using System;
using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 관리 컴퓨터의 구매와 소유 상태(상영관, 영화 판권, 장비, 메뉴 해금). 영업 준비 때만 살 수 있다.
    /// </summary>
    public class CinemaShop : MonoBehaviour
    {
        [SerializeField] private ShopCatalog catalog;
        [Tooltip("판매 목록 순서. 구매 비용이 0인 영화는 처음부터 갖고 있다")]
        [SerializeField] private MovieData[] movies;
        [SerializeField] private MenuUnlockTable unlockTable;
        [SerializeField] private GameManager game;
        [SerializeField] private EconomyManager economy;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private MenuUnlocks menuUnlocks;

        private readonly HashSet<string> owned = new HashSet<string>();
        private readonly HashSet<MovieData> ownedMovies = new HashSet<MovieData>();

        /// <summary>산 것, 잔고, 살 수 있는 시간이 바뀌었을 때.</summary>
        public event Action Changed;

        public ShopCatalog Catalog => catalog;
        public IReadOnlyList<MovieData> Movies => movies;
        public MenuUnlockTable UnlockTable => unlockTable;
        public bool IsShoppingTime => game.State == DayState.Prep;
        public int Balance => economy.Balance;

        private void Awake()
        {
            foreach (var entry in catalog.Entries)
                if (entry.ownedAtStart) owned.Add(entry.id);
            foreach (var movie in movies)
                if (movie.PurchaseCost <= 0) ownedMovies.Add(movie);
        }

        private void OnEnable()
        {
            game.OnStateChanged += HandleState;
            economy.Changed += Notify;
        }

        private void OnDisable()
        {
            game.OnStateChanged -= HandleState;
            economy.Changed -= Notify;
        }

        public bool Owns(ShopCatalog.Entry entry) => owned.Contains(entry.id);

        public bool Owns(string entryId) => owned.Contains(entryId);

        public bool Owns(MovieData movie) => ownedMovies.Contains(movie);

        public bool IsRoomOpen(int room)
        {
            foreach (var entry in catalog.Entries)
                if (entry.category == ShopCategory.Theater && entry.room == room) return Owns(entry);
            return false;
        }

        public bool TryBuy(ShopCatalog.Entry entry)
        {
            if (!entry.available || Owns(entry) || !IsShoppingTime) return false;
            // 잔고 알림이 올 때 이미 산 것으로 보이게 먼저 담는다.
            owned.Add(entry.id);
            if (economy.TrySpend(MoneySource.Investment, entry.price)) return true;
            owned.Remove(entry.id);
            return false;
        }

        public bool TryBuy(MovieData movie)
        {
            if (Owns(movie) || !IsShoppingTime) return false;
            ownedMovies.Add(movie);
            if (!economy.TrySpend(MoneySource.Investment, movie.PurchaseCost))
            {
                ownedMovies.Remove(movie);
                return false;
            }
            reputation.Apply(movie.PurchaseReputation);
            return true;
        }

        public void Capture(List<string> entryIds, List<string> movieIds)
        {
            entryIds.Clear();
            entryIds.AddRange(owned);
            movieIds.Clear();
            foreach (var movie in ownedMovies) movieIds.Add(movie.Id);
        }

        /// <summary>처음부터 갖는 것에 저장한 구매 목록을 더한다.</summary>
        public void Restore(List<string> entryIds, List<string> movieIds)
        {
            owned.UnionWith(entryIds);
            foreach (var movie in movies)
                if (movieIds.Contains(movie.Id)) ownedMovies.Add(movie);
            Notify();
        }

        /// <summary>그 차수에 필요한 기기 중 갖지 않은 것이 있는지.</summary>
        public bool HasEquipment(string title)
        {
            foreach (var entry in catalog.Entries)
                if (entry.category == ShopCategory.Equipment && entry.title == title) return Owns(entry);
            return false;
        }

        public bool CanUnlock(int tier)
        {
            var entry = unlockTable.Entries[tier];
            if (!IsShoppingTime || MenuUnlocks.IsUnlocked((UnlockTier)tier) || entry.Price > Balance) return false;
            foreach (var equipment in entry.Equipment)
                if (!HasEquipment(equipment)) return false;
            return true;
        }

        public bool TryUnlock(int tier)
        {
            if (!CanUnlock(tier)) return false;
            var entry = unlockTable.Entries[tier];
            if (!economy.TrySpend(MoneySource.Investment, entry.Price)) return false;
            menuUnlocks.Unlock((UnlockTier)tier);
            reputation.Apply(entry.Reputation);
            Notify();
            return true;
        }

        private void HandleState(DayState state) => Notify();

        private void Notify() => Changed?.Invoke();
    }
}
