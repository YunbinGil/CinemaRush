using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 음료 맛이 이상하다는 손님 한 명을 맡는다. 말에 맞는 통을 갈아 끼우고(<see cref="RefillSlot"/>) 새 탄산 컵을 건네면 끝난다.
    /// 한 번에 한 명만 온다.
    /// </summary>
    public class DrinkComplaintManager : MonoBehaviour
    {
        private enum Phase { None, Coming, Waiting }

        [SerializeField] private DrinkComplaintSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private CounterLine counterLine;
        [SerializeField] private RefillSlot[] slots;

        // 손님이 올 예정인 상영과 그 시각.
        private readonly Dictionary<ScreeningSession, float> planned = new Dictionary<ScreeningSession, float>();
        private readonly List<ScreeningSession> due = new List<ScreeningSession>();

        private Phase phase;
        private Customer customer;
        private RefillType wanted;
        private bool replaced;
        private float patienceLeft;
        private float repeatIn;

        /// <summary>켜면 저절로 오지 않는다(튜토리얼).</summary>
        public bool RandomSuspended { get; set; }

        private void OnEnable()
        {
            screening.OnScreeningStarted += HandleStarted;
            gameManager.OnStateChanged += HandleState;
            foreach (var slot in slots) slot.Replaced += HandleReplaced;
        }

        private void OnDisable()
        {
            screening.OnScreeningStarted -= HandleStarted;
            gameManager.OnStateChanged -= HandleState;
            foreach (var slot in slots) slot.Replaced -= HandleReplaced;
        }

        private void Update()
        {
            TickPlans();

            if (phase == Phase.Coming && customer.State == CustomerState.Waiting && counterLine.IsFront(customer)) Arrive();
            else if (phase == Phase.Waiting) TickWaiting();
        }

        /// <summary>디버그: 바로 한 명을 부른다. 영업 중이 아니거나 이미 있으면 false.</summary>
        public bool DebugCall()
        {
            if (phase != Phase.None || gameManager.State != DayState.Open) return false;
            Begin();
            return true;
        }

        private void HandleStarted(ScreeningSession started)
        {
            if (RandomSuspended || Random.value >= balance.DrinkComplaintChance) return;
            planned[started] = Random.Range(settings.VisitWindow.x, settings.VisitWindow.y);
        }

        private void TickPlans()
        {
            foreach (var plan in planned)
                if (plan.Key.Clock >= plan.Value) due.Add(plan.Key);
            foreach (var next in due)
            {
                planned.Remove(next);
                if (phase == Phase.None && gameManager.State == DayState.Open) Begin();
            }
            due.Clear();
        }

        private void Begin()
        {
            phase = Phase.Coming;
            wanted = slots[Random.Range(0, slots.Length)].Type;
            replaced = false;
            patienceLeft = settings.PatienceSeconds;
            customer = spawner.Rent();
            customer.Hold(MakeCup(), cup: true);
            counterLine.Join(customer, () => patienceLeft / settings.PatienceSeconds);
        }

        // 보여 주기만 하는 컵. 조준하거나 주울 수 없게 충돌체와 물리를 끈다.
        private GameObject MakeCup()
        {
            var view = Instantiate(settings.Soda.Prefab);
            if (view.TryGetComponent(out SodaCup cup)) cup.AttachLid();   // 손님이 가져온 것은 뚜껑까지 덮인 컵이다.
            foreach (var part in view.GetComponentsInChildren<Collider>(true)) part.enabled = false;
            if (view.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            return view;
        }

        private void HandleReplaced(RefillType type)
        {
            if (phase != Phase.None && type == wanted) replaced = true;
        }

        private void Arrive()
        {
            phase = Phase.Waiting;
            customer.Request.Show(settings.Icon);
            customer.Await(InteractKey.F, settings.Prompt, HoldsNewCup, Receive);
            SayRequest();
        }

        private void SayRequest()
        {
            repeatIn = settings.RepeatSeconds;
            customer.Say(settings.ComplaintLine(wanted), settings.LineSeconds);
        }

        // 통을 갈아 끼운 뒤에 뚜껑까지 덮은 탄산 컵을 들고 있는지.
        private bool HoldsNewCup(PlayerHands holder) =>
            replaced && holder.HasMainItem && holder.Inventory.MainSlot.Data == settings.Soda;

        private void Receive(PlayerHands holder)
        {
            holder.ConsumeMain();
            settlement.RecordIncident(IncidentType.RefillComplaint, true, balance.DrinkResolvedStars);
            Leave(true, settings.ThanksLine);
        }

        private void TickWaiting()
        {
            if (!timeManager.IsRunning) return;

            patienceLeft -= Time.deltaTime;
            customer.Request.SetPatience(patienceLeft / settings.PatienceSeconds);
            repeatIn -= Time.deltaTime;
            if (repeatIn <= 0f) SayRequest();
            if (patienceLeft > 0f) return;

            settlement.RecordIncident(IncidentType.RefillComplaint, false, balance.DrinkGaveUpStars);
            Leave(false, settings.GiveUpLine);
        }

        private void Leave(bool satisfied, string line)
        {
            var leaving = customer;
            Forget();
            leaving.CancelAwait();
            spawner.SendOut(leaving);
            leaving.Say(line, settings.LineSeconds);
            leaving.Farewell(satisfied);
            leaving.ShowResult(satisfied);
        }

        private void Forget()
        {
            phase = Phase.None;
            customer = null;
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open) return;
            // 다음 날 준비 때는 CustomerSpawner가 손님을 거둔다.
            if (next == DayState.Prep)
            {
                planned.Clear();
                Forget();
                return;
            }
            if (phase == Phase.None) return;

            // 마감에 남아 있던 손님은 탓하지 않고 돌려보낸다.
            var leaving = customer;
            Forget();
            leaving.CancelAwait();
            spawner.SendOut(leaving);
        }
    }
}
