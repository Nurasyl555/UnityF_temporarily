using SunfallHaven.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfallHaven.Player
{
    /// <summary>
    /// Third-person character controller with smooth acceleration/deceleration,
    /// responsive coyote-time jumping, and support for disappearing platforms.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 8.5f;
        [SerializeField] private float groundAcceleration = 26f;
        [SerializeField] private float groundDeceleration = 32f;
        [SerializeField] private float airAcceleration = 12f;
        [SerializeField] private float rotationSmoothTime = 0.12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.7f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("References")]
        [Tooltip("Leave empty to automatically use Camera.main")]
        [SerializeField] private Transform cameraTransform;

        [Header("Jump Sound")]
        [SerializeField] private AudioSource jumpAudioSource;
        [SerializeField] private AudioClip jumpSound; // Male jump sound
        [SerializeField] private AudioClip femaleJumpSound; // Female jump sound

        private CharacterController controller;
        private Animator animator;
        private Vector3 currentHorizontalVelocity;
        private float verticalVelocity;
        private float turnSmoothVelocity;
        private float lastGroundedTime = -10f;
        private float lastJumpPressedTime = -10f;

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
            if (ExplorerOptions.UsesWoman && animator) EquipWomanModel();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            CacheAnimatorParameters();
        }

        private void EquipWomanModel()
        {
            var options = ExplorerOptions.Load();
            if (!options || !options.womanModel) return;

            var original = animator.transform;
            var model = Instantiate(options.womanModel, original.parent, false);
            var replacement = model.GetComponent<Animator>();
            if (!replacement || !replacement.isHuman || original == transform)
            {
                Destroy(model);
                return;
            }

            model.transform.SetLocalPositionAndRotation(original.localPosition, original.localRotation);
            model.transform.localScale = original.localScale;
            replacement.runtimeAnimatorController = animator.runtimeAnimatorController;
            replacement.applyRootMotion = animator.applyRootMotion;
            replacement.speed = animator.speed;
            var equipment = GetComponent<PlayerMacheteDisplay>();
            if (equipment) equipment.AttachToHand(replacement.GetBoneTransform(HumanBodyBones.RightHand));
            original.gameObject.SetActive(false);
            animator = replacement;
        }

        public void ResetVerticalVelocity()
        {
            verticalVelocity = -2f;
        }

        public void ResetVelocity()
        {
            currentHorizontalVelocity = Vector3.zero;
            verticalVelocity = -2f;
            lastGroundedTime = -10f;
            lastJumpPressedTime = -10f;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (controller.isGrounded)
            {
                lastGroundedTime = Time.time;
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                lastJumpPressedTime = Time.time;
            }

            Vector2 moveInput = ReadMoveInput(keyboard);
            bool isSprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

            HandleGravityAndJump();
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

        private void HandleGravityAndJump()
        {
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            bool canCoyoteJump = (Time.time - lastGroundedTime) <= coyoteTime;
            bool hasBufferedJump = (Time.time - lastJumpPressedTime) <= jumpBufferTime;


if (canCoyoteJump && hasBufferedJump)
{
    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
    lastGroundedTime = -10f;
    lastJumpPressedTime = -10f;

    if (hasJumpParam && animator != null)
    {
        animator.SetTrigger(JumpHash);
    }

    AudioClip selectedJumpSound = ExplorerOptions.UsesWoman && femaleJumpSound != null
        ? femaleJumpSound
        : jumpSound;

    if (jumpAudioSource != null && selectedJumpSound != null)
    {
        float sfxVolume = SettingsManager.UsesMixer ? 1f : SettingsManager.Current.sfxVolume;
        jumpAudioSource.PlayOneShot(selectedJumpSound, sfxVolume);
    }
}


            verticalVelocity += gravity * Time.deltaTime;
        }

        private float HandleMovement(Vector2 moveInput, bool isSprinting)
        {
            Vector3 desiredVelocity = Vector3.zero;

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
                float targetSpeed = isSprinting ? sprintSpeed : walkSpeed;
                desiredVelocity = moveDir.normalized * targetSpeed;
            }

            float accelRate;
            if (controller.isGrounded)
            {
                accelRate = desiredVelocity.sqrMagnitude > 0.01f ? groundAcceleration : groundDeceleration;
            }
            else
            {
                accelRate = desiredVelocity.sqrMagnitude > 0.01f ? airAcceleration : airAcceleration * 0.5f;
            }

            currentHorizontalVelocity = Vector3.MoveTowards(
                currentHorizontalVelocity,
                desiredVelocity,
                accelRate * Time.deltaTime
            );

            Vector3 velocity = currentHorizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            return currentHorizontalVelocity.magnitude;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.5f)
            {
                var platform = hit.collider.GetComponentInParent<SunfallHaven.Environment.DisappearingPlatform>();
                if (platform != null)
                {
                    platform.NotifyPlayerStepped();
                }
            }

            var barrier = hit.collider.GetComponentInParent<SunfallHaven.Environment.IslandProgressionBarrier>();
            if (barrier != null)
            {
                barrier.NotifyPlayerTouched();
            }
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
