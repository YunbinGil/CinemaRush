using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;
using UnityEngine.AI;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 픽업 대기 군중. 정해 둔 자리 없이, 대기 구역 안에서 다른 손님과 겹치지 않으면서
    /// 픽업대에 가장 가까운 지점을 내준다.
    /// </summary>
    public class PickupCrowd : MonoBehaviour
    {
        [SerializeField] private CustomerSettings settings;
        [Tooltip("이 지점에 가까운 자리부터 채우고, 손님은 이쪽을 바라본다")]
        [SerializeField] private Transform counter;
        [Tooltip("대기 구역의 가로·세로(m). 이 오브젝트가 중심이다")]
        [SerializeField] private Vector2 size = new Vector2(9f, 5f);

        private readonly Dictionary<Customer, Vector3> taken = new Dictionary<Customer, Vector3>();
        private readonly List<Vector3> candidates = new List<Vector3>();

        /// <summary>손님의 대기 자리를 잡는다. 빈 곳이 없으면 구역 안 아무 곳이나 준다.</summary>
        public Vector3 Join(Customer customer)
        {
            Leave(customer);
            if (candidates.Count == 0) BuildCandidates();

            Vector3 spot = RandomPoint();
            foreach (var candidate in candidates)
            {
                Vector2 offset = Random.insideUnitCircle * settings.Jitter;
                Vector3 point = candidate + new Vector3(offset.x, 0f, offset.y);
                if (!IsFree(point) || !NavMesh.SamplePosition(point, out var hit, 0.1f, NavMesh.AllAreas)) continue;
                spot = hit.position;
                break;
            }
            taken[customer] = spot;
            return spot;
        }

        public void Leave(Customer customer) => taken.Remove(customer);

        /// <summary><paramref name="from"/>에서 픽업대 쪽을 보는 방향. 부를 때마다 보는 지점과 각도가 달라진다.</summary>
        public Quaternion FacingFrom(Vector3 from)
        {
            float half = settings.LookWidth * 0.5f;
            Vector3 to = counter.position + counter.right * Random.Range(-half, half) - from;
            to.y = 0f;
            if (to.sqrMagnitude < 0.001f) return transform.rotation;
            return Quaternion.Euler(0f, Random.Range(-settings.LookAngle, settings.LookAngle), 0f) * Quaternion.LookRotation(to);
        }

        private bool IsFree(Vector3 point)
        {
            float min = settings.Spacing * settings.Spacing;
            foreach (var other in taken.Values)
                if ((other - point).sqrMagnitude < min) return false;
            return true;
        }

        private Vector3 RandomPoint() => transform.position +
            new Vector3(Random.Range(-0.5f, 0.5f) * size.x, 0f, Random.Range(-0.5f, 0.5f) * size.y);

        // 간격의 절반으로 훑어 두고 픽업대에 가까운 순서로 정렬한다.
        private void BuildCandidates()
        {
            float step = settings.Spacing * 0.5f;
            for (float x = -size.x * 0.5f; x <= size.x * 0.5f; x += step)
            for (float z = -size.y * 0.5f; z <= size.y * 0.5f; z += step)
                candidates.Add(transform.position + new Vector3(x, 0f, z));

            Vector3 target = counter.position;
            candidates.Sort((a, b) => (a - target).sqrMagnitude.CompareTo((b - target).sqrMagnitude));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0.05f, size.y));
        }
    }
}
