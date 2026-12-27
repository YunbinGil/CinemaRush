using CinemaRush.Interaction;
using TMPro;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>무전기. 손에 들고 [좌클릭]하면 잰 온도를 보고한다. 남은 점검이 있으면 액정에 관 번호를 띄운다.</summary>
    public class Radio : MonoBehaviour, IHeldUsable, IHandOffset
    {
        [SerializeField] private TMP_Text display;
        [Tooltip("점검이 없을 때 액정에 띄우는 글")]
        [SerializeField] private string idleText = "CH2";
        [SerializeField] private Color idleColor = Color.white;
        [Tooltip("점검이 남았을 때의 글자색")]
        [SerializeField] private Color callColor = new Color(1f, 0.82f, 0.05f);
        [Tooltip("손을 옮기는 값(손 위치 기준)")]
        [SerializeField] private Vector3 handOffset;

        private ScreeningCheckManager checks;

        public Vector3 HandOffset => handOffset;

        private void Awake() => checks = FindAnyObjectByType<ScreeningCheckManager>();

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
            if (checks == null) return;
            checks.Changed -= HandleChanged;
            checks.Cleared -= Refresh;
        }

        public void Use(Transform view)
        {
            if (checks != null) checks.Report();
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
