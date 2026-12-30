using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>무거운 것을 들면 화면 가장자리를 어둡게 하고 숨 쉬듯 일렁이게 한다.</summary>
    public class HeavyCarryEffect : MonoBehaviour
    {
        [SerializeField] private PlayerHands hands;
        [SerializeField] private CanvasGroup shade;
        [SerializeField, Range(0f, 1f)] private float strength = 0.85f;
        [SerializeField, Range(0f, 1f)] private float pulse = 0.15f;
        [Tooltip("1초에 일렁이는 횟수")]
        [SerializeField, Min(0f)] private float pulsePerSecond = 0.8f;

        private float weight;

        private void Update()
        {
            weight = Mathf.MoveTowards(weight, hands.Inventory.IsHeavy ? 1f : 0f, Time.deltaTime * 3f);
            float wave = 1f - pulse * (0.5f + 0.5f * Mathf.Sin(Time.time * pulsePerSecond * Mathf.PI * 2f));
            float alpha = weight * strength * wave;
            if (!Mathf.Approximately(shade.alpha, alpha)) shade.alpha = alpha;
        }
    }
}
