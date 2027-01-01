using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Data
{
    /// <summary>상영 중 점검에서 살피는 것. 한 관에 여러 이상이 함께 있을 수 있어 묶어 쓴다.</summary>
    [Flags]
    public enum CheckKind
    {
        None = 0,
        Temperature = 1,
        Sound = 2,
        Screen = 4,
    }

    /// <summary>상영 중 점검(이상 확인과 무전 보고) 수치. 발생 확률과 평판 증감은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "ScreeningCheckSettings", menuName = "CinemaRush/Screening Check Settings")]
    public class ScreeningCheckSettings : ScriptableObject
    {
        [Serializable]
        public struct Item
        {
            public CheckKind kind;
            [Tooltip("안내 문구에 쓰는 이름. 예: 온도")]
            public string label;
        }

        [Header("보고 항목")]
        [Tooltip("점검표에 적는 순서. 확인하는 방법이 만들어진 종류만 넣는다")]
        [SerializeField] private Item[] items =
        {
            new Item { kind = CheckKind.Temperature, label = "온도" },
            new Item { kind = CheckKind.Screen, label = "화면" },
            new Item { kind = CheckKind.Sound, label = "소리" },
        };

        [Header("시각 (상영 시작 기준, 게임 분)")]
        [Tooltip("점검 요청 무전이 오는 때")]
        [SerializeField, Min(0f)] private float requestAfter = 10f;
        [Tooltip("이때까지 보고하지 않으면 방치로 남는다")]
        [SerializeField, Min(0f)] private float deadlineAfter = 50f;

        [Header("온도 (℃)")]
        [Tooltip("평소 상영관 온도의 최솟값과 최댓값")]
        [SerializeField] private Vector2 normalTemperature = new Vector2(22f, 25f);
        [Tooltip("너무 추울 때의 최솟값과 최댓값")]
        [SerializeField] private Vector2 coldTemperature = new Vector2(18f, 20f);
        [Tooltip("너무 더울 때의 최솟값과 최댓값")]
        [SerializeField] private Vector2 hotTemperature = new Vector2(26.5f, 27.5f);

        [Header("에어컨 온도조절기 (℃)")]
        [Tooltip("평소 설정 온도")]
        [SerializeField] private int defaultSetTemperature = 23;
        [Tooltip("▲▼로 고를 수 있는 최솟값과 최댓값")]
        [SerializeField] private Vector2Int setTemperatureRange = new Vector2Int(16, 30);

        [Tooltip("▲▼를 마지막으로 누른 뒤 관 온도에 반영하기까지의 시간(초)")]
        [SerializeField, Min(0.1f)] private float confirmSeconds = 1.5f;

        [Header("소리 이상")]
        [Tooltip("이상이 있는 관에서 반복해 나는 소리. 이 소리가 들리면 보고해야 한다")]
        [SerializeField] private AudioClip noiseClip;
        [SerializeField, Range(0f, 1f)] private float noiseVolume = 0.6f;

        [Header("온도계")]
        [Tooltip("레이저가 닿는 최대 거리(m)")]
        [SerializeField, Min(0.1f)] private float laserRange = 15f;
        [Tooltip("한 번 눌렀을 때 레이저가 보이는 시간(초)")]
        [SerializeField, Min(0.05f)] private float laserSeconds = 0.6f;
        [Tooltip("한 번 눌렀을 때 액정이 켜져 있는 시간(초). 지나면 숫자까지 꺼진다")]
        [SerializeField, Min(0f)] private float screenSeconds = 2.5f;

        public Item[] Items => items;
        public float RequestAfter => requestAfter;
        public float DeadlineAfter => Mathf.Max(requestAfter, deadlineAfter);
        public float LaserRange => laserRange;
        public float LaserSeconds => laserSeconds;
        public float ScreenSeconds => screenSeconds;

        public int DefaultSetTemperature => defaultSetTemperature;
        public int MinSetTemperature => setTemperatureRange.x;
        public int MaxSetTemperature => setTemperatureRange.y;
        public float ConfirmSeconds => confirmSeconds;
        public AudioClip NoiseClip => noiseClip;

        /// <summary>평소 온도 범위 안인지.</summary>
        public string NormalTemperatureText => $"{normalTemperature.x:0.#}~{normalTemperature.y:0.#}℃";

        public bool IsNormalTemperature(float temperature) =>
            temperature >= normalTemperature.x && temperature <= normalTemperature.y;
        public float NoiseVolume => noiseVolume;

        /// <summary>평소 온도 하나를 고른다. 화면에 보이는 자리까지만 남긴다.</summary>
        public float PickNormalTemperature() => Pick(normalTemperature);

        /// <summary>춥거나 더운 이상 온도 하나를 고른다.</summary>
        public float PickAbnormalTemperature() => Pick(Random.value < 0.5f ? coldTemperature : hotTemperature);

        private static float Pick(Vector2 range) => Mathf.Round(Random.Range(range.x, range.y) * 10f) / 10f;
    }
}
