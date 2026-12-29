using System.Collections.Generic;
using CinemaRush.Data;

namespace CinemaRush.Screening
{
    /// <summary>회차마다 직원이 하는 일.</summary>
    public enum StaffAction
    {
        Entrance,
        Check,
        Exit,
        /// <summary>돌발 고장 수리. 예정된 일이 아니므로 시간표에는 넣지 않는다.</summary>
        Repair,
        /// <summary>점검에서 보고한 온도 이상을 에어컨으로 맞춘다. 시간표에는 넣지 않는다.</summary>
        AirConditioner,
        /// <summary>점검에서 보고한 화면 흔들림을 제어판에서 고친다. 시간표에는 넣지 않는다.</summary>
        ScreenFix,
    }

    /// <summary>현장용 시간표의 한 줄. 시각은 자정부터 게임 분이다.</summary>
    public readonly struct StaffTask
    {
        public StaffTask(ScreeningSchedule.Show show, StaffAction action, float start, float end)
        {
            RoomNumber = show.room + 1;
            Movie = show.movie;
            Action = action;
            Start = (int)start;
            End = (int)end;
        }

        /// <summary>1부터 센 관 번호.</summary>
        public int RoomNumber { get; }
        public MovieData Movie { get; }
        public StaffAction Action { get; }
        public int Start { get; }
        /// <summary>이 시각부터는 지난 일로 본다.</summary>
        public int End { get; }
    }

    /// <summary>편성표를 시간순 할 일(입장 → 확인 → 퇴장)로 바꾼다. 기획서 7.2절.</summary>
    public static class StaffTimetable
    {
        /// <summary>회차 하나의 할 일(입장 → 확인 → 퇴장)을 덧붙인다.</summary>
        public static void Add(ScreeningSchedule.Show show, float cleanUntil, EntrySettings entry,
            ScreeningCheckSettings check, List<StaffTask> result)
        {
            float start = show.startMinute;
            result.Add(new StaffTask(show, StaffAction.Entrance, start - entry.OpenBefore, start));
            result.Add(new StaffTask(show, StaffAction.Check, start + check.RequestAfter, start + check.DeadlineAfter));
            result.Add(new StaffTask(show, StaffAction.Exit, show.EndMinute, cleanUntil));
        }

        public static void Build(Timetable timetable, EntrySettings entry, ScreeningCheckSettings check,
            List<StaffTask> result)
        {
            result.Clear();
            foreach (var show in timetable.Shows) Add(show, timetable.CleanUntil(show), entry, check, result);
            result.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.RoomNumber.CompareTo(b.RoomNumber));
        }
    }
}
