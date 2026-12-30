using System;
using CinemaRush.Core;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 영업 준비 목록. 영업 준비 때마다 띄우고, 줄마다 출근을 찍었는지와 맡은 머신이 켜졌는지 보여 준다.
    /// 영업에 꼭 필요하지 않은 머신은 '선택'으로 흐리게 둔다. 튜토리얼 중에는 튜토리얼이 요구할 때만 띄우고 모두 같은 모양으로 보인다.
    /// 줄과 모양은 씬에 두고 여기서는 상태만 바꾼다.
    /// </summary>
    public class PrepListUI : MonoBehaviour
    {
        [Serializable]
        private struct Row
        {
            [Tooltip("모두 켜져야 완료. 소다타워처럼 여러 대면 함께 넣는다. 비우면 출근 줄이다")]
            public MachineReadyState[] machines;
            public Image box;
            public GameObject mark;
            public TMP_Text label;
        }

        [SerializeField] private GameManager gameManager;
        [SerializeField] private AttendanceMachine attendance;
        [Tooltip("이 오브젝트는 켜 둔 채로 이것으로 숨긴다")]
        [SerializeField] private CanvasGroup group;
        [Tooltip("선택 줄 위의 제목")]
        [SerializeField] private GameObject optionalHeader;
        [SerializeField] private Row[] rows;
        [SerializeField] private Color waitingColor = new Color(0.35f, 0.38f, 0.45f);
        [SerializeField] private Color optionalColor = new Color(0.22f, 0.25f, 0.31f);
        [SerializeField] private Color doneColor = new Color(0.25f, 0.7f, 0.35f);
        [SerializeField] private Color waitingTextColor = Color.white;
        [SerializeField] private Color optionalTextColor = new Color(0.66f, 0.69f, 0.76f);
        [SerializeField] private Color doneTextColor = new Color(0.62f, 0.65f, 0.7f);

        private bool tutorialRunning;
        private bool tutorialWants;
        // 마지막으로 그린 상태. 달라졌을 때만 다시 그린다. 음수면 아직 안 그렸다.
        private int drawn = -1;

        /// <summary>튜토리얼이 진행 중인지와, 그 단계가 목록을 요구하는지.</summary>
        public void FollowTutorial(bool running, bool show)
        {
            tutorialRunning = running;
            tutorialWants = show;
        }

        private void OnEnable() => drawn = -1;

        // 출근 기록과 전원은 다음 날 준비가 될 때 다른 곳에서 지우므로, 순서에 기대지 않고 여기서 확인한다.
        private void LateUpdate()
        {
            bool visible = gameManager.State == DayState.Prep && (!tutorialRunning || tutorialWants);
            int state = (visible ? 1 : 0) | (tutorialRunning ? 2 : 0);
            for (int i = 0; i < rows.Length; i++)
                if (IsDone(rows[i])) state |= 4 << i;
            if (state == drawn) return;
            drawn = state;

            group.alpha = visible ? 1f : 0f;
            optionalHeader.SetActive(!tutorialRunning);
            foreach (var row in rows)
            {
                bool done = IsDone(row);
                bool optional = !tutorialRunning && IsOptional(row);
                row.box.color = done ? doneColor : optional ? optionalColor : waitingColor;
                row.mark.SetActive(done);
                row.label.color = done ? doneTextColor : optional ? optionalTextColor : waitingTextColor;
            }
        }

        private bool IsDone(Row row)
        {
            if (row.machines.Length == 0) return attendance.ClockedIn;
            foreach (var machine in row.machines)
                if (!machine.IsPoweredOn) return false;
            return true;
        }

        private static bool IsOptional(Row row)
        {
            if (row.machines.Length == 0) return false;
            foreach (var machine in row.machines)
                if (machine.RequiredToOpen) return false;
            return true;
        }
    }
}
