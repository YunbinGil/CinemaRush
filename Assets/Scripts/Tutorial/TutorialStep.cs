using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>단계가 시작될 때 어셔 튜토리얼이 할 일.</summary>
    public enum StepAction
    {
        None,
        OpenShow,
        StartScreening,
        RaiseFault,
        EndShow,
        AllowClockOut,
        AwaitRecheck,
        /// <summary>시계를 흘리고 정해진 수의 손님을 받는다(1일차 마무리).</summary>
        StartShift,
    }

    /// <summary>
    /// 튜토리얼 한 단계. 안내 문구의 {0}, {1}…에는 <see cref="values"/>가 가리키는 데이터 값이 들어가므로
    /// 밸런스를 바꿔도 문구를 고칠 필요가 없다.
    /// </summary>
    [CreateAssetMenu(fileName = "Step_", menuName = "CinemaRush/Tutorial/Step")]
    public class TutorialStep : ScriptableObject
    {
        public enum ValueKind
        {
            ItemName,
            ShelfLife,
            CookSeconds,
            BurnGraceSeconds,
            PopperCookSeconds,
            PopperBurnGraceSeconds,
            NormalTemperature,
            /// <summary>남은 손님 수. source는 비워 둔다.</summary>
            ShiftRemaining,
        }

        [Serializable]
        public struct TextValue
        {
            public ValueKind kind;
            [Tooltip("ItemData, CookRecipe, PopperSettings 중 kind에 맞는 것")]
            public ScriptableObject source;
        }

        [SerializeField] private string id;
        [SerializeField, TextArea(2, 5)] private string instruction;
        [SerializeField] private TextValue[] values = Array.Empty<TextValue>();
        [Tooltip("노란색으로 강조할 TutorialTarget id")]
        [SerializeField] private string[] highlights = Array.Empty<string>();
        [Tooltip("켜졌거나 예열 중인 기계는 강조하지 않는다(전원을 켜라는 단계)")]
        [SerializeField] private bool skipPoweredTargets;
        [SerializeField] private StepCondition condition;
        [Tooltip("이 단계가 시작될 때 튜토리얼 주문을 만든다")]
        [SerializeField] private bool createOrder;
        [Tooltip("조리가 끝난 팝퍼기의 전원을 끄지 못하게 한다(첫 팝콘을 태우는 구간)")]
        [SerializeField] private bool lockPopperSwitch;
        [Header("어셔 튜토리얼")]
        [SerializeField] private StepAction action;
        [Tooltip("진행 바에서 지금 칸. 1부터 센다. 0이면 진행 바를 숨기고, 칸 수보다 크면 모두 끝난 것으로 보인다")]
        [SerializeField] private int stage;
        [Tooltip("영업 준비 목록을 함께 띄운다(3일차)")]
        [SerializeField] private bool showPrepList;

        public string Id => id;
        public string[] Highlights => highlights;
        public bool SkipPoweredTargets => skipPoweredTargets;
        public StepCondition Condition => condition;
        public bool CreateOrder => createOrder;
        public bool LockPopperSwitch => lockPopperSwitch;
        public StepAction Action => action;
        public int Stage => stage;
        public bool ShowPrepList => showPrepList;

        /// <summary>데이터 값을 채운 안내 문구. 문장이 중간에서 끊기지 않게 문장마다 줄을 바꾼다.</summary>
        public string BuildInstruction(int shiftRemaining = 0)
        {
            string text = values.Length == 0 ? instruction : string.Format(instruction, ReadValues(shiftRemaining));
            return text.Replace(". ", ".\n").Replace("! ", "!\n").Replace("… ", "…\n");
        }

        private object[] ReadValues(int shiftRemaining)
        {
            var args = new object[values.Length];
            for (int i = 0; i < values.Length; i++) args[i] = values[i].kind == ValueKind.ShiftRemaining ? shiftRemaining.ToString() : Read(values[i]);
            return args;
        }

        private static string Read(TextValue value) => value.kind switch
        {
            ValueKind.ItemName => ((ItemData)value.source).DisplayName,
            ValueKind.ShelfLife => Duration(((ItemData)value.source).ShelfLifeSeconds),
            ValueKind.CookSeconds => Duration(((CookRecipe)value.source).CookSeconds),
            ValueKind.BurnGraceSeconds => Duration(((CookRecipe)value.source).BurnGraceSeconds),
            ValueKind.PopperCookSeconds => Duration(((PopperSettings)value.source).CookSeconds),
            ValueKind.PopperBurnGraceSeconds => Duration(((PopperSettings)value.source).BurnGraceSeconds),
            ValueKind.NormalTemperature => ((ScreeningCheckSettings)value.source).NormalTemperatureText,
            _ => string.Empty,
        };

        private static string Duration(float seconds)
        {
            int total = Mathf.CeilToInt(seconds);
            int minutes = total / 60;
            int rest = total % 60;
            if (minutes == 0) return $"{rest}초";
            return rest == 0 ? $"{minutes}분" : $"{minutes}분 {rest}초";
        }
    }
}
