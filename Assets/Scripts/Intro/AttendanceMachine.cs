using System;
using CinemaRush.Core;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Intro
{
    /// <summary>
    /// 출근 기계. [E]로 들여다보며 캐릭터와 닉네임을 정하고, 정한 뒤에는 [F]로 출근을 확정한다.
    /// 영업이 끝나면 [F]로 퇴근해 정산한다.
    /// 명찰을 받은 뒤에는 바꿀 수 없고 들여다보기만 한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class AttendanceMachine : MonoBehaviour, IInteractable
    {
        [SerializeField] private MonitorZoomView zoomView;
        [SerializeField] private AttendanceUI ui;
        [SerializeField] private GameManager gameManager;

        private HighlightEffect highlight;

        /// <summary>한 번이라도 들여다봤는지.</summary>
        public bool Viewed { get; private set; }
        /// <summary>오늘 출근을 확정했는지.</summary>
        public bool ClockedIn { get; private set; }

        public event Action Clocked;

        /// <summary>true면 출근한 뒤에 [F]로 퇴근할 수 있다. 다음 날 준비를 시작하면 꺼진다.</summary>
        public bool ClockOutAllowed { get; set; }

        private bool Closing => gameManager.State == DayState.Closing;

        private bool CanClockIn => !Closing && PlayerProfile.Exists && !ClockedIn;

        // 마감 시각에 끝난 날은 출근을 확정하지 않았어도 퇴근할 수 있어야 다음 날로 간다.
        private bool CanClockOut => Closing || (ClockOutAllowed && ClockedIn);

        public string KeyHint => CanClockIn || CanClockOut ? "E\nF" : "E";
        public string Description => CanClockOut ? "들여다보기\n퇴근" : !CanClockIn ? "들여다보기"
            : PlayerProfile.Locked ? "들여다보기\n출근 확정" : "캐릭터·닉네임 바꾸기\n출근 확정";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        public bool CanInteract(PlayerHands hands) => true;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key == InteractKey.F && CanClockIn)
            {
                ClockIn();
                return true;
            }
            if (key == InteractKey.F && CanClockOut)
            {
                ClockOutAllowed = false;
                if (Closing) gameManager.ClockOut();
                else gameManager.EndDay();
                return true;
            }
            if (key != InteractKey.E) return false;

            Viewed = true;
            zoomView.Open();
            ui.Open();
            return true;
        }

        public void MarkViewed() => Viewed = true;

        /// <summary>캐릭터와 닉네임을 정하지 않았으면 아무것도 하지 않는다.</summary>
        public void ClockIn()
        {
            if (!CanClockIn) return;
            ClockedIn = true;
            ui.ShowClockedIn();
            Clocked?.Invoke();
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            ClockedIn = false;
            ClockOutAllowed = false;
            ui.ResetDay();
        }
    }
}
