using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfallHaven.Player
{
    /// <summary>
    /// Third-person character controller using Unity's new Input System (WASD + Shift + Space).
    /// Moves relative to the active camera and optionally drives Animator parameters if present.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;
        [SerializeField] private float rotationSmoothTime = 0.1f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.5f;
        [SerializeField] private float gravity = -20f;

        [Header("References")]
        [Tooltip("Leave empty to automatically use Camera.main")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private Animator animator;
        private float verticalVelocity;
        private float turnSmoothVelocity;

        private bool hasBlendParam;
        private bool hasSpeedParam;
        private bool hasJumpParam;
        private bool hasGroundedParam;

        private static readonly int BlendHash = Animator.StringToHash("Blend");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            CacheAnimatorParameters();
        }

        public void ResetVerticalVelocity()
        {
            verticalVelocity = -2f;
        }

        private void Update()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            Vector2 moveInput = ReadMoveInput(keyboard);
            bool isSprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            bool jumpPressed = keyboard.spaceKey.wasPressedThisFrame;

            HandleGravityAndJump(jumpPressed);
            float currentHorizontalSpeed = HandleMovement(moveInput, isSprinting);
            UpdateAnimator(currentHorizontalSpeed);
        }

        private static Vector2 ReadMoveInput(Keyboard keyboard)
        {
            float x = 0f;
            float y = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;

            Vector2 input = new Vector2(x, y);
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        private void HandleGravityAndJump(bool jumpPressed)
        {
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (controller.isGrounded && jumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (hasJumpParam)
                {
                    animator.SetTrigger(JumpHash);
                }
            }

            verticalVelocity += gravity * Time.deltaTime;
        }

        private float HandleMovement(Vector2 moveInput, bool isSprinting)
        {
            Vector3 horizontalMove = Vector3.zero;
            float speed = 0f;

            if (moveInput.sqrMagnitude >= 0.01f)
            {
                float targetAngle = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg;
                if (cameraTransform != null)
                {
                    targetAngle += cameraTransform.eulerAngles.y;
                }

                float angle = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    targetAngle,
                    ref turnSmoothVelocity,
                    rotationSmoothTime
                );
                transform.rotation = Quaternion.Euler(0f, angle, 0f);

                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                speed = isSprinting ? sprintSpeed : walkSpeed;
                horizontalMove = moveDir.normalized * speed;
            }

            Vector3 velocity = horizontalMove + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
            return speed;
        }

        private void UpdateAnimator(float speed)
        {
            if (animator == null)
            {
                return;
            }

            if (hasSpeedParam)
            {
                animator.SetFloat(SpeedHash, speed);
            }

            if (hasBlendParam)
            {
                float normalized = sprintSpeed > 0f ? Mathf.Clamp01(speed / sprintSpeed) : 0f;
                animator.SetFloat(BlendHash, normalized);
            }

            if (hasGroundedParam)
            {
                animator.SetBool(GroundedHash, controller.isGrounded);
            }
        }

        private void CacheAnimatorParameters()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.nameHash == BlendHash) hasBlendParam = true;
                else if (param.nameHash == SpeedHash) hasSpeedParam = true;
                else if (param.nameHash == JumpHash) hasJumpParam = true;
                else if (param.nameHash == GroundedHash) hasGroundedParam = true;
            }
        }
    }
}
