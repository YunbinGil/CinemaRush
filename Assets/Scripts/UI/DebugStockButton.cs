using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 디버그 패널 「재고 조정」의 품목 버튼. 누르면 <see cref="DebugStockAdjuster"/>가 그 품목의 팝업을 연다.
    /// 버튼은 재고 설정에 맞춰 에디터가 자동으로 만든다(Assets/Editor/DebugItemMenuSync.cs).
    /// </summary>
    public class DebugStockButton : MonoBehaviour
    {
        [SerializeField] private ItemData item;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;

        public ItemData Item => item;
        public Button Button => button;

        public void Show(int count) => label.text = $"{item.DisplayName}  {count}";
    }
}
