using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 재료 하나를 설비에서 조리하는 방법(시간, 결과물). 조리 전 재료의 프리팹이 참조한다.
    /// </summary>
    [CreateAssetMenu(fileName = "Cook_", menuName = "CinemaRush/Cook Recipe")]
    public class CookRecipe : ScriptableObject
    {
        [Tooltip("조리 시간(초)")]
        [SerializeField, Min(0.1f)] private float cookSeconds = 6f;
        [Tooltip("완료 후 이 시간(초) 안에 꺼내지 않으면 탄다. 0이면 타지 않는다")]
        [SerializeField, Min(0f)] private float burnGraceSeconds = 10f;
        [Tooltip("잘 익은 결과물")]
        [SerializeField] private ItemData result;
        [Tooltip("타 버린 결과물. 타지 않는 조리법이면 비워 둔다")]
        [SerializeField] private ItemData burnt;

        public float CookSeconds => cookSeconds;
        public float BurnGraceSeconds => burnGraceSeconds;
        public ItemData Result => result;
        public ItemData Burnt => burnt;
        public bool CanBurn => burnGraceSeconds > 0f && burnt != null;
    }
}
