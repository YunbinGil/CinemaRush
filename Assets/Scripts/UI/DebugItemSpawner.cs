using System;
using CinemaRush.Data;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 디버그 패널의 「아이템 스폰」 하위 패널. 버튼을 누를 때마다 물건을 하나 만들어 [T] 버리기처럼 앞에 떨어뜨린다.
    /// <see cref="DebugPanel"/>과 같은 오브젝트에 둔다. 버튼·라벨은 씬의 스크롤 뷰에 있고,
    /// 새 아이템의 버튼은 에디터가 자동으로 추가한다(Assets/Editor/DebugItemMenuSync.cs).
    /// </summary>
    public class DebugItemSpawner : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            public Button button;
            public ItemData item;
            [Tooltip("가득 채우거나(옥수수 컵, 팝콘통) 뚜껑을 덮은(소다 컵) 상태로 만든다")]
            public bool filled;
        }

        [SerializeField] private Button toggleButton;
        [Tooltip("디버그 패널 안에 둔다. 디버그 패널을 닫으면 함께 가려진다")]
        [SerializeField] private GameObject subPanel;
        [Tooltip("아이템 버튼이 들어가는 스크롤 뷰의 Content")]
        [SerializeField] private RectTransform content;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private Entry[] entries;
        [Tooltip("프리팹은 있지만 게임에서 만들 수 없어 버튼을 만들지 않는 아이템")]
        [SerializeField] private ItemData[] excluded = Array.Empty<ItemData>();

        /// <summary>새 아이템 버튼을 만들 때 베끼는 원본.</summary>
        public Button ButtonTemplate => toggleButton;
        public RectTransform Content => content;
        public bool IsExcluded(ItemData item) => Array.IndexOf(excluded, item) >= 0;

        private void Awake()
        {
            if (!Debug.isDebugBuild) return;

            toggleButton.onClick.AddListener(() => subPanel.SetActive(!subPanel.activeSelf));
            foreach (var entry in entries)
            {
                var captured = entry;
                if (captured.button == null || captured.item == null) continue;
                captured.button.onClick.AddListener(() => Spawn(captured));
            }
            subPanel.SetActive(false);
        }

        private void Spawn(Entry entry)
        {
            GameObject view = Instantiate(entry.item.Prefab);
            if (entry.filled)
            {
                if (view.TryGetComponent(out CornCup cup)) cup.Fill();
                if (view.TryGetComponent(out PopcornBucket bucket)) bucket.AddFill(1f);
                if (view.TryGetComponent(out SodaCup soda)) soda.AttachLid();
            }
            hands.ThrowNew(new ItemInstance(entry.item, view));
        }
    }
}
