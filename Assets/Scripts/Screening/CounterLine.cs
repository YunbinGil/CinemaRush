using System;
using System.Collections.Generic;
using CinemaRush.Customers;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 이벤트 손님이 카운터 앞에 서는 줄. 이 오브젝트가 맨 앞자리이고, 뒤로 한 칸씩 선다.
    /// 앞사람이 자리를 뜨면 당겨 선다. 응대는 맨 앞 손님만 받는다(<see cref="IsFront"/>).
    /// </summary>
    public class CounterLine : MonoBehaviour
    {
        [Tooltip("줄 선 손님 사이의 간격(m)")]
        [SerializeField, Min(0.4f)] private float spacing = 0.8f;

        private readonly List<(Customer customer, Func<float> patience)> line = new();

        /// <summary>줄 끝에 선다. <paramref name="patience"/>는 남은 인내심 비율(0~1)이다.</summary>
        public void Join(Customer customer, Func<float> patience)
        {
            line.RemoveAll(member => member.customer == customer);
            line.Add((customer, patience));
            Stand(line.Count - 1);
        }

        public bool IsFront(Customer customer) => line.Count > 0 && line[0].customer == customer;

        // 떠났거나, 따라나섰거나, 입장 줄로 간 손님은 빼고 뒷사람을 당긴다.
        // 같은 프레임에 여럿이 떠날 수 있으므로 모두 뺀 뒤에 당긴다. 먼저 당기면 떠나는 뒷사람이 다시 줄에 선다.
        private void Update()
        {
            int moved = line.Count;
            for (int i = line.Count - 1; i >= 0; i--)
            {
                if (Standing(line[i].customer)) continue;
                line.RemoveAt(i);
                moved = i;
            }
            for (int i = moved; i < line.Count; i++) Stand(i);
        }

        private static bool Standing(Customer customer) =>
            customer != null && customer.gameObject.activeInHierarchy
            && (customer.State == CustomerState.Entering || customer.State == CustomerState.Waiting);

        private void Stand(int index)
        {
            var (customer, patience) = line[index];
            Quaternion facing = transform.rotation;
            customer.Enter(transform.position - transform.forward * (spacing * index), _ => facing, patience);
        }
    }
}
