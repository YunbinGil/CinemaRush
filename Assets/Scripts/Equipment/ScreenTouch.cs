using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 커서가 잠긴 1인칭 상태에서 조준점을 손가락처럼 써서 월드 화면을 만진다(확대하지 않고 바로 터치).
    /// 눌렀다 떼면 버튼을 누르고(버튼이 아니면 확대), 누른 채 시점을 움직이면 목록이나 스크롤바를 끈다.
    /// </summary>
    public class ScreenTouch : MonoBehaviour
    {
        [SerializeField] private GraphicRaycaster raycaster;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private MonitorZoomView zoomView;
        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("누른 채 화면 위에서 이만큼(캔버스 단위) 움직이면 터치가 아니라 드래그로 본다")]
        [SerializeField, Min(0f)] private float dragThreshold = 20f;

        private readonly List<RaycastResult> results = new List<RaycastResult>();
        private InputAction clickAction;
        private PointerEventData pointer;
        private Button pressedButton;
        private GameObject dragTarget;
        private Vector2 pressPoint;
        private bool pressing;
        private bool dragging;

        /// <summary>조준점 아래에 지금 누를 수 있는 버튼이 있는지.</summary>
        public bool IsAimingButton => Find(out Button button) && button != null && button.IsInteractable();

        private void Awake() => clickAction = inputActions.FindAction("Player/Attack", true);

        private void OnDisable() => Cancel();

        /// <summary>좌클릭을 누른 순간 부른다. 무엇을 할지는 뗄 때 정해진다.</summary>
        public void BeginPress()
        {
            if (!Find(out pressedButton) || !TryLocalPoint(out pressPoint))
            {
                zoomView.Open();
                return;
            }
            pressing = true;
            dragging = false;
            pointer.button = PointerEventData.InputButton.Left;
            pointer.pointerPressRaycast = results[0];
            pointer.pressPosition = pointer.position;
            // 스크롤바에서 누르기 시작했으면 목록 대신 스크롤바를 끈다.
            var scrollbar = results[0].gameObject.GetComponentInParent<Scrollbar>();
            dragTarget = scrollbar != null ? scrollbar.gameObject : scroll.gameObject;
        }

        // 시점 회전이 끝난 뒤의 조준점으로 끌어야 한 프레임 늦지 않는다.
        private void LateUpdate()
        {
            if (!pressing) return;

            if (!raycaster.isActiveAndEnabled)
            {
                Cancel();
                return;
            }

            if (!dragging && TryLocalPoint(out Vector2 point) && Vector2.Distance(point, pressPoint) > dragThreshold)
            {
                dragging = true;
                ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.initializePotentialDrag);
                ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.beginDragHandler);
            }
            // 화면 좌표는 가운데 그대로지만 카메라가 돌아서 화면 위의 위치가 바뀐다.
            if (dragging) ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.dragHandler);

            if (clickAction.IsPressed()) return;

            bool tapped = !dragging;
            Cancel();
            if (!tapped) return;

            // 누른 버튼 위에서 뗐을 때만 누른 것으로 친다. 버튼이 아닌 곳은 확대한다.
            if (pressedButton == null) zoomView.Open();
            else if (Find(out Button released) && released == pressedButton)
                ExecuteEvents.Execute(pressedButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private void Cancel()
        {
            if (dragging) ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.endDragHandler);
            pressing = false;
            dragging = false;
        }

        // 조준점이 화면 위에 있으면 true. 버튼이 아닌 곳이면 button은 null.
        private bool Find(out Button button)
        {
            button = null;
            Camera view = raycaster.GetComponent<Canvas>().worldCamera;
            if (view == null || EventSystem.current == null || !raycaster.isActiveAndEnabled) return false;

            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = view.pixelRect.center;
            results.Clear();
            raycaster.Raycast(pointer, results);
            // 맨 위에 그려진 것만 본다. 글자가 버튼 위에 있으면 부모 버튼을 찾는다.
            if (results.Count == 0) return false;
            button = results[0].gameObject.GetComponentInParent<Button>();
            return true;
        }

        private bool TryLocalPoint(out Vector2 point) => RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)raycaster.transform, pointer.position, raycaster.GetComponent<Canvas>().worldCamera, out point);
    }
}
