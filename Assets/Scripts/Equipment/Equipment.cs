using System;
using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>[F3] 현황판에서 설비가 놓이는 열.</summary>
    public enum BoardColumn
    {
        Left,
        Right,
    }

    /// <summary>
    /// 모든 설비(팝퍼기, 튀김기, 전자레인지 등)의 베이스. 상태·진행 게이지·남은 시간을 공통으로 노출해
    /// 설비별 타이머 링과 [F3] 통합 현황판이 설비 종류를 몰라도 읽을 수 있게 한다.
    /// 설비별 세부 단계는 파생 클래스가 따로 갖고, 여기에는 공통 상태와 표시용 값으로만 반영한다.
    /// </summary>
    public abstract class Equipment : MonoBehaviour
    {
        [SerializeField] private string displayName = "설비";
        [Tooltip("조준 타이머를 설비 중앙에서 띄울 거리(월드, m). 작은 설비는 키 안내와 겹치지 않게 위로 올린다")]
        [SerializeField] private Vector3 timerAnchorOffset;

        [Tooltip("[F3] 현황판의 같은 열 안에서 위에서부터 놓는 순서(작을수록 위). 같으면 씬의 x, z 위치 순")]
        [SerializeField] private int boardOrder;

        public Vector3 TimerAnchorOffset => timerAnchorOffset;
        public int BoardOrder => boardOrder;

        private static readonly List<Equipment> instances = new List<Equipment>();

        /// <summary>씬에서 활성화된 모든 설비. 현황판 등이 설비 종류를 몰라도 새 설비를 자동으로 잡도록 한다.</summary>
        public static IReadOnlyList<Equipment> Instances => instances;

        /// <summary>설비가 활성화될 때(씬 로드·새로 놓음).</summary>
        public static event Action<Equipment> Registered;

        /// <summary>설비가 비활성화·제거될 때.</summary>
        public static event Action<Equipment> Unregistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instances.Clear();
            Registered = null;
            Unregistered = null;
        }

        protected virtual void OnEnable()
        {
            if (instances.Contains(this)) return;
            instances.Add(this);
            Registered?.Invoke(this);
        }

        protected virtual void OnDisable()
        {
            if (instances.Remove(this)) Unregistered?.Invoke(this);
        }

        public string DisplayName => displayName;

        /// <summary>[F3] 현황판에 올릴지. 조리 설비가 아니면 false(조준 타이머는 그대로 나온다).</summary>
        public virtual bool ShowOnBoard => true;
        /// <summary>[F3] 현황판에서 놓일 열. 왼쪽은 팝퍼기, 음료 디스펜서, 추가 예정인 grill(오징어 굽기)이고, 나머지는 오른쪽이다.</summary>
        public virtual BoardColumn Column => BoardColumn.Right;
        /// <summary>타이머 링 가운데에 보여 줄 만들어지는 음식 그림. 탄 뒤에는 탄 그림. 음식이 없으면 null.</summary>
        public virtual Sprite ResultIcon => null;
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

        /// <summary>다음 날 준비 단계가 될 때 전날에 하던 것(내용물, 진행 중인 작업)을 없애고 처음 상태로 둔다.</summary>
        public virtual void ResetForNewDay() { }

        protected void SetState(EquipState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(this, next);
        }

        protected void NotifyDisplayChanged() => DisplayChanged?.Invoke(this);
    }
}
