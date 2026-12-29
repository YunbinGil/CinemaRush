using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>빗자루와 쓰레받기 한 세트. 메인 손에 들고 있어야 좌석 바닥(<see cref="SeatMess"/>)을 치울 수 있다.</summary>
    public class Broom : MonoBehaviour, IHandOffset, ITwoHandGrip
    {
        [Tooltip("쓸 때 앞뒤로 움직이는 빗자루 모형")]
        [SerializeField] private Transform brush;
        [Tooltip("쓸 때 쓰레받기 앞(+Z)으로 뻗는 각도")]
        [SerializeField] private float sweepAngle = 22f;
        [Tooltip("1초에 쓰는 횟수")]
        [SerializeField, Min(0.1f)] private float sweepsPerSecond = 2.5f;
        [Tooltip("손을 옮기는 값(손 위치 기준)")]
        [SerializeField] private Vector3 handOffset;

        [Header("쓰는 동안 손이 잡는 자리")]
        [Tooltip("왼손: 쓰레받기 손잡이(빗자루 세트 기준)")]
        [SerializeField] private Vector3 panGrip = new Vector3(0.04f, 0.6f, -0.1f);
        [Tooltip("오른손: 빗자루 손잡이(빗자루 기준, 위 끝이 원점)")]
        [SerializeField] private Vector3 brushGrip = new Vector3(0.05f, -0.08f, 0f);

        [Header("쓰는 자세(손 위치 기준). 쓰레받기는 낮게, 빗자루는 그 오른쪽 앞에 둔다")]
        [SerializeField] private Vector3 sweepPosition = new Vector3(-0.27f, -0.43f, 0.6f);
        [SerializeField] private Vector3 sweepEuler = new Vector3(-35f, 35f, 0f);
        [Tooltip("쓸 때 빗자루 손잡이 위 끝(빗자루 세트 기준)")]
        [SerializeField] private Vector3 sweepBrush = new Vector3(0.16f, 0.73f, 0.05f);
        [Tooltip("솔이 쓰레받기 쪽으로 모이게 기울이는 각도")]
        [SerializeField] private float sweepLean = -11.5f;
        [Tooltip("쓸기 끝에서 몸 쪽으로 당기는 각도")]
        [SerializeField] private float sweepPull = 0f;

        private float time;
        private Transform hand;
        private Vector3 carryPosition;
        private Quaternion carryRotation;
        private Vector3 carryBrush;

        public Vector3 HandOffset => handOffset;
        public bool Sweeping { get; set; }

        public bool Gripping => Sweeping;
        public Vector3 GripPoint(float side) =>
            side > 0f ? brush.TransformPoint(brushGrip) : transform.TransformPoint(panGrip);

        /// <summary>메인 손에 든 빗자루. 없으면 null.</summary>
        public static Broom InMainHand(PlayerHands hands) =>
            hands != null && hands.HasMainItem && hands.Inventory.MainSlot.View.TryGetComponent(out Broom broom) ? broom : null;

        private void Update()
        {
            if (!Sweeping)
            {
                if (hand != null) Carry();
                return;
            }

            if (hand == null)
            {
                hand = transform.parent;
                carryPosition = transform.localPosition;
                carryRotation = transform.localRotation;
                carryBrush = brush.localPosition;
                time = 0f;
            }
            time += Time.deltaTime;
            transform.SetLocalPositionAndRotation(sweepPosition, Quaternion.Euler(sweepEuler));
            // 앞에서 쓰레받기 입구로 쓸어 담는다.
            float reach = 0.5f - 0.5f * Mathf.Cos(time * sweepsPerSecond * Mathf.PI * 2f);
            brush.localPosition = sweepBrush;
            brush.localRotation = Quaternion.Euler(Mathf.Lerp(sweepPull, -sweepAngle, reach), 0f, sweepLean);
        }

        // 쓰기가 끝나면 들고 다니는 자세로 되돌린다. 손을 떠났으면 놓인 자리를 건드리지 않는다.
        private void Carry()
        {
            if (transform.parent == hand) transform.SetLocalPositionAndRotation(carryPosition, carryRotation);
            brush.SetLocalPositionAndRotation(carryBrush, Quaternion.identity);
            hand = null;
        }
    }
}
