using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>손님이 상황별로 재생하는 클립 목록. 클립을 늘릴 때는 여기에 항목만 더한다.</summary>
    [CreateAssetMenu(fileName = "CustomerAnimationSet", menuName = "CinemaRush/Customer Animation Set")]
    public class CustomerAnimationSet : ScriptableObject
    {
        /// <summary>시작 → 유지 → 끝. 시작과 끝은 비워 둘 수 있다.</summary>
        [Serializable]
        public struct Clips
        {
            public AnimationClip intro;
            public AnimationClip main;
            public AnimationClip outro;
        }

        [Serializable]
        public class Action
        {
            public string name;
            [Min(0f)] public float weight = 1f;
            public Clips clips;
            [Tooltip("여성 전용 클립. 비워 두면 위의 클립을 같이 쓴다")]
            public Clips femaleClips;
            [Tooltip("main을 유지하는 시간(초)의 최소·최대. 0이면 한 번만 재생")]
            public Vector2 holdSeconds;
            [Tooltip("main이 길 때 여기서 끊는다(초). 0이면 끝까지")]
            [Min(0f)] public float maxSeconds;
            [Tooltip("눕거나 앉는 등 자리를 차지해서 주변이 비어 있어야 하는 동작")]
            public bool needsSpace;
            [Tooltip("main과 끝 동작으로 넘어갈 때 섞는 시간(초). 자세가 크게 바뀔 때 늘린다. 0이면 기본값")]
            [Min(0f)] public float blendSeconds;
            [Tooltip("main을 유지하는 동안 오른손으로 플레이어를 삿대질한다")]
            public bool pointsAtPlayer;
            [Tooltip("몸째 돌거나 뛰는 동작. 물건을 든 손님은 하지 않는다")]
            public bool movesBody;
            [Tooltip("동작하는 동안 손에 드는 소품. 비워 두면 없음")]
            public GameObject prop;
            public HumanBodyBones propHand = HumanBodyBones.RightHand;
            [Tooltip("손 뼈 기준 위치·회전과 크기")]
            public Vector3 propPosition;
            public Vector3 propEuler;
            [Min(0.01f)] public float propScale = 1f;

            public Clips For(bool female) => female && femaleClips.main != null ? femaleClips : clips;
        }

        [Header("서기·걷기")]
        [SerializeField] private AnimationClip[] maleIdles;
        [SerializeField] private AnimationClip[] femaleIdles;
        [SerializeField] private AnimationClip maleWalk;
        [SerializeField] private AnimationClip femaleWalk;
        [Tooltip("걷기 클립 재생 속도. 발이 미끄러지면 조절한다")]
        [SerializeField, Min(0.1f)] private float walkPlaybackSpeed = 1.1f;
        [Tooltip("도망갈 때")]
        [SerializeField] private AnimationClip maleRun;
        [SerializeField] private AnimationClip femaleRun;
        [Tooltip("달리기 클립 재생 속도. 발이 미끄러지면 조절한다")]
        [SerializeField, Min(0.1f)] private float runPlaybackSpeed = 0.9f;
        [Tooltip("클립 사이를 섞는 시간(초)")]
        [SerializeField, Min(0f)] private float fadeSeconds = 0.25f;

        [Header("제자리 회전")]
        [SerializeField] private AnimationClip turnLeft;
        [SerializeField] private AnimationClip turnRight;
        [Tooltip("몸을 돌리는 속도(도/초). 클립의 발놀림과 맞춘다")]
        [SerializeField, Min(10f)] private float turnDegreesPerSecond = 110f;
        [Tooltip("이보다 크게 돌 때만 발을 옮긴다(도)")]
        [SerializeField, Range(1f, 180f)] private float stepTurnAbove = 30f;

        [Header("상황별")]
        [SerializeField] private Action[] fidgets;
        [SerializeField] private Action[] impatient;
        [Tooltip("호출됐을 때")]
        [SerializeField] private Action[] called;
        [Tooltip("제대로 받은 뒤")]
        [SerializeField] private Action[] thanks;
        [Tooltip("품목이 빠졌거나 기다리다 나갈 때")]
        [SerializeField] private Action[] angry;

        [Tooltip("좌석에 앉기. 유지 시간을 아주 길게 두면 일어날 때까지 앉아 있는다")]
        [SerializeField] private Action sit;

        [Header("펀치")]
        [Tooltip("맞는 순간. 고개가 젖혀지는 앞부분만 쓰고 쓰러지기로 잇는다")]
        [SerializeField] private Action punched;
        [Tooltip("쓰러지기 → 누워 있기 → 일어나기")]
        [SerializeField] private Action knockedDown;

        [Header("빈도")]
        [SerializeField] private Vector2 fidgetInterval = new Vector2(3f, 12f);
        [SerializeField] private Vector2 impatientInterval = new Vector2(1f, 4f);
        [Tooltip("남은 인내심 비율이 이 아래면 짜증 동작을 한다")]
        [SerializeField, Range(0f, 1f)] private float impatientBelow = 0.4f;
        [Tooltip("자리를 차지하는 동작에 필요한 주변 거리(m)")]
        [SerializeField, Min(0f)] private float spaceRadius = 1.3f;

        public AnimationClip[] Idles(bool female) => female ? femaleIdles : maleIdles;
        public AnimationClip Walk(bool female) => female ? femaleWalk : maleWalk;
        public AnimationClip Run(bool female) => female ? femaleRun : maleRun;
        public float RunPlaybackSpeed => runPlaybackSpeed;
        public float WalkPlaybackSpeed => walkPlaybackSpeed;
        public float FadeSeconds => fadeSeconds;
        /// <summary><paramref name="direction"/>이 음수면 왼쪽.</summary>
        public AnimationClip Turn(int direction) => direction < 0 ? turnLeft : turnRight;
        public float TurnDegreesPerSecond => turnDegreesPerSecond;
        public float StepTurnAbove => stepTurnAbove;
        public Action[] Fidgets => fidgets;
        public Action[] Impatient => impatient;
        public Action[] Called => called;
        public Action[] Thanks => thanks;
        public Action[] Angry => angry;
        public Action Sit => sit;
        public Action Punched => punched;
        public Action KnockedDown => knockedDown;
        public float ImpatientBelow => impatientBelow;
        public float SpaceRadius => spaceRadius;

        private static bool Fits(Action action, bool hasRoom, bool handsFree) =>
            (hasRoom || !action.needsSpace) && (handsFree || (!action.needsSpace && action.prop == null && !action.pointsAtPlayer && !action.movesBody));

        public float NextInterval(bool isImpatient)
        {
            Vector2 range = isImpatient ? impatientInterval : fidgetInterval;
            return UnityEngine.Random.Range(range.x, range.y);
        }

        /// <summary>
        /// 가중치대로 하나 고른다. <paramref name="hasRoom"/>이 false면 자리를 차지하는 동작은 뺀다.
        /// <paramref name="handsFree"/>가 false면(물건을 들고 있으면) 자리를 차지하거나, 소품을 들거나, 삿대질하는 동작도 뺀다.
        /// </summary>
        public static Action Pick(Action[] list, bool hasRoom, bool handsFree = true)
        {
            float total = 0f;
            foreach (var action in list)
                if (Fits(action, hasRoom, handsFree)) total += action.weight;
            if (total <= 0f) return null;

            float roll = UnityEngine.Random.value * total;
            Action last = null;
            foreach (var action in list)
            {
                if (!Fits(action, hasRoom, handsFree)) continue;
                last = action;
                if (roll < action.weight) break;
                roll -= action.weight;
            }
            return last;
        }
    }
}
