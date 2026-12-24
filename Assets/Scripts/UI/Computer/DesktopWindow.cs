using System;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 컴퓨터 바탕화면의 창 하나. 열기·최소화·닫기와 맨 앞으로 가져오기를 맡는다.
    /// 창들은 같은 부모 아래에 두며, 마지막 형제가 가장 위에 그려진다.
    /// </summary>
    public class DesktopWindow : MonoBehaviour
    {
        [SerializeField] private Button minimizeButton;
        [SerializeField] private Button closeButton;

        private bool minimized;

        /// <summary>열기·최소화·닫기나 앞뒤 순서가 바뀌었을 때.</summary>
        public event Action Changed;

        /// <summary>닫지 않은 창. 최소화한 창도 열려 있다.</summary>
        public bool IsOpen => minimized || gameObject.activeSelf;

        /// <summary>보이는 창 중에서 맨 앞인지.</summary>
        public bool IsFront
        {
            get
            {
                if (!gameObject.activeSelf) return false;
                Transform parent = transform.parent;
                for (int i = parent.childCount - 1; i > transform.GetSiblingIndex(); i--)
                    if (parent.GetChild(i).gameObject.activeSelf) return false;
                return true;
            }
        }

        private void Awake()
        {
            minimizeButton.onClick.AddListener(Minimize);
            closeButton.onClick.AddListener(Close);
        }

        /// <summary>열거나 되살려 맨 앞으로 가져온다.</summary>
        public void Show()
        {
            minimized = false;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Changed?.Invoke();
        }

        public void Minimize()
        {
            minimized = true;
            gameObject.SetActive(false);
            Changed?.Invoke();
        }

        public void Close()
        {
            minimized = false;
            gameObject.SetActive(false);
            Changed?.Invoke();
        }
    }
}
