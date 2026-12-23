using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 사용자가 설정 창에서 바꾼 값. PlayerPrefs에 저장하고, 설정 에셋의 값은 기본값으로만 쓴다.
    /// 화면 모드와 해상도는 Unity가 저장하므로 여기서 다루지 않는다.
    /// </summary>
    public static class UserPrefs
    {
        private const string LookSensitivityKey = "user.lookSensitivity";
        private const string InvertYKey = "user.invertY";
        private const string VolumeKey = "user.masterVolume";
        private const string VSyncKey = "user.vSync";
        private const string FrameLimitKey = "user.frameLimit";

        private static float? lookSensitivity;
        private static bool? invertY;
        private static int defaultVSyncCount;

        /// <summary>저장한 음량, 수직동기화, 프레임 제한을 게임 시작 때 적용한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnStartup()
        {
            lookSensitivity = null;
            invertY = null;
            defaultVSyncCount = QualitySettings.vSyncCount;
            // 에디터에서 바꾼 품질 설정은 플레이를 멈춰도 남으므로 되돌린다.
            Application.quitting -= RestoreVSync;
            Application.quitting += RestoreVSync;

            AudioListener.volume = MasterVolume;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameLimit;
        }

        private static void RestoreVSync() => QualitySettings.vSyncCount = defaultVSyncCount;

        /// <summary>저장한 값이 없으면 기본값. 범위를 벗어나면 잘라서 돌려준다.</summary>
        public static float LookSensitivity(PlayerSettings defaults)
        {
            lookSensitivity ??= PlayerPrefs.GetFloat(LookSensitivityKey, defaults.LookSensitivity);
            return Mathf.Clamp(lookSensitivity.Value, defaults.MinLookSensitivity, defaults.MaxLookSensitivity);
        }

        public static void SetLookSensitivity(float value)
        {
            lookSensitivity = value;
            PlayerPrefs.SetFloat(LookSensitivityKey, value);
        }

        public static bool InvertY
        {
            get => invertY ??= PlayerPrefs.GetInt(InvertYKey, 0) == 1;
            set
            {
                invertY = value;
                PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0);
            }
        }

        /// <summary>전체 음량(0~1).</summary>
        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, value);
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(VSyncKey, defaultVSyncCount > 0 ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
                QualitySettings.vSyncCount = value ? 1 : 0;
            }
        }

        /// <summary>초당 프레임 상한. -1은 무제한. 수직동기화가 켜져 있으면 Unity가 무시한다.</summary>
        public static int FrameLimit
        {
            get => PlayerPrefs.GetInt(FrameLimitKey, -1);
            set
            {
                PlayerPrefs.SetInt(FrameLimitKey, value);
                Application.targetFrameRate = value;
            }
        }

        /// <summary>화면 설정을 뺀 값을 기본값으로 되돌린다.</summary>
        public static void ResetToDefaults()
        {
            foreach (var key in new[] { LookSensitivityKey, InvertYKey, VolumeKey, VSyncKey, FrameLimitKey })
                PlayerPrefs.DeleteKey(key);
            lookSensitivity = null;
            invertY = null;
            AudioListener.volume = MasterVolume;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameLimit;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
