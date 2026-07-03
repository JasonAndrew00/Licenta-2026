using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class BuildingSystem : MonoBehaviour
{
    public static BuildingSystem Instance { get; private set; }

    [Header("Pieces")]
    public BuildingPieceData[] pieces;

    [Header("Settings")]
    [Tooltip("How far forward the placement raycast reaches.")]
    public float placeRange = 12f;
    [Tooltip("Grid cell size used when snapping to terrain.")]
    public float gridSize   = 3f;

    [Header("Ghost Materials (auto-created if left blank)")]
    public Material ghostValidMaterial;
    public Material ghostInvalidMaterial;

    public bool IsPlacing { get; private set; }
    public bool MenuOpen  { get; private set; }

    public event System.Action<bool> OnMenuToggled;

    private BuildingPieceData _selected;
    private GameObject        _ghost;
    private BuildingPiece     _ghostPiece;
    private bool              _ghostValid;
    private float             _ghostYRot;
    private Quaternion        _ghostBaseRot;

    private void Awake()
    {
        Instance = this;
        EnsureGhostMaterials();
        if (GetComponent<BuildingGraph>() == null)
            gameObject.AddComponent<BuildingGraph>();
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        bool otherUIOpen = InventoryUI.IsOpen || CraftingUI.IsOpen || SaveMenuUI.IsOpen;

        if (kb.bKey.wasPressedThisFrame && !otherUIOpen)
        {
            if (IsPlacing)
            {
                CancelPlacement();
                OpenMenu();
            }
            else
            {
                SetMenuOpen(!MenuOpen);
            }
        }

        if (!IsPlacing) return;

        UpdateGhost();

        if (kb.rKey.wasPressedThisFrame)
            _ghostYRot = (_ghostYRot + 90f) % 360f;

        if (Mouse.current.leftButton.wasPressedThisFrame && _ghostValid)
            ConfirmPlacement();

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelPlacement();
            OpenMenu();
        }
    }

    public void SelectPiece(BuildingPieceData piece)
    {
        if (piece?.prefab == null)
        {
            Debug.LogWarning("[Building] Piece or prefab is null — assign the Prefab field on your BuildingPieceData asset.");
            return;
        }

        _selected  = piece;
        _ghostYRot = 0f;
        IsPlacing  = true;
        SetMenuOpen(false);
        Cursor.lockState = CursorLockMode.Locked;
        SpawnGhost();
    }

    public void CancelPlacement()
    {
        IsPlacing = false;
        DestroyGhost();
    }

    public void ForceCloseMenu()
    {
        if (IsPlacing) CancelPlacement();
        SetMenuOpen(false);
    }

    private void OpenMenu()
    {
        SetMenuOpen(true);
    }

    private void SetMenuOpen(bool open)
    {
        MenuOpen = open;
        OnMenuToggled?.Invoke(open);
        if (!open && !IsPlacing)
        {
            bool anyUI = InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen;
            if (!anyUI) Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void SpawnGhost()
    {
        DestroyGhost();

        Camera cam = Camera.main;
        Vector3 startPos = cam != null
            ? cam.transform.position + cam.transform.forward * 3f
            : Vector3.zero;

        _ghostBaseRot = _selected.prefab.transform.rotation;
        Door.GhostMode = true;
        _ghost         = Instantiate(_selected.prefab, startPos, _ghostBaseRot);
        Door.GhostMode = false;
        _ghostPiece    = _ghost.GetComponent<BuildingPiece>();

        foreach (var col in _ghost.GetComponentsInChildren<Collider>())
            col.enabled = false;
        foreach (var rb in _ghost.GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = true;
        var obs = _ghost.GetComponent<NavMeshObstacle>();
        if (obs != null) obs.enabled = false;

        ApplyGhostMaterials(true);
    }

    private void DestroyGhost()
    {
        if (_ghost != null) { Destroy(_ghost); _ghost = null; }
        _ghostPiece = null;
    }

    private void UpdateGhost()
    {
        if (_ghost == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        _ghost.transform.rotation = Quaternion.Euler(0f, _ghostYRot, 0f) * _ghostBaseRot;

        bool placed = false;

        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, placeRange))
        {
            if (_selected.isFurniture)
            {
                var host = hit.collider.GetComponentInParent<BuildingPiece>();
                placed = host != null && TrySnapToHostSurface(host, hit);
            }
            else
            {
                var targetPiece = hit.collider.GetComponentInParent<BuildingPiece>();

                bool snapped = targetPiece != null && _ghostPiece != null
                               && TrySnapToSockets(targetPiece, hit.point);

                if (!snapped)
                    SnapToTerrain(hit.point);
                placed = true;
            }
        }

        _ghostValid = placed && !HasOverlap();
        ApplyGhostMaterials(_ghostValid);
    }

    private bool TrySnapToSockets(BuildingPiece target, Vector3 hitPoint)
    {
        if (_ghostPiece.Sockets == null) return false;

        SnapSocket bestTarget = null;
        SnapSocket bestGhost  = null;
        float      bestDist   = float.MaxValue;

        foreach (var ts in target.Sockets)
        foreach (var gs in _ghostPiece.Sockets)
        {
            if (!ts.Accepts(gs.type)) continue;
            float d = Vector3.Distance(ts.transform.position, hitPoint);
            if (d < bestDist) { bestDist = d; bestTarget = ts; bestGhost = gs; }
        }

        if (bestTarget == null) return false;

        SnapGhostToSocket(bestGhost, bestTarget);
        return true;
    }

    private void SnapGhostToSocket(SnapSocket ghostSock, SnapSocket targetSock)
    {
        bool wallOnFloor  = ghostSock.type == SocketType.WallBase  && targetSock.type == SocketType.FloorEdge;
        bool stairOnFloor = ghostSock.type == SocketType.StairBase &&
                            (targetSock.type == SocketType.FloorCenter || targetSock.type == SocketType.StairTop);

        if (wallOnFloor)
        {
            // only rotate around Y 
            Vector3 ghostFwd  = Vector3.ProjectOnPlane(ghostSock.transform.forward, Vector3.up);
            Vector3 targetFwd = Vector3.ProjectOnPlane(targetSock.transform.forward, Vector3.up);
            if (ghostFwd.sqrMagnitude > 0.001f && targetFwd.sqrMagnitude > 0.001f)
            {
                float yAngle = Vector3.SignedAngle(ghostFwd.normalized, targetFwd.normalized, Vector3.up);
                _ghost.transform.rotation = Quaternion.AngleAxis(yAngle, Vector3.up) * _ghost.transform.rotation;
            }
        }
        else if (stairOnFloor)
        {
            // spiral stairs stay however the player rotated them
        }
        else
        {
            Quaternion fromTo = Quaternion.FromToRotation(
                ghostSock.transform.forward, -targetSock.transform.forward);
            _ghost.transform.rotation = fromTo * _ghost.transform.rotation;
        }

        Vector3 offset = ghostSock.transform.position - _ghost.transform.position;
        _ghost.transform.position = targetSock.transform.position - offset;

        bool needsLift = wallOnFloor || stairOnFloor
                      || (ghostSock.type == SocketType.FloorBottom && targetSock.type == SocketType.WallTop);
        if (needsLift)
        {
            var renderers = _ghost.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                float lift = targetSock.transform.position.y - b.min.y;
                _ghost.transform.position += Vector3.up * lift;
            }
        }
    }

    private bool TrySnapToHostSurface(BuildingPiece host, RaycastHit hit)
    {
        if (Vector3.Dot(hit.normal, Vector3.up) < 0.5f) return false;

        Vector3 localHit = host.transform.InverseTransformPoint(hit.point);
        float cell = _selected.furnitureCellSize;
        if (cell > 0f)
        {
            localHit.x = Mathf.Round(localHit.x / cell) * cell;
            localHit.z = Mathf.Round(localHit.z / cell) * cell;
        }
        Vector3 worldXZ = host.transform.TransformPoint(localHit);

        _ghost.transform.position = new Vector3(worldXZ.x, hit.point.y, worldXZ.z);

        var renderers = _ghost.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float lift = hit.point.y - b.min.y;
            _ghost.transform.position += Vector3.up * lift;
        }
        return true;
    }

    private void SnapToTerrain(Vector3 hitPoint)
    {
        float g = _selected.snapGridSize;
        float x = g > 0f ? Mathf.Round(hitPoint.x / g) * g : hitPoint.x;
        float z = g > 0f ? Mathf.Round(hitPoint.z / g) * g : hitPoint.z;
        _ghost.transform.position = new Vector3(x, hitPoint.y, z);

        var renderers = _ghost.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float sinkDepth = _ghost.transform.position.y - b.min.y;
            _ghost.transform.position += Vector3.up * sinkDepth;
        }
    }

    private bool HasOverlap()
    {
        var renderers = _ghost.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;

        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);

        Collider[] hits = Physics.OverlapBox(
            b.center, b.extents * 0.85f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

        foreach (var c in hits)
        {
            if (c is TerrainCollider) continue;
            if (c.GetComponentInParent<PlayerController>() != null) continue;
            // doorways/windows are hollow -let pieces share their space 
            if (IsPassThrough(c)) continue;
            return true;
        }
        return false;
    }

    private static bool IsPassThrough(Collider c)
    {
        if (c.GetComponentInParent<DoorSlab>() != null) return true;
        var bp = c.GetComponentInParent<BuildingPiece>();
        return bp != null && bp.GetComponentInChildren<Door>(true) != null;
    }

    private void ConfirmPlacement()
    {
        if (!CanAfford()) return;

        if (Inventory.Instance != null)
            foreach (var cost in _selected.costs)
                Inventory.Instance.RemoveItem(cost.item, cost.amount);

        Instantiate(_selected.prefab, _ghost.transform.position, _ghost.transform.rotation);

        _ghostYRot = 0f;
        SpawnGhost();
    }

    private bool CanAfford()
    {
        if (Inventory.Instance == null) return true;
        foreach (var cost in _selected.costs)
        {
            int have = Inventory.Instance.CountItem(cost.item);
            Debug.Log($"[Building] Cost check: {cost.item?.itemName ?? "NULL item"} need={cost.amount} have={have}");
            if (have < cost.amount) return false;
        }
        return true;
    }

    private void ApplyGhostMaterials(bool valid)
    {
        if (_ghost == null) return;
        Material mat = valid ? ghostValidMaterial : ghostInvalidMaterial;
        if (mat == null) return;
        var renderers = _ghost.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            Debug.LogWarning("[BuildingSystem] Ghost has no Renderer components — prefab may be missing a mesh.");
        foreach (var r in renderers)
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.materials = mats;
        }
    }

    private void EnsureGhostMaterials()
    {
        if (ghostValidMaterial == null)
            ghostValidMaterial = CreateGhostMaterial(new Color(0.15f, 0.85f, 0.15f, 0.4f));
        if (ghostInvalidMaterial == null)
            ghostInvalidMaterial = CreateGhostMaterial(new Color(0.85f, 0.1f, 0.1f, 0.4f));
    }

    private static Material CreateGhostMaterial(Color color)
    {
        Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (urpUnlit != null)
        {
            var mat = new Material(urpUnlit);
            mat.SetFloat("_Surface", 1f);   //  needed for the alpha to actually show
            mat.SetFloat("_Blend",   0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.color = color;
            Debug.Log($"[BuildingSystem] Ghost material created using URP/Unlit  color={color}");
            return mat;
        }

        Shader sh = Shader.Find("Sprites/Default")
                 ?? Shader.Find("Unlit/Transparent Colored")
                 ?? Shader.Find("Standard");

        if (sh == null)
        {
            Debug.LogError("[BuildingSystem] Could not find a shader for ghost materials. " +
                           "Assign ghostValidMaterial and ghostInvalidMaterial manually in the Inspector.");
            return null;
        }

        var fallback = new Material(sh) { color = color };
        if (sh.name == "Standard")
        {
            fallback.SetFloat("_Mode", 3f);
            fallback.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fallback.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            fallback.SetInt("_ZWrite", 0);
            fallback.DisableKeyword("_ALPHATEST_ON");
            fallback.EnableKeyword("_ALPHABLEND_ON");
            fallback.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            fallback.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        Debug.Log($"[BuildingSystem] Ghost material created using {sh.name}  color={color}");
        return fallback;
    }
}
