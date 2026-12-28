using CinemaRush.Data;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>진상 손님이 난동을 시작하고 끝낸 것과 매니저가 나선 것을 무전으로 알린다.</summary>
    public class RudeCustomerNotice : MonoBehaviour
    {
        [SerializeField] private RudeCustomerManager rudeCustomers;
        [SerializeField] private ManagerNPC manager;
        [SerializeField] private HintPopup popup;
        [SerializeField] private RadioLines lines;

        private void OnEnable()
        {
            rudeCustomers.Visited += HandleVisited;
            manager.Called += HandleCalled;
        }

        private void OnDisable()
        {
            rudeCustomers.Visited -= HandleVisited;
            manager.Called -= HandleCalled;
        }

        private void HandleCalled() => popup.Show("무전", lines.ManagerCalled);

        private void HandleVisited(RudeCustomerData kind, RudeVisit visit) => popup.Show("무전", visit switch
        {
            RudeVisit.Started => lines.RudeStarted,
            RudeVisit.EnteredKitchen => lines.RudeEnteredKitchen,
            RudeVisit.LaidDown => lines.RudeLaidDown,
            RudeVisit.SentAway => lines.RudeSentAway,
            RudeVisit.Punched => lines.RudePunched,
            RudeVisit.PunchSeen => lines.RudePunchSeen,
            _ => lines.RudeGaveUp,
        });
    }
}
