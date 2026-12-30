using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>첫 출근 때 점장의 대사와 명찰.</summary>
    [CreateAssetMenu(fileName = "IntroSettings", menuName = "CinemaRush/Intro Settings")]
    public class IntroSettings : ScriptableObject
    {
        [SerializeField] private string greeting = "어 왔어~? 얼굴 찍고 출근해~";
        [SerializeField] private string reply = "네~";
        [SerializeField] private string badgeLine = "어 출근 찍었니? 여기 명찰.";
        [SerializeField] private string receivePrompt = "받기";
        [SerializeField] private ItemData nameTag;
        [Header("해 봤다고 대답했을 때")]
        [SerializeField] private string experiencedReply = "해 봤어요~";
        [SerializeField] private string experiencedBadgeLine = "경력직이구나? 정식 명찰 여기.";
        [Header("튜토리얼을 마친 뒤의 정식 명찰")]
        [SerializeField] private string staffTagLine = "교육 끝! 이제 정식 명찰 받아.";
        [SerializeField] private ItemData staffNameTag;
        [Tooltip("명찰을 건넨 뒤 점장이 자리로 돌아가기까지(초)")]
        [SerializeField, Min(0f)] private float leaveDelay = 1.2f;

        public string Greeting => greeting;
        public string Reply => reply;
        public string BadgeLine => badgeLine;
        public string ReceivePrompt => receivePrompt;
        public ItemData NameTag => nameTag;
        public string ExperiencedReply => experiencedReply;
        public string ExperiencedBadgeLine => experiencedBadgeLine;
        public string StaffTagLine => staffTagLine;
        public ItemData StaffNameTag => staffNameTag;
        public float LeaveDelay => leaveDelay;
    }
}
