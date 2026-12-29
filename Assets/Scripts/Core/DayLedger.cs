using System.Collections.Generic;

namespace CinemaRush.Core
{
    /// <summary>돈이 드나든 이유. 정산 화면의 항목과 같다.</summary>
    public enum MoneySource
    {
        /// <summary>매점 매출.</summary>
        ConcessionSales,
        /// <summary>티켓 매출.</summary>
        TicketSales,
        /// <summary>사례금(분실물 주인의 보상 등).</summary>
        Reward,
        /// <summary>재료비.</summary>
        Supplies,
        /// <summary>인건비.</summary>
        Wages,
        /// <summary>고정비.</summary>
        FixedCost,
        /// <summary>상영관·영화·장비·메뉴 해금에 쓴 돈.</summary>
        Investment,
    }

    /// <summary>거래 하나. 들어온 돈은 양수, 나간 돈은 음수.</summary>
    public readonly struct Transaction
    {
        public Transaction(MoneySource source, int amount)
        {
            Source = source;
            Amount = amount;
        }

        public MoneySource Source { get; }
        public int Amount { get; }
    }

    /// <summary>닫은 하루의 장부. 앞 정산이 끝난 뒤부터 이번 정산까지의 거래를 담는다.</summary>
    public sealed class DayLedger
    {
        private readonly Transaction[] transactions;

        public DayLedger(int day, int openingBalance, int closingBalance, Transaction[] transactions)
        {
            Day = day;
            OpeningBalance = openingBalance;
            ClosingBalance = closingBalance;
            this.transactions = transactions;
        }

        public int Day { get; }
        public int OpeningBalance { get; }
        public int ClosingBalance { get; }
        public IReadOnlyList<Transaction> Transactions => transactions;

        /// <summary>그날 늘거나 준 돈.</summary>
        public int NetProfit => ClosingBalance - OpeningBalance;

        /// <summary>항목별 합. 지출 항목은 음수다.</summary>
        public int Total(MoneySource source)
        {
            int total = 0;
            foreach (var transaction in transactions)
                if (transaction.Source == source) total += transaction.Amount;
            return total;
        }
    }
}
