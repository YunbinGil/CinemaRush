using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 타이틀 화면. 티켓이 메뉴이고, 이어하기와 새로 시작은 출근 카드 꽂이에서 슬롯을 고른다.
    /// 첫 실행에는 저장 방식을 알리는 메모를 먼저 띄운다.
    /// </summary>
    public class TitleUI : MonoBehaviour
    {
        private const string NoticeKey = "title.saveNoticeSeen";

        [SerializeField] private string gameScene = "Cinema_Main";
        [SerializeField] private SettingsMenuUI settingsMenu;

        [Header("티켓")]
        [SerializeField] private Button continueButton;
        [Tooltip("이어하기 티켓에 적는 마지막 슬롯의 일차")]
        [SerializeField] private TMP_Text continueInfo;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("출근 카드 꽂이")]
        [SerializeField] private GameObject rack;
        [SerializeField] private TMP_Text rackTitle;
        [SerializeField] private Button rackCloseButton;
        [SerializeField] private SaveCardUI[] cards;
        [SerializeField] private PlayerCharacterSet characters;
        [SerializeField, Min(0f)] private float introStagger = 0.06f;

        [Header("첫 실행 안내")]
        [SerializeField] private GameObject notice;
        [SerializeField] private Button noticeButton;

        private bool startingNew;
        private int armedSlot = -1;

        private void Awake()
        {
            continueButton.onClick.AddListener(() => OpenRack(false));
            newGameButton.onClick.AddListener(() => OpenRack(true));
            settingsButton.onClick.AddListener(settingsMenu.Open);
            quitButton.onClick.AddListener(Quit);
            rackCloseButton.onClick.AddListener(() => rack.SetActive(false));
            noticeButton.onClick.AddListener(CloseNotice);
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                cards[i].SaveButton.onClick.AddListener(() => StartNew(slot));
                cards[i].LoadButton.onClick.AddListener(() => Continue(slot));
            }
        }

        private void Start()
        {
            // 게임 장면에서 멈춘 채 넘어와도 메뉴가 움직이게 한다.
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            bool any = false;
            for (int i = 0; i < SaveSystem.SlotCount; i++) any |= SaveSystem.HasSave(i);
            continueButton.gameObject.SetActive(any);
            bool last = SaveSystem.TryRead(SaveSystem.ActiveSlot, out var data);
            continueInfo.text = last ? $"{data.day}일차" : string.Empty;

            rack.SetActive(false);
            notice.SetActive(PlayerPrefs.GetInt(NoticeKey, 0) == 0);
        }

        private void CloseNotice()
        {
            PlayerPrefs.SetInt(NoticeKey, 1);
            PlayerPrefs.Save();
            notice.SetActive(false);
        }

        private void OpenRack(bool newGame)
        {
            startingNew = newGame;
            armedSlot = -1;
            rackTitle.text = newGame ? "새 출근 카드" : "출근 카드";
            rack.SetActive(true);
            for (int i = 0; i < cards.Length; i++)
            {
                bool exists = SaveSystem.TryRead(i, out var data);
                cards[i].Show(data, characters, exists && i == SaveSystem.ActiveSlot, newGame);
                if (newGame) cards[i].LoadButton.gameObject.SetActive(false);
                cards[i].Disarm();
                cards[i].PlayIntro(i * introStagger);
            }
        }

        // 저장이 있는 슬롯은 두 번 눌러야 한다.
        private void StartNew(int slot)
        {
            if (!startingNew) return;
            if (SaveSystem.HasSave(slot) && armedSlot != slot)
            {
                if (armedSlot >= 0) cards[armedSlot].Disarm();
                armedSlot = slot;
                cards[slot].ArmSave();
                return;
            }
            SaveSystem.PrepareNewGame(slot);
            SceneManager.LoadScene(gameScene);
        }

        private void Continue(int slot)
        {
            // 읽을 수 없는 파일이면 화면을 그대로 둔다.
            if (!SaveSystem.TryRead(slot, out _)) return;
            SaveSystem.PrepareContinue(slot);
            SceneManager.LoadScene(gameScene);
        }

        private void Quit()
        {
            UserPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
