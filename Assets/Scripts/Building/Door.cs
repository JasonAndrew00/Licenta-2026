using System.Collections;
using UnityEngine;

public class Door : MonoBehaviour, IInteractable
{
    [Tooltip("The visible door slab. Must be a child of this Hinge at edit time.")]
    public Transform slab;

    [Tooltip("Degrees the door rotates open. Negative swings the opposite way.")]
    public float openAngle = 90f;
    [Tooltip("Swing speed in degrees per second.")]
    public float speed = 220f;
    [Tooltip("World-space hinge axis. Use Vector3.up for normal doors.")]
    public Vector3 hingeAxis = Vector3.up;
    [Tooltip("Name shown in the player prompt, e.g. \"Door\" or \"Window\".")]
    public string objectName = "Door";

    public static bool GhostMode;

    public bool IsOpen { get; private set; }

    private Vector3    _slabRestPos;
    private Quaternion _slabRestRot;
    private float      _currentAngle;
    private Coroutine  _swing;

    private void Awake()
    {
        if (slab == null)
        {
            Debug.LogError("[Door] Slab not assigned in inspector.");
            enabled = false;
            return;
        }

        // ghost preview – leave it attached so it moves with the wall
        if (GhostMode)
        {
            enabled = false;
            return;
        }


        //wall prefabs are non-uniformly scaled: pull the slab out of the hierarchy so it can swing cleanly
        _slabRestPos = slab.position;
        _slabRestRot = slab.rotation;
        slab.SetParent(null, worldPositionStays: true);

        var proxy = slab.gameObject.AddComponent<DoorSlab>();
        proxy.door = this;
    }

    private void OnDestroy()
    {
        // the slab is unparented need manual cleanup
        if (slab != null) Destroy(slab.gameObject);
    }

    public string GetPromptText() => IsOpen ? $"[F] Close {objectName}" : $"[F] Open {objectName}";

    public void Interact()
    {
        IsOpen = !IsOpen;
        if (_swing != null) StopCoroutine(_swing);
        _swing = StartCoroutine(Swing(IsOpen ? openAngle : 0f));
    }

    public void SetOpenImmediate(bool open)
    {
        IsOpen = open;
        if (_swing != null) { StopCoroutine(_swing); _swing = null; }
        ApplyAngle(open ? openAngle : 0f);
    }

    private IEnumerator Swing(float targetAngle)
    {
        while (Mathf.Abs(_currentAngle - targetAngle) > 0.5f)
        {
            _currentAngle = Mathf.MoveTowards(_currentAngle, targetAngle, speed * Time.deltaTime);
            ApplyAngle(_currentAngle);
            yield return null;
        }
        ApplyAngle(targetAngle);
        _swing = null;
    }

    private void ApplyAngle(float angle)
    {
        if (slab == null) return;
        // reset to the closed pose first  then swing around the hinge
        slab.position = _slabRestPos;
        slab.rotation = _slabRestRot;
        slab.RotateAround(transform.position, hingeAxis, angle);
        _currentAngle = angle;
    }
}
