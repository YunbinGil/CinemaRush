using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 조리 설비가 아닌 머신(음료 디스펜서)을 예열하는 동안에만 [F3] 현황판 왼쪽 열에 올린다.
    /// 예열이 시작되면 스스로 켜져 설비 목록에 등록되고, 끝나면 빠진다.
    /// </summary>
    public class WarmupBoardEntry : Equipment
    {
        [SerializeField] private MachineReadyState state;

        public override bool StartWork() => false;
        public override BoardColumn Column => BoardColumn.Left;

        private void Awake()
        {
            state.Changed += Sync;
            enabled = state.IsWarmingUp;
        }

        private void OnDestroy() => state.Changed -= Sync;

        private void Sync() => enabled = state.IsWarmingUp;
    }
}
