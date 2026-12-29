using CinemaRush.Intro;
using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 영업 준비 확인. 출근을 찍고 <see cref="MachineReadyState.RequiredToOpen"/>인 머신(주문 모니터, 관리 컴퓨터)을 켜야
    /// 영업을 시작할 수 있고, 다음 날 준비 단계가 되면 모든 머신의 전원을 끄고 설비를 비운다.
    /// </summary>
    public class PrepChecklist : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AttendanceMachine attendance;
        /// <summary>true면 필수 머신만이 아니라 모든 머신을 켜야 영업을 시작할 수 있다(튜토리얼).</summary>
        public bool RequireAll { get; set; }

        public bool NeedsClockIn => attendance != null && !attendance.ClockedIn;

        public bool CanOpen
        {
            get
            {
                if (NeedsClockIn) return false;
                foreach (var machine in MachineReadyState.Instances)
                    if ((RequireAll || machine.RequiredToOpen) && !machine.IsPoweredOn) return false;
                return true;
            }
        }

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            foreach (var machine in MachineReadyState.Instances) machine.PowerOff();
            foreach (var equipment in Equipment.Instances) equipment.ResetForNewDay();
        }
    }
}
