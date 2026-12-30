using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// [Esc]로 여닫는 설정 창. 열려 있는 동안 게임 시간을 멈추고 플레이어 조작을 끈 뒤 커서를 푼다.
    /// 닫으면 열기 전 상태(모니터 확대, 미니게임 중 포함)로 되돌린다.
    /// 오브젝트·레이아웃은 씬에 두고 여기서는 값과 표시 여부만 바꾼다.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        [Tooltip("열고 닫을 루트. 이 컴포넌트가 붙은 오브젝트의 자식이어야 닫혀도 [Esc]가 동작한다")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Slider sensitivitySlider;
        [Tooltip("기본 감도를 1로 본 배율을 보여 준다")]
        [SerializeField] private TMP_Text sensitivityText;
        [SerializeField] private PlayerSettings playerSettings;
        [SerializeField] private OptionSelector invertYSelector;

        [Header("소리")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeText;

        [Header("화면")]
        [SerializeField] private OptionSelector screenModeSelector;
        [SerializeField] private OptionSelector resolutionSelector;
        [SerializeField] private OptionSelector vSyncSelector;
        [SerializeField] private OptionSelector frameLimitSelector;
        [Tooltip("프레임 제한 선택지. -1은 무제한")]
        [SerializeField] private int[] frameLimits = { 30, 60, 120, 144, -1 };

        [Header("하단 버튼")]
        [SerializeField] private Button resetButton;
        [Tooltip("실수로 끄지 않게 두 번 눌러야 종료한다")]
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text quitText;

        [Header("세이브 (타이틀처럼 없는 화면에서는 비워 둔다)")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private SaveSystem saveSystem;
        [Tooltip("마지막 저장 시점으로 되돌린다. 두 번 눌러야 한다")]
        [SerializeField] private Button restartButton;
        [SerializeField] private TMP_Text restartText;
        [SerializeField] private Button slotsButton;
        [Tooltip("저장 슬롯 화면(출근 카드 꽂이). 설정 창의 자식")]
        [SerializeField] private GameObject slotsScreen;
        [Tooltip("마감 화면이 아닐 때 끄려 하면 띄우는 안내창. 설정 창의 자식이며 다른 버튼을 가린다")]
        [SerializeField] private GameObject quitNotice;
        [SerializeField] private Button quitConfirmButton;
        [SerializeField] private Button quitCancelButton;

        private static readonly string[] OnOff = { "끄기", "켜기" };
        private static readonly string[] ScreenModes = { "전체 화면", "창 모드" };

        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        private string quitLabel;
        private bool quitArmed;
        private bool quitConfirmed;
        private string restartLabel;
        private bool restartArmed;
        // Screen 값은 다음 프레임에야 바뀌므로 고른 값을 따로 둔다.
        private int screenMode;
        private int resolutionIndex;

        [Header("열려 있는 동안 멈출 플레이어 조작 (타이틀처럼 없는 화면에서는 비워 둔다)")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;

        private float previousTimeScale;
        private bool controllerWasEnabled;
        private bool interactorWasEnabled;
        private CursorLockMode previousLockState;
        private bool previousCursorVisible;

        /// <summary>저장 슬롯 화면만 열었는지(마감 화면의 저장 버튼). 그 화면을 닫으면 설정 창도 닫는다.</summary>
        public bool SlotsOnly { get; private set; }

        /// <summary>설정 창을 거치지 않고 저장 슬롯 화면을 연다.</summary>
        public void OpenSlots()
        {
            Open();
            SlotsOnly = true;
            slotsScreen.SetActive(true);
        }

        /// <summary>설정 창이 열려 있는지. 직접 키를 읽는 화면은 이 동안 입력을 받지 않는다.</summary>
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        private void Awake()
        {
            sensitivitySlider.minValue = playerSettings.MinLookSensitivity;
            sensitivitySlider.maxValue = playerSettings.MaxLookSensitivity;
            sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
            volumeSlider.onValueChanged.AddListener(ApplyVolume);

            invertYSelector.SetOptions(OnOff, 0);
            vSyncSelector.SetOptions(OnOff, 0);
            var frameLabels = new string[frameLimits.Length];
            for (int i = 0; i < frameLimits.Length; i++)
                frameLabels[i] = frameLimits[i] < 0 ? "무제한" : $"{frameLimits[i]} FPS";
            frameLimitSelector.SetOptions(frameLabels, 0);
            SetUpScreen();

            invertYSelector.Changed += i => UserPrefs.InvertY = i == 1;
            vSyncSelector.Changed += i =>
            {
                UserPrefs.VSync = i == 1;
                frameLimitSelector.SetInteractable(i == 0);
            };
            frameLimitSelector.Changed += i => UserPrefs.FrameLimit = frameLimits[i];
            screenModeSelector.Changed += i => { screenMode = i; ApplyScreen(); };
            resolutionSelector.Changed += i => { resolutionIndex = i; ApplyScreen(); };

            closeButton.onClick.AddListener(Close);
            resetButton.onClick.AddListener(ResetToDefaults);
            quitButton.onClick.AddListener(Quit);
            quitLabel = quitText.text;
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(Restart);
                restartLabel = restartText.text;
            }
            if (slotsButton != null)
            {
                slotsButton.onClick.AddListener(() => slotsScreen.SetActive(true));
                slotsScreen.SetActive(false);
            }
            if (quitNotice != null)
            {
                quitConfirmButton.onClick.AddListener(ConfirmQuit);
                quitCancelButton.onClick.AddListener(Close);
                quitNotice.SetActive(false);
            }

            ShowValues();
            panel.SetActive(false);
        }

        private void SetUpScreen()
        {
            foreach (var resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (!resolutions.Contains(size)) resolutions.Add(size);
            }
            // 창 크기를 직접 바꿨거나 에디터면 목록에 없을 수 있다.
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!resolutions.Contains(current)) resolutions.Add(current);
            resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

            var labels = new string[resolutions.Count];
            for (int i = 0; i < labels.Length; i++) labels[i] = $"{resolutions[i].x} × {resolutions[i].y}";

            resolutionIndex = resolutions.IndexOf(current);
            screenMode = Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 0;
            resolutionSelector.SetOptions(labels, resolutionIndex);
            screenModeSelector.SetOptions(ScreenModes, screenMode);
        }

        private void ApplyScreen()
        {
            var size = resolutions[resolutionIndex];
            Screen.SetResolution(size.x, size.y, screenMode == 1 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }

        private void ShowValues()
        {
            sensitivitySlider.SetValueWithoutNotify(UserPrefs.LookSensitivity(playerSettings));
            ShowSensitivity(sensitivitySlider.value);
            volumeSlider.SetValueWithoutNotify(UserPrefs.MasterVolume);
            ShowVolume(volumeSlider.value);
            invertYSelector.Show(UserPrefs.InvertY ? 1 : 0);
            vSyncSelector.Show(UserPrefs.VSync ? 1 : 0);
            frameLimitSelector.Show(Mathf.Max(0, System.Array.IndexOf(frameLimits, UserPrefs.FrameLimit)));
            frameLimitSelector.SetInteractable(!UserPrefs.VSync);
        }

        private void ResetToDefaults()
        {
            UserPrefs.ResetToDefaults();
            ShowValues();
        }

        /// <summary>마감 화면이 아니라서 마지막 자동 저장 뒤의 일이 남지 않을 수 있는지.</summary>
        private bool Unsaved => quitNotice != null && gameManager != null && gameManager.State != DayState.Settlement;

        private void Quit()
        {
            if (Unsaved)
            {
                quitNotice.SetActive(true);
                return;
            }
            if (!quitArmed)
            {
                quitArmed = true;
                quitText.text = "한 번 더 누르면 종료";
                return;
            }
            ExitGame();
        }

        private void ConfirmQuit()
        {
            quitConfirmed = true;
            ExitGame();
        }

        private void ExitGame()
        {
            UserPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 창 닫기 단추나 Alt+F4로 끄는 것을 붙잡는다. 에디터의 플레이 중지에는 불리지 않는다.
        private bool HandleWantsToQuit()
        {
            if (quitConfirmed || !Unsaved) return true;
            Open();
            quitNotice.SetActive(true);
            return false;
        }

        private void Restart()
        {
            if (!restartArmed)
            {
                restartArmed = true;
                restartText.text = "한 번 더 누르면 다시 시작";
                return;
            }
            Close();
            Time.timeScale = 1f;
            saveSystem.RestartFromSave();
        }

        private void OnEnable() => Application.wantsToQuit += HandleWantsToQuit;

        private void OnDisable()
        {
            Application.wantsToQuit -= HandleWantsToQuit;
            Close();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            if (IsOpen) Close();
            // 모니터로 카메라가 움직이는 중에는 끝난 뒤 조작이 다시 켜지므로 열지 않는다.
            else if (!MonitorZoomView.IsMoving) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;

            SlotsOnly = false;
            quitArmed = false;
            quitText.text = quitLabel;
            restartArmed = false;
            if (restartButton != null) restartText.text = restartLabel;
            if (quitNotice != null) quitNotice.SetActive(false);
            if (slotsScreen != null) slotsScreen.SetActive(false);
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            previousLockState = Cursor.lockState;
            previousCursorVisible = Cursor.visible;

            controllerWasEnabled = playerController != null && playerController.enabled;
            interactorWasEnabled = playerInteractor != null && playerInteractor.enabled;
            if (controllerWasEnabled) playerController.enabled = false;
            if (interactorWasEnabled) playerInteractor.enabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            panel.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;

            if (panel != null) panel.SetActive(false);
            Time.timeScale = previousTimeScale;
            if (controllerWasEnabled && playerController != null) playerController.enabled = true;
            if (interactorWasEnabled && playerInteractor != null) playerInteractor.enabled = true;
            Cursor.lockState = previousLockState;
            Cursor.visible = previousCursorVisible;
            UserPrefs.Save();
        }

        private void ApplySensitivity(float value)
        {
            UserPrefs.SetLookSensitivity(value);
            ShowSensitivity(value);
        }

        private void ApplyVolume(float value)
        {
            UserPrefs.MasterVolume = value;
            ShowVolume(value);
        }

        private void ShowVolume(float value) => volumeText.SetText("{0}%", Mathf.RoundToInt(value * 100f));

        private void ShowSensitivity(float value) =>
            sensitivityText.SetText("{0:2}", value / playerSettings.LookSensitivity);
    }
}
