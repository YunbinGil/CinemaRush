using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>5점 만점 평판. 지금은 값만 기록하며, 손님 유입·티켓 배율은 평판 효과 기능에서 더한다.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ReputationManager : MonoBehaviour
    {
        public const float MaxStars = 5f;

        public static ReputationManager Instance { get; private set; }

        [SerializeField] private BalanceTable balance;

        public float Stars { get; private set; }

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
