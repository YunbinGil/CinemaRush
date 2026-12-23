using CinemaRush.Data;
using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>음식 하나의 남은 신선도를 불 아이콘 개수로 보여 준다. 아이콘과 배치는 씬에서 조정한다.</summary>
    public class FreshnessPips : MonoBehaviour
    {
        [SerializeField] private FreshnessSettings settings;
        [Tooltip("왼쪽부터 세 개. 남은 단계만큼 켠다")]
        [SerializeField] private GameObject[] pips;

        private Perishable food;
        private int shown = -1;

        /// <summary>보여 줄 음식을 바꾼다. null이면 모두 끈다.</summary>
        public void SetFood(Perishable next)
        {
            food = next;
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            int count = food != null && !food.IsSpoiled && settings != null
                ? settings.PipsFor(food.Remaining, food.ShelfLife) : 0;
            if (count == shown) return;

            shown = count;
            for (int i = 0; i < pips.Length; i++) pips[i].SetActive(i < count);
        }
    }
}
