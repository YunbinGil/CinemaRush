using UnityEngine;
using UnityEngine.AI;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 앞뒤로 열리는 양쪽 여닫이문. 사람이 다가오면 반대쪽으로 밀리듯 열리고, 지나가면 닫힌다.
    /// opensToFrontOnly를 켜면 다가온 쪽과 상관없이 늘 +Z 쪽으로 열린다.
    /// 문짝에는 콜라이더를 두지 않는다. 로컬 X가 입구 폭 방향, Z가 드나드는 방향이다.
    /// 플레이어(CharacterController)와 NavMeshAgent가 있는 콜라이더를 감지한다.
    /// </summary>
    public class SwingDoor : MonoBehaviour
    {
        private const float ScanInterval = 0.1f;

        [Tooltip("로컬 -X 쪽 경첩. 문짝이 +X로 뻗는다")]
        [SerializeField] private Transform leftHinge;
        [Tooltip("로컬 +X 쪽 경첩. 문짝이 -X로 뻗는다")]
        [SerializeField] private Transform rightHinge;
        [Tooltip("감지 상자 크기. Z는 문 앞뒤 합계")]
        [SerializeField] private Vector3 sensorSize = new Vector3(2.6f, 2f, 2.8f);
        [SerializeField, Range(45f, 110f)] private float openAngle = 92f;
        [Tooltip("켜면 다가온 쪽과 상관없이 두 문짝을 늘 +Z 쪽(2관 문은 복도)으로 연다. 안쪽 문 옆에 계단처럼 문짝이 가리면 안 되는 것이 있을 때 쓴다")]
        [SerializeField] private bool opensToFrontOnly;
        [SerializeField, Min(1f)] private float openSpeed = 280f;
        [SerializeField, Min(1f)] private float closeSpeed = 130f;
        [Tooltip("아무도 없게 된 뒤 닫기 시작할 때까지(초)")]
        [SerializeField, Min(0f)] private float holdSeconds = 0.4f;

        private readonly Collider[] hits = new Collider[32];
        private bool occupied;
        private float side = 1f;
        private float angle;
        private float emptySeconds;
        private float nextScan;

        /// <summary>켜면 +Z 쪽에서 다가오는 손님(NavMeshAgent)에게는 열지 않는다. 플레이어에게는 늘 열린다.</summary>
        public bool BlocksFrontAgents { get; set; }

        private void Update()
        {
            nextScan -= Time.deltaTime;
            if (nextScan <= 0f)
            {
                nextScan = ScanInterval;
                Scan();
            }

            emptySeconds = occupied ? 0f : emptySeconds + Time.deltaTime;
            bool open = occupied || (angle != 0f && emptySeconds < holdSeconds);
            float target = open ? openAngle * (opensToFrontOnly ? -1f : side) : 0f;
            if (angle == target) return;

            angle = Mathf.MoveTowards(angle, target, (open ? openSpeed : closeSpeed) * Time.deltaTime);
            leftHinge.localRotation = Quaternion.Euler(0f, angle, 0f);
            rightHinge.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }

        private void Scan()
        {
            Vector3 center = transform.TransformPoint(0f, sensorSize.y * 0.5f, 0f);
            int count = Physics.OverlapBoxNonAlloc(center, sensorSize * 0.5f, hits, transform.rotation, ~0, QueryTriggerInteraction.Collide);

            occupied = false;
            for (int i = 0; i < count; i++)
            {
                if (!(hits[i] is CharacterController))
                {
                    if (hits[i].GetComponentInParent<NavMeshAgent>() == null) continue;
                    if (BlocksFrontAgents && transform.InverseTransformPoint(hits[i].bounds.center).z > 0f) continue;
                }

                occupied = true;
                // 닫혀 있을 때 다가온 쪽의 반대로 연다. 열려 있는 동안에는 방향을 바꾸지 않는다.
                if (angle == 0f) side = transform.InverseTransformPoint(hits[i].bounds.center).z >= 0f ? 1f : -1f;
                return;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(0f, sensorSize.y * 0.5f, 0f), sensorSize);
        }
    }
}
