using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>상영관의 좌석 모음. 아래의 <see cref="Seat"/>를 모두 쓴다.</summary>
    public class TheaterSeats : MonoBehaviour
    {
        private readonly List<Seat> free = new List<Seat>();

        private void Awake() => Clear();

        /// <summary>빈 좌석 하나를 무작위로 잡는다. 만석이면 false.</summary>
        public bool TryReserve(out Seat seat)
        {
            seat = null;
            if (free.Count == 0) return false;

            int index = Random.Range(0, free.Count);
            seat = free[index];
            free.RemoveAt(index);
            return true;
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
