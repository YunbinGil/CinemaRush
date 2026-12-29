using CinemaRush.Data;

namespace CinemaRush.Screening
{
    public enum SessionPhase
    {
        /// <summary>아직 손님이 오기 전.</summary>
        Scheduled,
        /// <summary>손님이 줄을 서고 들어간다.</summary>
        Entrance,
        /// <summary>상영 중. 늦은 손님은 마저 들어온다.</summary>
        Screening,
        /// <summary>손님이 일어나 나간다.</summary>
        Exit,
        Done,
    }

    /// <summary>회차 하나의 진행. 단계는 <see cref="ScreeningManager"/>만 바꾼다.</summary>
    public class ScreeningSession
    {
        public ScreeningSession(ScreenRoom room, MovieData movie, float clock, bool manual)
        {
            Room = room;
            Movie = movie;
            Clock = clock;
            Manual = manual;
        }

        public ScreenRoom Room { get; }
        public MovieData Movie { get; }
        /// <summary>상영 시작 시각 기준 게임 분. 시작 전이면 음수다.</summary>
        public float Clock { get; private set; }
        /// <summary>디버그로 연 회차. 게임 시계가 멈춰 있어도 흐른다.</summary>
        public bool Manual { get; }
        public SessionPhase Phase { get; internal set; }
        /// <summary>시계가 이 시각에서 기다린다(튜토리얼). 평소에는 무한대.</summary>
        public float HoldAt { get; set; } = float.PositiveInfinity;

        internal void Advance(float minutes) => Clock = System.Math.Min(Clock + minutes, HoldAt);
    }
}
