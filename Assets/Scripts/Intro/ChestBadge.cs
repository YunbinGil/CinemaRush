using CinemaRush.Core;
using TMPro;
using UnityEngine;

namespace CinemaRush.Intro
{
    /// <summary>명찰을 달면 가슴에 걸리는 간소화한 명찰. 플레이어에 붙이고, 모형은 가슴 뼈 아래에 꺼 둔다.</summary>
    public class ChestBadge : MonoBehaviour
    {
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text nameText;
        [Tooltip("\"교육생\" 글자. 정식 명찰에서는 숨긴다")]
        [SerializeField] private GameObject traineeLine;
        [Tooltip("교육생은 은색, 정식은 금색으로 바꿀 테두리")]
        [SerializeField] private Renderer rim;
        [SerializeField] private Material traineeMetal;
        [SerializeField] private Material staffMetal;
        [Tooltip("캐릭터 순서대로 잰 왼쪽 가슴 자리(가슴 뼈 기준). 몸마다 두께가 다르다")]
        [SerializeField] private Vector3[] spots;

        private void OnEnable()
        {
            NameTag.WornChanged += Show;
            PlayerProfile.Changed += Show;
            Show();
        }

        private void OnDisable()
        {
            NameTag.WornChanged -= Show;
            PlayerProfile.Changed -= Show;
        }

        private void Show()
        {
            badge.SetActive(NameTag.Worn);
            if (!NameTag.Worn) return;

            if (PlayerProfile.Exists)
            {
                nameText.text = PlayerProfile.Nickname;
                if (PlayerProfile.Character < spots.Length) badge.transform.localPosition = spots[PlayerProfile.Character];
            }
            traineeLine.SetActive(NameTag.WornTrainee);
            rim.sharedMaterial = NameTag.WornTrainee ? traineeMetal : staffMetal;
        }
    }
}
