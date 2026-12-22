using UnityEngine;

namespace CinemaRush.Character
{
    /// <summary>
    /// 실제로 움직인 속도를 Animator의 이동 파라미터에 넣는다. 위치 변화만 보므로
    /// CharacterController(플레이어)와 NavMeshAgent(손님) 어느 쪽에나 붙일 수 있다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterLocomotionAnimator : MonoBehaviour
    {
        [Tooltip("파라미터가 목표값을 따라가는 시간(초)")]
        [SerializeField, Min(0f)] private float dampTime = 0.1f;

        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveZ = Animator.StringToHash("MoveZ");
        private static readonly int Speed = Animator.StringToHash("Speed");

        private Animator animator;
        private Vector3 lastPosition;

        private void Awake() => animator = GetComponent<Animator>();

        private void OnEnable() => lastPosition = transform.position;

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;

            Vector3 local = transform.InverseTransformDirection(delta / Time.deltaTime);
            animator.SetFloat(MoveX, local.x, dampTime, Time.deltaTime);
            animator.SetFloat(MoveZ, local.z, dampTime, Time.deltaTime);
            animator.SetFloat(Speed, delta.magnitude / Time.deltaTime, dampTime, Time.deltaTime);
        }
    }
}
