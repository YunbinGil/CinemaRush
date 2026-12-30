using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 창고에 쌓아 둔 여분. 자식으로 놓은 통들의 자리를 기억해 두고, 재고 개수만큼 아래부터 채운다.
    /// 자리보다 많이 산 것은 재고에만 남아 있다가 빈자리가 생기면 다음 날 준비 때 나온다.
    /// 위에 다른 것이 쌓여 있는 통은 못 든다.
    /// </summary>
    public class RefillStock : MonoBehaviour
    {
        private class Spot
        {
            public ItemData Item;
            public GameObject Prefab;
            public GameObject Unit;
            public Vector3 Position;
            public Quaternion Rotation;
            public bool Stored;   // 처음 자리에 놓여 있다
        }

        private const float SameStack = 0.2f;   // 가로 거리가 이 안이면 같은 더미(m)

        [SerializeField] private GameManager gameManager;
        [SerializeField] private StockManager stock;

        private readonly List<Spot> spots = new List<Spot>();

        private void Awake()
        {
            foreach (var pickup in GetComponentsInChildren<ItemPickup>())
                spots.Add(new Spot
                {
                    Item = pickup.Item,
                    Prefab = pickup.Item.Prefab,
                    Unit = pickup.gameObject,
                    Position = pickup.transform.position,
                    Rotation = pickup.transform.rotation,
                    Stored = true,
                });
            RefreshCovered();
        }

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            stock.OnStockChanged += HandleStock;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            stock.OnStockChanged -= HandleStock;
        }

        private void Start()
        {
            // 낮은 자리부터 채운다.
            spots.Sort((a, b) => a.Position.y.CompareTo(b.Position.y));
            foreach (var spot in spots) Sync(spot.Item);
        }

        private void HandleStock(ItemData item, int count) => Sync(item);

        // 창고에 있는 그 통의 수를 재고에 맞춘다. 손에 들었거나 옮겨 놓은 것도 수에 든다.
        private void Sync(ItemData item)
        {
            int live = 0;
            foreach (var spot in spots)
                if (spot.Item == item && IsLive(spot.Unit)) live++;
            int target = stock.GetCount(item);

            for (int i = spots.Count - 1; i >= 0 && live > target; i--)
            {
                var spot = spots[i];
                if (spot.Item != item || !spot.Stored || !IsLive(spot.Unit)) continue;
                spot.Unit.SetActive(false);
                Destroy(spot.Unit);
                spot.Stored = false;
                live--;
            }

            foreach (var spot in spots)
            {
                if (live >= target) break;
                if (spot.Item != item || IsLive(spot.Unit)) continue;
                spot.Unit = Instantiate(spot.Prefab, spot.Position, spot.Rotation, transform);
                spot.Stored = true;
                live++;
            }
            RefreshCovered();
        }

        // 막 써서 없어지는 중인 것은 꺼져 있다.
        private static bool IsLive(GameObject unit) => unit != null && unit.activeSelf;

        private void Update()
        {
            bool taken = false;
            foreach (var spot in spots)
            {
                if (!spot.Stored || (spot.Unit != null && spot.Unit.transform.parent == transform)) continue;
                spot.Stored = false;
                taken = true;
            }
            if (taken) RefreshCovered();
        }

        private void RefreshCovered()
        {
            foreach (var spot in spots)
            {
                if (!spot.Stored || !spot.Unit.TryGetComponent(out RefillUnit unit)) continue;
                unit.Covered = HasAbove(spot);
            }
        }

        private bool HasAbove(Spot below)
        {
            foreach (var spot in spots)
            {
                Vector3 offset = spot.Position - below.Position;
                if (!spot.Stored || offset.y < 0.1f) continue;
                offset.y = 0f;
                if (offset.sqrMagnitude < SameStack * SameStack) return true;
            }
            return false;
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            foreach (var spot in spots)
            {
                // 다른 데 내려놓은 것은 치우고 제자리에 다시 놓는다. 손에 든 것은 그대로 둔다.
                if (spot.Stored || !IsLive(spot.Unit) || spot.Unit.GetComponentInParent<Player.PlayerHands>() != null) continue;
                spot.Unit.SetActive(false);
                Destroy(spot.Unit);
            }
            foreach (var spot in spots) Sync(spot.Item);
        }
    }
}
