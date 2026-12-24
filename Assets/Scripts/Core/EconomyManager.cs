using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>잔고. 지금은 잔고만 바꾸며, 거래 내역과 정산은 정산 기능에서 더한다.</summary>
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

        /// <summary>잔고가 충분하면 amount를 빼고 true. 부족하면 아무것도 바꾸지 않고 false.</summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > Balance) return false;
            Balance -= amount;
            Changed?.Invoke();
            return true;
        }
    }
}
