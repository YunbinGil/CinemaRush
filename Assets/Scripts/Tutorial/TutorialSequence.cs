using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>튜토리얼 단계 목록. 단계를 더하거나 순서를 바꿀 때는 이 에셋만 고친다.</summary>
    [CreateAssetMenu(fileName = "TutorialSequence", menuName = "CinemaRush/Tutorial/Sequence")]
    public class TutorialSequence : ScriptableObject
    {
        [SerializeField] private TutorialStep[] steps;
        [Tooltip("튜토리얼에서 들어오는 주문")]
        [SerializeField] private ComboData orderCombo;

        public TutorialStep[] Steps => steps;
        public ComboData OrderCombo => orderCombo;
    }
}
