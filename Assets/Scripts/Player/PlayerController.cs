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
        private PlayerHands hands;
        private float swayWeight;
        private float swayPhase;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float stunStart = float.NegativeInfinity;
        private float stunSeconds;

        /// <summary>맞아서 움직이거나 조작할 수 없는 중인지.</summary>
        public bool Stunned => Time.time < stunStart + stunSeconds;

        /// <summary>연출 중이라 시점과 이동을 막은 상태. 커서는 잠긴 채로 둔다.</summary>
        public bool Frozen { get; set; }

        /// <summary>맞았거나 연출 중이라 조작을 받지 않는지.</summary>
        public bool Locked => Stunned || Frozen;

        private void Awake()
        {
            hands = GetComponent<PlayerHands>();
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

        /// <summary>
        /// <paramref name="point"/>를 화면 가운데에서 세로 화각의 <paramref name="above"/>배만큼 위에 두고 바라본다.
        /// 화면 아래를 가리는 창을 열 때 상대의 얼굴이 보이게 한다.
        /// </summary>
        public void LookToward(Vector3 point, float above)
        {
            Vector3 to = point - cameraPivot.position;
            transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f);
            float toPoint = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            var view = cameraPivot.GetComponentInChildren<Camera>();
            pitch = Mathf.Clamp(toPoint + view.fieldOfView * above, -settings.MaxPitch, settings.MaxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>맞아서 <paramref name="from"/>의 반대쪽으로 밀려나고, <paramref name="seconds"/> 동안 조작할 수 없다.</summary>
        public void Stun(Vector3 from, float seconds)
        {
            Vector3 away = transform.position - from;
            away.y = 0f;
            horizontalVelocity = away.normalized * settings.KnockbackSpeed;
            stunStart = Time.time;
            stunSeconds = seconds;
        }

        // 맞은 순간 확 젖혀졌다가 풀릴 때까지 돌아오는 정도(0~1).
        private float StunTilt()
        {
            if (!Stunned) return 0f;
            float t = Time.time - stunStart;
            if (t < settings.StunTiltSeconds) return t / settings.StunTiltSeconds;
            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(settings.StunTiltSeconds, stunSeconds, t));
        }

        private void Update()
        {
            Look();
            Move();
        }

        private void Look()
        {
            // 마우스 델타는 프레임 간 이동량이므로 deltaTime을 곱하지 않는다.
            Vector2 delta = Locked ? Vector2.zero : lookAction.ReadValue<Vector2>() * UserPrefs.LookSensitivity(settings);

            transform.Rotate(0f, delta.x, 0f, Space.Self);

            pitch = Mathf.Clamp(pitch - (UserPrefs.InvertY ? -delta.y : delta.y), -settings.MaxPitch, settings.MaxPitch);
            float tilt = StunTilt();
            Vector2 sway = HeavySway();
            cameraPivot.localRotation = Quaternion.Euler(pitch - settings.StunTilt.x * tilt + sway.x, 0f, settings.StunTilt.y * tilt + sway.y);
        }

        private bool Heavy => hands != null && hands.Inventory.IsHeavy;

        // 무거운 것을 들고 걸을 때 화면이 걸음에 맞춰 기우뚱거리는 각도(끄덕임, 좌우 기울기).
        private Vector2 HeavySway()
        {
            swayWeight = Mathf.MoveTowards(swayWeight, Heavy ? 1f : 0f, Time.deltaTime * 3f);
            if (swayWeight <= 0f) return Vector2.zero;
            float walked = horizontalVelocity.magnitude * Time.deltaTime;
            swayPhase += walked * settings.HeavyStepsPerMetre * Mathf.PI;
            return new Vector2(Mathf.Abs(Mathf.Sin(swayPhase)) * settings.HeavySway.x, Mathf.Sin(swayPhase) * settings.HeavySway.y)
                * swayWeight;
        }

        private void Move()
        {
            Vector2 input = Locked ? Vector2.zero : Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            float speed = Heavy ? settings.HeavyWalkSpeed : sprintAction.IsPressed() ? settings.SprintSpeed : settings.WalkSpeed;

            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity, target, (Stunned ? settings.KnockbackDrag : settings.Acceleration) * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -settings.GroundedStickSpeed;
            else
                verticalVelocity -= settings.Gravity * Time.deltaTime;

            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }
    }
}
