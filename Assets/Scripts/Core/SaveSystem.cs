using System;
using System.Collections.Generic;
using System.IO;
using CinemaRush.Data;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using CinemaRush.Screening;
using CinemaRush.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CinemaRush.Core
{
    /// <summary>
    /// 정산에 들어갈 때(다음 날 준비부터)와 영업을 시작할 때(그날 준비부터) 저장하고, 장면이 시작되면 불러온다.
    /// 튜토리얼 중에 시작한 영업은 저장하지 않는다. 불러오면 그 교육을 처음부터 다시 하기 때문이다.
    /// 슬롯은 <see cref="SlotCount"/>개다. 자동 저장은 지금 슬롯(마지막으로 불러온 슬롯)에 하고,
    /// <see cref="SaveTo"/>는 지금 슬롯을 바꾸지 않고 고른 슬롯에 따로 남긴다. 슬롯 번호는 0부터다.
    /// </summary>
    [DefaultExecutionOrder(50)] // 각 매니저의 Start가 처음 값을 채운 뒤에 덮어쓴다.
    public class SaveSystem : MonoBehaviour
    {
        public const int SlotCount = 5;
        private const string SlotKey = "save.slot";

        [Tooltip("끄면 세이브를 읽지 않고 첫날부터 시작한다. 저장은 그대로 한다(기능 시험용)")]
        [SerializeField] private bool loadOnStart = true;

        [SerializeField] private GameManager gameManager;
        [SerializeField] private EconomyManager economy;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private MenuUnlocks menuUnlocks;
        [SerializeField] private CinemaShop shop;
        [SerializeField] private StockManager stock;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private TutorialManager tutorial;
        [SerializeField] private BossIntro boss;

        /// <summary>자동 저장과 시작할 때 불러오기에 쓰는 슬롯.</summary>
        public static int ActiveSlot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 0), 0, SlotCount - 1);
            private set
            {
                PlayerPrefs.SetInt(SlotKey, value);
                PlayerPrefs.Save();
            }
        }

        // 새 게임을 고르고 아직 한 번도 저장하지 않은 슬롯. 앞 저장은 첫 자동 저장이 덮어쓰기 전까지 남는다.
        private static int freshSlot = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => freshSlot = -1;

        /// <summary>타이틀의 이어하기. 게임 장면을 열기 전에 부른다.</summary>
        public static void PrepareContinue(int slot)
        {
            freshSlot = -1;
            ActiveSlot = slot;
        }

        /// <summary>타이틀의 새로 시작. 게임 장면을 열기 전에 부른다. 캐릭터와 닉네임도 다시 정하게 한다.</summary>
        public static void PrepareNewGame(int slot)
        {
            freshSlot = slot;
            ActiveSlot = slot;
            PlayerProfile.Clear();
        }

        public static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, $"save{slot + 1}.json");

        public static bool HasSave(int slot) => File.Exists(PathOf(slot));

        public static void DeleteAll()
        {
            for (int slot = 0; slot < SlotCount; slot++) File.Delete(PathOf(slot));
            PlayerPrefs.DeleteKey(SlotKey);
        }

        /// <summary>직접 저장은 마감(정산) 화면에서만 한다. 다른 때는 불러와도 그 자리에서 이어지지 않는다.</summary>
        public bool CanSave => gameManager.State == DayState.Settlement && !settlement.Closed;

        private void OnEnable()
        {
            gameManager.DaySettled += SaveSettled;
            gameManager.OnDayStarted += SaveDayStart;
        }

        private void OnDisable()
        {
            gameManager.DaySettled -= SaveSettled;
            gameManager.OnDayStarted -= SaveDayStart;
        }

        private void Start()
        {
            // 장면을 다시 열어도 남는 값들은 세이브가 없어도 처음으로 돌린다.
            PlayerProfile.RestoreLock(false);
            NameTag.Restore(false, false);
            SodaTower.SetPendingSodaOrders(0);

            if (loadOnStart && freshSlot != ActiveSlot && TryRead(ActiveSlot, out var data)) Apply(data);
        }

        /// <summary>지금 상태를 고른 슬롯에 저장한다. 저장할 수 없는 때이거나 실패하면 false.</summary>
        // 마감 화면의 저장은 자동 저장처럼 다음 날 준비부터다.
        public bool SaveTo(int slot) => CanSave && Write(slot, Capture(gameManager.CurrentDay + 1));

        /// <summary>고른 슬롯을 지금 슬롯으로 삼아 장면을 다시 연다. 읽을 수 없으면 아무것도 바꾸지 않고 false.</summary>
        public bool LoadFrom(int slot)
        {
            if (!TryRead(slot, out _)) return false;
            PrepareContinue(slot);
            RestartFromSave();
            return true;
        }

        /// <summary>마지막으로 저장한 시점으로 장면을 다시 연다. 저장이 없으면 처음부터다.</summary>
        public void RestartFromSave() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // 폐점한 정산은 남기지 않아, 불러오면 그날 영업을 시작할 때의 저장에서 다시 한다.
        private void SaveSettled(int day)
        {
            if (!settlement.Closed) Write(ActiveSlot, Capture(day + 1));
        }

        private void SaveDayStart(int day)
        {
            if (!tutorial.IsRunning) Write(ActiveSlot, Capture(day));
        }

        private SaveData Capture(int day)
        {
            var data = new SaveData
            {
                day = day,
                character = PlayerProfile.Character,
                nickname = PlayerProfile.Nickname,
                stars = reputation.Stars,
                starsBefore = settlement.StarsBefore,
                profileLocked = PlayerProfile.Locked,
                nameTagWorn = NameTag.Worn,
                nameTagTrainee = NameTag.WornTrainee,
                experienced = boss.Experienced,
                staffTagDue = tutorial.StaffTagDue,
                // 받고 달지 않은 명찰은 남지 않으므로 다시 건네게 한다.
                staffTagReceived = boss.StaffTagReceived && NameTag.Worn && !NameTag.WornTrainee,
            };
            data.lowStars.AddRange(settlement.LowStars);
            economy.Capture(data.economy);
            menuUnlocks.Capture(data.unlockedTiers);
            shop.Capture(data.ownedShopIds, data.ownedMovieIds);
            stock.Capture(data.stock);
            foreach (var show in screening.Timetable.Shows)
                data.shows.Add(new SaveData.ShowState { room = show.room, movieId = show.movie.Id, startMinute = show.startMinute });
            return data;
        }

        private bool Write(int slot, SaveData data)
        {
            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            try
            {
                // 쓰는 도중에 꺼져도 앞 저장이 남게 임시 파일에 쓰고 바꿔치기한다.
                string path = PathOf(slot);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                if (slot == freshSlot) freshSlot = -1;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"저장하지 못했습니다: {e.Message}", this);
                return false;
            }
        }

        /// <summary>슬롯의 내용. 비었거나 읽을 수 없으면 false.</summary>
        public static bool TryRead(int slot, out SaveData data)
        {
            data = null;
            if (!HasSave(slot)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogError($"세이브 {slot + 1}번을 읽지 못했습니다: {e.Message}");
                return false;
            }
            if (data != null && data.version == SaveData.CurrentVersion) return true;
            Debug.LogError($"세이브 {slot + 1}번은 형식이 달라 읽지 않습니다.");
            return false;
        }

        private void Apply(SaveData data)
        {
            economy.Restore(data.economy);
            reputation.Restore(data.stars);
            settlement.RestoreStarsBefore(data.starsBefore);
            settlement.RestoreLowStars(data.lowStars);
            foreach (int tier in data.unlockedTiers) menuUnlocks.Unlock((UnlockTier)tier);
            shop.Restore(data.ownedShopIds, data.ownedMovieIds);
            stock.Restore(data.stock);
            RestoreTimetable(data.shows);

            if (!string.IsNullOrEmpty(data.nickname)) PlayerProfile.Save(data.character, data.nickname);
            PlayerProfile.RestoreLock(data.profileLocked);
            NameTag.Restore(data.nameTagWorn, data.nameTagTrainee);
            tutorial.RestoreStaffTagDue(data.staffTagDue);
            boss.RestoreExperienced(data.experienced);
            boss.RestoreStaffTagReceived(data.staffTagReceived);

            // 마지막에 불러야 준비 단계를 듣는 곳들이 되살린 값을 본다.
            gameManager.RestoreDay(data.day);
        }

        private void RestoreTimetable(List<SaveData.ShowState> states)
        {
            var shows = new List<ScreeningSchedule.Show>();
            foreach (var state in states)
                foreach (var movie in shop.Movies)
                {
                    if (movie.Id != state.movieId) continue;
                    shows.Add(new ScreeningSchedule.Show { room = state.room, movie = movie, startMinute = state.startMinute });
                    break;
                }
            screening.Timetable.Replace(shows);
        }
    }
}
