using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 상호작용 판정 거리와 강조 외곽선 설정. 코드에 하드코딩하지 않고 에셋에서 조정한다.
    /// </summary>
    [CreateAssetMenu(fileName = "InteractionSettings", menuName = "CinemaRush/Interaction Settings")]
    public class InteractionSettings : ScriptableObject
    {
        [Header("판정")]
        [Tooltip("화면 중앙 레이캐스트의 최대 거리(m). 이 안에 들어온 대상만 상호작용 가능")]
        [SerializeField, Min(0.1f)] private float maxDistance = 2.5f;
        [Tooltip("레이가 맞출 레이어. 벽 같은 가림막도 포함해야 벽 너머 대상이 잡히지 않는다")]
        [SerializeField] private LayerMask raycastMask = ~0;

        [Tooltip("조준이 대상 가장자리에서 잠깐 벗어나도 이 시간(초) 동안은 대상을 유지한다. 강조·힌트 깜빡임 방지")]
        [SerializeField, Min(0f)] private float targetLossGrace = 0.12f;

        [Tooltip("콜라이더 크기(대각선, m)가 이보다 크면 호버 UI를 물체 중앙이 아니라 조준한 지점 위쪽에 띄운다")]
        [SerializeField, Min(0.1f)] private float largeObjectSize = 1.5f;

        [Header("외곽선")]
        [Tooltip("CinemaRush/HighlightOutline 셰이더를 쓰는 머티리얼. 색과 두께는 코드가 인스턴스에 덮어쓴다")]
        [SerializeField] private Material outlineMaterial;
        [Tooltip("일반 플레이에서 상호작용 가능 대상에 쓰는 색 (HDR)")]
        [SerializeField, ColorUsage(false, true)] private Color hoverColor = Color.white;
        [Tooltip("튜토리얼 안내 대상에 쓰는 색 (HDR)")]
        [SerializeField, ColorUsage(false, true)] private Color tutorialColor = new Color(1f, 0.85f, 0.1f);
        [Tooltip("외곽선 두께(m)")]
        [SerializeField, Min(0.001f)] private float outlineWidth = 0.02f;

        [Header("제자리 미리보기")]
        [Tooltip("제자리로 가져오기를 조준할 때 돌아올 자리에 띄우는 반투명 머티리얼")]
        [SerializeField] private Material homePreviewMaterial;

        public Material HomePreviewMaterial => homePreviewMaterial;
        public float MaxDistance => maxDistance;
        public LayerMask RaycastMask => raycastMask;
        public float TargetLossGrace => targetLossGrace;
        public float LargeObjectSize => largeObjectSize;
        public Material OutlineMaterial => outlineMaterial;
        public Color HoverColor => hoverColor;
        public Color TutorialColor => tutorialColor;
        public float OutlineWidth => outlineWidth;
    }
}
