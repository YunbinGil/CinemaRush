using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>전자레인지의 문·원판·버튼 움직임. 조리 시간은 <see cref="CookRecipe"/>가 갖는다.</summary>
    [CreateAssetMenu(fileName = "MicrowaveSettings", menuName = "CinemaRush/Microwave Settings")]
    public class MicrowaveSettings : ScriptableObject
    {
        [Tooltip("문을 열 때 Y축으로 돌리는 각도(도)")]
        [SerializeField] private float doorOpenAngle = 100f;
        [Tooltip("문이 완전히 열리거나 닫히는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float doorMoveSeconds = 0.35f;
        [Tooltip("조리 중 원판 회전 속도(도/초)")]
        [SerializeField] private float turntableDegreesPerSecond = 60f;
        [Tooltip("버튼이 눌려 들어가는 깊이(m)")]
        [SerializeField, Min(0f)] private float buttonPressDepth = 0.006f;
        [Tooltip("버튼이 눌렸다 돌아오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float buttonPressSeconds = 0.2f;

        public float DoorOpenAngle => doorOpenAngle;
        public float DoorMoveSeconds => doorMoveSeconds;
        public float TurntableDegreesPerSecond => turntableDegreesPerSecond;
        public float ButtonPressDepth => buttonPressDepth;
        public float ButtonPressSeconds => buttonPressSeconds;
    }
}
