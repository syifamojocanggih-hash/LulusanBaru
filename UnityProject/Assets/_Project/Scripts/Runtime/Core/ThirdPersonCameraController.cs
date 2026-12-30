using UnityEngine;
using UnityEngine.InputSystem;

namespace LulusanBaru.Core
{
    public class ThirdPersonCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.45f, 0f);

        [Header("Orbit")]
        [SerializeField] private float distance = 3.8f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private float gamepadSensitivity = 120f;
        [SerializeField] private float positionSmoothSpeed = 14f;

        [Header("Collision (3m interior ceiling safe)")]
        [SerializeField] private float collisionRadius = 0.22f;
        [SerializeField] private float minCollisionDistance = 0.8f;
        [SerializeField] private LayerMask collisionMask = ~0;

        [Header("Cursor")]
        [SerializeField] private bool lockCursorOnStart = true;

        private float _yaw;
        private float _pitch = 15f;

        public bool IsCameraLocked { get; set; }

        private void Start()
        {
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
            }

            SetCursorLocked(lockCursorOnStart);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (!IsCameraLocked)
            {
                ReadLookInput();
            }

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 desiredOffset = rotation * new Vector3(0f, 0f, -distance);
            Vector3 desiredPos = pivot + desiredOffset;

            float actualDistance = distance;
            if (Physics.SphereCast(pivot, collisionRadius, desiredOffset.normalized, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                actualDistance = Mathf.Clamp(hit.distance - 0.1f, minCollisionDistance, distance);
                desiredPos = pivot + desiredOffset.normalized * actualDistance;
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime));
            transform.LookAt(pivot);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
            }
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void ReadLookInput()
        {
            var mouse = Mouse.current;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch -= delta.y * mouseSensitivity;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.01f)
                {
                    _yaw += stick.x * gamepadSensitivity * Time.deltaTime;
                    _pitch -= stick.y * gamepadSensitivity * Time.deltaTime;
                }
            }

            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }
    }
}
