using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 플레이어 이동·시점 수치. 코드에 하드코딩하지 않고 에셋에서 조정한다.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "CinemaRush/Player Settings")]
    public class PlayerSettings : ScriptableObject
    {
        [Header("이동")]
        [SerializeField, Min(0f)] private float walkSpeed = 3.5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 5.5f;
        [Tooltip("목표 속도에 도달하는 가속도(m/s²). 클수록 반응이 빠르다")]
        [SerializeField, Min(0.1f)] private float acceleration = 25f;
        [SerializeField, Min(0f)] private float gravity = 20f;
        [Tooltip("바닥에 붙어 있도록 누르는 작은 하향 속도")]
        [SerializeField, Min(0f)] private float groundedStickSpeed = 2f;

        [Header("시점")]
        [Tooltip("마우스 델타 1픽셀당 회전 각도(도)")]
        [SerializeField, Min(0.001f)] private float lookSensitivity = 0.1f;
        [Tooltip("설정 창 감도 슬라이더의 범위. 위 값은 저장한 설정이 없을 때의 기본값")]
        [SerializeField, Min(0.001f)] private float minLookSensitivity = 0.02f;
        [SerializeField, Min(0.001f)] private float maxLookSensitivity = 0.3f;
        [SerializeField, Range(0f, 89f)] private float maxPitch = 85f;

        [Header("맞았을 때")]
        [Tooltip("뒤로 밀려나는 처음 속도(m/s)")]
        [SerializeField, Min(0f)] private float knockbackSpeed = 4f;
        [Tooltip("밀려나다 멈추는 감속도(m/s²)")]
        [SerializeField, Min(0.1f)] private float knockbackDrag = 10f;
        [Tooltip("시점이 뒤로 젖혀지는 각도와 옆으로 기우는 각도(도)")]
        [SerializeField] private Vector2 stunTilt = new Vector2(20f, 14f);
        [Tooltip("시점이 젖혀지는 시간(초). 나머지 시간 동안 천천히 돌아온다")]
        [SerializeField, Min(0.01f)] private float stunTiltSeconds = 0.12f;

        public float KnockbackSpeed => knockbackSpeed;
        public float KnockbackDrag => knockbackDrag;
        public Vector2 StunTilt => stunTilt;
        public float StunTiltSeconds => stunTiltSeconds;

        [Header("무거운 것을 들었을 때")]
        [SerializeField, Min(0.1f)] private float heavyWalkSpeed = 1.7f;
        [Tooltip("걸음에 맞춰 화면이 끄덕이고(x) 좌우로 기우는(y) 각도(도)")]
        [SerializeField] private Vector2 heavySway = new Vector2(3.5f, 4.5f);
        [SerializeField, Min(0.1f)] private float heavyStepsPerMetre = 1.3f;

        public float HeavyWalkSpeed => heavyWalkSpeed;
        public Vector2 HeavySway => heavySway;
        public float HeavyStepsPerMetre => heavyStepsPerMetre;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float Acceleration => acceleration;
        public float Gravity => gravity;
        public float GroundedStickSpeed => groundedStickSpeed;
        public float LookSensitivity => lookSensitivity;
        public float MinLookSensitivity => minLookSensitivity;
        public float MaxLookSensitivity => maxLookSensitivity;
        public float MaxPitch => maxPitch;
    }
}
