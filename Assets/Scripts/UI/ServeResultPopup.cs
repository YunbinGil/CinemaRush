using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 손님 머리 위에 수령 결과를 띄운다(월드 캔버스). 아래에서 떠올랐다가 사라지며 카메라를 마주 본다.
    /// 오브젝트·스타일은 프리팹에 두고 여기서는 내용과 표시만 바꾼다.
    /// </summary>
    public class ServeResultPopup : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform content;
        [SerializeField] private Image moneyIcon;
        [Tooltip("돈을 받았을 때만 보이는 ++ 묶음")]
        [SerializeField] private GameObject moneyMarks;
        [SerializeField] private Image[] moneyPluses;
        [Tooltip("평판 변화를 나타내는 ++ 또는 -- 아이콘")]
        [SerializeField] private Image[] starMarks;
        [SerializeField] private Sprite plus;
        [SerializeField] private Sprite minus;
        [Tooltip("돈을 못 받았을 때 돈 아이콘에 씌우는 흑백 머티리얼")]
        [SerializeField] private Material grayscale;
        [SerializeField] private Color gainColor = Color.green;
        [SerializeField] private Color lossColor = Color.red;

        [Header("애니메이션")]
        [SerializeField] private float duration = 1.8f;
        [SerializeField] private float fadeIn = 0.2f;
        [SerializeField] private float fadeOut = 0.5f;
        [Tooltip("떠오르는 높이(캔버스 단위)")]
        [SerializeField] private float rise = 70f;

        private Camera viewCamera;
        private float elapsed;

        public void Show(bool success)
        {
            moneyIcon.material = success ? null : grayscale;
            moneyMarks.SetActive(success);
            foreach (var mark in moneyPluses) mark.color = gainColor;
            foreach (var mark in starMarks)
            {
                mark.sprite = success ? plus : minus;
                mark.color = success ? gainColor : lossColor;
            }

            elapsed = 0f;
            gameObject.SetActive(true);
            Animate();
        }

        public void Hide() => gameObject.SetActive(false);

        private void LateUpdate()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Hide();
                return;
            }
            Animate();
        }

        private void Animate()
        {
            float left = 1f - Mathf.Clamp01(elapsed / duration);
            // 처음에 빠르게 올라가고 점점 느려진다.
            content.anchoredPosition = new Vector2(0f, rise * (1f - left * left));
            group.alpha = Mathf.Min(Mathf.Clamp01(elapsed / fadeIn), Mathf.Clamp01((duration - elapsed) / fadeOut));

            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null) transform.rotation = Quaternion.LookRotation(viewCamera.transform.forward);
        }
    }
}
