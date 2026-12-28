using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 콘솔실 제어판에서 관 하나를 맡은 스위치. 영사 고장이나 화면 흔들림이 있으면 손잡이가 내려가고 표시등이 깜빡이며,
    /// [좌클릭]으로 올리면 고쳐진다. 평소에는 반응하지 않는다. 흔들림은 무전으로 맞게 보고한 뒤에 켜진다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ControlPanelSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private ScreenRoom room;
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private string description = "1관 영사기 복구";

        [Header("표시등")]
        [SerializeField] private Renderer lamp;
        [SerializeField] private Material normalMaterial;
        [SerializeField] private Material faultMaterial;
        [SerializeField] private Material offMaterial;
        [SerializeField, Min(0.05f)] private float blinkSeconds = 0.35f;

        [Header("손잡이")]
        [SerializeField] private Transform lever;
        [Tooltip("고장 났을 때 로컬 X축으로 도는 각도")]
        [SerializeField] private float trippedAngle = 60f;
        [SerializeField, Min(1f)] private float degreesPerSecond = 400f;

        private HighlightEffect highlight;
        private Quaternion restRotation;
        private float angle;

        public string KeyHint => "좌클릭";
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake() => restRotation = lever.localRotation;

        public bool CanInteract(PlayerHands hands) => NeedsWork;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.Click) return false;
            if (room.IsFaulted) return incidents.RepairProjector(room);
            return checks.Fix(room, CheckKind.Screen);
        }

        private bool NeedsWork => room.IsFaulted || checks.NeedsFix(room, CheckKind.Screen);

        private void Update()
        {
            bool needsWork = NeedsWork;
            Material next = !needsWork ? normalMaterial
                : Mathf.Repeat(Time.time, blinkSeconds * 2f) < blinkSeconds ? faultMaterial : offMaterial;
            if (lamp.sharedMaterial != next) lamp.sharedMaterial = next;

            float target = needsWork ? trippedAngle : 0f;
            if (angle == target) return;
            angle = Mathf.MoveTowards(angle, target, degreesPerSecond * Time.deltaTime);
            lever.localRotation = restRotation * Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
