using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 손님 머리 위의 말풍선(월드 캔버스). 찾는 물건의 그림과 남은 인내심을 보여 주며 카메라를 마주 본다.
    /// 오브젝트·스타일은 프리팹에 두고 여기서는 내용과 표시만 바꾼다.
    /// </summary>
    public class RequestBubble : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private GaugeBar gauge;

        private Camera viewCamera;

        public void Show(Sprite sprite)
        {
            icon.sprite = sprite;
            gauge.Show(1f);
            gameObject.SetActive(true);
        }

        /// <param name="ratio">남은 비율(0~1).</param>
        public void SetPatience(float ratio) => gauge.Show(ratio);

        public void Hide() => gameObject.SetActive(false);

        private void LateUpdate()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null) transform.rotation = Quaternion.LookRotation(viewCamera.transform.forward);
        }
    }
}
