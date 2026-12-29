using System;
using System.Text;
using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 주문관리의 '메뉴 해금' 페이지. 차수마다 카드 한 장을 가로로 늘어놓는다. 필요한 기기를 갖추고 돈이 있으면 영업 준비 때 해금한다.
    /// </summary>
    public class MenuUnlockPanel : MonoBehaviour
    {
        [Serializable]
        private struct Card
        {
            public GameObject root;
            public TMP_Text title;
            public TMP_Text price;
            [Tooltip("해금하면 오르는 평판")]
            public TMP_Text reputation;
            public TMP_Text menus;
            [Tooltip("필요한 기기가 있는 차수에 보인다")]
            public GameObject equipmentBox;
            public TMP_Text equipment;
            [Tooltip("처음부터 파는 차수에 보인다")]
            public GameObject owned;
            [Tooltip("잠긴 차수에 보인다")]
            public GameObject locked;
            public Button unlockButton;
            public TMP_Text unlockLabel;
        }

        [SerializeField] private CinemaShop shop;
        [Tooltip("왼쪽부터 기본, 1차, 2차, …")]
        [SerializeField] private Card[] cards;

        private readonly StringBuilder equipment = new StringBuilder();

        private void Awake()
        {
            if (shop.UnlockTable.Entries.Length > cards.Length)
                Debug.LogWarning("MenuUnlockPanel: 카드가 부족해 일부를 표시하지 못합니다. 씬에서 카드를 복제해 배열에 추가하세요.", this);
            for (int i = 0; i < cards.Length; i++)
            {
                int tier = i;
                cards[i].unlockButton.onClick.AddListener(() => shop.TryUnlock(tier));
            }
        }

        private void OnEnable()
        {
            shop.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => shop.Changed -= Refresh;

        private void Refresh()
        {
            var entries = shop.UnlockTable.Entries;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                card.root.SetActive(i < entries.Length);
                if (i >= entries.Length) continue;

                var entry = entries[i];
                bool unlocked = MenuUnlocks.IsUnlocked((UnlockTier)i);
                card.title.text = entry.Title;
                card.price.text = entry.Price > 0 ? $"{entry.Price:N0}원" : "기본 제공";
                card.reputation.text = entry.Reputation > 0f ? $"평판 +{entry.Reputation:0.##}" : "";
                card.menus.text = string.Join("\n", entry.Menus);
                card.equipmentBox.SetActive(entry.Equipment.Length > 0);
                card.equipment.text = Describe(entry.Equipment, out string missing);
                card.owned.SetActive(unlocked);
                card.locked.SetActive(!unlocked);
                if (unlocked) continue;

                card.unlockButton.interactable = shop.CanUnlock(i);
                card.unlockLabel.text = missing != null ? $"{missing} 필요"
                    : !shop.IsShoppingTime ? "영업 준비 때 해금"
                    : entry.Price > shop.Balance ? $"{entry.Price - shop.Balance:N0}원 부족"
                    : "해금하기";
            }
        }

        // 갖춘 기기는 초록, 없는 기기는 빨강으로 적는다.
        private string Describe(string[] names, out string missing)
        {
            missing = null;
            equipment.Clear();
            foreach (var name in names)
            {
                bool has = shop.HasEquipment(name);
                if (!has) missing ??= name;
                if (equipment.Length > 0) equipment.Append(" · ");
                equipment.Append(has ? "<color=#2E7D4F>" : "<color=#C0433F>").Append(name).Append("</color>");
            }
            return equipment.ToString();
        }
    }
}
