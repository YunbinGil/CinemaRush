using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 진상이 카운터를 넘어 주방에서 돌아다니는 길. 주방은 손님의 NavMesh와 끊겨 있어 이 지점들을 직접 따라간다.
    /// 안쪽 지점과 훈수 자리는 설비에 붙은 한 줄 위에 두어, 반대쪽으로 플레이어가 지나갈 틈을 남긴다.
    /// </summary>
    public class KitchenRoute : MonoBehaviour
    {
        [Tooltip("넘기 전에 서는 로비 쪽 자리")]
        [SerializeField] private Transform outside;
        [Tooltip("뛰어넘을 카운터의 높이(m)")]
        [SerializeField, Min(0f)] private float counterHeight = 1.05f;
        [Tooltip("내려서는 주방 쪽 자리")]
        [SerializeField] private Transform inside;
        [Tooltip("훈수 두는 자리. 안쪽 지점과 한 줄이어야 한다")]
        [SerializeField] private Transform[] spots;
        [SerializeField] private Transform player;

        public Vector3 Outside => outside.position;
        public float CounterHeight => counterHeight;
        public Vector3 Inside => inside.position;
        public Vector3 Player => player.position;
        public int SpotCount => spots.Length;
        public Vector3 Spot(int index) => spots[index].position;

        private void OnDrawGizmosSelected()
        {
            if (outside == null || inside == null) return;
            Gizmos.color = Color.red;
            Vector3 over = Vector3.Lerp(outside.position, inside.position, 0.5f) + Vector3.up * counterHeight;
            Gizmos.DrawLine(outside.position, over);
            Gizmos.DrawLine(over, inside.position);
            foreach (var spot in spots)
            {
                if (spot == null) continue;
                Gizmos.DrawLine(inside.position, spot.position);
                Gizmos.DrawWireSphere(spot.position, 0.28f);
            }
        }
    }
}
