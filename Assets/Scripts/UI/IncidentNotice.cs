using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>돌발 이벤트가 일어나고 끝난 것을 무전으로 알린다.</summary>
    public class IncidentNotice : MonoBehaviour
    {
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private HintPopup popup;

        private void OnEnable() => incidents.Changed += HandleChanged;

        private void OnDisable() => incidents.Changed -= HandleChanged;

        private void HandleChanged(Incident incident)
        {
            string room = $"{incident.RoomNumber}관";
            popup.Show("무전", incident.State switch
            {
                IncidentState.Open => $"{room} 화면이 녹색입니다! 콘솔실 제어판 스위치를 올려 주세요",
                IncidentState.Resolved => $"{room} 화면이 돌아왔습니다. 고맙습니다",
                _ => $"{room} 영사 고장으로 손님들 불만이 큽니다",
            });
        }
    }
}
