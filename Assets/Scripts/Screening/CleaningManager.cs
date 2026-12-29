using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 퇴장 청소. 상영이 끝나 손님이 일어난 좌석마다 확률로 바닥을 더럽히거나 시트·분실물을 남기고,
    /// 같은 관의 다음 상영이 시작할 때(없으면 영업이 끝날 때)까지 다 치웠는지를 정산(<see cref="SettlementManager"/>)에 남긴다.
    /// 남긴 분실물은 <see cref="LostItemManager"/>가 이어서 맡는다.
    /// </summary>
    public class CleaningManager : MonoBehaviour
    {
        private static readonly SeatEventKind[] Kinds = (SeatEventKind[])Enum.GetValues(typeof(SeatEventKind));

        [SerializeField] private CleaningSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private EntryQueue entryQueue;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private LostItemManager lostItems;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private PlayerHands hands;

        // 관마다 마지막 청소 하나. 놓친 것은 다음 청소가 이어받는다.
        private readonly List<CleaningJob> jobs = new List<CleaningJob>();

        /// <summary>관마다 가장 최근 청소. 끝난 것도 들어 있다.</summary>
        public IReadOnlyList<CleaningJob> Jobs => jobs;

        /// <summary>값이 있으면 확률 대신 상영이 끝날 때 좌석마다 하나씩 차례로 남긴다(튜토리얼).</summary>
        public IReadOnlyList<SeatEventKind> Script { get; set; }

        /// <summary>남은 수나 상태가 바뀌었을 때.</summary>
        public event Action<CleaningJob> Changed;

        private void OnEnable()
        {
            screening.OnScreeningStarted += HandleStarted;
            screening.OnScreeningEnded += HandleEnded;
            entryQueue.Vacated += HandleVacated;
            entryQueue.Seated += HandleSeated;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            screening.OnScreeningStarted -= HandleStarted;
            screening.OnScreeningEnded -= HandleEnded;
            entryQueue.Vacated -= HandleVacated;
            entryQueue.Seated -= HandleSeated;
            gameManager.OnStateChanged -= HandleState;
        }

        // 손님이 모두 나가기 전에는 더 어질러질 수 있으므로 그 뒤에 끝난 것으로 본다.
        private void Update()
        {
            foreach (var job in jobs)
            {
                if (!job.IsOpen || job.Remaining > 0 || entryQueue.Has(job.Session)) continue;
                if (job.HadMess) settlement.RecordIncident(IncidentType.SeatCleaning, true, balance.CleanDoneStars);
                Close(job);
            }
        }

        /// <summary>그 회차의 진행 중인 청소. 없으면 null.</summary>
        public CleaningJob OpenFor(ScreeningSession session) => jobs.Find(job => job.IsOpen && job.Session == session);

        /// <summary>마감까지 남은 게임 분. 같은 관의 다음 상영 시작, 없으면 영업 종료까지다.</summary>
        public float TimeLeft(CleaningJob job)
        {
            float left = gameManager.Config.CloseHour * 60 - timeManager.GameMinutes;
            foreach (var session in screening.Sessions)
                if (session.Room == job.Session.Room && session.Clock < 0f) left = Mathf.Min(left, -session.Clock);
            return left;
        }

        /// <summary>시트를 보관함에 꽂았다. 좌석에서 나온 것이 아니면 아무 일도 없다.</summary>
        public void ReturnSheet(GameObject view)
        {
            foreach (var job in jobs)
                if (job.Sheets.RemoveAll(sheet => sheet.gameObject == view) > 0) Changed?.Invoke(job);
        }

        /// <summary>디버그: 그 관 좌석에 종류별로 하나씩 남긴다.</summary>
        public void DebugMess(int room)
        {
            var target = screening.Rooms[room];
            var job = jobs.Find(item => item.IsOpen && item.Session.Room == target);
            if (job == null)
            {
                var session = new ScreeningSession(target, null, 0f, true) { Phase = SessionPhase.Done };
                job = Open(session);
            }

            var seats = target.Seats.GetComponentsInChildren<Seat>();
            foreach (var kind in Kinds)
                for (int i = 0; i < seats.Length; i++)
                {
                    var seat = seats[Random.Range(0, seats.Length)];
                    if (seat.IsDirty) continue;
                    Leave(job, seat, kind);
                    break;
                }
            Changed?.Invoke(job);
        }

        /// <summary>디버그: 그 관의 청소를 마감 시각이 지난 것으로 한다. 진행 중인 청소가 없으면 false.</summary>
        public bool DebugMiss(int room)
        {
            var job = jobs.Find(item => item.IsOpen && item.Session.Room == screening.Rooms[room]);
            if (job == null || job.Remaining == 0) return false;
            Miss(job);
            return true;
        }

        private void HandleEnded(ScreeningSession session)
        {
            var job = Open(session);
            if (Script == null) return;

            var seats = session.Room.Seats.GetComponentsInChildren<Seat>();
            // 겹쳐 보이지 않게 좌석을 고르게 벌린다.
            int stride = Mathf.Max(1, seats.Length / (Script.Count + 1));
            for (int i = 0; i < Script.Count; i++) Leave(job, seats[(i + 1) * stride % seats.Length], Script[i]);
            Changed?.Invoke(job);
        }

        /// <summary>그 관의 진행 중인 청소에 남은 것. 없으면 아무것도 담지 않는다.</summary>
        public void CollectRemaining(ScreenRoom room, List<GameObject> into)
        {
            foreach (var job in jobs)
            {
                if (job.Session.Room != room) continue;
                foreach (var mess in job.Messes) into.Add(mess.gameObject);
                foreach (var sheet in job.Sheets) into.Add(sheet.gameObject);
            }
        }

        /// <summary>디버그: 그 관에 남은 것을 모두 치운 것으로 한다.</summary>
        public void DebugFinish(ScreenRoom room)
        {
            foreach (var job in jobs)
            {
                if (job.Session.Room != room) continue;
                for (int i = job.Messes.Count - 1; i >= 0; i--) job.Messes[i].Finish();
                foreach (var sheet in job.Sheets) Discard(sheet.gameObject);
                job.Sheets.Clear();
                Changed?.Invoke(job);
            }
        }

        private CleaningJob Open(ScreeningSession session)
        {
            var job = new CleaningJob(session, screening.NumberOf(session.Room));
            int index = jobs.FindIndex(item => item.Session.Room == session.Room);
            if (index >= 0)
            {
                // 지난번에 못 치운 것도 이번에 치워야 한다.
                job.Messes.AddRange(jobs[index].Messes);
                job.Sheets.AddRange(jobs[index].Sheets);
                job.HadMess = job.Remaining > 0;
                jobs.RemoveAt(index);
            }
            jobs.Add(job);
            job.Limit = TimeLeft(job);
            return job;
        }

        private void HandleVacated(ScreeningSession session, Seat seat)
        {
            var job = jobs.Find(item => item.Session == session);
            if (job == null || Script != null) return;

            foreach (var kind in Kinds)
                if (Random.value < balance.SeatEventChance(kind)) Leave(job, seat, kind);
            Changed?.Invoke(job);
        }

        private void Leave(CleaningJob job, Seat seat, SeatEventKind kind)
        {
            if (seat.Has(kind)) return;

            if (kind == SeatEventKind.LostItem)
            {
                var items = settings.LostItems;
                var data = items[Random.Range(0, items.Length)];
                lostItems.Register(data, Spawn(data.Prefab, seat, settings.LostItemOffset, Random.Range(0f, 360f)));
                return;
            }

            if (kind == SeatEventKind.Sheet)
            {
                var sheet = Spawn(settings.Sheet.Prefab, seat, settings.SheetOffset, 0f).GetComponent<ItemPickup>();
                seat.Put(sheet);
                job.Sheets.Add(sheet);
            }
            else
            {
                var entry = settings.MessFor(kind);
                var mess = Spawn(entry.prefab.gameObject, seat, entry.offset, Random.Range(0f, 360f)).GetComponent<SeatMess>();
                mess.Place(seat, entry.seconds);
                mess.Cleaned += HandleCleaned;
                job.Messes.Add(mess);
            }
            job.HadMess = true;
        }

        // 의자 크기를 바꿔도 수치가 m 그대로이게 스케일은 뺀다.
        private static GameObject Spawn(GameObject prefab, Seat seat, Vector3 offset, float yaw) =>
            Instantiate(prefab, seat.transform.position + seat.transform.rotation * offset, seat.transform.rotation * Quaternion.Euler(0f, yaw, 0f));

        private void HandleCleaned(SeatMess mess)
        {
            foreach (var job in jobs)
                if (job.Messes.Remove(mess)) Changed?.Invoke(job);
        }

        // 안 치운 자리에 앉은 손님은 바로 불평한다.
        private void HandleSeated(ScreeningSession session, Seat seat)
        {
            if (seat.IsDirty) settlement.RecordIncidentStars(IncidentType.SeatCleaning, balance.DirtySeatStars);
        }

        private void HandleStarted(ScreeningSession session)
        {
            var job = jobs.Find(item => item.IsOpen && item.Session.Room == session.Room);
            if (job != null && job.Remaining > 0) Miss(job);
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Settlement)
            {
                foreach (var job in jobs)
                    if (job.IsOpen && job.Remaining > 0) Miss(job);
            }
            else if (next == DayState.Prep) Clear();
        }

        private void Miss(CleaningJob job)
        {
            settlement.RecordIncident(IncidentType.SeatCleaning, false, balance.CleanMissedStars);
            Close(job);
        }

        private void Close(CleaningJob job)
        {
            job.IsOpen = false;
            Changed?.Invoke(job);
        }

        private void Clear()
        {
            foreach (var job in jobs)
            {
                foreach (var mess in job.Messes) mess.Remove();
                foreach (var sheet in job.Sheets) Discard(sheet.gameObject);
            }
            jobs.Clear();
        }

        // 손에 들고 있을 수도 있으므로 손에서도 뺀다.
        private void Discard(GameObject view)
        {
            if (view == null) return;
            hands.Remove(view);
            Destroy(view);
        }
    }
}
