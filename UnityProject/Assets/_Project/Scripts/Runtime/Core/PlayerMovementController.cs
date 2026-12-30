using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LulusanBaru.Core
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovementController : MonoBehaviour
    {
        [Header("Movement (P06 Scale: 1.75m height, 0.32m radius)")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.4f;
        [SerializeField] private float rotationSmoothTime = 0.12f;
        [SerializeField] private float gravity = -18f;

        [Header("Interaction")]
        [SerializeField] private float interactDistance = 2.4f;
        [SerializeField] private float interactRadius = 0.45f;
        [SerializeField] private LayerMask interactableMask = ~0;
        [SerializeField] private Transform cameraTransform;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _turnSmoothVelocity;

        public bool IsInputLocked { get; set; }
        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public IInteractable CurrentInteractable { get; private set; }

        public event Action<IInteractable> OnInteractableChanged;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (_controller.height <= 0.1f)
            {
                _controller.height = 1.75f;
                _controller.radius = 0.32f;
                _controller.center = new Vector3(0f, 0.875f, 0f);
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            if (IsInputLocked)
            {
                IsMoving = false;
                IsSprinting = false;
                ApplyGravityOnly();
                return;
            }

            HandleMovement();
            UpdateInteractionTarget();
            HandleInteractionInput();
        }

        public void SetCameraTransform(Transform cam)
        {
            cameraTransform = cam;
        }

        private void HandleMovement()
        {
            Vector2 moveInput = ReadMoveInput();
            bool sprintHeld = ReadSprintInput();

            Vector3 inputDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
            IsMoving = inputDir.sqrMagnitude >= 0.01f;
            IsSprinting = IsMoving && sprintHeld;

            Vector3 horizontalMove = Vector3.zero;
            if (IsMoving)
            {
                float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
                float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;
                float smoothedAngle = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    targetAngle,
                    ref _turnSmoothVelocity,
                    rotationSmoothTime
                );

                transform.rotation = Quaternion.Euler(0f, smoothedAngle, 0f);
                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                float speed = IsSprinting ? sprintSpeed : walkSpeed;
                horizontalMove = moveDir.normalized * speed;
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = horizontalMove + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private void ApplyGravityOnly()
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;
            _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
        }

        private void UpdateInteractionTarget()
        {
            Vector3 origin = transform.position + Vector3.up * 1.1f;
            Vector3 direction = transform.forward;

            IInteractable found = null;
            if (Physics.SphereCast(origin, interactRadius, direction, out RaycastHit hit, interactDistance, interactableMask, QueryTriggerInteraction.Collide))
            {
                if (hit.collider.TryGetComponent<IInteractable>(out var direct) && direct.CanInteract)
                {
                    found = direct;
                }
                else
                {
                    var parentInteractable = hit.collider.GetComponentInParent<IInteractable>();
                    if (parentInteractable != null && parentInteractable.CanInteract)
                    {
                        found = parentInteractable;
                    }
                }
            }

            if (!ReferenceEquals(found, CurrentInteractable))
            {
                CurrentInteractable = found;
                OnInteractableChanged?.Invoke(CurrentInteractable);
            }
        }

        private void HandleInteractionInput()
        {
            if (CurrentInteractable == null || !CurrentInteractable.CanInteract)
            {
                return;
            }

            bool pressed = false;
            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                pressed = true;
            }

            var mouse = Mouse.current;
            if (!pressed && mouse != null && Cursor.lockState == CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                pressed = true;
            }

            var pad = Gamepad.current;
            if (!pressed && pad != null && pad.buttonSouth.wasPressedThisFrame)
            {
                pressed = true;
            }

            if (pressed)
            {
                CurrentInteractable.Interact(gameObject);
            }
        }

        private static Vector2 ReadMoveInput()
        {
            Vector2 move = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude)
                {
                    move = stick;
                }
            }

            return Vector2.ClampMagnitude(move, 1f);
        }

        private static bool ReadSprintInput()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed))
            {
                return true;
            }

            var pad = Gamepad.current;
            return pad != null && (pad.leftStickButton.isPressed || pad.rightTrigger.ReadValue() > 0.5f);
        }
    }
}
