using System;
using System.Collections;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 캐비닛(서랍장) 문을 [F]로 여닫는다. 문은 경첩 위치를 피벗으로 Y축 회전한다.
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
        }

        [SerializeField] private Door[] doors = Array.Empty<Door>();
        [Tooltip("문이 완전히 열리거나 닫히는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float moveSeconds = 0.35f;
        [SerializeField] private string openDescription = "서랍문 열기";
        [SerializeField] private string closeDescription = "서랍문 닫기";

        private Quaternion[] closedRotations;
        private float openAmount;        // 0 = 닫힘, 1 = 열림
        private bool wantOpen;
        private Coroutine motion;

        public bool IsOpen => wantOpen;
        public string KeyHint => "F";
        public string Description => wantOpen ? closeDescription : openDescription;
        public HighlightEffect Highlight => null;

        private void Awake()
        {
            closedRotations = new Quaternion[doors.Length];
            for (int i = 0; i < doors.Length; i++)
                if (doors[i].pivot != null) closedRotations[i] = doors[i].pivot.localRotation;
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
            }
        }

        private void OnDisable() => motion = null;
    }
}
