using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using TMPro;
using UnityEngine;

namespace CinemaRush.Intro
{
    /// <summary>
    /// 점장이 주는 명찰. 손에 들고 [F]를 누르면 가슴에 달고 손에서 없어진다.
    /// 처음 받는 것은 "교육생"이 적혀 있고, 튜토리얼을 마치면 이름만 적힌 새 명찰을 받는다.
    /// </summary>
    public class NameTag : MonoBehaviour, IHeldUsedFirst, IHandOffset, IOwnIcon
    {
        /// <summary>이번 플레이에서 명찰을 달았는지.</summary>
        public static bool Worn { get; private set; }
        /// <summary>달고 있는 것이 교육생 명찰인지.</summary>
        public static bool WornTrainee { get; private set; }
        public static event System.Action WornChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Worn = false;
            WornChanged = null;
        }

        [Tooltip("윗줄에 \"교육생\"이 적힌 명찰인지")]
        [SerializeField] private bool trainee;
        [Tooltip("이름을 적는 글자")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private PlayerCharacterSet characters;
        [Tooltip("고른 캐릭터의 얼굴")]
        [SerializeField] private SpriteRenderer portrait;
        [Tooltip("얼굴을 정하기 전의 빈 그림")]
        [SerializeField] private GameObject silhouette;

        [Tooltip("이름이 손가락에 가리지 않게 손을 옮기는 값(손 위치 기준, m)")]
        [SerializeField] private Vector3 handOffset = new Vector3(0.035f, -0.025f, 0f);

        [Tooltip("캐릭터 순서대로 구운 슬롯 그림")]
        [SerializeField] private Sprite[] icons;

        /// <summary>장면을 다시 열어도 남는 값이라 불러올 때(세이브가 없어도) 덮어쓴다.</summary>
        public static void Restore(bool worn, bool wornTrainee)
        {
            Worn = worn;
            WornTrainee = wornTrainee;
            WornChanged?.Invoke();
        }

        public bool Trainee => trainee;
        public Sprite Icon => PlayerProfile.Exists && PlayerProfile.Character < icons.Length
            ? icons[PlayerProfile.Character] : null;
        public Vector3 HandOffset => handOffset;

        public InteractKey UseKey => InteractKey.F;

        private void OnEnable()
        {
            PlayerProfile.Changed += Write;
            Write();
        }

        private void OnDisable() => PlayerProfile.Changed -= Write;

        // 이름을 정하기 전에 생긴 명찰(디버그 스폰)은 프리팹의 글자와 빈 그림을 그대로 둔다.
        private void Write()
        {
            if (!PlayerProfile.Exists) return;
            nameText.text = PlayerProfile.Nickname;
            portrait.sprite = characters.At(PlayerProfile.Character).portrait;
            silhouette.SetActive(false);
        }

        public void Use(Transform view)
        {
            var hands = GetComponentInParent<PlayerHands>();
            if (hands == null) return;
            Worn = true;
            WornTrainee = trainee;
            hands.ConsumeMain();
            WornChanged?.Invoke();
        }
    }
}
