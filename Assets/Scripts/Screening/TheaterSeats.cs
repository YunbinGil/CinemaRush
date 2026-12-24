using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>상영관의 좌석 모음. 자식 하나가 좌석 하나이고, 좌석의 +Z가 스크린 쪽이다.</summary>
    public class TheaterSeats : MonoBehaviour
    {
        private readonly List<Transform> free = new List<Transform>();

        private void Awake() => Clear();

        /// <summary>빈 좌석 하나를 무작위로 잡는다. 만석이면 false.</summary>
        public bool TryReserve(out Transform seat)
        {
            seat = null;
            if (free.Count == 0) return false;

            int index = Random.Range(0, free.Count);
            seat = free[index];
            free.RemoveAt(index);
            return true;
        }

        public void Release(Transform seat)
        {
            if (!free.Contains(seat)) free.Add(seat);
        }

        public void Clear()
        {
            free.Clear();
            foreach (Transform seat in transform) free.Add(seat);
        }
    }
}
