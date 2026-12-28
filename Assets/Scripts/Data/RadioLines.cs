using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 화면에 띄우는 무전 멘트. 중괄호 자리는 띄울 때 채운다.
    /// {관}은 관 번호, {점검}은 이상 항목 이름(<see cref="ScreeningCheckSettings"/>), {물건}은 분실물 이름이다.
    /// </summary>
    [CreateAssetMenu(fileName = "RadioLines", menuName = "CinemaRush/Radio Lines")]
    public class RadioLines : ScriptableObject
    {
        private const string RoomSlot = "{관}";
        private const string CheckSlot = "{점검}";
        private const string ItemSlot = "{물건}";

        [Header("상영 중 점검")]
        [Tooltip("점검 요청. 무엇을 볼지 알려 주지 않는다. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string checkRequested = "{관}관 확인 보고 해주세요";
        [Tooltip("보고 없이 시간이 지났을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string checkMissed = "{관}관 점검 보고가 없었습니다";
        [Tooltip("내가 이상 없다고 보고할 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string checkClear = "{관}관 이상 없습니다";
        [Tooltip("내가 이상을 보고할 때. 쓸 수 있는 자리: {관}, {점검}")]
        [SerializeField, TextArea] private string checkFound = "{관}관 {점검} 이상 있습니다";

        [Header("보고 답신")]
        [Tooltip("보고가 모두 맞았을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string replyExact = "{관}관 확인했습니다. 정확해요";
        [Tooltip("빠뜨린 이상이 있을 때. 쓸 수 있는 자리: {점검}")]
        [SerializeField, TextArea] private string replyOverlooked = "{점검} 이상도 있었어요";
        [Tooltip("없는 이상을 보고했을 때. 쓸 수 있는 자리: {점검}")]
        [SerializeField, TextArea] private string replyFalseAlarm = "{점검} 쪽은 멀쩡한데요";

        [Header("영사 고장")]
        [Tooltip("고장 났을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string projectorFault = "{관}관 화면이 녹색입니다! 콘솔실 제어판 스위치를 올려 주세요";
        [Tooltip("고쳤을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string projectorFixed = "{관}관 화면이 돌아왔습니다. 고맙습니다";
        [Tooltip("고치지 못했을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string projectorMissed = "{관}관 영사 고장으로 손님들 불만이 큽니다";

        [Header("분실물 주인")]
        [Tooltip("주인이 왔을 때. 쓸 수 있는 자리: {물건}")]
        [SerializeField, TextArea] private string ownerCame = "분실물({물건}) 찾는 손님이 오셨습니다";
        [Tooltip("돌려주었을 때. 쓸 수 있는 자리: {물건}")]
        [SerializeField, TextArea] private string ownerReturned = "분실물({물건}) 잘 전달됐습니다. 고맙습니다";
        [Tooltip("주인이 기다리다 떠났을 때. 쓸 수 있는 자리: {물건}")]
        [SerializeField, TextArea] private string ownerGaveUp = "분실물({물건}) 찾던 손님이 그냥 가셨습니다";
        [Tooltip("버린 물건의 주인이 떠났을 때. 쓸 수 있는 자리: {물건}")]
        [SerializeField, TextArea] private string ownerFoundThrown = "분실물({물건})을 버려 손님이 화내고 가셨습니다";
        [Tooltip("보관하지 않은 물건의 주인이 떠났을 때. 쓸 수 있는 자리: {물건}")]
        [SerializeField, TextArea] private string ownerFoundNothing = "분실물({물건})이 없어 손님이 화내고 가셨습니다";

        [Header("진상 손님")]
        [Tooltip("난동을 시작했을 때")]
        [SerializeField, TextArea] private string rudeStarted = "카운터에서 진상 손님이 난동을 부리고 있습니다!";
        [Tooltip("카운터를 넘어 주방에 들어왔을 때")]
        [SerializeField, TextArea] private string rudeEnteredKitchen = "진상 손님이 카운터를 넘어 주방에 들어갔습니다!";
        [Tooltip("바닥에 드러누웠을 때")]
        [SerializeField, TextArea] private string rudeLaidDown = "진상 손님이 바닥에 드러누웠습니다! 사무실 매니저를 불러 주세요";
        [Tooltip("사무실에서 매니저를 불렀을 때")]
        [SerializeField, TextArea] private string managerCalled = "매니저가 진상 손님에게 가고 있습니다";
        [Tooltip("매니저가 돌려보냈을 때")]
        [SerializeField, TextArea] private string rudeSentAway = "진상 손님을 돌려보냈습니다";
        [Tooltip("아무도 못 볼 때 때려서 쫓아냈을 때")]
        [SerializeField, TextArea] private string rudePunched = "진상 손님이 도망갔습니다. 본 사람은 없는 것 같습니다";
        [Tooltip("때리는 것을 다른 손님이 보았을 때")]
        [SerializeField, TextArea] private string rudePunchSeen = "손님들이 때리는 걸 봤습니다! 소문이 나겠는데요";
        [Tooltip("말리지 않아 스스로 떠났을 때")]
        [SerializeField, TextArea] private string rudeGaveUp = "진상 손님 때문에 손님들 불만이 큽니다";

        public string CheckRequested(int room) => ForRoom(checkRequested, room);
        public string CheckMissed(int room) => ForRoom(checkMissed, room);
        public string CheckClear(int room) => ForRoom(checkClear, room);
        public string CheckFound(int room, string items) => ForRoom(checkFound, room).Replace(CheckSlot, items);

        public string ReplyExact(int room) => ForRoom(replyExact, room);
        public string ReplyOverlooked(string items) => replyOverlooked.Replace(CheckSlot, items);
        public string ReplyFalseAlarm(string items) => replyFalseAlarm.Replace(CheckSlot, items);

        public string ProjectorFault(int room) => ForRoom(projectorFault, room);
        public string ProjectorFixed(int room) => ForRoom(projectorFixed, room);
        public string ProjectorMissed(int room) => ForRoom(projectorMissed, room);

        public string OwnerCame(string item) => ownerCame.Replace(ItemSlot, item);
        public string OwnerReturned(string item) => ownerReturned.Replace(ItemSlot, item);
        public string OwnerGaveUp(string item) => ownerGaveUp.Replace(ItemSlot, item);
        public string OwnerFoundThrown(string item) => ownerFoundThrown.Replace(ItemSlot, item);
        public string OwnerFoundNothing(string item) => ownerFoundNothing.Replace(ItemSlot, item);

        public string RudeStarted => rudeStarted;
        public string RudeEnteredKitchen => rudeEnteredKitchen;
        public string RudeLaidDown => rudeLaidDown;
        public string ManagerCalled => managerCalled;
        public string RudeSentAway => rudeSentAway;
        public string RudePunched => rudePunched;
        public string RudePunchSeen => rudePunchSeen;
        public string RudeGaveUp => rudeGaveUp;

        private static string ForRoom(string line, int room) => line.Replace(RoomSlot, room.ToString());
    }
}
