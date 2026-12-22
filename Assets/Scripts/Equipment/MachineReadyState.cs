using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 머신의 전원·예열 상태. 준비 단계에서 켜면 바로 준비되고,
    /// 준비하지 않은 머신은 영업 중 처음 쓸 때 예열한 뒤 사용할 수 있다.
    /// </summary>
    public class MachineReadyState : MonoBehaviour
    {
        [SerializeField] private PrepSettings settings;
        [Tooltip("준비 단계에서 켜도 예열을 거친다(튀김기: 기름이 차오른다)")]
        [SerializeField] private bool alwaysWarmUp;
        [Tooltip("예열 중에 현황판과 로딩 링에 띄울 말")]
        [SerializeField] private string warmupLabel = "예열 중";

        private static readonly List<MachineReadyState> instances = new List<MachineReadyState>();

        [Tooltip("켜지 않으면 영업을 시작할 수 없는 필수 머신")]
        [SerializeField] private bool requiredToOpen;

        private float remaining;

        /// <summary>씬에서 활성화된 모든 머신. 머신을 더 놓아도 따로 연결하지 않는다.</summary>
        public static IReadOnlyList<MachineReadyState> Instances => instances;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instances.Clear();

        /// <summary>예열 진행률 0~1.</summary>
        public float WarmupProgress => IsWarmingUp ? 1f - Mathf.Clamp01(remaining / settings.WarmupSeconds) : IsPoweredOn ? 1f : 0f;
        /// <summary>예열이 끝날 때까지 남은 초.</summary>
        public float WarmupRemaining => IsWarmingUp ? Mathf.Max(0f, remaining) : 0f;

        private void OnEnable() => instances.Add(this);

        private void OnDisable() => instances.Remove(this);

        public PrepSettings Settings => settings;
        public string WarmupLabel => warmupLabel;
        public bool RequiredToOpen => requiredToOpen;
        public bool IsPoweredOn { get; private set; }
        public bool IsWarmingUp { get; private set; }

        /// <summary>전원·예열 상태가 바뀔 때.</summary>
        public event Action Changed;

        /// <summary>전원 버튼. 영업 중이거나 <c>alwaysWarmUp</c>이면 예열을 거치고, 아니면 바로 켜진다.</summary>
        public void Press()
        {
            var game = GameManager.Instance;
            if (alwaysWarmUp || (game != null && game.State == DayState.Open)) PlayWarmup();
            else PowerOn();
        }

        /// <summary>머신을 쓰기 직전에 호출한다. 꺼져 있으면 예열을 시작하고 false.</summary>
        public bool TryUse()
        {
            if (IsPoweredOn) return true;
            PlayWarmup();
            return false;
        }

        public void PlayWarmup()
        {
            if (IsPoweredOn || IsWarmingUp) return;
            IsWarmingUp = true;
            remaining = settings.WarmupSeconds;
            Changed?.Invoke();
        }

        public void PowerOn() => Set(true);

        public void PowerOff() => Set(false);

        private void Set(bool on)
        {
            if (IsPoweredOn == on && !IsWarmingUp) return;
            IsPoweredOn = on;
            IsWarmingUp = false;
            Changed?.Invoke();
        }

        private void Update()
        {
            if (!IsWarmingUp) return;
            remaining -= Time.deltaTime;
            if (remaining <= 0f) PowerOn();
        }
    }
}
