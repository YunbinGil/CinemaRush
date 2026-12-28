using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>매니저 NPC의 걸음, 대화 길이, 대사와 동작.</summary>
    [CreateAssetMenu(fileName = "ManagerData", menuName = "CinemaRush/Manager")]
    public class ManagerData : ScriptableObject
    {
        [SerializeField] private string callPrompt = "매니저에게 진상 손님 맡기기";

        [Header("걸음")]
        [SerializeField] private AnimationClip walkClip;
        [SerializeField, Min(0.1f)] private float walkSpeed = 2.4f;
        [Tooltip("걷기 클립 재생 속도. 발이 미끄러지면 조절한다")]
        [SerializeField, Min(0.1f)] private float walkPlaybackSpeed = 1.6f;
        [Tooltip("진상과 이 거리(m) 안이면 말을 건다. 진상이 자리를 옮겨 더 멀어지면 다시 다가간다")]
        [SerializeField, Min(0.1f)] private float talkDistance = 3f;
        [Tooltip("진상 옆에 설 때 띄우는 거리(m)")]
        [SerializeField, Min(0.1f)] private float standBeside = 1.2f;

        [Header("대화")]
        [Tooltip("매니저가 말하고 진상이 대답하기를 되풀이하는 횟수")]
        [SerializeField, Min(1)] private int rounds = 3;
        [Tooltip("한 마디를 띄워 두는 시간(초)")]
        [SerializeField, Min(0.1f)] private float lineSeconds = 1.6f;
        [Tooltip("한 마디가 끝나고 상대가 말하기까지(초)")]
        [SerializeField, Min(0f)] private float linePause = 0.25f;
        [SerializeField] private string[] managerLines;
        [SerializeField] private string[] rudeLines;
        [SerializeField] private CustomerAnimationSet.Action[] gestures;

        [Header("의자 (의자 기준, m)")]
        [Tooltip("앉았을 때 몸의 위치. X 오른쪽, Y 위, Z 앞")]
        [SerializeField] private Vector3 sitOffset;
        [Tooltip("앉기 전과 일어난 뒤 의자 앞에 서는 거리")]
        [SerializeField, Min(0f)] private float standDistance = 0.45f;
        [Tooltip("일어날 때 의자를 뒤로 미는 거리")]
        [SerializeField, Min(0f)] private float pushBack = 0.6f;
        [Tooltip("의자를 밀거나 당기는 시간(초)")]
        [SerializeField, Min(0.01f)] private float rollSeconds = 0.5f;
        [Tooltip("앉거나 일어나며 몸을 옮기는 시간(초)")]
        [SerializeField, Min(0.01f)] private float sitSeconds = 0.9f;

        public string CallPrompt => callPrompt;
        public AnimationClip WalkClip => walkClip;
        public float WalkSpeed => walkSpeed;
        public float WalkPlaybackSpeed => walkPlaybackSpeed;
        public float TalkDistance => talkDistance;
        public float StandBeside => standBeside;
        public int Rounds => rounds;
        public float LineSeconds => lineSeconds;
        public float LinePause => linePause;
        public string[] ManagerLines => managerLines;
        public string[] RudeLines => rudeLines;
        public CustomerAnimationSet.Action[] Gestures => gestures;
        public Vector3 SitOffset => sitOffset;
        public float StandDistance => standDistance;
        public float PushBack => pushBack;
        public float RollSeconds => rollSeconds;
        public float SitSeconds => sitSeconds;
    }
}
