using CinemaRush.Core;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 모든 조리 음식의 신선도를 흘리고, 일차가 끝나면 남은 음식을 없앤다.
    /// 제한 시간은 품목(ItemData)마다 정한다.
    /// </summary>
    public class FreshnessManager : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [Tooltip("상한 음식의 원래 색에 곱하는 색")]
        [SerializeField] private Color spoiledTint = new Color(0.45f, 0.55f, 0.35f, 1f);

        /// <summary>true면 신선도가 줄지 않는다(튜토리얼).</summary>
        public bool Frozen { get; set; }

        private void OnEnable()
        {
            if (gameManager != null) gameManager.OnStateChanged += HandleState;
            else Debug.LogError("FreshnessManager: gameManager가 비어 있습니다.", this);
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.OnStateChanged -= HandleState;
        }

        private void Update()
        {
            if (Frozen) return;

            var foods = Perishable.All;
            for (int i = 0; i < foods.Count; i++) foods[i].Tick(Time.deltaTime, spoiledTint);
        }

        // 마감 판정이 끝난 뒤인 다음 날 준비 단계에서 지운다.
        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;

            for (int i = Perishable.All.Count - 1; i >= 0; i--) Discard(Perishable.All[i].gameObject);
        }

        /// <summary>손, 설비, 바닥 어디에 있든 없앤다.</summary>
        public static void Discard(GameObject food)
        {
            var holder = food.GetComponentInParent<IFoodHolder>(true);
            if (holder != null)
            {
                holder.DiscardFood();
                return;
            }

            var hands = food.GetComponentInParent<PlayerHands>(true);
            if (hands != null) hands.Remove(food);
            // 파괴는 프레임 끝에 일어나므로 먼저 떼어 내야 트레이 수량에서 바로 빠진다.
            food.SetActive(false);
            food.transform.SetParent(null);
            Destroy(food);
        }
    }
}
