using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>5점 만점 평판. 별점에 따른 손님 유입·티켓 배율을 준다(값은 BalanceTable).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ReputationManager : MonoBehaviour
    {
        public const float MaxStars = 5f;

        public static ReputationManager Instance { get; private set; }

        [SerializeField] private BalanceTable balance;

        public float Stars { get; private set; }

        /// <summary>손님이 오는 빈도와 수에 곱하는 값.</summary>
        public float InflowMultiplier => balance.InflowMultiplier(Stars);

        /// <summary>지금 평판을 반영한 티켓값(원).</summary>
        public int TicketPrice(int basePrice) => balance.TicketPrice(basePrice, Stars);

        /// <summary>평판이 바뀌었을 때.</summary>
        public event Action Changed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            Stars = balance.StartingStars;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>저장한 평판을 되살린다.</summary>
        public void Restore(float stars)
        {
            Stars = Mathf.Clamp(stars, 0f, MaxStars);
            Changed?.Invoke();
        }

        public void Apply(float delta)
        {
            float next = Mathf.Clamp(Stars + delta, 0f, MaxStars);
            if (Mathf.Approximately(next, Stars)) return;
            Stars = next;
            Changed?.Invoke();
        }
    }
}
