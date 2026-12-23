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
