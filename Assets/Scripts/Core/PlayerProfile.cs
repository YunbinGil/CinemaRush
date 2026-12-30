using System;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 플레이어가 출근 기계에서 고른 캐릭터와 닉네임. PlayerPrefs에 둔다.
    /// </summary>
    public static class PlayerProfile
    {
        private const string CharacterKey = "profile.character";
        private const string NicknameKey = "profile.nickname";

        /// <summary>저장하거나 지울 때.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            Locked = false;
        }

        /// <summary>명찰을 받아 더는 바꿀 수 없는 상태. 세이브에 담는다.</summary>
        public static bool Locked { get; private set; }

        public static void Lock() => Locked = true;

        /// <summary>장면을 다시 열어도 남는 값이라 불러올 때 덮어쓴다.</summary>
        public static void RestoreLock(bool locked) => Locked = locked;

        public static bool Exists => PlayerPrefs.HasKey(CharacterKey);
        /// <summary>고른 캐릭터의 순번. 고르기 전에는 0.</summary>
        public static int Character => PlayerPrefs.GetInt(CharacterKey, 0);
        public static string Nickname => PlayerPrefs.GetString(NicknameKey, string.Empty);

        public static void Save(int character, string nickname)
        {
            PlayerPrefs.SetInt(CharacterKey, character);
            PlayerPrefs.SetString(NicknameKey, nickname);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(CharacterKey);
            PlayerPrefs.DeleteKey(NicknameKey);
            Locked = false;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
