using System;
using System.Collections;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 캐비닛(서랍장) 문과 방문을 [F]로 여닫는다. 여닫이문은 경첩 위치를 피벗으로 Y축 회전하고, 미닫이문은 옆으로 밀린다.
    /// 미닫이문은 문짝마다 이 컴포넌트를 붙이면 조준한 문짝만 움직인다.
    /// 문이 닫혀 있으면 문 콜라이더가 안쪽 물건 조준을 막고, 열면 안쪽 물건을 조준할 수 있다.
    /// 캐비닛 오브젝트(자식 콜라이더가 조준되면 부모에서 이 컴포넌트를 찾는다)에 붙인다.
    /// </summary>
    public class CabinetDoors : MonoBehaviour, IInteractable
    {
        [Serializable]
        private struct Door
        {
            [Tooltip("경첩 위치에 피벗이 있는 문 오브젝트")]
            public Transform pivot;
            [Tooltip("열 때 Y축으로 돌릴 각도(도). 바깥쪽으로 열리는 부호로 정한다")]
            public float openAngle;
            [Tooltip("미닫이문: 열었을 때 닫힌 위치에서 밀려나는 거리(부모 로컬 좌표)")]
            public Vector3 slideOffset;
        }

        [SerializeField] private Door[] doors = Array.Empty<Door>();
        [Tooltip("문이 완전히 열리거나 닫히는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float moveSeconds = 0.35f;
        [SerializeField] private string openDescription = "서랍문 열기";
        [SerializeField] private string closeDescription = "서랍문 닫기";
        [Tooltip("처음 열기 전에만 보여 줄 설명(예: 튜토리얼 시작). 비워두면 openDescription을 쓴다")]
        [SerializeField] private string firstOpenDescription = "";

        private Quaternion[] closedRotations;
        private Vector3[] closedPositions;
        private float openAmount;        // 0 = 닫힘, 1 = 열림
        private bool wantOpen;
        private Coroutine motion;
        private bool openedOnce;

        /// <summary>문을 처음 열 때 한 번만 호출한다. 튜토리얼 시작 등에 쓴다.</summary>
        public event Action FirstOpened;

        /// <summary>열리거나 닫히기 시작할 때.</summary>
        public event Action Toggled;

        public bool IsOpen => wantOpen;
        /// <summary>문이 완전히 열리거나 닫히는 데 걸리는 시간(초).</summary>
        public float MoveSeconds => moveSeconds;
        /// <summary>한 번이라도 연 적이 있는지. <see cref="FirstOpened"/>를 늦게 구독할 때 확인한다.</summary>
        public bool OpenedOnce => openedOnce;
        public string KeyHint => "F";
        public string Description => wantOpen ? closeDescription
            : !openedOnce && !string.IsNullOrEmpty(firstOpenDescription) ? firstOpenDescription
            : openDescription;
        public HighlightEffect Highlight => null;

        private void Awake()
        {
            closedRotations = new Quaternion[doors.Length];
            closedPositions = new Vector3[doors.Length];
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i].pivot == null) continue;
                closedRotations[i] = doors[i].pivot.localRotation;
                closedPositions[i] = doors[i].pivot.localPosition;
            }
        }

        public bool CanInteract(PlayerHands hands) => doors.Length > 0;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.F) return false;
            SetOpen(!wantOpen);
            return true;
        }

        /// <summary>문을 연다/닫는다. 움직이는 도중이면 현재 각도에서 방향만 바뀐다.</summary>
        public void SetOpen(bool open)
        {
            wantOpen = open;
            if (motion == null) motion = StartCoroutine(Move());
            Toggled?.Invoke();
            if (!open || openedOnce) return;
            openedOnce = true;
            FirstOpened?.Invoke();
        }

        private IEnumerator Move()
        {
            while (true)
            {
                float target = wantOpen ? 1f : 0f;
                openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / moveSeconds);
                Apply(Mathf.SmoothStep(0f, 1f, openAmount));
                if (Mathf.Approximately(openAmount, target)) break;
                yield return null;
            }
            motion = null;
        }

        private void Apply(float t)
        {
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i].pivot == null) continue;
                doors[i].pivot.localRotation = closedRotations[i] * Quaternion.Euler(0f, doors[i].openAngle * t, 0f);
                doors[i].pivot.localPosition = closedPositions[i] + doors[i].slideOffset * t;
            }
        }

        private void OnDisable() => motion = null;
    }
}
