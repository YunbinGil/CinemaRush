using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 분실물이 좌석에 남은 때부터 주인이 다녀갈 때까지를 맡고, 하나마다 결과를 한 번씩 정산(<see cref="SettlementManager"/>)에 남긴다.
    /// 주인은 얼마 뒤 카운터로 찾아오며, 물건을 버렸거나 보관하지 않았으면 화를 내고 떠난다. 한 번에 한 명만 온다.
    /// </summary>
    public class LostItemManager : MonoBehaviour
    {
        [SerializeField] private IncidentSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private CleaningSettings cleaning;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private LostAndFoundBox box;
        [SerializeField] private TrashBin[] trashBins;
        [Tooltip("주인이 와서 서는 자리와 바라보는 방향")]
        [SerializeField] private Transform ownerPoint;

        private readonly List<LostItem> items = new List<LostItem>();
        // 지금 와 있는 주인과 찾는 물건. 없으면 null.
        private Customer owner;
        private LostItem wanted;
        private bool asking;
        private float patience;
        private float patienceLeft;

        /// <summary>주인이 오거나 떠났을 때.</summary>
        public event Action<ItemData, OwnerVisit> Visited;

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            foreach (var bin in trashBins) bin.ThrownAway += HandleThrown;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            foreach (var bin in trashBins) bin.ThrownAway -= HandleThrown;
        }

        private void Update()
        {
            if (gameManager.State != DayState.Open || !timeManager.IsRunning) return;

            if (owner == null) TryBringOwner();
            else TickOwner();
        }

        /// <summary>좌석에서 나온 분실물을 모두 보관함에 넣었거나 처리했는지.</summary>
        public bool AllHandled
        {
            get
            {
                foreach (var item in items)
                    if (item.State == LostItemState.Left) return false;
                return true;
            }
        }

        /// <summary>아직 보관하지 않은 분실물.</summary>
        public void CollectUnstored(List<GameObject> into)
        {
            foreach (var item in items)
                if (item.State == LostItemState.Left && item.View != null) into.Add(item.View);
        }

        /// <summary>디버그: 남은 분실물을 보관함에 넣는다.</summary>
        public void DebugStoreAll()
        {
            foreach (var item in items.ToArray())
                if (item.State == LostItemState.Left && item.View != null) box.Put(new ItemInstance(item.Data, item.View));
        }

        /// <summary>좌석에 분실물이 남았다.</summary>
        public void Register(ItemData data, GameObject view)
        {
            var lost = new LostItem(data, view);
            items.Add(lost);
            Schedule(lost, settings.PickUnstoredOwnerDelay());
        }

        /// <summary>보관함에 넣었다. 처음 넣을 때만 주인이 올 시각을 다시 정한다.</summary>
        public void Store(ItemInstance item)
        {
            var lost = FindOrRegister(item);
            if (lost.State != LostItemState.Left) return;
            lost.State = LostItemState.Stored;
            if (lost != wanted) Schedule(lost, settings.PickOwnerDelay());
            // 화내기 직전이던 주인도 물건이 들어오면 제대로 기다린다.
            else if (asking) patience = patienceLeft = settings.OwnerPatienceSeconds;
        }

        /// <summary>디버그: 주인을 바로 부른다. 올 주인이 없으면 보관함에 하나를 넣고 부른다. 영업 중이 아니거나 이미 와 있으면 false.</summary>
        public bool DebugCallOwner()
        {
            if (gameManager.State != DayState.Open || owner != null) return false;

            var next = NextVisit();
            if (next == null)
            {
                var data = cleaning.LostItems[Random.Range(0, cleaning.LostItems.Length)];
                var item = new ItemInstance(data, Instantiate(data.Prefab));
                box.Put(item);
                next = Find(item.View);
            }
            next.VisitAt = timeManager.GameMinutes;
            return true;
        }

        private void HandleThrown(ItemInstance item)
        {
            if (item.Data.Kind != ItemKind.LostItem) return;

            var lost = FindOrRegister(item);
            if (lost.State == LostItemState.Closed) return;
            // 이미 정한 시각에 온다.
            lost.State = LostItemState.Thrown;
        }

        // 영업이 끝나기 전에 기다릴 시간이 남도록 당긴다. 그럴 시간도 없으면 오지 않는다.
        private void Schedule(LostItem lost, float delay)
        {
            float last = timeManager.CloseMinutes - settings.LastOwnerBeforeClose;
            if (timeManager.GameMinutes <= last)
                lost.VisitAt = Mathf.Min(timeManager.GameMinutes + delay, last);
        }

        private LostItem Find(GameObject view) => items.Find(item => item.View == view);

        private LostItem FindOrRegister(ItemInstance item)
        {
            var lost = Find(item.View);
            if (lost != null) return lost;
            Register(item.Data, item.View);
            return items[^1];
        }

        private LostItem NextVisit()
        {
            LostItem next = null;
            foreach (var item in items)
                if (item.State != LostItemState.Closed && !float.IsPositiveInfinity(item.VisitAt)
                    && (next == null || item.VisitAt < next.VisitAt)) next = item;
            return next;
        }

        private void TryBringOwner()
        {
            var next = NextVisit();
            if (next == null || next.VisitAt > timeManager.GameMinutes) return;

            wanted = next;
            asking = false;
            patience = patienceLeft = settings.OwnerPatienceSeconds;
            owner = spawner.Rent();
            owner.Enter(ownerPoint.position, _ => ownerPoint.rotation, () => patienceLeft / patience);
            Visited?.Invoke(wanted.Data, OwnerVisit.Came);
        }

        private void TickOwner()
        {
            if (!asking)
            {
                if (owner.State != CustomerState.Waiting) return;
                asking = true;
                // 보관된 물건이 없으면 오래 기다리지 않는다.
                if (wanted.State != LostItemState.Stored) patience = patienceLeft = settings.NoItemOwnerSeconds;
                owner.Request.Show(wanted.Data.Icon);
                owner.Await(InteractKey.F, $"{wanted.Data.DisplayName} 돌려주기", HoldsWanted, ReturnItem);
            }

            patienceLeft -= Time.deltaTime * timeManager.Speed;
            owner.Request.SetPatience(patienceLeft / patience);
            if (patienceLeft > 0f) return;

            var (stars, result) = wanted.State switch
            {
                LostItemState.Thrown => (balance.LostThrownStars, OwnerVisit.FoundThrown),
                LostItemState.Stored => (balance.LostGaveUpStars, OwnerVisit.GaveUp),
                _ => (balance.LostLeftStars, OwnerVisit.FoundNothing),
            };
            Close(wanted, false, stars, 0);
            Dismiss(false, result);
        }

        private bool HoldsWanted(PlayerHands holder) =>
            holder.HasMainItem && holder.Inventory.MainSlot.Data == wanted.Data;

        private void ReturnItem(PlayerHands holder)
        {
            // 같은 종류의 다른 물건을 받았으면 그것을 돌려준 것으로 하고, 원래 물건은 그 물건의 주인이 찾는다.
            var given = Find(holder.Inventory.MainSlot.View);
            if (given == null || given.State == LostItemState.Closed) given = wanted;
            if (given != wanted) wanted.VisitAt = given.VisitAt;

            holder.ConsumeMain();
            Close(given, true, balance.LostReturnedStars, balance.PickLostReward());
            Dismiss(true, OwnerVisit.Returned);
        }

        private void Close(LostItem item, bool resolved, float stars, int reward)
        {
            item.State = LostItemState.Closed;
            settlement.RecordIncident(IncidentType.LostItem, resolved, stars, reward);
        }

        private void Dismiss(bool satisfied, OwnerVisit result)
        {
            var data = wanted.Data;
            var leaving = owner;
            owner = null;
            wanted = null;
            leaving.CancelAwait();
            spawner.SendOut(leaving);
            leaving.Farewell(satisfied);
            leaving.ShowResult(satisfied);
            Visited?.Invoke(data, result);
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Settlement)
            {
                // 기다리던 주인도 돌아간다. 보관해 두었으면 할 일은 한 것으로 본다.
                if (owner != null)
                {
                    owner.CancelAwait();
                    spawner.SendOut(owner);
                }
                foreach (var item in items)
                    if (item.State != LostItemState.Closed)
                        Close(item, item.State == LostItemState.Stored, item.State switch
                        {
                            LostItemState.Stored => 0f,
                            LostItemState.Thrown => balance.LostThrownStars,
                            _ => balance.LostLeftStars,
                        }, 0);
            }
            else if (next == DayState.Prep) Clear();
            else return;

            owner = null;
            wanted = null;
        }

        // 손에 들고 있을 수도 있으므로 손에서도 뺀다.
        private void Clear()
        {
            foreach (var item in items)
            {
                if (item.View == null) continue;
                hands.Remove(item.View);
                Destroy(item.View);
            }
            items.Clear();
        }
    }
}
