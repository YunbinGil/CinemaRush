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
        [Tooltip("저장 기능이 없어 실수로 끄지 않게 두 번 눌러야 종료한다")]
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text quitText;

        private static readonly string[] OnOff = { "끄기", "켜기" };
        private static readonly string[] ScreenModes = { "전체 화면", "창 모드" };

        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        private string quitLabel;
        private bool quitArmed;
        // Screen 값은 다음 프레임에야 바뀌므로 고른 값을 따로 둔다.
        private int screenMode;
        private int resolutionIndex;

        [Header("열려 있는 동안 멈출 플레이어 조작 (타이틀처럼 없는 화면에서는 비워 둔다)")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private MonitorZoomView zoomView;

        private float previousTimeScale;
        private bool controllerWasEnabled;
        private bool interactorWasEnabled;
        private CursorLockMode previousLockState;
        private bool previousCursorVisible;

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

        private void Quit()
        {
            if (!quitArmed)
            {
                quitArmed = true;
                quitText.text = "한 번 더 누르면 종료";
                return;
            }
            UserPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDisable() => Close();

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            if (IsOpen) Close();
            // 모니터로 카메라가 움직이는 중에는 끝난 뒤 조작이 다시 켜지므로 열지 않는다.
            else if (zoomView == null || !zoomView.IsMoving) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;

            quitArmed = false;
            quitText.text = quitLabel;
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
