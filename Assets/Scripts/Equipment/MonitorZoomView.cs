using System.Collections;
using CinemaRush.Player;
using CinemaRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 모니터를 크게 보는 화면. 카메라를 화면 앞으로 옮기고 커서를 풀어 버튼을 누를 수 있게 한다. [Q]로 돌아온다.
    /// 화면(주문 모니터, 관리 컴퓨터)마다 하나씩 두며, 한 번에 하나만 열린다.
    /// </summary>
    public class MonitorZoomView : MonoBehaviour
    {
        [Tooltip("모니터 화면의 캔버스. 크기와 방향으로 카메라 위치를 정한다")]
        [SerializeField] private Canvas screenCanvas;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private PlayerHands hands;
        [Tooltip("확대 중에 숨길 HUD 캔버스")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("화면이 시야에서 차지하는 비율")]
        [SerializeField, Range(0.3f, 1f)] private float screenFill = 0.88f;
        [Tooltip("안내 자리를 내려고 화면을 가운데에서 비키는 양(시야 높이 대비). +는 아래, -는 위")]
        [SerializeField, Range(-0.1f, 0.1f)] private float screenDrop;
        [SerializeField, Min(0f)] private float moveSeconds = 0.35f;

        [Tooltip("확대한 동안 나가는 키를 알려 준다")]
        [SerializeField] private HintPopup exitHint;
        [Tooltip("안내와 함께 화면 바깥을 어둡게 한다")]
        [SerializeField] private ScreenDim exitDim;

        private InputAction cancelAction;
        private Vector3 restLocalPosition;
        private Quaternion restLocalRotation;
        private bool moving;

        private static MonitorZoomView current;

        /// <summary>어느 화면이든 확대 중(이동하는 동안 포함).</summary>
        public static bool IsOpen => current != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        /// <summary>카메라가 화면 앞으로 가거나 돌아오는 중.</summary>
        public static bool IsMoving => current != null && current.moving;

        private void Awake()
        {
            cancelAction = inputActions.FindAction("Player/Cancel", true);
            screenCanvas.worldCamera = viewCamera;
        }

        private void Update()
        {
            if (current == this && !moving && !SettingsMenuUI.IsOpen && !IsTyping() && cancelAction.WasPressedThisFrame()) Close();
        }

        // 글자를 치는 중에는 q가 나가기가 아니라 글자다.
        private static bool IsTyping()
        {
            var events = EventSystem.current;
            return events != null && events.currentSelectedGameObject != null
                && events.currentSelectedGameObject.TryGetComponent(out TMP_InputField field) && field.isFocused;
        }

        public void Open()
        {
            if (IsOpen) return;
            current = this;

            // 플레이어 스크립트를 끄면 이동·시점이 멈추고 커서가 풀린다.
            playerController.enabled = false;
            playerInteractor.enabled = false;
            // PlayerInteractor가 꺼지며 입력도 꺼지므로 [Q]만 다시 켠다.
            cancelAction.Enable();
            hands.SetHandsVisible(false);
            hudCanvas.enabled = false;

            Transform view = viewCamera.transform;
            restLocalPosition = view.localPosition;
            restLocalRotation = view.localRotation;

            var rect = (RectTransform)screenCanvas.transform;
            Vector3 size = Vector3.Scale(rect.rect.size, rect.lossyScale);
            float halfTan = Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Max(size.x / viewCamera.aspect, size.y) / (2f * halfTan * screenFill);
            float viewHeight = 2f * halfTan * distance;
            if (exitDim != null) exitDim.Fit(size.x / (viewHeight * viewCamera.aspect), size.y / viewHeight, screenDrop);
            Vector3 position = rect.position - rect.forward * distance + rect.up * (screenDrop * viewHeight);
            StartCoroutine(Move(position, rect.rotation, null));
            if (exitHint != null) exitHint.Show("<b><color=#FFD91A>[Q]</color> 나가기</b>");   // 키 색은 호버 안내와 같다
        }

        /// <summary>돌아오는 연출 없이 바로 닫는다. 열려 있는 화면이 없으면 아무것도 하지 않는다.</summary>
        public static void CloseImmediately()
        {
            var view = current;
            if (view == null) return;
            view.StopAllCoroutines();
            view.moving = false;
            if (view.exitHint != null) view.exitHint.Hide();
            view.Restore();
        }

        public void Close()
        {
            if (current != this) return;
            if (exitHint != null) exitHint.Hide();
            Transform parent = viewCamera.transform.parent;
            StartCoroutine(Move(parent.TransformPoint(restLocalPosition), parent.rotation * restLocalRotation, Restore));
        }

        private void Restore()
        {
            viewCamera.transform.localPosition = restLocalPosition;
            viewCamera.transform.localRotation = restLocalRotation;
            hudCanvas.enabled = true;
            hands.SetHandsVisible(true);
            playerController.enabled = true;
            playerInteractor.enabled = true;
            current = null;
        }

        private IEnumerator Move(Vector3 position, Quaternion rotation, System.Action done)
        {
            moving = true;
            Transform view = viewCamera.transform;
            Vector3 from = view.position;
            Quaternion fromRotation = view.rotation;
            for (float t = 0f; t < moveSeconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / moveSeconds);
                view.SetPositionAndRotation(Vector3.Lerp(from, position, k), Quaternion.Slerp(fromRotation, rotation, k));
                yield return null;
            }
            view.SetPositionAndRotation(position, rotation);
            moving = false;
            done?.Invoke();
        }
    }
}
