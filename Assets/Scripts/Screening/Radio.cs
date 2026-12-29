using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.UI;
using TMPro;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>무전기. 손에 들고 [F]를 누르면 점검표를 열고, 고른 뒤 보내면 입가로 들어 보고한다. 남은 점검이 있으면 액정에 관 번호를 띄운다.</summary>
    public class Radio : MonoBehaviour, IHeldUsable, ICarryable, IHandOffset
    {
        [SerializeField] private TMP_Text display;
        [Tooltip("점검이 없을 때 액정에 띄우는 글")]
        [SerializeField] private string idleText = "CH2";
        [SerializeField] private Color idleColor = Color.white;
        [Tooltip("점검이 남았을 때의 글자색")]
        [SerializeField] private Color callColor = new Color(1f, 0.82f, 0.05f);
        [Tooltip("손을 옮기는 값(손 위치 기준)")]
        [SerializeField] private Vector3 handOffset;

        [Header("말하는 동작")]
        [Tooltip("입가로 들었을 때의 위치(m)와 회전(도). 평소 든 자세 기준")]
        [SerializeField] private Vector3 talkOffset = new Vector3(-0.155f, 0.105f, -0.285f);
        [SerializeField] private Vector3 talkEuler = new Vector3(-16f, 6f, 14f);
        [Tooltip("들어 올리거나 내리는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float raiseSeconds = 0.25f;
        [Tooltip("입가에 대고 말하는 시간(초)")]
        [SerializeField, Min(0f)] private float talkSeconds = 1.6f;
        [Tooltip("말하는 동안 위아래로 흔들리는 폭(m)")]
        [SerializeField, Min(0f)] private float talkSway = 0.003f;

        private ScreeningCheckManager checks;
        private ReportBoardUI board;
        private CheckKind found;
        private bool talking;
        private bool reported;
        private float talkTime;
        private Vector3 restPosition;
        private Quaternion restRotation;

        public Vector3 HandOffset => handOffset;
        public InteractKey UseKey => InteractKey.F;

        private void Awake()
        {
            checks = FindAnyObjectByType<ScreeningCheckManager>();
            board = FindAnyObjectByType<ReportBoardUI>(FindObjectsInactive.Include);
        }

        // 서브 칸에 있는 동안은 꺼져 있으므로 다시 켜질 때 맞춘다.
        private void OnEnable()
        {
            if (checks != null)
            {
                checks.Changed += HandleChanged;
                checks.Cleared += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            // 서브 칸으로 넘기면 말을 끊고 든 자세로 되돌린다.
            if (talking) transform.SetLocalPositionAndRotation(restPosition, restRotation);
            talking = false;
            CloseBoard();

            if (checks == null) return;
            checks.Changed -= HandleChanged;
            checks.Cleared -= Refresh;
        }

        public void Use(Transform view)
        {
            if (checks == null || talking) return;
            // 점검표가 열려 있으면 고른 대로 보낸다.
            if (board.IsOpen)
            {
                board.Submit();
                return;
            }

            // 보고할 것이 없으면 안내만 띄운다.
            if (checks.ReportTarget == null)
            {
                checks.Report(CheckKind.None);
                return;
            }

            board.Open(Transmit);
        }

        private void Transmit(CheckKind picked)
        {
            found = picked;
            talking = true;
            reported = false;
            talkTime = 0f;
            transform.GetLocalPositionAndRotation(out restPosition, out restRotation);
        }

        public void OnPicked() { }

        // 말하는 중에 던지거나 내려놓으면 그 자리에서 끊는다. 위치는 손이 이미 정했다.
        public void OnDropped()
        {
            talking = false;
            CloseBoard();
        }

        private void CloseBoard()
        {
            if (board != null) board.Close();
        }

        // 손은 무전기를 따라온다(PlayerArms).
        private void Update()
        {
            if (!talking) return;

            talkTime += Time.deltaTime;
            float lowerAt = raiseSeconds + talkSeconds;
            if (!reported && talkTime >= raiseSeconds)
            {
                reported = true;
                checks.Report(found);
            }
            if (talkTime >= lowerAt + raiseSeconds)
            {
                talking = false;
                transform.SetLocalPositionAndRotation(restPosition, restRotation);
                return;
            }

            float raised = talkTime < lowerAt ? talkTime / raiseSeconds : 1f - (talkTime - lowerAt) / raiseSeconds;
            float amount = Mathf.SmoothStep(0f, 1f, raised);
            float sway = Mathf.Sin(talkTime * 13f) * Mathf.Sin(talkTime * 5f) * talkSway;
            transform.SetLocalPositionAndRotation(
                restPosition + (talkOffset + Vector3.up * sway) * amount,
                restRotation * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(talkEuler), amount));
        }

        private void HandleChanged(ScreeningCheck check) => Refresh();

        private void Refresh()
        {
            ScreeningCheck open = null;
            if (checks != null)
                foreach (var check in checks.Checks)
                    if (check.IsOpen)
                    {
                        open = check;
                        break;
                    }

            display.text = open == null ? idleText : $"{open.RoomNumber}관";
            display.color = open == null ? idleColor : callColor;
        }
    }
}
