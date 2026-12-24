using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>검표 자리. 플레이어가 서랍 뒤의 발판 안에 서 있으면 직원이 있는 것으로 본다.</summary>
    public class TicketCheckpoint : MonoBehaviour
    {
        [Tooltip("직원이 서는 발판. 크기 1인 큐브를 늘려 쓴다(높이는 보지 않는다)")]
        [SerializeField] private Transform staffZone;
        [SerializeField] private Transform player;
        [Tooltip("검표받는 손님이 서는 곳. 직원을 바라보는 방향")]
        [SerializeField] private Transform customerPoint;

        public Transform CustomerPoint => customerPoint;

        public bool StaffPresent
        {
            get
            {
                Vector3 local = staffZone.InverseTransformPoint(player.position);
                return Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.z) <= 0.5f;
            }
        }
    }
}
