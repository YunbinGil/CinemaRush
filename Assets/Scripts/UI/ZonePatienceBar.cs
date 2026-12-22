using CinemaRush.Kitchen;
using CinemaRush.Orders;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 픽업존 위의 인내심 막대(월드 캔버스). 빌지가 놓여 있고 아직 호출하지 않은 동안에만 보이며 카메라를 마주 본다.
    /// 오브젝트·스타일은 픽업존 프리팹에 두고 여기서는 값만 갱신한다.
    /// </summary>
    public class ZonePatienceBar : MonoBehaviour
    {
        [SerializeField] private PickupZone zone;
        [SerializeField] private GameObject content;
        [SerializeField] private GaugeBar gauge;

        private Camera viewCamera;

        private void LateUpdate()
        {
            Order order = zone.Order;
            bool visible = order != null && order.State != OrderState.Called;
            if (content.activeSelf != visible) content.SetActive(visible);
            if (!visible) return;

            gauge.Show(order.Remaining / order.Patience);
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null) content.transform.rotation = Quaternion.LookRotation(viewCamera.transform.forward);
        }
    }
}
