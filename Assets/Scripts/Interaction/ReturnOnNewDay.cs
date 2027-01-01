using CinemaRush.Core;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 하나뿐인 물건(옥수수 컵 등)을 어디에 두었든 다음 날 준비를 시작하면 처음 놓여 있던 자리로 되돌린다.
    /// 거치대에 꽂는 도구는 <see cref="Screening.ToolDock"/>이 맡는다.
    /// </summary>
    public class ReturnOnNewDay : MonoBehaviour
    {
        private GameManager game;
        private PlayerHands hands;
        private Vector3 homePosition;
        private Quaternion homeRotation;

        /// <summary>돌아갈 자리가 있고, 손에 없이 그 자리를 벗어나 있는지.</summary>
        public bool IsAway => game != null && hands.IsAway(gameObject, homePosition);

        /// <summary>안내에 띄우는 물건 이름.</summary>
        public string ItemName => TryGetComponent(out ItemPickup pickup) ? pickup.DisplayName : name;

        public HomePose Home => new HomePose(transform, homePosition, homeRotation);

        public void ReturnHome()
        {
            if (game != null) hands.ReturnTo(gameObject, homePosition, homeRotation);
        }

        private void Start()
        {
            hands = FindAnyObjectByType<PlayerHands>();
            // 손에 쥐어 주거나 던지며 만든 것(디버그 스폰)은 돌아갈 자리가 없다.
            if (GetComponentInParent<PlayerHands>() != null || TryGetComponent(out Rigidbody _)) return;

            game = GameManager.Instance;
            if (game == null) return;
            homePosition = transform.position;
            homeRotation = transform.rotation;
            // 서브 칸에 든 물건은 꺼져 있어도 돌아와야 하므로 OnDisable이 아니라 OnDestroy에서 푼다.
            game.OnStateChanged += HandleState;
        }

        private void OnDestroy()
        {
            if (game != null) game.OnStateChanged -= HandleState;
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Prep) ReturnHome();
        }
    }
}
