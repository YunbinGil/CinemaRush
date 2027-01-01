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
    /// 팝콘이 눅눅하다며 바꿔 달라는 손님 한 명을 맡는다. 말한 크기의 팝콘통을 새로 퍼 담아 건네면 끝난다.
    /// 오리지널 팝콘만 쓴다. 다른 맛을 추가할 때는 남은 팝콘을 세는 곳(<see cref="CanServe"/>)에서 그 맛의 팝퍼기와 통을 빼야 한다.
    /// 한 번에 한 명만 온다.
    /// 통이나 옥수수가 없어 해결할 수 없으면 오지 않고, 온 뒤에 그렇게 되면 불이익 없이 돌아간다.
    /// </summary>
    public class PopcornComplaintManager : MonoBehaviour
    {
        private enum Phase { None, Coming, Waiting }

        // 퍼담고 남는 몇 알의 계산 오차(통 수).
        private const float Tolerance = 0.02f;

        [SerializeField] private PopcornComplaintSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private CounterLine counterLine;

        // 손님이 올 예정인 상영과 그 시각.
        private readonly Dictionary<ScreeningSession, float> planned = new Dictionary<ScreeningSession, float>();
        private readonly List<ScreeningSession> due = new List<ScreeningSession>();

        private Phase phase;
        private Customer customer;
        private BucketSize wanted;
        private float patienceLeft;
        private float repeatIn;
        private float checkIn;
        private readonly List<BucketSize> servable = new List<BucketSize>();

        /// <summary>켜면 저절로 오지 않는다(튜토리얼).</summary>
        public bool RandomSuspended { get; set; }

        private void OnEnable()
        {
            screening.OnScreeningStarted += HandleStarted;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            screening.OnScreeningStarted -= HandleStarted;
            gameManager.OnStateChanged -= HandleState;
        }

        private void Update()
        {
            TickPlans();

            if (phase != Phase.None && timeManager.IsRunning) TickSupplies();

            if (phase == Phase.Coming && customer.State == CustomerState.Waiting && counterLine.IsFront(customer)) Arrive();
            else if (phase == Phase.Waiting) TickWaiting();
        }

        /// <summary>디버그: 바로 한 명을 부른다. 영업 중이 아니거나 이미 있으면 false.</summary>
        public bool DebugCall()
        {
            if (phase != Phase.None || gameManager.State != DayState.Open) return false;
            return Begin();
        }

        private void HandleStarted(ScreeningSession started)
        {
            if (RandomSuspended || Random.value >= balance.PopcornComplaintChance) return;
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

        // 지금 해결할 수 있는 크기가 없으면 아무도 부르지 않고 false.
        private bool Begin()
        {
            servable.Clear();
            if (CanServe(BucketSize.Large)) servable.Add(BucketSize.Large);
            if (CanServe(BucketSize.Regular)) servable.Add(BucketSize.Regular);
            if (servable.Count == 0) return false;

            phase = Phase.Coming;
            wanted = servable[Random.Range(0, servable.Count)];
            checkIn = ComplaintSupplies.CheckSeconds;
            patienceLeft = settings.PatienceSeconds;
            customer = spawner.Rent();
            customer.Hold(MakeSoggy());
            counterLine.Join(customer, () => patienceLeft / settings.PatienceSeconds);
            return true;
        }

        // 이미 가득 담은 통이 있거나, 담을 통과 채울 팝콘(또는 새로 튀길 옥수수)이 남아 있는지.
        private bool CanServe(BucketSize size)
        {
            // 가장 많이 담긴 통. 없고 재고도 없으면 -1.
            float most = ComplaintSupplies.InStock(size == BucketSize.Large ? settings.LargeBucket : settings.RegularBucket) ? 0f : -1f;
            bool full = ComplaintSupplies.AnyOut(pickup =>
            {
                if (!pickup.TryGetComponent(out PopcornBucket bucket) || bucket.Size != size) return false;
                if (bucket.IsFilled) return pickup.Item == settings.Popcorn(size);
                most = Mathf.Max(most, bucket.Fill);
                return false;
            });
            if (full) return true;
            if (most < 0f) return false;

            if (ComplaintSupplies.InStock(settings.Corn)
                || ComplaintSupplies.AnyOut(pickup => pickup.TryGetComponent(out CornCup cup) && cup.Points > 0)) return true;

            float left = 0f;
            foreach (var popper in FindObjectsByType<Popper>()) left += popper.BucketsLeft(size);
            return left >= 1f - most - Tolerance;
        }

        private void TickSupplies()
        {
            checkIn -= Time.deltaTime;
            if (checkIn > 0f) return;
            checkIn = ComplaintSupplies.CheckSeconds;
            if (!CanServe(wanted)) Dismiss(settings.UnavailableLine);
        }

        // 해결할 수 없게 된 손님은 평점과 정산에 남기지 않고 돌려보낸다.
        private void Dismiss(string line)
        {
            var leaving = customer;
            Forget();
            leaving.CancelAwait();
            spawner.SendOut(leaving);
            leaving.Say(line, settings.LineSeconds);
        }

        // 보여 주기만 하는 가득 찬 통. 조준하거나 주울 수 없게 충돌체와 물리를 끈다.
        private GameObject MakeSoggy()
        {
            var data = wanted == BucketSize.Large ? settings.LargeBucket : settings.RegularBucket;
            var view = Instantiate(data.Prefab);
            if (view.TryGetComponent(out PopcornBucket bucket)) bucket.AddFill(1f);
            foreach (var part in view.GetComponentsInChildren<Collider>(true)) part.enabled = false;
            if (view.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            return view;
        }

        private void Arrive()
        {
            phase = Phase.Waiting;
            customer.Request.Show(settings.Icon);
            customer.Await(InteractKey.F, settings.Prompt, HoldsWanted, Receive);
            SayRequest();
        }

        private void SayRequest()
        {
            repeatIn = settings.RepeatSeconds;
            customer.Say(wanted == BucketSize.Large ? settings.LargeLine : settings.RegularLine, settings.LineSeconds);
        }

        // 말한 크기의 오리지널 팝콘을 들고 있는지.
        private bool HoldsWanted(PlayerHands holder) =>
            holder.HasMainItem && holder.Inventory.MainSlot.Data == settings.Popcorn(wanted)
            && holder.Inventory.MainSlot.View.TryGetComponent(out PopcornBucket bucket)
            && bucket.IsFilled && !bucket.IsBusy;

        private void Receive(PlayerHands holder)
        {
            holder.ConsumeMain();
            settlement.RecordIncident(IncidentType.RefillComplaint, true, balance.RefillResolvedStars);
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

            settlement.RecordIncident(IncidentType.RefillComplaint, false, balance.RefillGaveUpStars);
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
