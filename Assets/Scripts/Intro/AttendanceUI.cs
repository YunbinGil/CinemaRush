using System.Collections;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Kitchen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.Intro
{
    /// <summary>
    /// 출근 기계 화면. 대기 화면, 캐릭터 고르기, 닉네임 정하기를 바꿔 띄운다.
    /// 오브젝트·스타일은 씬에 두고 여기서는 내용과 표시 여부만 바꾼다.
    /// </summary>
    public class AttendanceUI : MonoBehaviour, ITextPreprocessor
    {
        [SerializeField] private PlayerCharacterSet characters;
        [SerializeField] private MonitorZoomView zoomView;

        [Header("공통")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text title;

        [Header("캐릭터 고르기")]
        [SerializeField] private GameObject selectPanel;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button chooseButton;

        [Header("닉네임")]
        [SerializeField] private GameObject namePanel;
        [SerializeField] private Button nameButton;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private Button confirmButton;

        [Header("대기")]
        [SerializeField] private GameObject idlePanel;
        [SerializeField] private TMP_Text idleText;

        [Tooltip("닉네임을 확정한 뒤 화면에서 물러나기까지(초)")]
        [SerializeField, Min(0f)] private float closeDelay = 1.4f;

        private int selected;
        // 출근을 확정한 날에는 화면을 다시 열었다 나가도 "출근 완료"가 남는다.
        private bool clockedIn;

        private void Awake()
        {
            previousButton.onClick.AddListener(() => Step(-1));
            nextButton.onClick.AddListener(() => Step(1));
            chooseButton.onClick.AddListener(Choose);
            nameButton.onClick.AddListener(Edit);
            confirmButton.onClick.AddListener(Confirm);
            nameInput.onSubmit.AddListener(_ => Confirm());
            nameInput.onValueChanged.AddListener(Preview);
            nameInput.characterLimit = characters.MaxNicknameLength;
            nameInput.textComponent.textPreprocessor = this;
        }

        // characterLimit은 확정된 글자만 막고, 조합 중인 글자는 입력창이 덧붙여 그린다.
        // 글자 수가 다 찼으면 확정된 글자만 보여 준다. 끝의 폭 없는 공백은 입력창이 커서 자리로 쓴다.
        string ITextPreprocessor.PreprocessText(string shown) =>
            nameInput.text.Length < characters.MaxNicknameLength ? shown : nameInput.text + "\u200B";

        private void Start()
        {
            if (PlayerProfile.Exists) Exclude(PlayerProfile.Character);
            ShowIdle();
        }

        // 고르다가 [Q]로 나가면 대기 화면으로 되돌린다.
        private void Update()
        {
            if (!idlePanel.activeSelf && !MonitorZoomView.IsOpen) ShowIdle();
        }

        // 글자 수가 다 찼는데 조합이 시작되면 취소한다. 숨기기만 하면 IME에 남은 글자가 지우기 키를 먼저 받는다.
        // 선택한 글자를 덮어쓰는 조합은 두어야 해서, 입력창이 선택 영역을 지운 뒤인 LateUpdate에서 본다.
        private void LateUpdate()
        {
            if (!nameInput.isFocused || nameInput.text.Length < characters.MaxNicknameLength) return;
            if (nameInput.selectionAnchorPosition != nameInput.selectionFocusPosition) return;
            if (Input.compositionString.Length > 0) ImeComposition.Cancel();
        }

        /// <summary>캐릭터 고르기부터 시작한다. 명찰을 받은 뒤에는 대기 화면만 보여 준다.</summary>
        public void Open()
        {
            if (PlayerProfile.Locked)
            {
                ShowIdle();
                return;
            }
            StopAllCoroutines();
            selected = PlayerProfile.Character;
            title.text = "얼굴을 인식합니다";
            Show(selectPanel);
            ShowPortrait(selected);
        }

        public void ShowIdle()
        {
            StopAllCoroutines();
            Show(idlePanel);
            bool exists = PlayerProfile.Exists;
            title.text = "출근 기록기";
            idleText.text = !exists ? "얼굴을 인식해 주세요"
                : clockedIn ? $"{PlayerProfile.Nickname} 님\n출근 완료!" : $"{PlayerProfile.Nickname} 님";
            portrait.enabled = exists;
            if (exists) ShowPortrait(PlayerProfile.Character);
        }

        public void ShowClockedIn()
        {
            clockedIn = true;
            ShowIdle();
        }

        /// <summary>새 영업일: 출근 전 화면으로 되돌린다.</summary>
        public void ResetDay()
        {
            clockedIn = false;
            ShowIdle();
        }

        /// <summary>디버그·건너뛰기용: 화면을 거치지 않고 처음 캐릭터와 기본 닉네임으로 정한다.</summary>
        public void UseDefaults()
        {
            if (PlayerProfile.Exists) return;
            Save(0, characters.DefaultNickname);
            ShowIdle();
        }

        private void Show(GameObject panel)
        {
            selectPanel.SetActive(panel == selectPanel);
            namePanel.SetActive(panel == namePanel);
            idlePanel.SetActive(panel == idlePanel);
        }

        private void ShowPortrait(int index)
        {
            portrait.enabled = true;
            portrait.sprite = characters.At(index).portrait;
        }

        private void Step(int direction)
        {
            int count = characters.Characters.Length;
            selected = (selected + direction + count) % count;
            ShowPortrait(selected);
        }

        private void Choose()
        {
            Show(namePanel);
            string current = PlayerProfile.Exists ? PlayerProfile.Nickname : characters.DefaultNickname;
            nameInput.SetTextWithoutNotify(current);
            nameInput.gameObject.SetActive(false);
            nameButton.gameObject.SetActive(true);
            confirmButton.gameObject.SetActive(true);
            title.text = "이름을 확인해 주세요";
            Preview(current);
        }

        private void Edit()
        {
            nameInput.gameObject.SetActive(true);
            nameButton.gameObject.SetActive(false);
            nameInput.ActivateInputField();
        }

        private void Preview(string value) =>
            nameText.text = $"<color=#FFD10D><u>{(string.IsNullOrWhiteSpace(value) ? "?" : value.Trim())}</u></color> 님 출근 완료!";

        private void Confirm()
        {
            if (!confirmButton.gameObject.activeSelf) return;

            // 한글 조합 중인 글자는 입력창을 놓아야 글자에 반영된다.
            nameInput.DeactivateInputField();
            string nickname = nameInput.text.Trim();
            if (nickname.Length == 0) return;
            if (nickname.Length > characters.MaxNicknameLength) nickname = nickname.Substring(0, characters.MaxNicknameLength);

            Save(selected, nickname);
            nameInput.gameObject.SetActive(false);
            nameButton.gameObject.SetActive(true);
            confirmButton.gameObject.SetActive(false);
            title.text = "등록했습니다";
            Preview(nickname);
            StartCoroutine(Leave());
        }

        private void Save(int index, string nickname)
        {
            PlayerProfile.Save(index, nickname);
            Exclude(index);
        }

        private void Exclude(int index)
        {
            var character = characters.At(index);
            CustomerAppearance.Exclude(character.look, character.mesh);
        }

        private IEnumerator Leave()
        {
            yield return new WaitForSeconds(closeDelay);
            zoomView.Close();
            ShowIdle();
        }
    }
}
