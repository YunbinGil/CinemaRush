using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 화면에 띄우는 무전 멘트. 중괄호 자리는 띄울 때 채운다.
    /// {관}은 관 번호, {점검}은 점검 이름(<see cref="ScreeningCheckSettings"/>), {결과}는 확인한 값이다.
    /// </summary>
    [CreateAssetMenu(fileName = "RadioLines", menuName = "CinemaRush/Radio Lines")]
    public class RadioLines : ScriptableObject
    {
        private const string RoomSlot = "{관}";
        private const string CheckSlot = "{점검}";
        private const string ResultSlot = "{결과}";

        [Header("상영 중 점검")]
        [Tooltip("점검 요청. 쓸 수 있는 자리: {관}, {점검}")]
        [SerializeField, TextArea] private string checkRequested = "{관}관 {점검} 확인 부탁드립니다";
        [Tooltip("보고 없이 시간이 지났을 때. 쓸 수 있는 자리: {관}, {점검}")]
        [SerializeField, TextArea] private string checkMissed = "{관}관 점검 보고가 없었습니다";
        [Tooltip("내가 보고할 때. {결과}에는 관 번호까지 들어간다. 예: 1관 22.6°C, 2관 23.1°C")]
        [SerializeField, TextArea] private string checkReported = "{결과}, 이상 없습니다";

        [Header("영사 고장")]
        [Tooltip("고장 났을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string projectorFault = "{관}관 화면이 녹색입니다! 콘솔실 제어판 스위치를 올려 주세요";
        [Tooltip("고쳤을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string projectorFixed = "{관}관 화면이 돌아왔습니다. 고맙습니다";
        [Tooltip("고치지 못했을 때. 쓸 수 있는 자리: {관}")]
        [SerializeField, TextArea] private string projectorMissed = "{관}관 영사 고장으로 손님들 불만이 큽니다";

        public string CheckRequested(int room, string check) => ForRoom(checkRequested, room).Replace(CheckSlot, check);
        public string CheckMissed(int room, string check) => ForRoom(checkMissed, room).Replace(CheckSlot, check);
        public string CheckReported(string results) => checkReported.Replace(ResultSlot, results);

        public string ProjectorFault(int room) => ForRoom(projectorFault, room);
        public string ProjectorFixed(int room) => ForRoom(projectorFixed, room);
        public string ProjectorMissed(int room) => ForRoom(projectorMissed, room);

        private static string ForRoom(string line, int room) => line.Replace(RoomSlot, room.ToString());
    }
}
