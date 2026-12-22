using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 영업 준비 확인. <see cref="MachineReadyState.RequiredToOpen"/>인 머신(주문 모니터)이 켜져야 영업을 시작할 수 있고,
    /// 다음 날 준비 단계가 되면 모든 머신의 전원을 끈다.
    /// </summary>
    public class PrepChecklist : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        public bool CanOpen
        {
            get
            {
                foreach (var machine in MachineReadyState.Instances)
                    if (machine.RequiredToOpen && !machine.IsPoweredOn) return false;
                return true;
            }
        }

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            foreach (var machine in MachineReadyState.Instances) machine.PowerOff();
        }
    }
}
