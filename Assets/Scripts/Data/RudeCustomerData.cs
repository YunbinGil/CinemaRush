using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>진상 손님 한 종류. 공통 확률과 평판 증감은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "Rude_", menuName = "CinemaRush/Rude Customer")]
    public class RudeCustomerData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("진상이 올 때 이 종류가 뽑히는 비중")]
        [SerializeField, Min(0f)] private float weight = 1f;
        [Tooltip("도착한 뒤 이 시간(초)이 지나면 스스로 떠난다")]
        [SerializeField, Min(1f)] private float rantSeconds = 45f;

        [Header("난동 동작")]
        [SerializeField] private CustomerAnimationSet.Action[] rants;
        [Tooltip("동작과 동작 사이에 쉬는 시간(초). 최소·최대")]
        [SerializeField] private Vector2 rantPause = new Vector2(0.3f, 1.2f);

        [Header("드러눕기")]
        [Tooltip("난동을 시작하고 이 시간(초)이 지나면 물러나 드러눕는다. 누우면 때릴 수 없다. 0이면 눕지 않는다")]
        [SerializeField, Min(0f)] private float lieDownAfter;
        [Tooltip("눕기 → 누워 있기 → 일어나기. 유지 시간을 아주 길게 두면 떠날 때까지 누워 있는다")]
        [SerializeField] private CustomerAnimationSet.Action lieDown;
        [Tooltip("누워 있는 동안 다른 손님이 돌아가는 반경(m)")]
        [SerializeField, Min(0.1f)] private float lieDownRadius = 0.95f;

        [Header("겉모습과 걸음")]
        [SerializeField] private bool maleOnly;
        [Tooltip("비우면 보통 손님처럼 걷는다")]
        [SerializeField] private AnimationClip walkClip;
        [SerializeField, Min(0.1f)] private float walkSpeed = 0.9f;
        [Tooltip("walkSpeed에 발을 맞추는 재생 배율")]
        [SerializeField, Min(0.1f)] private float walkPlaybackSpeed = 2f;

        [Header("주방 난입")]
        [Tooltip("카운터를 넘어 주방에서 자리를 옮겨 다니며 난동을 부린다")]
        [SerializeField] private bool entersKitchen;
        [Tooltip("한 자리에서 하는 난동 동작 수. 최소·최대")]
        [SerializeField] private Vector2Int nagsPerSpot = new Vector2Int(1, 2);
        [Tooltip("걷다가 플레이어가 이 거리(m) 안에 있으면 멈춰서 난동을 부린다")]
        [SerializeField, Min(0.1f)] private float personalSpace = 0.8f;
        [Tooltip("내려설 자리에 플레이어가 있을 때 뛰어넘지 않고 기다리는 최대 시간(초)")]
        [SerializeField, Min(0f)] private float landingWait = 3f;
        [Tooltip("발 구르기 → 공중 → 착지. 유지 시간은 공중에 떠 있는 시간에 맞춘다")]
        [SerializeField] private CustomerAnimationSet.Action jump;
        [Tooltip("발을 구르고 나서 몸이 뜰 때까지(초)")]
        [SerializeField, Min(0f)] private float leapDelay = 0.17f;
        [Tooltip("공중에 떠 있는 시간(초)")]
        [SerializeField, Min(0.1f)] private float leapSeconds = 0.7f;
        [Tooltip("카운터보다 더 뛰어오르는 높이(m)")]
        [SerializeField, Min(0.01f)] private float leapClearance = 0.2f;

        [Header("반격")]
        [Tooltip("때렸을 때 쓰러지지 않고 반격할 확률. 카운터 앞에 서서 난동을 부리는 종류에만 쓴다")]
        [SerializeField, Range(0f, 1f)] private float fightBackChance;
        [Tooltip("맞고 버티는 동작")]
        [SerializeField] private CustomerAnimationSet.Action withstand;
        [SerializeField] private CustomerAnimationSet.Action kick;
        [Tooltip("발차기를 시작하고 발이 닿을 때까지(초)")]
        [SerializeField, Min(0f)] private float kickHitDelay = 0.55f;
        [Tooltip("발이 몸의 정면에서 벗어나 나가는 각도(도). 왼쪽이 양수. 그만큼 몸을 돌려 발이 플레이어를 향하게 한다")]
        [SerializeField] private float kickAngle = 38f;

        [Header("대사")]
        [Tooltip("대사를 띄워 두는 시간(초)")]
        [SerializeField, Min(0.1f)] private float lineSeconds = 2.8f;
        [Tooltip("대사가 끝나고 다음 대사까지(초). 최소·최대")]
        [SerializeField] private Vector2 linePause = new Vector2(0.8f, 2.2f);
        [Tooltip("난동을 부리며 하는 말")]
        [SerializeField, TextArea] private string[] rantLines;
        [Tooltip("드러누워서 하는 말")]
        [SerializeField, TextArea] private string[] lyingLines;
        [Tooltip("맞고 도망가며 하는 말")]
        [SerializeField, TextArea] private string[] punchedLines;
        [Tooltip("맞고 버틴 뒤 반격하며 하는 말")]
        [SerializeField, TextArea] private string[] fightBackLines;
        [Tooltip("매니저가 돌려보내거나 제풀에 지쳐 떠날 때 하는 말")]
        [SerializeField, TextArea] private string[] leavingLines;

        public float FightBackChance => fightBackChance;
        public CustomerAnimationSet.Action Withstand => withstand;
        public CustomerAnimationSet.Action Kick => kick;
        public float KickHitDelay => kickHitDelay;
        public float KickAngle => kickAngle;
        public float LineSeconds => lineSeconds;
        public Vector2 LinePause => linePause;
        public string[] RantLines => rantLines;
        public string[] LyingLines => lyingLines;
        public string[] PunchedLines => punchedLines;
        public string[] FightBackLines => fightBackLines;
        public string[] LeavingLines => leavingLines;

        public string DisplayName => displayName;
        public float Weight => weight;
        public float RantSeconds => rantSeconds;
        public CustomerAnimationSet.Action[] Rants => rants;
        public Vector2 RantPause => rantPause;
        public bool LiesDown => lieDownAfter > 0f;
        public float LieDownAfter => lieDownAfter;
        public CustomerAnimationSet.Action LieDown => lieDown;
        public float LieDownRadius => lieDownRadius;
        public bool MaleOnly => maleOnly;
        public AnimationClip WalkClip => walkClip;
        public float WalkSpeed => walkSpeed;
        public float WalkPlaybackSpeed => walkPlaybackSpeed;
        public bool EntersKitchen => entersKitchen;
        public float PersonalSpace => personalSpace;
        public float LandingWait => landingWait;
        public CustomerAnimationSet.Action Jump => jump;
        public float LeapDelay => leapDelay;
        public float LeapSeconds => leapSeconds;
        public float LeapClearance => leapClearance;

        public int NextNagCount() => Random.Range(nagsPerSpot.x, nagsPerSpot.y + 1);
    }
}
