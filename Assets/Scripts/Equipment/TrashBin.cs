using System;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 쓰레기통. 손의 물건을 [T]·[C]로 버리고 [F]로 비운다(팝퍼기 청소처럼 시간이 걸린다). 가득 차면 물건은 손에 남는다.
    /// 담긴 만큼 쓰레기 더미가 차오른다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class TrashBin : Equipment, IInteractable
    {
        [SerializeField] private TrashSettings settings;
        [Tooltip("담긴 양에 따라 차오르는 쓰레기 더미. 지금 놓인 위치가 가득 찬 상태다")]
        [SerializeField] private Transform rubbish;
        [Tooltip("하나만 담겼을 때 더미가 가득 찬 위치보다 내려가는 깊이(m)")]
        [SerializeField, Min(0f)] private float rubbishSink = 0.35f;

        private HighlightEffect highlight;
        private PlayerHands aimingHands;
        private Vector3 rubbishFullPosition;
        private int count;
        private float timer;          // 비우기 남은 시간(초)
        private int shownSeconds = -1;
        private bool describedEmptying;
        private int describedCount = -1;
        private bool describedHolding;
        private string description = string.Empty;

        /// <summary>물건을 버렸을 때. 물건은 이 뒤에 없어진다.</summary>
        public event Action<ItemInstance> ThrownAway;

        public int Count => count;
        public bool IsEmptying => State == EquipState.Working;
        public override bool ShowOnBoard => false;
        public override string StatusText => IsEmptying ? "비우는 중" : string.Empty;
        public override float TimerFill => IsEmptying ? Mathf.Clamp01(timer / settings.EmptySeconds) : 0f;
        public override int TimerSeconds => IsEmptying ? Mathf.CeilToInt(timer) : -1;
        public bool IsFull => settings != null && count >= settings.Capacity;

        private bool Holding => CanThrowAway(aimingHands);

        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());
        public string KeyHint => Holding && !IsFull && !IsEmptying ? "T·C" : "F";

        public string Description
        {
            get
            {
                // 호버 UI가 매 프레임 읽으므로 내용이 바뀔 때만 문자열을 만든다.
                if (describedCount != count || describedHolding != Holding || describedEmptying != IsEmptying)
                {
                    describedCount = count;
                    describedHolding = Holding;
                    describedEmptying = IsEmptying;
                    string fill = settings != null ? $"({count}/{settings.Capacity})" : string.Empty;
                    description = IsEmptying ? "비우는 중"
                        : IsFull ? $"가득 참 · 비우기 {fill}"
                        : !Holding ? $"비우기 {fill}"
                        : count > 0 ? $"버리기 {fill} · [F] 비우기"
                        : $"버리기 {fill}";
                }
                return description;
            }
        }

        private void Awake()
        {
            if (rubbish != null) rubbishFullPosition = rubbish.localPosition;
            RefreshRubbish();
        }

        public bool CanInteract(PlayerHands hands)
        {
            aimingHands = hands;
            return settings != null && (count > 0 || Holding);
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            aimingHands = player.Hands;
            switch (key)
            {
                case InteractKey.T:
                case InteractKey.C:
                    if (!Holding) return false;
                    TryThrowAway(player.Hands);
                    return true;   // 가득 차도 키를 먹어, 던지거나 내려놓지 않는다.
                case InteractKey.F:
                    return StartWork();
                default:
                    return false;
            }
        }

        /// <summary>손의 메인 물건을 버린다. 가득 찼거나 손이 비었으면 false.</summary>
        public bool TryThrowAway(PlayerHands hands)
        {
            if (IsEmptying || IsFull || !CanThrowAway(hands)) return false;

            ThrownAway?.Invoke(hands.Inventory.MainSlot);
            hands.ConsumeMain();
            count++;
            RefreshRubbish();
            return true;
        }

        // 도구는 하나뿐이라 버리면 되찾을 수 없고, 시트는 보관함에 꽂아야 한다.
        private static bool CanThrowAway(PlayerHands hands) =>
            hands != null && hands.HasMainItem
            && hands.Inventory.MainSlot.Data.Kind is not (ItemKind.Tool or ItemKind.Sheet or ItemKind.Refill);

        /// <summary>통 비우기를 시작한다. 비었거나 이미 비우는 중이면 false.</summary>
        public override bool StartWork()
        {
            if (settings == null || count == 0 || IsEmptying) return false;

            timer = settings.EmptySeconds;
            Progress = 0f;
            SetState(EquipState.Working);
            RefreshDisplay();
            return true;
        }

        public override void ResetForNewDay()
        {
            count = 0;
            RefreshRubbish();
            SetState(EquipState.Idle);
            RefreshDisplay();
        }

        private void Update()
        {
            if (!IsEmptying) return;

            timer -= Time.deltaTime;
            Progress = 1f - Mathf.Clamp01(timer / settings.EmptySeconds);
            if (timer <= 0f)
            {
                count = 0;
                RefreshRubbish();
                SetState(EquipState.Idle);
            }
            RefreshDisplay();
        }

        // 남은 초가 바뀔 때만 타이머 표시를 갱신한다.
        private void RefreshDisplay()
        {
            if (TimerSeconds == shownSeconds) return;
            shownSeconds = TimerSeconds;
            NotifyDisplayChanged();
        }

        private void RefreshRubbish()
        {
            if (rubbish == null || settings == null) return;

            rubbish.gameObject.SetActive(count > 0);
            float fill = settings.Capacity > 1 ? Mathf.InverseLerp(1, settings.Capacity, count) : 1f;
            // 부모가 확대돼 있어도 깊이가 m 단위가 되도록 부모 공간으로 바꾼다.
            Vector3 sink = rubbish.parent != null
                ? rubbish.parent.InverseTransformVector(Vector3.down * rubbishSink)
                : Vector3.down * rubbishSink;
            rubbish.localPosition = rubbishFullPosition + sink * (1f - fill);
        }
    }
}
