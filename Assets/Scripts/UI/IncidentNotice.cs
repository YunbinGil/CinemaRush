using CinemaRush.Data;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>돌발 이벤트가 일어나고 끝난 것을 무전으로 알린다.</summary>
    public class IncidentNotice : MonoBehaviour
    {
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private HintPopup popup;
        [SerializeField] private RadioLines lines;

        private void OnEnable() => incidents.Changed += HandleChanged;

        private void OnDisable() => incidents.Changed -= HandleChanged;

        private void HandleChanged(Incident incident)
        {
            int room = incident.RoomNumber;
            popup.Show("무전", incident.State switch
            {
                IncidentState.Open => lines.ProjectorFault(room),
                IncidentState.Resolved => lines.ProjectorFixed(room),
                _ => lines.ProjectorMissed(room),
            });
        }
    }
}
