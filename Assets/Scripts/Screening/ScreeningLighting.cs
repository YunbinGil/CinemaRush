using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영관 조명 적용. 관 안 램프는 평소에도 낮춰 켜고, 그 관의 상영 상태를 따라 끈다.
    /// 환경광, 방향광, 벽을 넘어 들어오는 옆 램프(다른 관 램프 포함)는 건물 전체에 영향을 주므로,
    /// 보는 위치가 관 안일 때만 낮춘다(상영 중이면 소등 수준까지). 램프 세기를 바꾸는 곳은 여기 하나다.
    /// </summary>
    public class ScreeningLighting : MonoBehaviour
    {
        [SerializeField] private ScreeningSettings settings;
        [Tooltip("플레이어 카메라")]
        [SerializeField] private Transform viewer;
        [SerializeField] private ScreenRoom[] rooms;
        [Tooltip("관 밖에 있지만 빛이 관 안까지 닿는 조명(방향광, 그림자 없는 옆 램프)")]
        [SerializeField] private Light[] spillLights;

        // 원래 세기는 ManagedLights() 순서. 배열이라 플레이 중 다시 컴파일해도 남는다
        private float[] fullIntensity;
        private Color fullAmbient;
        private float fullReflection;
        private float indoor;
        private float adaptation;
        private float appliedIndoor;
        private float appliedAdaptation;
        private float[] appliedDims;

        private bool Captured => fullIntensity != null && fullIntensity.Length > 0;

        private void Awake() => Capture();

        private void OnEnable() => Apply(indoor, adaptation);

        private void OnDisable()
        {
            if (!Captured) return;
            int index = 0;
            foreach (var lamp in ManagedLights())
            {
                if (lamp != null) lamp.intensity = fullIntensity[index];
                index++;
            }
            RenderSettings.ambientLight = fullAmbient;
            RenderSettings.reflectionIntensity = fullReflection;
            indoor = adaptation = 0f;
        }

        private void LateUpdate()
        {
            float indoorTarget = 0f;
            float darkTarget = 0f;
            bool roomChanged = false;
            for (int i = 0; i < rooms.Length; i++)
            {
                indoorTarget = Mathf.Max(indoorTarget, rooms[i].IndoorAt(viewer.position));
                darkTarget = Mathf.Max(darkTarget, rooms[i].DarknessAt(viewer.position));
                roomChanged |= rooms[i].Dim != appliedDims[i];
            }

            float step = Time.deltaTime / settings.AdaptSeconds;
            indoor = Mathf.MoveTowards(indoor, indoorTarget, step);
            adaptation = Mathf.MoveTowards(adaptation, darkTarget, step);
            if (roomChanged || indoor != appliedIndoor || adaptation != appliedAdaptation) Apply(indoor, adaptation);
        }

        /// <summary>
        /// 각 관의 소등 정도와, 보는 위치가 관 안인 정도·눈의 적응 정도(0~1)를 조명에 바로 반영한다.
        /// </summary>
        public void Apply(float indoorAmount, float eyeAdaptation)
        {
            if (!Captured) Capture();
            appliedIndoor = indoorAmount;
            appliedAdaptation = eyeAdaptation;

            int index = 0;
            for (int i = 0; i < rooms.Length; i++)
            {
                appliedDims[i] = rooms[i].Dim;
                float level = settings.HouseLampScale * (1f - Mathf.Max(rooms[i].Dim, eyeAdaptation));
                foreach (var lamp in rooms[i].HouseLights)
                    lamp.intensity = fullIntensity[index++] * level;
            }

            float spill = Mathf.Lerp(1f, settings.HouseSpillScale, indoorAmount) * (1f - eyeAdaptation);
            foreach (var lamp in spillLights)
                lamp.intensity = fullIntensity[index++] * spill;

            float house = Mathf.Lerp(1f, settings.HouseAmbientScale, indoorAmount);
            RenderSettings.ambientLight = Color.Lerp(fullAmbient * house, settings.DarkAmbient, eyeAdaptation);
            RenderSettings.reflectionIntensity = Mathf.Lerp(fullReflection * house, settings.DarkReflection, eyeAdaptation);
        }

        private IEnumerable<Light> ManagedLights()
        {
            foreach (var room in rooms)
                foreach (var lamp in room.HouseLights)
                    yield return lamp;
            foreach (var lamp in spillLights)
                yield return lamp;
        }

        private void Capture()
        {
            var full = new List<float>();
            foreach (var lamp in ManagedLights())
                full.Add(lamp.intensity);
            fullIntensity = full.ToArray();

            fullAmbient = RenderSettings.ambientLight;
            fullReflection = RenderSettings.reflectionIntensity;
            appliedDims = new float[rooms.Length];
        }
    }
}
