using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 음료 디스펜서. 음료를 따르는 기능은 없다. 여러 대를 놓을 수 있고, 한 대라도 켜져 있으면 소다 주문을 처리할 수 있다.
    /// 모두 꺼진 채로 소다 주문이 들어오면 디스펜서마다 느낌표를 띄운다.
    /// 주문 처리(#12, #13)는 <see cref="CanFulfillSoda"/>가 false인 동안 소다가 포함된 주문을 완료하면 안 된다
    /// (주문은 받고, 소다컵을 올리거나 호출해도 주문이 빠지지 않는다).
    /// </summary>
    public class SodaTower : MonoBehaviour
    {
        [SerializeField] private MachineReadyState state;
        [Tooltip("머신 위에 띄울 느낌표")]
        [SerializeField] private Transform alert;

        private static readonly List<SodaTower> towers = new List<SodaTower>();
        private Camera viewCamera;

        /// <summary>처리 대기 중인 소다 주문 수.</summary>
        public static int PendingSodaOrders { get; private set; }

        public static bool CanFulfillSoda
        {
            get
            {
                foreach (var tower in towers)
                    if (tower.state.IsPoweredOn) return true;
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            towers.Clear();
            PendingSodaOrders = 0;
        }

        /// <summary>처리 대기 중인 소다 주문 수를 알려 준다.</summary>
        public static void SetPendingSodaOrders(int count)
        {
            PendingSodaOrders = Mathf.Max(0, count);
            RefreshAll();
        }

        private static void RefreshAll()
        {
            bool blocked = PendingSodaOrders > 0 && !CanFulfillSoda;
            foreach (var tower in towers) tower.alert.gameObject.SetActive(blocked);
        }

        private void OnEnable()
        {
            towers.Add(this);
            state.Changed += RefreshAll;
            RefreshAll();
        }

        private void OnDisable()
        {
            towers.Remove(this);
            state.Changed -= RefreshAll;
            RefreshAll();
        }

        private void LateUpdate()
        {
            if (!alert.gameObject.activeSelf) return;
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null) alert.rotation = Quaternion.LookRotation(viewCamera.transform.forward);
        }
    }
}
