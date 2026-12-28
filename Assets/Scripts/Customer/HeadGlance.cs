using UnityEngine;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 재생 중인 클립 위에 고개만 대상 쪽으로 돌린다. 클립이 뼈를 잡은 뒤(LateUpdate) 맞춘다.
    /// 언제 누구를 볼지는 <see cref="Customer"/>가 정한다.
    /// </summary>
    public class HeadGlance : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("고개를 돌리거나 되돌리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float blendSeconds = 0.35f;
        [Tooltip("몸의 정면에서 이 각도(도)를 넘는 곳은 고개만으로 볼 수 없다")]
        [SerializeField, Range(0f, 90f)] private float turnLimit = 75f;

        private HeadTurn turn;
        private Transform target;
        private float weight;
        private float left;

        public Transform Head => turn.Head;

        /// <summary>고개를 돌려 보는 중인지.</summary>
        public bool Looking => target != null && left > 0f;

        /// <summary>고개가 눈에 띄게 대상 쪽으로 돌아가 있는지. 돌리기 시작했거나 거의 되돌린 때는 아니다.</summary>
        public bool Facing => weight >= 0.5f;

        // 아직 아무 클립도 재생하지 않아 뼈가 프리팹의 T자세에 있을 때 적어 둔다.
        private void Awake() => turn = new HeadTurn(animator);

        /// <summary>몸을 돌리지 않고 볼 수 있는 방향인지.</summary>
        public bool CanReach(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            return Vector3.Angle(transform.forward, to) <= turnLimit;
        }

        public void Look(Transform at, float seconds)
        {
            target = at;
            left = seconds;
            enabled = true;
        }

        /// <summary>고개를 천천히 되돌린다.</summary>
        public void Release() => left = 0f;

        public void Clear()
        {
            target = null;
            weight = 0f;
            left = 0f;
            enabled = false;
        }

        private void LateUpdate()
        {
            left -= Time.deltaTime;
            bool look = left > 0f && CanReach(target.position);
            weight = Mathf.MoveTowards(weight, look ? 1f : 0f, Time.deltaTime / blendSeconds);
            if (weight > 0f) turn.Apply(target.position, turnLimit, Mathf.SmoothStep(0f, 1f, weight));
            else if (left <= 0f) Clear();
        }
    }
}
