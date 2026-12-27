using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Data
{
    /// <summary>상영 중에 확인해 무전으로 보고하는 것.</summary>
    public enum CheckKind
    {
        Temperature,
        Sound,
        Screen,
    }

    /// <summary>상영 중 점검(온도 확인과 무전 보고) 수치. 평판 증감은 <see cref="BalanceTable"/>에 있다.</summary>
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

        [Header("점검 항목")]
        [Tooltip("상영마다 요청하는 점검. 확인하는 방법이 만들어진 종류만 넣는다")]
        [SerializeField] private Item[] items = { new Item { kind = CheckKind.Temperature, label = "온도" } };

        [Header("시각 (상영 시작 기준, 게임 분)")]
        [Tooltip("점검 요청 무전이 오는 때")]
        [SerializeField, Min(0f)] private float requestAfter = 10f;
        [Tooltip("이때까지 보고하지 않으면 방치로 남는다")]
        [SerializeField, Min(0f)] private float deadlineAfter = 30f;

        [Header("온도 (℃)")]
        [Tooltip("평소 상영관 온도의 최솟값과 최댓값")]
        [SerializeField] private Vector2 normalTemperature = new Vector2(22f, 24f);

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

        /// <summary>평소 온도 하나를 고른다. 화면에 보이는 자리까지만 남긴다.</summary>
        public float PickNormalTemperature() =>
            Mathf.Round(Random.Range(normalTemperature.x, normalTemperature.y) * 10f) / 10f;
    }
}
