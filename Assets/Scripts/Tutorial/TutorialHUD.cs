using TMPro;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>튜토리얼 안내 패널. 모양은 씬에 두고 여기서는 문구와 표시 여부만 바꾼다.</summary>
    public class TutorialHUD : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text label;

        private void Awake() => panel.SetActive(false);

        /// <summary>문구를 띄운다. 비어 있으면 패널을 숨긴다.</summary>
        public void Show(string message)
        {
            label.text = message;
            panel.SetActive(!string.IsNullOrEmpty(message));
        }
    }
}
