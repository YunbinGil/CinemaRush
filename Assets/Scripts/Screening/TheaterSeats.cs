using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>상영관의 좌석 모음. 아래의 <see cref="Seat"/>를 모두 쓴다.</summary>
    public class TheaterSeats : MonoBehaviour
    {
        private readonly List<Seat> free = new List<Seat>();

        private void Awake() => Clear();

        /// <summary>빈 좌석 하나를 무작위로 잡는다. 시트가 남은 좌석은 빼며, 잡을 자리가 없으면 false.</summary>
        public bool TryReserve(out Seat seat)
        {
            seat = null;
            var open = free.FindAll(candidate => !candidate.HasSheet);
            if (open.Count == 0) return false;

            seat = open[Random.Range(0, open.Count)];
            free.Remove(seat);
            return true;
        }

        /// <summary>표에 적는 좌석 이름. 스크린에 가까운 줄이 A열이고, 번호는 관 기준 왼쪽부터 센다.</summary>
        public string LabelOf(Seat seat)
        {
            // 같은 줄로 보는 앞뒤 차이(m).
            const float sameRow = 0.3f;
            Vector3 at = transform.InverseTransformPoint(seat.transform.position);
            var rowsAhead = new List<float>();
            int number = 1;
            foreach (var other in GetComponentsInChildren<Seat>())
            {
                Vector3 p = transform.InverseTransformPoint(other.transform.position);
                if (p.z > at.z + sameRow)
                {
                    if (!rowsAhead.Exists(z => Mathf.Abs(z - p.z) <= sameRow)) rowsAhead.Add(p.z);
                }
                else if (p.z >= at.z - sameRow && p.x < at.x) number++;
            }
            return $"{(char)('A' + rowsAhead.Count)}열{number}번";
        }

        public void Release(Seat seat)
        {
            if (!free.Contains(seat)) free.Add(seat);
        }

        public void Clear()
        {
            free.Clear();
            GetComponentsInChildren(free);
        }
    }
}
