using System;
using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 잔고와 거래 내역. 거래를 하루치씩 모았다가 정산 때 <see cref="CloseDay"/>로 닫는다.
    /// 영업 준비 때 산 재료비는 그날 장부에 들어간다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] private GameConfig config;

        private readonly List<Transaction> today = new List<Transaction>();
        private readonly List<DayLedger> history = new List<DayLedger>();
        private int openingBalance;

        public int Balance { get; private set; }

        /// <summary>정산 때 잔고가 마이너스였던 날이 연속으로 며칠인지.</summary>
        public int NegativeDays { get; private set; }

        /// <summary>닫은 장부. 오래된 날부터.</summary>
        public IReadOnlyList<DayLedger> History => history;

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
            openingBalance = Balance;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddIncome(MoneySource source, int amount)
        {
            if (amount <= 0) return;
            Record(source, amount);
        }

        /// <summary>잔고가 충분하면 amount를 빼고 true. 부족하면 아무것도 바꾸지 않고 false.</summary>
        public bool TrySpend(MoneySource source, int amount)
        {
            if (amount <= 0 || amount > Balance) return false;
            Record(source, -amount);
            return true;
        }

        /// <summary>고정비·인건비처럼 반드시 나가는 돈. 모자라면 잔고가 마이너스가 된다.</summary>
        public void Charge(MoneySource source, int amount)
        {
            if (amount <= 0) return;
            Record(source, -amount);
        }

        /// <summary>하루 장부를 닫고 새 장부를 연다. 연속 적자 일수도 여기서 센다.</summary>
        public DayLedger CloseDay(int day)
        {
            var ledger = new DayLedger(day, openingBalance, Balance, today.ToArray());
            history.Add(ledger);
            today.Clear();
            openingBalance = Balance;
            NegativeDays = Balance < 0 ? NegativeDays + 1 : 0;
            return ledger;
        }

        /// <summary>잔고가 정해진 일수만큼 연속으로 마이너스였는지. 폐업 처리는 부르는 쪽이 한다.</summary>
        public bool IsBankrupt() => NegativeDays >= config.BankruptNegativeDays;

        public void Capture(SaveData.EconomyState state)
        {
            state.balance = Balance;
            state.openingBalance = openingBalance;
            state.negativeDays = NegativeDays;
            state.today.Clear();
            foreach (var transaction in today)
                state.today.Add(new SaveData.TransactionState { source = transaction.Source, amount = transaction.Amount });
        }

        /// <summary>저장한 잔고와 열린 장부를 되살린다. 닫은 장부(<see cref="History"/>)는 저장하지 않는다.</summary>
        public void Restore(SaveData.EconomyState state)
        {
            Balance = state.balance;
            openingBalance = state.openingBalance;
            NegativeDays = state.negativeDays;
            today.Clear();
            foreach (var transaction in state.today) today.Add(new Transaction(transaction.source, transaction.amount));
            Changed?.Invoke();
        }

        private void Record(MoneySource source, int amount)
        {
            today.Add(new Transaction(source, amount));
            Balance += amount;
            Changed?.Invoke();
        }
    }
}
