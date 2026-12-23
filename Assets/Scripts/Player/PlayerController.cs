using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Player
{
    /// <summary>
    /// 1인칭 이동과 시점 회전. 몸통은 좌우(yaw), 카메라는 상하(pitch)를 담당한다.
    /// 수치는 PlayerSettings 에셋에서 읽는다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [Tooltip("Assets/InputSystem_Actions.inputactions")]
        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("PlayerCamera(자식). 비워두면 자식에서 Camera를 찾는다")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private bool lockCursor = true;

        private CharacterController controller;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;

        private float pitch;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (cameraPivot == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }

            if (settings == null || inputActions == null || cameraPivot == null)
            {
                Debug.LogError("PlayerController: settings, inputActions, 카메라 중 비어 있는 항목이 있습니다.", this);
                enabled = false;
                return;
            }

            moveAction = inputActions.FindAction("Player/Move", true);
            lookAction = inputActions.FindAction("Player/Look", true);
            sprintAction = inputActions.FindAction("Player/Sprint", true);
        }

        private void OnEnable()
        {
            if (moveAction == null) return;
            moveAction.Enable();
            lookAction.Enable();
            sprintAction.Enable();

            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            if (moveAction == null) return;
            moveAction.Disable();
            lookAction.Disable();
            sprintAction.Disable();

            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            Look();
            Move();
        }

        private void Look()
        {
            // 마우스 델타는 프레임 간 이동량이므로 deltaTime을 곱하지 않는다.
            Vector2 delta = lookAction.ReadValue<Vector2>() * UserPrefs.LookSensitivity(settings);

            transform.Rotate(0f, delta.x, 0f, Space.Self);

            pitch = Mathf.Clamp(pitch - (UserPrefs.InvertY ? -delta.y : delta.y), -settings.MaxPitch, settings.MaxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move()
        {
            Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            float speed = sprintAction.IsPressed() ? settings.SprintSpeed : settings.WalkSpeed;

            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity, target, settings.Acceleration * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -settings.GroundedStickSpeed;
            else
                verticalVelocity -= settings.Gravity * Time.deltaTime;

            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }
    }
}
