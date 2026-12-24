using System;
using CinemaRush.Data;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 주문관리의 '메뉴 해금' 페이지. 차수마다 카드 한 장을 가로로 늘어놓는다. 지금은 보여 주기만 한다(구매는 아직 없다).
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
        }

        [SerializeField] private MenuUnlockTable table;
        [Tooltip("왼쪽부터 기본, 1차, 2차, …")]
        [SerializeField] private Card[] cards;

        private void Awake()
        {
            var entries = table.Entries;
            if (entries.Length > cards.Length)
                Debug.LogWarning("MenuUnlockPanel: 카드가 부족해 일부를 표시하지 못합니다. 씬에서 카드를 복제해 배열에 추가하세요.", this);

            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                card.root.SetActive(i < entries.Length);
                if (i >= entries.Length) continue;

                var entry = entries[i];
                card.title.text = entry.Title;
                card.price.text = entry.Price > 0 ? $"{entry.Price:N0}원" : "기본 제공";
                card.reputation.text = entry.Reputation > 0f ? $"평판 +{entry.Reputation:0.##}" : "";
                card.menus.text = string.Join("\n", entry.Menus);
                bool needsEquipment = entry.Equipment.Length > 0;
                card.equipmentBox.SetActive(needsEquipment);
                if (needsEquipment) card.equipment.text = string.Join(" · ", entry.Equipment);
                card.owned.SetActive(entry.Price == 0);
                card.locked.SetActive(entry.Price > 0);
            }
        }
    }
}
