using System;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 좌석 앞 바닥에 남은 것(팝콘, 음료, 쓰레기) 하나. 빗자루 세트를 메인 손에 들고 [E]를 누른 뒤
    /// 다 치울 때까지 계속 조준해야 한다. 시선을 떼거나 빗자루를 내려놓으면 처음부터 다시 한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class SeatMess : MonoBehaviour, IInteractable, IHeldItemAction
    {
        [SerializeField] private SeatEventKind kind;
        [Tooltip("안내 문구. 예: 팝콘 쓸기")]
        [SerializeField] private string label;
        [Tooltip("치우는 동안 작아지는 모형")]
        [SerializeField] private Transform visual;
        [Tooltip("다 치우기 직전의 크기 비율")]
        [SerializeField, Range(0f, 1f)] private float sweptScale = 0.25f;
        [Tooltip("조준이 이 시간(초)보다 오래 벗어나면 그만둔다")]
        [SerializeField, Min(0f)] private float aimGrace = 0.15f;

        private HighlightEffect highlight;
        private PlayerInteractor worker;
        private Broom broom;
        private Seat seat;
        private float seconds;
        private float worked;
        private float aimLost;
        private bool hasBroom;

        public SeatEventKind Kind => kind;
        public string KeyHint => "E";
        public string Description => worker != null ? "치우는 중" : hasBroom ? label : noBroomLabel ??= $"{label} (빗자루 필요)";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private string noBroomLabel;

        /// <summary>다 치웠을 때. 오브젝트는 곧바로 사라진다.</summary>
        public event Action<SeatMess> Cleaned;

        /// <summary>좌석에 남긴다. <paramref name="cleanSeconds"/>는 치우는 데 걸리는 시간이다.</summary>
        public void Place(Seat owner, float cleanSeconds)
        {
            seat = owner;
            seconds = cleanSeconds;
            seat.Add(this);
        }

        public bool CanInteract(PlayerHands hands)
        {
            hasBroom = Broom.InMainHand(hands) != null;
            return true;
        }

        // 빗자루로 치우므로 빈손 누르기 동작을 하지 않는다.
        public bool UsesHeldItem(InteractKey key) => key == InteractKey.E && hasBroom;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.E) return false;
            if (worker != null) return true;

            broom = Broom.InMainHand(player.Hands);
            if (broom == null) return true;
            worker = player;
            worked = aimLost = 0f;
            broom.Sweeping = true;
            return true;
        }

        private void Update()
        {
            if (worker == null) return;

            var aimed = worker.AimedCollider;
            aimLost = aimed != null && aimed.transform.IsChildOf(transform) ? 0f : aimLost + Time.deltaTime;
            if (aimLost > aimGrace || Broom.InMainHand(worker.Hands) != broom)
            {
                Stop();
                visual.localScale = Vector3.one;
                return;
            }

            worked += Time.deltaTime;
            if (worked >= seconds) Finish();
            else visual.localScale = Vector3.one * Mathf.Lerp(1f, sweptScale, worked / seconds);
        }

        /// <summary>바로 다 치운 것으로 한다.</summary>
        public void Finish()
        {
            Remove();
            Cleaned?.Invoke(this);
        }

        /// <summary>치운 것으로 세지 않고 없앤다(다음 날 준비).</summary>
        public void Remove()
        {
            Stop();
            seat.Remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Stop()
        {
            if (broom != null) broom.Sweeping = false;
            worker = null;
            broom = null;
        }
    }
}
