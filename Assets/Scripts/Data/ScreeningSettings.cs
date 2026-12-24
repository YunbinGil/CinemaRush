using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>상영관 조명 수치. 평소 밝기와 상영 중 소등.</summary>
    [CreateAssetMenu(fileName = "ScreeningSettings", menuName = "CinemaRush/Screening Settings")]
    public class ScreeningSettings : ScriptableObject
    {
        [Tooltip("상영관 조명이 꺼지거나 켜지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float dimSeconds = 2f;

        [Tooltip("상영관에 드나들 때 눈에 보이는 밝기가 따라 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float adaptSeconds = 0.5f;

        [Tooltip("입구에서 이 거리(m) 안은 바깥과 같은 밝기")]
        [SerializeField, Min(0f)] private float doorLightNear = 0.2f;

        [Tooltip("입구에서 이 거리(m)부터 완전히 어둡다")]
        [SerializeField, Min(0.01f)] private float doorLightFar = 1.5f;

        [Header("평소 (상영 중이 아닐 때)")]
        [Tooltip("상영관 램프 밝기 비율. 씬에 넣은 세기에 곱한다")]
        [SerializeField, Range(0f, 1f)] private float houseLampScale = 0.7f;
        [Tooltip("상영관 안에 있을 때의 환경광·반사 비율. 관 밖에서는 그대로다")]
        [SerializeField, Range(0f, 1f)] private float houseAmbientScale = 0.7f;
        [Tooltip("상영관 안에 있을 때 벽을 넘어 들어오는 빛(해, 옆 램프) 비율")]
        [SerializeField, Range(0f, 1f)] private float houseSpillScale;

        [Header("소등했을 때")]
        [SerializeField] private Color darkAmbient = new Color(0.035f, 0.04f, 0.06f);
        [SerializeField, Range(0f, 1f)] private float darkReflection = 0.03f;
        [Tooltip("벽등에 남기는 희미한 발광색")]
        [SerializeField, ColorUsage(false, true)] private Color wallLampEmission = new Color(0.07f, 0.05f, 0.04f);
        [Tooltip("스크린에서 객석으로 비치는 빛의 세기")]
        [SerializeField, Min(0f)] private float screenLightIntensity = 9f;

        public float DimSeconds => dimSeconds;
        public float AdaptSeconds => adaptSeconds;
        public float DoorLightNear => doorLightNear;
        public float DoorLightFar => doorLightFar;
        public float HouseLampScale => houseLampScale;
        public float HouseAmbientScale => houseAmbientScale;
        public float HouseSpillScale => houseSpillScale;
        public Color DarkAmbient => darkAmbient;
        public float DarkReflection => darkReflection;
        public Color WallLampEmission => wallLampEmission;
        public float ScreenLightIntensity => screenLightIntensity;
    }
}
