using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 옥수수 알갱이가 담긴 상자. 빈(또는 덜 찬) 옥수수 컵을 들고 [F]를 누를 때마다 퍼담기 미니게임을 한 판 한다.
    /// 구간 안에서 멈추면 한 번에 가득, 벗어나면 반만 담겨 한 번 더 해야 한다.
    /// 옥수수 재고는 컵 하나를 처음 퍼담을 때 1개 차감한다. 재고 관리자가 없는 씬에서는 재고 검사를 하지 않는다(디버그용).
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class CornBox : MonoBehaviour, IInteractable, IHeldItemAction
    {
        [Tooltip("재고에서 차감할 옥수수 품목. 비워두면 재고를 건드리지 않는다")]
        [SerializeField] private ItemData cornItem;
        [Tooltip("퍼담기 타이밍 미니게임. 비워두면 미니게임 없이 한 번에 가득 담긴다")]
        [SerializeField] private ScoopTimingGame minigame;

        [Tooltip("퍼담을 때 컵을 왼쪽으로 기울여 아래로 향하게 하는 각도(도)")]
        [SerializeField, Range(0f, 150f)] private float scoopTiltDegrees = 90f;

        private HighlightEffect highlight;
        private string description = "옥수수 퍼담기";
        private int shownStock = -2;
        private bool shownPartial;

        private void Awake()
        {
            // 씬의 퍼담기 미니게임을 직접 연결하지 않았으면 찾아서 쓴다(프리팹은 씬 오브젝트를 참조할 수 없다).
            if (minigame == null) minigame = FindAnyObjectByType<ScoopTimingGame>();
        }

        public string KeyHint => "F";
        public bool UsesHeldItem(InteractKey key) => key == InteractKey.F;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());
        public string Description => description;

        public bool CanInteract(PlayerHands hands)
        {
            CornCup cup = HeldCup(hands);
            if (cup != null) RefreshDescription(cup);
            return cup != null && !cup.IsFilled && !cup.IsBusy && (minigame == null || !minigame.IsActive);
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.F) return false;

            CornCup cup = HeldCup(player.Hands);
            if (cup == null || cup.IsFilled || cup.IsBusy) return false;

            var stock = StockManager.Instance;
            bool first = !cup.IsPartial;
            if (first && stock != null && cornItem != null && !stock.CanConsume(cornItem)) return true;   // 재고 없음: 키만 소비

            if (minigame == null)
            {
                cup.PlayMotion(ScoopTarget(), scoopTiltDegrees, sweepLeft: true, commit: () =>
                {
                    if (first && !Consume()) return;
                    cup.Fill();
                });
                return true;
            }

            minigame.Begin(points =>
            {
                // 첫 퍼담기에서만 재고를 차감한다. 미니게임 도중 재고가 줄었으면 담지 않는다.
                // 컵을 상자 위로 내밀어 도착하는 순간 실제로 담긴다.
                cup.PlayMotion(ScoopTarget(), scoopTiltDegrees, sweepLeft: true, commit: () =>
                {
                    if (first && !Consume()) return;
                    cup.Scoop(points, minigame.FullPoints);
                });
            });
            return true;
        }

        // 컵이 향할 지점: 상자 윗면 중앙 약간 위.
        private Vector3 ScoopTarget()
        {
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            return new Vector3(bounds.center.x, bounds.max.y - 0.1f, bounds.center.z);
        }

        private bool Consume()
        {
            var stock = StockManager.Instance;
            return stock == null || cornItem == null || stock.TryConsume(cornItem);
        }

        // 재고나 담긴 상태가 바뀔 때만 문자열을 새로 만든다.
        private void RefreshDescription(CornCup cup)
        {
            var stock = StockManager.Instance;
            int count = stock != null && cornItem != null ? stock.GetCount(cornItem) : -1;
            bool partial = cup.IsPartial;
            if (count == shownStock && partial == shownPartial) return;

            shownStock = count;
            shownPartial = partial;
            if (partial) description = "옥수수 더 퍼담기";
            else if (count == 0) description = "옥수수 재고 없음";
            else if (count > 0) description = $"옥수수 퍼담기 (재고 {count})";
            else description = "옥수수 퍼담기";
        }

        private static CornCup HeldCup(PlayerHands hands)
        {
            ItemInstance main = hands != null ? hands.Inventory.MainSlot : null;
            return main != null && main.View.TryGetComponent(out CornCup cup) ? cup : null;
        }
    }
}
