using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>구매 화면의 카드 한 장. 모양은 씬에 두고 여기서는 내용만 바꾼다.</summary>
    public class ShopCard : MonoBehaviour
    {
        [SerializeField] private Image picture;
        [Tooltip("영화 포스터처럼 그림 대신 색과 제목을 보일 때")]
        [SerializeField] private Image poster;
        [SerializeField] private TMP_Text posterTitle;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text detail;
        [SerializeField] private TMP_Text price;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text buttonLabel;

        public event Action<ShopCard> Clicked;

        private void Awake() => button.onClick.AddListener(() => Clicked?.Invoke(this));

        public void Show(string name, string description, string cost, string label, bool canClick, Sprite sprite, Color? posterColor)
        {
            gameObject.SetActive(true);
            title.text = name;
            detail.text = description;
            price.text = cost;
            buttonLabel.text = label;
            button.interactable = canClick;
            // 업그레이드 줄에는 그림도 포스터도 없다.
            if (picture != null)
            {
                picture.enabled = sprite != null;
                picture.sprite = sprite;
            }
            if (poster == null) return;
            poster.gameObject.SetActive(posterColor.HasValue);
            if (!posterColor.HasValue) return;
            poster.color = posterColor.Value;
            posterTitle.text = name;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
