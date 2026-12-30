using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>창고에서 들고 오는 시럽 상자나 탄산통. 무거워서 두 손으로 든다(<see cref="ItemKind.Refill"/>).</summary>
    public class RefillUnit : MonoBehaviour, ICarryable, ITwoHandGrip
    {
        [SerializeField] private RefillType type;
        [Tooltip("두 손이 잡는 자리: 가운데에서 좌우 거리와 바닥에서 높이(m)")]
        [SerializeField] private float gripHalfWidth = 0.22f;
        [SerializeField] private float gripHeight = 0.08f;

        private bool held;

        public RefillType Type => type;
        /// <summary>위에 다른 통이 쌓여 있어 들 수 없다.</summary>
        public bool Covered { get; set; }
        public bool Gripping => held;

        public Vector3 GripPoint(float side)
        {
            Transform hand = transform.parent != null ? transform.parent : transform;
            return transform.position + hand.right * (side * gripHalfWidth) + Vector3.up * gripHeight;
        }

        public void OnPicked() => held = true;

        public void OnDropped() => held = false;
    }
}
