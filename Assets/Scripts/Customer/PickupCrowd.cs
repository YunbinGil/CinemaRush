using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;
using UnityEngine.AI;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 픽업 대기 군중. 정해 둔 자리 없이, 대기 구역 안에서 몇 명씩 무리를 짓거나 혼자 떨어져 선다.
    /// 새 무리는 대체로 픽업대 가까운 곳에 생긴다.
    /// </summary>
    public class PickupCrowd : MonoBehaviour
    {
        private const int Attempts = 30;

        [SerializeField] private CustomerSettings settings;
        [Tooltip("이 지점에 가까울수록 먼저 채우고, 손님은 주로 이쪽을 바라본다")]
        [SerializeField] private Transform counter;
        [Tooltip("대기 구역의 가로·세로(m). 이 오브젝트가 중심이다")]
        [SerializeField] private Vector2 size = new Vector2(9f, 5f);

        [Tooltip("진상이 드러눕는 자리. 대기 손님은 이곳을 늘 비워 둔다")]
        [SerializeField] private Transform keepClear;
        [Tooltip("비워 두는 가로·세로(m)")]
        [SerializeField] private Vector2 keepClearSize = new Vector2(2.6f, 1.3f);

        private struct Place
        {
            public Vector3 Spot;
            public int Group;
        }

        private readonly Dictionary<Customer, Place> taken = new Dictionary<Customer, Place>();
        private readonly List<Place> joinable = new List<Place>();
        private int nextGroup;

        /// <summary>손님의 대기 자리를 잡는다. 빈 곳이 없으면 구역 안 아무 곳이나 준다.</summary>
        public Vector3 Join(Customer customer)
        {
            Leave(customer);

            if (!(Random.value < settings.JoinChance && TryJoinGroup(out var place)) && !TryStartGroup(out place))
                place = new Place { Spot = RandomPoint(), Group = nextGroup++ };

            taken[customer] = place;
            return place.Spot;
        }

        public void Leave(Customer customer) => taken.Remove(customer);

        /// <summary>손님의 자리 주변 <paramref name="radius"/> 안에 다른 대기 손님이 없는지.</summary>
        public bool HasRoom(Customer customer, float radius)
        {
            if (!taken.TryGetValue(customer, out var place)) return false;
            foreach (var pair in taken)
                if (pair.Key != customer && (pair.Value.Spot - place.Spot).sqrMagnitude < radius * radius) return false;
            return true;
        }

        /// <summary>
        /// <paramref name="from"/>에 선 손님이 볼 방향. 일행이 있으면 가끔 일행 쪽을, 아니면 픽업대 쪽을 본다.
        /// </summary>
        public Quaternion FacingFrom(Customer customer, Vector3 from)
        {
            float half = settings.LookWidth * 0.5f;
            float spread = settings.LookAngle;
            Vector3 target = counter.position + counter.right * Random.Range(-half, half);

            if (Random.value < settings.ChatChance && TryGroupCenter(customer, out var center))
            {
                target = center;
                spread *= 0.3f;
            }

            Vector3 to = target - from;
            to.y = 0f;
            if (to.sqrMagnitude < 0.001f) return transform.rotation;
            return Quaternion.Euler(0f, Random.Range(-spread, spread), 0f) * Quaternion.LookRotation(to);
        }

        private bool TryGroupCenter(Customer customer, out Vector3 center)
        {
            center = Vector3.zero;
            if (!taken.TryGetValue(customer, out var mine)) return false;

            int count = 0;
            foreach (var pair in taken)
            {
                if (pair.Key == customer || pair.Value.Group != mine.Group) continue;
                center += pair.Value.Spot;
                count++;
            }
            if (count > 0) center /= count;
            return count > 0;
        }

        // 자리가 남은 무리의 한 사람 곁에 선다.
        private bool TryJoinGroup(out Place place)
        {
            joinable.Clear();
            foreach (var member in taken.Values)
                if (CountOf(member.Group) < settings.MaxGroupSize) joinable.Add(member);

            place = default;
            if (joinable.Count == 0) return false;

            for (int i = 0; i < Attempts; i++)
            {
                var friend = joinable[Random.Range(0, joinable.Count)];
                Vector2 direction = Random.insideUnitCircle.normalized;
                float distance = settings.Spacing * Random.Range(1f, 1.2f);
                Vector3 point = friend.Spot + new Vector3(direction.x, 0f, direction.y) * distance;
                if (!IsUsable(point, friend.Group, out var spot)) continue;
                place = new Place { Spot = spot, Group = friend.Group };
                return true;
            }
            return false;
        }

        // 다른 무리와 떨어진 곳을 여러 개 뽑아, 픽업대에 가까운 쪽을 약간의 운을 섞어 고른다.
        private bool TryStartGroup(out Place place)
        {
            place = default;
            float best = float.MaxValue;
            for (int i = 0; i < Attempts; i++)
            {
                if (!IsUsable(RandomPoint(), nextGroup, out var spot)) continue;
                float score = Vector3.Distance(spot, counter.position) + Random.value * settings.Scatter;
                if (score >= best) continue;
                best = score;
                place = new Place { Spot = spot, Group = nextGroup };
            }
            if (best == float.MaxValue) return false;
            nextGroup++;
            return true;
        }

        private int CountOf(int group)
        {
            int count = 0;
            foreach (var member in taken.Values)
                if (member.Group == group) count++;
            return count;
        }

        // 구역 안의 걸을 수 있는 곳이고, 일행과는 Spacing, 남과는 GroupGap 이상 떨어져야 한다.
        private bool IsUsable(Vector3 point, int group, out Vector3 spot)
        {
            spot = point;
            Vector3 local = point - transform.position;
            if (Mathf.Abs(local.x) > size.x * 0.5f || Mathf.Abs(local.z) > size.y * 0.5f) return false;

            Vector3 fromClear = point - keepClear.position;
            if (Mathf.Abs(fromClear.x) < keepClearSize.x * 0.5f && Mathf.Abs(fromClear.z) < keepClearSize.y * 0.5f) return false;

            foreach (var other in taken.Values)
            {
                float min = other.Group == group ? settings.Spacing * 0.95f : settings.GroupGap;
                if ((other.Spot - point).sqrMagnitude < min * min) return false;
            }

            if (!NavMesh.SamplePosition(point, out var hit, 0.2f, NavMesh.AllAreas)) return false;
            spot = hit.position;
            return true;
        }

        private Vector3 RandomPoint() => transform.position +
            new Vector3(Random.Range(-0.5f, 0.5f) * size.x, 0f, Random.Range(-0.5f, 0.5f) * size.y);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0.05f, size.y));
            if (keepClear == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(keepClear.position, new Vector3(keepClearSize.x, 0.05f, keepClearSize.y));
        }
    }
}
