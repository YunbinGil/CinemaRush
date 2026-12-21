using System;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 모든 설비(팝퍼기, 튀김기, 전자레인지 등)의 베이스. 상태·진행 게이지·남은 시간을 공통으로 노출해
    /// 설비별 타이머 링과 [F1] 통합 현황판이 설비 종류를 몰라도 읽을 수 있게 한다.
    /// 설비별 세부 단계는 파생 클래스가 따로 갖고, 여기에는 공통 상태와 표시용 값으로만 반영한다.
    /// </summary>
    public abstract class Equipment : MonoBehaviour
    {
        [SerializeField] private string displayName = "설비";

        public string DisplayName => displayName;
        public EquipState State { get; private set; } = EquipState.Idle;

        /// <summary>작동 중 진행률 0~1. 대기 중에는 0, 완료 후에는 1.</summary>
        public float Progress { get; protected set; }

        /// <summary>표시할 상태 문구(예: "조리 중", "탄 팝콘! 청소 필요").</summary>
        public virtual string StatusText => State.ToString();

        /// <summary>타이머 링이 채워진 비율 0~1. 시간 제한이 없는 단계에서는 0.</summary>
        public virtual float TimerFill => 0f;

        /// <summary>타이머 링 가운데에 표시할 남은 초. 시간이 없는 단계는 -1.</summary>
        public virtual int TimerSeconds => -1;

        /// <summary>true면 타이머를 경고색(빨강)으로 표시한다(예: 전원을 꺼야 하는 시간).</summary>
        public virtual bool TimerWarning => false;

        /// <summary>공통 상태가 바뀔 때 호출된다.</summary>
        public event Action<Equipment, EquipState> StateChanged;

        /// <summary>표시용 값(상태 문구·남은 초·경고)이 바뀔 때 호출된다. 초 단위로만 갱신된다.</summary>
        public event Action<Equipment> DisplayChanged;

        /// <summary>작업을 시작한다(조리 시작 스위치). 시작할 수 없는 상태면 false.</summary>
        public abstract bool StartWork();

        protected void SetState(EquipState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(this, next);
        }

        protected void NotifyDisplayChanged() => DisplayChanged?.Invoke(this);
    }
}
