using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>빗자루와 쓰레받기 한 세트. 메인 손에 들고 있어야 좌석 바닥(<see cref="SeatMess"/>)을 치울 수 있다.</summary>
    public class Broom : MonoBehaviour, IHandOffset
    {
        [Tooltip("쓸 때 좌우로 움직이는 빗자루 모형")]
        [SerializeField] private Transform brush;
        [Tooltip("쓸 때 좌우로 도는 각도")]
        [SerializeField] private float sweepAngle = 14f;
        [Tooltip("1초에 쓰는 횟수")]
        [SerializeField, Min(0.1f)] private float sweepsPerSecond = 2.5f;
        [Tooltip("손을 옮기는 값(손 위치 기준)")]
        [SerializeField] private Vector3 handOffset;

        private float time;

        public Vector3 HandOffset => handOffset;
        public bool Sweeping { get; set; }

        /// <summary>메인 손에 든 빗자루. 없으면 null.</summary>
        public static Broom InMainHand(PlayerHands hands) =>
            hands != null && hands.HasMainItem && hands.Inventory.MainSlot.View.TryGetComponent(out Broom broom) ? broom : null;

        private void Update()
        {
            if (!Sweeping && time == 0f) return;

            time = Sweeping ? time + Time.deltaTime : 0f;
            brush.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * sweepsPerSecond * Mathf.PI * 2f) * sweepAngle);
        }
    }
}
