using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영관 하나. 상영을 켜면 관 안 조명을 서서히 끄고 스크린을 밝힌다.
    /// 램프 세기와 환경광은 <see cref="ScreeningLighting"/>이 적용하고, 여기서는 상태와 발광 재질, 스크린을 맡는다.
    /// 상영을 켜고 끄는 것은 <see cref="ScreeningManager"/>다.
    /// </summary>
    public class ScreenRoom : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private ScreeningSettings settings;

        [Tooltip("관 안쪽 범위(월드 좌표). 보는 위치가 안에 있는지 판단한다")]
        [SerializeField] private Bounds interior;
        [Tooltip("입구 가운데 바닥. 로컬 X가 입구 폭 방향, Z가 드나드는 방향")]
        [SerializeField] private Transform doorway;
        [SerializeField, Min(0f)] private float doorwayWidth = 2.5f;

        [Header("상영 중 끄는 것")]
        [SerializeField] private Light[] houseLights;
        [Tooltip("램프 모형. 발광을 끈다")]
        [SerializeField] private Renderer[] houseFixtures;
        [Tooltip("벽등 모형. 희미하게만 남긴다")]
        [SerializeField] private Renderer[] wallLamps;

        [SerializeField] private TheaterSeats seats;

        [Header("스크린")]
        [SerializeField] private Renderer screen;
        [SerializeField] private Material projectionMaterial;
        [SerializeField] private Light screenLight;
        [Tooltip("영사기가 고장 났을 때의 화면")]
        [SerializeField] private Material faultMaterial;
        [Tooltip("고장 났을 때 스크린에서 객석으로 비치는 빛의 색")]
        [SerializeField] private Color faultLightColor = new Color(0.2f, 1f, 0.3f);

        private Material idleMaterial;
        private Color normalLightColor;
        private MaterialPropertyBlock block;
        private Vector3 screenRest;
        private float noiseVolume;

        [Tooltip("소리 이상이 났을 때 울리는 음원")]
        [SerializeField] private AudioSource noise;

        public bool IsScreening { get; private set; }
        /// <summary>영사기가 고장 나 녹색 화면이 나오는 중인지. <see cref="IncidentManager"/>가 바꾼다.</summary>
        public bool IsFaulted { get; private set; }
        /// <summary>점검 이상으로 화면이 흔들리는 중인지.</summary>
        public bool IsShaking { get; private set; }
        /// <summary>0이면 불이 켜진 상태, 1이면 소등.</summary>
        public float Dim { get; private set; }
        public Light[] HouseLights => houseLights;
        public TheaterSeats Seats => seats;
        /// <summary>관 안 온도(℃). 온도계가 이 값을 읽는다. 냉난방 이상처럼 온도를 바꾸는 기능은 여기에 쓴다.</summary>
        public float Temperature { get; set; }

        private void Awake()
        {
            idleMaterial = screen.sharedMaterial;
            normalLightColor = screenLight.color;
            screenLight.enabled = false;
            screenRest = screen.transform.localPosition;
        }

        public void SetShaking(bool shaking)
        {
            if (IsShaking == shaking) return;
            IsShaking = shaking;
            if (shaking) return;

            screen.transform.localPosition = screenRest;
            screen.SetPropertyBlock(null);
            screenLight.intensity = settings.ScreenLightIntensity * Dim;
        }

        /// <summary>반복해 낼 이상한 소리를 정한다. null이면 멎는다.</summary>
        public void SetNoise(AudioClip clip, float volume)
        {
            noiseVolume = volume;
            noise.Stop();
            noise.clip = clip;
            noise.volume = 0f;
            if (clip != null) noise.Play();
        }

        /// <summary>듣는 위치에 맞춰 소리 크기를 바꾼다. 벽 너머에서는 들리지 않는다.</summary>
        public void UpdateNoise(Vector3 listener)
        {
            if (noise.clip != null) noise.volume = noiseVolume * IndoorAt(listener);
        }

        public void SetScreening(bool on) => IsScreening = on;

        public void SetFaulted(bool faulted)
        {
            if (IsFaulted == faulted) return;
            IsFaulted = faulted;
            screenLight.color = faulted ? faultLightColor : normalLightColor;
            ApplyDim(Dim);
        }

        private void Update()
        {
            float target = IsScreening ? 1f : 0f;
            if (Dim != target) ApplyDim(Mathf.MoveTowards(Dim, target, Time.deltaTime / settings.DimSeconds));
            if (IsShaking && Dim > 0f) Shake();
        }

        // 스크린을 상하좌우로 떨고 밝기를 들쭉날쭉하게 한다.
        private void Shake()
        {
            float time = Time.time * settings.ShakeRate;
            var offset = new Vector3(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(0f, time) - 0.5f, 0f);
            screen.transform.position = screen.transform.parent.TransformPoint(screenRest)
                + ScreenPlane(offset) * (settings.ShakeDistance * 2f);

            float brightness = 1f - settings.ShakeFlicker * Mathf.PerlinNoise(time * 0.7f, 7f);
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(BaseColor, screen.sharedMaterial.GetColor(BaseColor) * brightness);
            screen.SetPropertyBlock(block);
            screenLight.intensity = settings.ScreenLightIntensity * Dim * brightness;
        }

        // 스크린 면을 따라 움직이게 가장 얇은 축(앞뒤)을 뺀다.
        private Vector3 ScreenPlane(Vector3 offset)
        {
            Vector3 size = screen.bounds.size;
            return size.x < size.z ? new Vector3(0f, offset.y, offset.x) : new Vector3(offset.x, offset.y, 0f);
        }

        /// <summary>발광 재질과 스크린을 주어진 소등 정도로 바로 맞춘다.</summary>
        public void ApplyDim(float dim)
        {
            Dim = Mathf.Clamp01(dim);
            foreach (var fixture in houseFixtures) SetEmission(fixture, Color.black);
            foreach (var lamp in wallLamps) SetEmission(lamp, settings.WallLampEmission);

            if (idleMaterial == null) idleMaterial = screen.sharedMaterial;
            screen.sharedMaterial = Dim <= 0f ? idleMaterial : IsFaulted ? faultMaterial : projectionMaterial;
            screenLight.enabled = Dim > 0f;
            screenLight.intensity = settings.ScreenLightIntensity * Dim;
        }

        public bool Contains(Vector3 position) => interior.Contains(position);

        /// <summary>
        /// 이 위치가 관 안인 정도(0~1). 관 밖이면 0이고,
        /// 입구 가까이는 열린 문으로 바깥 빛이 들어오므로 낮다.
        /// </summary>
        public float IndoorAt(Vector3 position)
        {
            if (!interior.Contains(position)) return 0f;

            Vector3 local = doorway.InverseTransformPoint(position);
            float beside = Mathf.Max(0f, Mathf.Abs(local.x) - doorwayWidth * 0.5f);
            float distance = new Vector2(beside, local.z).magnitude;
            return Mathf.InverseLerp(settings.DoorLightNear, settings.DoorLightFar, distance);
        }

        /// <summary>이 위치에서 눈에 느껴지는 어두운 정도. 상영 중인 관 안일수록 1에 가깝다.</summary>
        public float DarknessAt(Vector3 position) => Dim <= 0f ? 0f : Dim * IndoorAt(position);

        private void SetEmission(Renderer target, Color dark)
        {
            if (Dim <= 0f)
            {
                target.SetPropertyBlock(null);
                return;
            }

            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(EmissionColor, Color.Lerp(target.sharedMaterial.GetColor(EmissionColor), dark, Dim));
            target.SetPropertyBlock(block);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(interior.center, interior.size);
        }
    }
}
