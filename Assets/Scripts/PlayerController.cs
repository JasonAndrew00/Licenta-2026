using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }
    public float CameraPitch => _cameraPitch;
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 2f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -20f;

    [Header("Flying")]
    [SerializeField] private float flySpeed = 8f;
    [SerializeField] private float flyVerticalSpeed = 6f;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maxPitchAngle = 85f;

    private CharacterController _cc;
    private InputSystem_Actions _input;
    private Transform _cameraTransform;

    private float _cameraPitch;
    private Vector3 _velocity;
    private bool _isFlying;

    private void Awake()
    {
        Instance = this;
        _cc = GetComponent<CharacterController>();
        _input = new InputSystem_Actions();

        Camera cam = GetComponentInChildren<Camera>();
        if (cam != null)
            _cameraTransform = cam.transform;
        else
            Debug.LogError("PlayerController: no Camera found in children. Add a Camera as a child of the Player.");
    }

    private void OnEnable()  => _input.Enable();
    private void OnDisable() => _input.Disable();

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        SpawnSaveMenu();
        SpawnDeathScreen();
    }

    private void SpawnSaveMenu()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        if (FindAnyObjectByType<SaveMenuUI>() != null) return;

        var go = new GameObject("SaveMenuUI", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.AddComponent<SaveMenuUI>();
    }

    private void SpawnDeathScreen()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        if (FindAnyObjectByType<DeathScreenUI>() != null) return;

        var go = new GameObject("DeathScreenUI", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.AddComponent<DeathScreenUI>();
    }

    public void LoadCameraPitch(float pitch)
    {
        _cameraPitch = Mathf.Clamp(pitch, -maxPitchAngle, maxPitchAngle);
        if (_cameraTransform != null)
            _cameraTransform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

    private void Update()
    {
        HandleCursorLock();

        if (InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen || SaveMenuUI.IsOpen || DeathScreenUI.IsOpen) return;

        HandleFlyToggle();
        HandleLook();
        HandleMove();
    }

    // menu cursor locking
    private void HandleCursorLock()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame
            && Cursor.lockState != CursorLockMode.Locked
            && !InventoryUI.IsOpen && !CraftingUI.IsOpen
            && !BuildMenuUI.IsOpen && !SaveMenuUI.IsOpen && !DeathScreenUI.IsOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void HandleFlyToggle()
    {
        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            _isFlying = !_isFlying;
            _velocity = Vector3.zero;
        }
    }

    private void HandleLook()
    {
        if (_cameraTransform == null) return;

        Vector2 delta = _input.Player.Look.ReadValue<Vector2>();

        _cameraPitch -= delta.y * mouseSensitivity;
        _cameraPitch = Mathf.Clamp(_cameraPitch, -maxPitchAngle, maxPitchAngle);
        _cameraTransform.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);

        transform.Rotate(Vector3.up * (delta.x * mouseSensitivity));
    }

    private void HandleMove()
    {
        Vector2 moveInput = _input.Player.Move.ReadValue<Vector2>();
        bool canSprint = PlayerStats.Instance == null || PlayerStats.Instance.CanSprint;
        bool sprinting = _input.Player.Sprint.IsPressed() && canSprint;
        bool moving    = moveInput.sqrMagnitude > 0.01f;

        PlayerStats.Instance?.DrainMovement(moving, sprinting && moving);

        Vector3 horizontal = transform.right * moveInput.x + transform.forward * moveInput.y;

        if (_isFlying)
        {
            float vertical = 0f;
            if (_input.Player.Jump.IsPressed())   vertical =  1f;
            if (_input.Player.Crouch.IsPressed()) vertical = -1f;

            float speed = sprinting ? flySpeed * sprintMultiplier : flySpeed;
            _cc.Move((horizontal * speed + Vector3.up * (vertical * flyVerticalSpeed)) * Time.deltaTime);
        }
        else
        {
            if (_cc.isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;

            if (_input.Player.Jump.triggered && _cc.isGrounded)
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _velocity.y += gravity * Time.deltaTime;

            float speed = sprinting ? walkSpeed * sprintMultiplier : walkSpeed;
            _cc.Move((horizontal * speed + Vector3.up * _velocity.y) * Time.deltaTime);
        }
    }
}
