using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 창고에 쌓아 둔 여분. 자식으로 놓은 통들의 자리를 기억해 두고, 재고 개수만큼 씬에 놓인 순서대로 채운다(아래 상자를 앞에 둔다).
    /// 자리보다 많이 산 것은 재고에만 남아 있다가 빈자리가 생기면 다음 날 준비 때 나온다.
    /// 손에 들었거나 옮겨 놓은 통도 수에 들어, 끼워서 없어져야 다시 채운다. 중간 통을 빼면 위의 통이 내려앉는다.
    /// 팔레트에 다시 내려놓은 통도 받치는 것이 없어지면 떨어진다.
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
            public bool Stored;   // 이 자리에 놓여 있다
            public Spot Below;    // 바로 아래 자리. 바닥이나 팔레트 위면 null
        }

        private const float SameStack = 0.2f;   // 가로 거리가 이 안이면 같은 더미(m)
        private const float TurnSpeed = 90f;    // 내려앉으며 방향을 맞추는 속도(도/초)
        private const float Probe = 0.02f;      // 바닥면보다 이만큼 위에서 아래를 살핀다(m)
        private const float Gap = 0.002f;       // 이보다 가까우면 받쳐진 것으로 본다(m)
        private const float FootRatio = 0.7f;   // 바닥 넓이 중 받침을 살피는 비율

        private class Falling
        {
            public Transform Unit;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Speed;
        }

        [SerializeField] private GameManager gameManager;
        [SerializeField] private StockManager stock;

        private readonly List<Spot> spots = new List<Spot>();
        private readonly List<Spot> byHeight = new List<Spot>();
        private readonly List<GameObject> loose = new List<GameObject>();   // 꺼내 간 통
        private readonly List<Falling> falling = new List<Falling>();
        private readonly Dictionary<GameObject, float> looseSpeeds = new Dictionary<GameObject, float>();
        private readonly RaycastHit[] hits = new RaycastHit[8];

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
            byHeight.AddRange(spots);
            byHeight.Sort((a, b) => a.Position.y.CompareTo(b.Position.y));
            foreach (var spot in spots) spot.Below = FindBelow(spot);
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
            foreach (var spot in spots) Sync(spot.Item);
        }

        private void HandleStock(ItemData item, int count) => Sync(item);

        // 창고에 있는 그 통의 수를 재고에 맞춘다. 손에 들었거나 옮겨 놓은 것도 수에 든다.
        private void Sync(ItemData item)
        {
            CollectTaken();
            loose.RemoveAll(unit => unit == null || !IsLive(unit));
            int live = 0;
            foreach (var unit in loose)
                if (unit.GetComponent<ItemPickup>().Item == item) live++;
            foreach (var spot in spots)
                if (spot.Item == item && spot.Stored) live++;
            int target = stock.GetCount(item);

            for (int i = spots.Count - 1; i >= 0 && live > target; i--)
            {
                var spot = spots[i];
                if (spot.Item != item || !spot.Stored) continue;
                spot.Unit.SetActive(false);
                Destroy(spot.Unit);
                spot.Unit = null;
                spot.Stored = false;
                live--;
            }
            Settle();

            foreach (var spot in spots)
            {
                if (live >= target) break;
                if (spot.Item != item || spot.Stored || Blocked(spot)) continue;
                spot.Unit = Instantiate(spot.Prefab, spot.Position, spot.Rotation, transform);
                spot.Stored = true;
                live++;
            }
        }

        // 자리를 떠난 통은 꺼내 간 목록으로 옮긴다.
        private bool CollectTaken()
        {
            bool taken = false;
            foreach (var spot in spots)
            {
                if (!spot.Stored || (spot.Unit != null && spot.Unit.transform.parent == transform)) continue;
                if (spot.Unit != null) loose.Add(spot.Unit);
                spot.Unit = null;
                spot.Stored = false;
                taken = true;
            }
            return taken;
        }

        // 아래가 빈 통은 한 칸씩 내려온다. 낮은 자리부터 보므로 위의 것들이 차례로 따라 내려온다.
        private void Settle()
        {
            foreach (var spot in byHeight)
            {
                var below = spot.Below;
                if (!spot.Stored || below == null || below.Stored || Blocked(below)) continue;
                below.Unit = spot.Unit;
                below.Stored = true;
                spot.Unit = null;
                spot.Stored = false;
                Drop(below.Unit.transform, below.Position, below.Rotation);
            }
        }

        private void Drop(Transform unit, Vector3 position, Quaternion rotation)
        {
            falling.RemoveAll(fall => fall.Unit == unit);
            falling.Add(new Falling { Unit = unit, Position = position, Rotation = rotation });
        }

        private void Fall()
        {
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var fall = falling[i];
                // 떨어지는 중에 집었거나 없어졌으면 그만둔다.
                if (fall.Unit == null || fall.Unit.parent != transform)
                {
                    falling.RemoveAt(i);
                    continue;
                }
                fall.Speed -= Physics.gravity.y * Time.deltaTime;
                var next = Vector3.MoveTowards(fall.Unit.position, fall.Position, fall.Speed * Time.deltaTime);
                var turn = Quaternion.RotateTowards(fall.Unit.rotation, fall.Rotation, TurnSpeed * Time.deltaTime);
                fall.Unit.SetPositionAndRotation(next, turn);
                if (next == fall.Position)
                {
                    fall.Unit.rotation = fall.Rotation;
                    falling.RemoveAt(i);
                }
            }
        }

        // 막 써서 없어지는 중인 것은 꺼져 있다.
        private static bool IsLive(GameObject unit) => unit != null && unit.activeSelf;

        private void Update()
        {
            CollectTaken();
            Settle();
            Fall();
            DropLoose();
        }

        // 내려놓은 통이 그 자리를 차지하고 있으면 새로 채우거나 내려보내지 않는다.
        private bool Blocked(Spot spot)
        {
            foreach (var unit in loose)
            {
                if (unit == null || !IsLive(unit) || unit.transform.parent != null) continue;
                Vector3 offset = unit.transform.position - spot.Position;
                if (Mathf.Abs(offset.y) >= SameStack) continue;
                offset.y = 0f;
                if (offset.sqrMagnitude < SameStack * SameStack) return true;
            }
            return false;
        }

        // 내려놓은 통은 아래에 받치는 것이 없으면 떨어진다. 통의 기준점은 바닥면 가운데다.
        private void DropLoose()
        {
            foreach (var unit in loose)
            {
                if (unit == null || !IsLive(unit) || unit.transform.parent != null || !unit.TryGetComponent(out Collider box)) continue;
                looseSpeeds.TryGetValue(unit, out float speed);
                speed -= Physics.gravity.y * Time.deltaTime;
                float step = speed * Time.deltaTime;

                Vector3 extents = box.bounds.extents;
                var half = new Vector3(extents.x * FootRatio, 0.005f, extents.z * FootRatio);
                Vector3 origin = unit.transform.position + Vector3.up * Probe;
                int count = Physics.BoxCastNonAlloc(origin, half, Vector3.down, hits, Quaternion.identity,
                    Probe + Mathf.Max(step, Gap * 2f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float room = float.MaxValue;
                for (int i = 0; i < count; i++)
                    if (!hits[i].collider.transform.IsChildOf(unit.transform))
                        room = Mathf.Min(room, hits[i].distance - Probe);

                if (room <= Gap)
                {
                    looseSpeeds.Remove(unit);
                    continue;
                }
                unit.transform.position += Vector3.down * Mathf.Min(step, room);
                looseSpeeds[unit] = speed;
            }
        }

        private Spot FindBelow(Spot above)
        {
            Spot found = null;
            foreach (var spot in spots)
            {
                Vector3 offset = above.Position - spot.Position;
                if (offset.y < 0.1f || (found != null && spot.Position.y <= found.Position.y)) continue;
                offset.y = 0f;
                if (offset.sqrMagnitude < SameStack * SameStack) found = spot;
            }
            return found;
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            CollectTaken();
            foreach (var unit in loose)
            {
                // 다른 데 내려놓은 것은 치우고 팔레트에 다시 놓는다. 손에 든 것은 그대로 둔다.
                if (unit == null || unit.GetComponentInParent<Player.PlayerHands>() != null) continue;
                unit.SetActive(false);
                Destroy(unit);
            }
            foreach (var spot in spots) Sync(spot.Item);
        }
    }
}
