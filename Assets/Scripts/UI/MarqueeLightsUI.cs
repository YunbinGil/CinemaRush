using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>간판 전구. 한 칸씩 번갈아 켜진다.</summary>
    public class MarqueeLightsUI : MonoBehaviour
    {
        [Tooltip("간판을 도는 순서대로")]
        [SerializeField] private Image[] bulbs;
        [SerializeField] private Color lit = new Color(1f, 0.85f, 0.42f);
        [SerializeField] private Color dim = new Color(0.55f, 0.42f, 0.22f);
        [SerializeField, Min(0.05f)] private float interval = 0.5f;

        private float time;
        private int phase;

        private void OnEnable() => Show();

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            if (time < interval) return;
            time = 0f;
            phase ^= 1;
            Show();
        }

        private void Show()
        {
            for (int i = 0; i < bulbs.Length; i++) bulbs[i].color = (i & 1) == phase ? lit : dim;
        }
    }
}
