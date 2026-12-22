using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>잔고. 지금은 매점 매출만 기록하며, 지출과 정산 내역은 정산 기능에서 더한다.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] private GameConfig config;

        public int Balance { get; private set; }

        /// <summary>잔고가 바뀌었을 때.</summary>
        public event Action Changed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            Balance = config.StartingMoney;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddIncome(int amount)
        {
            if (amount <= 0) return;
            Balance += amount;
            Changed?.Invoke();
        }
    }
}
