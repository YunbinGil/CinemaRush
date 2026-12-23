using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>"&lt; 값 &gt;" 꼴의 선택기. 양 끝에서 반대쪽으로 넘어간다.</summary>
    public class OptionSelector : MonoBehaviour
    {
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text valueText;

        private string[] labels = Array.Empty<string>();
        private int index;

        /// <summary>사용자가 버튼으로 바꿨을 때의 새 번호.</summary>
        public event Action<int> Changed;

        private void Awake()
        {
            previousButton.onClick.AddListener(() => Step(-1));
            nextButton.onClick.AddListener(() => Step(1));
        }

        public void SetOptions(string[] options, int selected)
        {
            labels = options;
            Show(selected);
        }

        /// <summary>알림 없이 표시만 바꾼다.</summary>
        public void Show(int selected)
        {
            if (labels.Length == 0) return;
            index = Mathf.Clamp(selected, 0, labels.Length - 1);
            valueText.text = labels[index];
        }

        public void SetInteractable(bool interactable)
        {
            previousButton.interactable = interactable;
            nextButton.interactable = interactable;
            valueText.alpha = interactable ? 1f : 0.4f;
        }

        private void Step(int step)
        {
            if (labels.Length == 0) return;
            Show((index + step + labels.Length) % labels.Length);
            Changed?.Invoke(index);
        }
    }
}
