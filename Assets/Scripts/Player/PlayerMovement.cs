using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.8f;
    [SerializeField] private float walkSpeed = 2.8f;
    [SerializeField] private float blockSpeedMultiplier = 0.65f;
    [SerializeField] private float rotationSpeed = 14f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Camera Feel")]
    [SerializeField] private float baseFov = 60f;
    [SerializeField] private float runFov = 65f;
    [SerializeField] private float fovLerpSpeed = 6f;

    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;

    private CharacterController controller;
    private Transform cameraTransform;
    private Animator animator;
    private PlayerCombat combat;
    private CinemachineInputAxisController camInput;
    private CinemachineCamera cinemachineCam;
    private Vector3 currentHorizontalVelocity;
    private Vector2 currentAnimInput;
    private float verticalVelocity;
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cameraTransform = Camera.main != null ? Camera.main.transform : null;
        animator = GetComponentInChildren<Animator>();
        combat = GetComponent<PlayerCombat>();
    }

    private void OnEnable()
    {
        if (moveAction != null)
            moveAction.action.Enable();

        if (!Application.isBatchMode)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SetCameraLookEnabled(true);
        }
    }

    private void OnDisable()
    {
        if (moveAction != null)
            moveAction.action.Disable();

        currentHorizontalVelocity = Vector3.zero;
        currentAnimInput = Vector2.zero;
        verticalVelocity = 0f;

        if (animator != null)
        {
            animator.SetFloat(MoveXHash, 0f);
            animator.SetFloat(MoveYHash, 0f);
        }

        if (!Application.isBatchMode)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetCameraLookEnabled(false);
        }
    }

    private void Update()
    {
        UpdateCursorLock();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        Vector2 input = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
        bool isAttacking = combat != null && combat.IsAttacking;
        bool isBlocking = combat != null && combat.IsBlocking;
        // Default to walk; hold Left Shift to run.
        bool isRunHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        // Combat strafe mode: always face camera forward so S walks back and A/D strafe.
        if (cameraTransform != null && !isAttacking)
        {
            Vector3 camForward = cameraTransform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(camForward.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }

        Vector3 moveDir = isAttacking ? Vector3.zero : GetCameraRelativeDirection(input);
        float baseSpeed = isRunHeld && !isBlocking ? moveSpeed : walkSpeed;
        float targetSpeed = baseSpeed * (isBlocking ? blockSpeedMultiplier : 1f);
        Vector3 targetVelocity = moveDir * targetSpeed;

        currentHorizontalVelocity = Vector3.MoveTowards(
            currentHorizontalVelocity,
            targetVelocity,
            acceleration * Time.deltaTime);

        ApplyGravity();

        Vector3 velocity = currentHorizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
        {
            // Keep animation speed tied 1:1 to real movement speed so legs do not slide.
            float animScale = (isRunHeld && !isBlocking) ? 1f : 0.5f;
            Vector2 targetAnim = isAttacking ? Vector2.zero : input.normalized * animScale;
            currentAnimInput = Vector2.MoveTowards(currentAnimInput, targetAnim, 10f * Time.deltaTime);
            animator.SetFloat(MoveXHash, currentAnimInput.x);
            animator.SetFloat(MoveYHash, currentAnimInput.y);
        }

        // Dynamic FOV shift (God of War style) for better running momentum feel.
        if (cinemachineCam == null)
            cinemachineCam = FindFirstObjectByType<CinemachineCamera>();
        if (cinemachineCam != null)
        {
            float targetFov = (isRunHeld && !isBlocking && input.sqrMagnitude > 0.001f) ? runFov : baseFov;
            cinemachineCam.Lens.FieldOfView = Mathf.Lerp(cinemachineCam.Lens.FieldOfView, targetFov, fovLerpSpeed * Time.deltaTime);
        }
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.001f)
            return Vector3.zero;

        if (cameraTransform == null)
            return new Vector3(input.x, 0f, input.y).normalized;

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return (forward * input.y + right * input.x).normalized;
    }

    private void ApplyGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            // Small downward force keeps CharacterController snapped to slopes.
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void UpdateCursorLock()
    {
        if (Application.isBatchMode)
            return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetCameraLookEnabled(false);
        }
        else if (Cursor.lockState == CursorLockMode.None &&
                 Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame &&
                 !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SetCameraLookEnabled(true);
        }

        // Keep Cinemachine input state strictly synced with cursor lock so mouse look never gets stuck off.
        SetCameraLookEnabled(Cursor.lockState == CursorLockMode.Locked);
    }

    private void SetCameraLookEnabled(bool enabled)
    {
        if (camInput == null)
            camInput = FindFirstObjectByType<CinemachineInputAxisController>();
        if (camInput != null)
            camInput.enabled = enabled;
    }
}
