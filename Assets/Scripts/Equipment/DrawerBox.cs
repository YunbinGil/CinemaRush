using System.Collections;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 선반에 둔 상자를 [F]로 서랍처럼 왼손으로 꺼내고 다시 넣는다.
    /// 상자 앞면을 조준할 때만 받는다. 안의 통(<see cref="SauceBin"/>)을 조준하면 통의 조작만 뜬다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class DrawerBox : MonoBehaviour, IInteractable, ILeftHandPull
    {
        [Tooltip("꺼냈을 때 넣은 자리에서 옮겨지는 거리(상자 로컬 좌표 m)")]
        [SerializeField] private Vector3 slideOffset = new Vector3(0f, 0f, -0.22f);
        [Tooltip("손이 상자에 닿을 때까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float delaySeconds = 0.12f;
        [SerializeField, Min(0.05f)] private float moveSeconds = 0.25f;

        private HighlightEffect highlight;
        private Vector3 closedPosition;
        private float openAmount;   // 0 = 넣음, 1 = 꺼냄
        private Coroutine motion;

        public bool IsOpen { get; private set; }
        public string KeyHint => "F";
        public string Description => IsOpen ? "상자 넣기" : "상자 꺼내기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake() => closedPosition = transform.localPosition;

        public bool CanInteract(PlayerHands hands) => true;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.F) return false;
            Toggle();
            return true;
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(Move());
        }

        private IEnumerator Move()
        {
            yield return new WaitForSeconds(delaySeconds);
            float target = IsOpen ? 1f : 0f;
            while (!Mathf.Approximately(openAmount, target))
            {
                openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / moveSeconds);
                transform.localPosition = closedPosition
                    + transform.localRotation * slideOffset * Mathf.SmoothStep(0f, 1f, openAmount);
                yield return null;
            }
            motion = null;
        }
    }
}
