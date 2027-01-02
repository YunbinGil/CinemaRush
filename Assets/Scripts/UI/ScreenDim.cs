using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 확대한 화면의 바깥을 어둡게 한다. 네 장의 가림막은 씬에 두고, 여기서는 가운데를 비우는 위치만 화면 크기에 맞춘다.
    /// </summary>
    public class ScreenDim : MonoBehaviour
    {
        [SerializeField] private RectTransform left;
        [SerializeField] private RectTransform right;
        [SerializeField] private RectTransform top;
        [SerializeField] private RectTransform bottom;
        [Tooltip("캔버스보다 넓게 비우는 여백(캔버스 단위). 모니터 화면 가장자리까지 덮지 않게 한다")]
        [SerializeField] private Vector2 padding = new Vector2(24f, 22f);

        /// <summary>가로·세로로 차지하는 비율만큼 비운다. drop은 빈 곳이 가운데에서 아래로 내려간 비율.</summary>
        public void Fit(float width, float height, float drop)
        {
            float xMin = 0.5f - width * 0.5f, xMax = 0.5f + width * 0.5f;
            float yMin = 0.5f - drop - height * 0.5f, yMax = 0.5f - drop + height * 0.5f;

            Place(left, new Vector2(0f, 0f), new Vector2(xMin, 1f), Vector2.zero, new Vector2(-padding.x, 0f));
            Place(right, new Vector2(xMax, 0f), new Vector2(1f, 1f), new Vector2(padding.x, 0f), Vector2.zero);
            Place(bottom, new Vector2(xMin, 0f), new Vector2(xMax, yMin), new Vector2(-padding.x, 0f), new Vector2(padding.x, -padding.y));
            Place(top, new Vector2(xMin, yMax), new Vector2(xMax, 1f), new Vector2(-padding.x, padding.y), new Vector2(padding.x, 0f));
        }

        private static void Place(RectTransform panel, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            panel.anchorMin = anchorMin;
            panel.anchorMax = anchorMax;
            panel.offsetMin = offsetMin;
            panel.offsetMax = offsetMax;
        }
    }
}
