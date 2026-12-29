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

        [Tooltip("진행 바의 칸 이름")]
        [SerializeField] private string[] stageNames = System.Array.Empty<string>();

        [Header("근무 규칙 (1일차)")]
        [Tooltip("이 튜토리얼 동안 편성표 상영과 진상 손님이 없다")]
        [SerializeField] private bool concessionOnly;
        [Tooltip("StartShift 단계부터 받는 손님 수")]
        [SerializeField, Min(0)] private int shiftOrders;
        [Tooltip("그 손님들이 시키는 메뉴. 가르친 것만 넣는다")]
        [SerializeField] private BalanceTable.OrderCandidate[] shiftCandidates = System.Array.Empty<BalanceTable.OrderCandidate>();

        public bool ConcessionOnly => concessionOnly;
        public int ShiftOrders => shiftOrders;
        public BalanceTable.OrderCandidate[] ShiftCandidates => shiftCandidates;
        public TutorialStep[] Steps => steps;
        public string[] StageNames => stageNames;
        public ComboData OrderCombo => orderCombo;
    }
}
