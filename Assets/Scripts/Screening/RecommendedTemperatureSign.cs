using TMPro;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>에어컨 온도조절기 위의 권장 온도 표지. 범위는 점검 수치에서 가져온다.</summary>
    public class RecommendedTemperatureSign : MonoBehaviour
    {
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private TMP_Text label;

        private void Start() => label.text = $"권장 온도 {checks.Settings.NormalTemperatureText}";
    }
}
