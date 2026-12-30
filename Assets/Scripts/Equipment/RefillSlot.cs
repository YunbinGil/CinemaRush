using System;
using System.Collections;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 소다타워에 연결된 통 한 자리. 같은 종류의 새 통을 들고 [F]를 누르면 헌 통을 빼고 새 통을 끼운다.
    /// </summary>
    public class RefillSlot : MonoBehaviour, IInteractable
    {
        [SerializeField] private RefillType type;
        [SerializeField] private DrinkComplaintSettings settings;
        [Tooltip("끼운 통은 재고에서 뺀다")]
        [SerializeField] private StockManager stock;
        [Tooltip("연결돼 있는 통과 호스. 교체하는 동안 감춘다")]
        [SerializeField] private GameObject installed;

        private bool swapping;
        private float swapLeft;
        private RefillType held;

        public RefillType Type => type;
        public bool Swapping => swapping;
        /// <summary>교체가 끝날 때까지 남은 시간(초).</summary>
        public float SwapLeft => swapLeft;
        /// <summary>남은 비율(1에서 0).</summary>
        public float SwapRemaining => Mathf.Clamp01(swapLeft / settings.SwapSeconds);

        /// <summary>새 통을 다 끼웠을 때.</summary>
        public event Action<RefillType> Replaced;

        public HighlightEffect Highlight => null;
        public string KeyHint => !swapping && held == type ? "F" : string.Empty;
        public string Description => swapping ? settings.SwappingText : held == type ? settings.SwapPrompt : settings.WrongUnitText;

        public bool CanInteract(PlayerHands hands)
        {
            if (swapping) return true;
            if (!hands.HasMainItem || !hands.Inventory.MainSlot.View.TryGetComponent(out RefillUnit unit)) return false;
            held = unit.Type;
            return true;
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.F || swapping || !CanInteract(player.Hands) || held != type) return false;
            var item = player.Hands.Inventory.MainSlot.Data;
            player.Hands.ConsumeMain();
            // 손에서 치운 뒤에 빼야 창고가 남은 수를 바르게 센다.
            stock.TryConsume(item);
            StartCoroutine(Swap());
            return true;
        }

        private IEnumerator Swap()
        {
            swapping = true;
            installed.SetActive(false);
            for (swapLeft = settings.SwapSeconds; swapLeft > 0f; swapLeft -= Time.deltaTime)
                yield return null;
            installed.SetActive(true);
            swapping = false;
            Replaced?.Invoke(type);
        }

        private void OnDisable()
        {
            swapping = false;
            if (installed != null) installed.SetActive(true);
        }
    }
}
