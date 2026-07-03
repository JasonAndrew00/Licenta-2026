using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildingGraph : MonoBehaviour
{
    public static BuildingGraph Instance { get; private set; }

    public static bool SkipChecks;

    [Tooltip("Two sockets are considered connected when closer than this (world units).")]
    public float connectionRadius = 0.35f;
    [Tooltip("Real-time seconds before unsupported pieces fall. Gives a brief visual pause.")]
    public float collapseDelay = 0.45f;

    private bool _checkPending;

    private void Awake() => Instance = this;

    public void OnPieceDestroyed()
    {
        if (SkipChecks || _checkPending) return;
        _checkPending = true;
        StartCoroutine(CollapseCheck());
    }

    private IEnumerator CollapseCheck()
    {
        yield return null; // let the destroyed piece actually leave the scene before scan
        _checkPending = false;

        var all = new List<BuildingPiece>(
            FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None));

        if (all.Count == 0) yield break;

        var adj = BuildAdjacency(all);

        var supported = new HashSet<BuildingPiece>();
        var queue     = new Queue<BuildingPiece>();

        foreach (var p in all)
            if (IsGrounded(p)) { supported.Add(p); queue.Enqueue(p); }

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (!adj.TryGetValue(cur, out var neighbours)) continue;
            foreach (var nb in neighbours)
                if (supported.Add(nb)) queue.Enqueue(nb);
        }

        var collapse = new List<BuildingPiece>();
        foreach (var p in all)
            if (!supported.Contains(p)) collapse.Add(p);

        if (collapse.Count == 0) yield break;

        yield return new WaitForSecondsRealtime(collapseDelay);

        foreach (var p in collapse)
            if (p != null) p.CollapseDestroy();
    }

    private Dictionary<BuildingPiece, List<BuildingPiece>> BuildAdjacency(List<BuildingPiece> pieces)
    {
        var adj = new Dictionary<BuildingPiece, List<BuildingPiece>>();
        foreach (var p in pieces) adj[p] = new List<BuildingPiece>();

        for (int i = 0; i < pieces.Count; i++)
        for (int j = i + 1; j < pieces.Count; j++)
        {
            if (!AreConnected(pieces[i], pieces[j])) continue;
            adj[pieces[i]].Add(pieces[j]);
            adj[pieces[j]].Add(pieces[i]);
        }
        return adj;
    }

    private bool AreConnected(BuildingPiece a, BuildingPiece b)
    {
        if (a.Sockets == null || b.Sockets == null) return false;
        foreach (var sa in a.Sockets)
        foreach (var sb in b.Sockets)
        {
            if (Vector3.Distance(sa.transform.position, sb.transform.position) > connectionRadius)
                continue;
            if (sa.Accepts(sb.type) || sb.Accepts(sa.type))
                return true;
        }
        return false;
    }


    private bool IsGrounded(BuildingPiece piece)
    {
        var renderers = piece.GetComponentsInChildren<Renderer>();
        float bottomY = piece.transform.position.y;
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            bottomY = b.min.y;
        }

        Vector3 origin = new Vector3(piece.transform.position.x, bottomY + 0.12f, piece.transform.position.z);
        return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.4f)
               && hit.collider is TerrainCollider;
    }
}
