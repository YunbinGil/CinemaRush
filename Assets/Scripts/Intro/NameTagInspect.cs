using CinemaRush.Player;
using CinemaRush.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Intro
{
    /// <summary>
    /// 명찰을 들고 [V]를 누르면 눈앞으로 들어 올려 살짝 흔들며 보여 준다. 손은 물건을 따라온다(PlayerArms).
    /// [V]나 [Q]로 내려놓는다.
    /// </summary>
    public class NameTagInspect : MonoBehaviour
    {
        [SerializeField] private PlayerHands hands;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Camera viewCamera;

        [Header("눈앞에 든 자세(카메라 기준, m)")]
        [SerializeField] private Vector3 offset = new(0f, 0.012f, 0.22f);
        [Tooltip("두께가 보이게 좌우·위아래로 기울이는 각도")]
        [SerializeField] private Vector2 sway = new(16f, 7f);
        [SerializeField, Min(0.1f)] private float swaySeconds = 3.2f;
        [SerializeField, Min(0.01f)] private float raiseSeconds = 0.22f;

        private InputAction cancelAction;
        private Transform tag;          // 들어 올리는 중인 명찰
        private Vector3 heldPosition;   // 원래 든 자세(손 위치 기준)
        private Quaternion heldRotation;
        private float raised;           // 0 = 손, 1 = 눈앞
        private float shownFor;

        private void Awake() => cancelAction = inputActions.FindAction("Player/Cancel", true);

        private void Update()
        {
            if (raised > 0f && hands.IsInspecting && !SettingsMenuUI.IsOpen && cancelAction.WasPressedThisFrame())
                hands.EndInspect();
        }

        // 시점 회전이 끝난 뒤의 카메라에 맞춘다.
        private void LateUpdate()
        {
            var main = hands.Inventory.MainSlot;
            bool isTag = main != null && main.View.TryGetComponent(out NameTag _);

            // 달아서 없어졌거나 슬롯을 바꾼 명찰은 든 자세로 바로 돌려놓는다.
            if (tag != null && (!isTag || main.View.transform != tag)) Restore();

            if (tag == null)
            {
                if (!isTag || !hands.IsInspecting) return;
                tag = main.View.transform;
                heldPosition = tag.localPosition;
                heldRotation = tag.localRotation;
                shownFor = 0f;
            }

            bool up = hands.IsInspecting;
            raised = Mathf.MoveTowards(raised, up ? 1f : 0f, Time.deltaTime / raiseSeconds);
            if (raised <= 0f)
            {
                Restore();
                return;
            }

            shownFor += Time.deltaTime;
            float phase = shownFor / swaySeconds * Mathf.PI * 2f;
            Transform view = viewCamera.transform;
            Vector3 position = view.TransformPoint(offset);
            Quaternion rotation = view.rotation
                * Quaternion.Euler(Mathf.Cos(phase) * sway.y, Mathf.Sin(phase) * sway.x, 0f);

            float t = Mathf.SmoothStep(0f, 1f, raised);
            Transform anchor = tag.parent;
            tag.SetPositionAndRotation(
                Vector3.Lerp(anchor.TransformPoint(heldPosition), position, t),
                Quaternion.Slerp(anchor.rotation * heldRotation, rotation, t));
        }

        private void Restore()
        {
            if (tag != null) tag.SetLocalPositionAndRotation(heldPosition, heldRotation);
            tag = null;
            raised = 0f;
        }
    }
}
