using System;
using System.Collections;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using CinemaRush.UI;
using UnityEngine;
using UnityEngine.AI;

namespace CinemaRush.Customers
{
    public enum CustomerState
    {
        /// <summary>대기 자리로 걸어간다.</summary>
        Entering,
        /// <summary>픽업대 근처에서 호출을 기다린다.</summary>
        Waiting,
        /// <summary>입장 줄의 자리에 선다(#17).</summary>
        Queueing,
        /// <summary>호출되어 픽업대로 걸어간다.</summary>
        ToPickup,
        /// <summary>받았거나 화가 난 반응을 하고 돌아선다.</summary>
        Receiving,
        /// <summary>출구로 걸어간다.</summary>
        Leaving,
        /// <summary>정해 준 곳으로 걸어간다(검표, 게이트, 좌석).</summary>
        Walking,
        /// <summary>좌석에 앉아 있거나 앉고 일어서는 중.</summary>
        Seated,
        /// <summary>카운터 앞이나 주방에서 난동을 부린다(진상 손님).</summary>
        Ranting,
        /// <summary>맞고 버틴 뒤 반격하는 중.</summary>
        FightingBack,
        /// <summary>맞고 쓰러졌다가 일어나는 중.</summary>
        KnockedDown,
        /// <summary>플레이어를 따라 걷는다(길 안내).</summary>
        Following,
    }

    /// <summary>
    /// 손님 한 명의 상태. 어디로 갈지는 <see cref="CustomerSpawner"/>가 정하고,
    /// 외형은 <see cref="CustomerAppearance"/>, 클립 재생은 <see cref="CustomerAnimator"/>가 맡는다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public partial class Customer : MonoBehaviour, IInteractable, IPunchTarget
    {
        private const float ArriveTolerance = 0.05f;
        private const float MovingSpeed = 0.2f;
        private const float FacedAngle = 1f;

        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private CustomerAppearance appearance;
        [SerializeField] private CustomerAnimator animator;
        [SerializeField] private ServeResultPopup resultPopup;
        [Tooltip("평소에는 트리거(문만 감지). 검표나 물건을 기다릴 때만 조준할 수 있게 푼다")]
        [SerializeField] private CapsuleCollider body;
        [SerializeField] private SeatedArms arms;
        [SerializeField] private RequestBubble request;
        [SerializeField] private SpeechBubble speech;
        [SerializeField] private HeadGlance glance;

        private CustomerSettings settings;
        private CustomerAnimationSet animations;
        private PickupCrowd crowd;
        // 누워서 자리를 넓게 차지하는 동안, 걸을 때의 값을 적어 둔다.
        private bool takingSpace;
        private float walkRadius;
        private int walkPriority;
        private Func<float> patienceLeft;
        private Func<Vector3, Quaternion> lookFrom;
        private Action arrived;
        private Quaternion facing;
        private float travelled;
        private float lookIn;
        private float actIn;
        // 난동을 부리는 손님. 없으면 null.
        private Customer spectacle;
        private float gawkIn;
        // 난동 중에 말을 걸어온 매니저. 없으면 null.
        private Customer partner;
        private CustomerAnimationSet.Action[] rants;
        private Vector2 rantPause;
        // 걷기 전에 갈 방향으로 먼저 도는 중.
        private bool departing;

        private bool leaving;
        private CustomerAnimationSet.Action[] farewell;
        private Vector3 exit;
        private Action<Customer> exited;
        // 플레이어가 응대하면 부를 것(검표, 분실물). null이면 기다리는 것이 없다.
        private Action<PlayerHands> served;
        private Func<PlayerHands, bool> canServe;
        private string servePrompt;
        private InteractKey serveKey;

        public CustomerState State { get; private set; }

        public CustomerAppearance Appearance => appearance;

        /// <summary>줄의 자리에 다 걸어가 섰는지.</summary>
        public bool Settled { get; private set; }

        public string KeyHint => serveKey switch
        {
            InteractKey.F => "F",
            InteractKey.Click => "좌클릭",
            _ => "E",
        };
        public string Description => servePrompt;
        public HighlightEffect Highlight => null;
        public bool CanInteract(PlayerHands hands) => served != null && (canServe == null || canServe(hands));

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != serveKey || !CanInteract(player.Hands)) return false;
            served(player.Hands);
            return true;
        }

        /// <summary>머리 위 말풍선. <see cref="CancelAwait"/>가 함께 숨긴다.</summary>
        public RequestBubble Request => request;

        /// <summary>풀에서 꺼낸 직후 부른다. 외형을 새로 고르고 입구에 놓아 켠다.</summary>
        public void Spawn(CustomerSettings customerSettings, CustomerAnimationSet animationSet, PickupCrowd pickupCrowd,
            Vector3 position, Quaternion rotation, bool maleOnly = false)
        {
            settings = customerSettings;
            animations = animationSet;
            crowd = pickupCrowd;
            arrived = null;
            exited = null;
            leaving = false;
            farewell = null;
            kitchen = null;
            leader = null;
            SetVisible(true);
            State = CustomerState.Entering;
            Settled = false;
            StopAllCoroutines();
            CancelAwait();
            agent.enabled = true;
            GiveBackSpace();
            arms.Clear();
            DropHeld();

            resultPopup.Hide();
            speech.Hide();
            spectacle = null;
            partner = null;
            glance.Clear();
            appearance.Randomize(maleOnly);
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
            animator.ResetFor(animations, appearance.Female);
            agent.Warp(position);
            agent.speed = settings.WalkSpeed;
        }

        /// <summary>
        /// 대기 자리로 간다. <paramref name="look"/>은 서 있는 위치에서 바라볼 방향을 주며, 기다리는 동안 가끔 다시 묻는다.
        /// <paramref name="patience"/>는 남은 인내심 비율(0~1)이다.
        /// </summary>
        public void Enter(Vector3 spot, Func<Vector3, Quaternion> look, Func<float> patience)
        {
            lookFrom = look;
            patienceLeft = patience;
            Walk(CustomerState.Entering, spot, look(spot), () =>
            {
                State = CustomerState.Waiting;
                lookIn = settings.NextLookInterval();
                actIn = animations.NextInterval(false);
            });
        }

        /// <summary>줄의 자리로 옮겨 선다.</summary>
        public void Queue(Vector3 slot, Quaternion look) => Walk(CustomerState.Queueing, slot, look, () => Settled = true);

        /// <summary>정해 준 곳으로 걸어가고, 도착하면 <paramref name="onArrived"/>를 한 번 부른다.</summary>
        public void WalkTo(Vector3 point, Quaternion look, Action onArrived) => Walk(CustomerState.Walking, point, look, onArrived);

        /// <summary>
        /// <paramref name="spot"/>으로 가서 <paramref name="actions"/>를 돌아가며 한다. 떠나보낼 때까지 그치지 않는다.
        /// 도착하면 <paramref name="onStarted"/>를 한 번 부른다.
        /// </summary>
        public void Rant(Vector3 spot, Quaternion look, CustomerAnimationSet.Action[] actions, Vector2 pause, Action onStarted)
        {
            // 하던 동작이 있으면 끊고 걷는다.
            animator.Interrupt(() => Walk(CustomerState.Walking, spot, look, () =>
            {
                rants = actions;
                rantPause = pause;
                State = CustomerState.Ranting;
                actIn = 0f;
                onStarted();
            }));
        }

        /// <summary>떠날 때까지 이 걸음으로 걷는다.</summary>
        public void SetGait(AnimationClip walk, float speed, float playbackSpeed)
        {
            agent.speed = speed;
            animator.SetWalk(walk, playbackSpeed);
        }

        /// <summary>누워 있는 동안 다른 손님이 <paramref name="radius"/>(m)만큼 돌아가게 한다. 다시 걸으면 풀린다.</summary>
        public void TakeSpace(float radius)
        {
            if (!takingSpace)
            {
                walkRadius = agent.radius;
                walkPriority = agent.avoidancePriority;
                takingSpace = true;
            }
            agent.radius = radius;
            agent.avoidancePriority = 0;
        }

        private void GiveBackSpace()
        {
            if (!takingSpace) return;
            takingSpace = false;
            agent.radius = walkRadius;
            agent.avoidancePriority = walkPriority;
        }

        /// <summary>맞고 쓰러진다. 다시 일어나면 <paramref name="onStood"/>를 부른다.</summary>
        public void KnockDown(Action onStood)
        {
            CancelAwait();
            Stop();
            State = CustomerState.KnockedDown;
            animator.Moving = false;
            if (kitchen != null)
            {
                StopAllCoroutines();
                StartCoroutine(TurnAlongLane());
            }
            animator.Play(animations.Punched, () => animator.Play(animations.KnockedDown, onStood));
        }

        /// <summary>근처에서 <paramref name="other"/>가 난동을 부리는 동안 가끔 쳐다본다. null이면 그만둔다.</summary>
        public void Gawk(Customer other)
        {
            spectacle = other;
            gawkIn = settings.NextGawkReaction();
            if (other == null) glance.Release();
            else if (State == CustomerState.Waiting) lookIn = Mathf.Min(lookIn, gawkIn);
        }

        /// <summary>눈높이에서 <paramref name="other"/>까지 가리는 것이 없는지. 손님의 몸은 평소 트리거라서 가리지 않는다.</summary>
        public bool HasSightOf(Customer other)
        {
            Vector3 eye = Vector3.up * settings.EyeHeight;
            // 상대가 응대를 기다리는 중이면 몸이 트리거가 아니므로, 상대의 몸에 닿은 것은 본 것으로 친다.
            return !Physics.Linecast(transform.position + eye, other.transform.position + eye, out var hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider == other.body;
        }

        /// <summary>난동에 고개를 돌려 쳐다보는 중인지.</summary>
        public bool IsGawking => spectacle != null && glance.Facing;

        private bool CanGawk() =>
            spectacle != null
            && (spectacle.transform.position - transform.position).sqrMagnitude <= settings.GawkDistance * settings.GawkDistance
            && HasSightOf(spectacle);

        private void TickGawk()
        {
            if (spectacle == null) return;
            // 플레이어나 카운터를 상대하는 중에는 한눈팔지 않는다.
            if (State != CustomerState.Entering && State != CustomerState.Waiting && State != CustomerState.Queueing
                && State != CustomerState.Walking && State != CustomerState.Leaving)
            {
                glance.Release();
                return;
            }
            if (glance.Looking) return;

            gawkIn -= Time.deltaTime;
            if (gawkIn > 0f) return;
            gawkIn = settings.NextGawkPause();
            if (glance.CanReach(spectacle.transform.position) && CanGawk())
                glance.Look(spectacle.glance.Head, settings.NextGawkSeconds());
        }

        /// <summary>난동을 부리면서 <paramref name="other"/>를 상대한다. 누워 있지 않으면 그쪽으로 돌아서고, 자리를 옮기지 않는다.</summary>
        public void TalkWith(Customer other)
        {
            partner = other;
            speech.Hide();
            if (!takingSpace) facing = Facing(other.transform.position - transform.position);
        }

        /// <summary>머리 위 말풍선으로 말한다.</summary>
        public void Say(string line, float seconds) => speech.Say(line, seconds);

        /// <summary>말풍선을 바로 끈다.</summary>
        public void Hush() => speech.Hide();

        /// <summary>
        /// 맞고 버틴 뒤 <paramref name="opponent"/>에게 발차기를 한다. 발이 닿을 때 <paramref name="onHit"/>을,
        /// 다 차면 하던 난동으로 돌아가며 <paramref name="onDone"/>을 부른다. 그 사이에 떠나보내면 둘 다 부르지 않는다.
        /// </summary>
        public void FightBack(RudeCustomerData kind, Transform opponent, Action onHit, Action onDone)
        {
            CancelAwait();
            Stop();
            State = CustomerState.FightingBack;
            animator.Moving = false;
            StartCoroutine(Kick(kind, opponent, onHit, onDone));
        }

        private IEnumerator Kick(RudeCustomerData kind, Transform opponent, Action onHit, Action onDone)
        {
            animator.Play(kind.Withstand, null);
            while (animator.Busy) yield return null;

            animator.Play(kind.Kick, null);
            for (float t = 0f; t < kind.KickHitDelay; t += Time.deltaTime)
            {
                var aim = Facing(opponent.position - transform.position) * Quaternion.Euler(0f, kind.KickAngle, 0f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, aim, agent.angularSpeed * Time.deltaTime);
                yield return null;
            }
            onHit();
            while (animator.Busy) yield return null;

            State = CustomerState.Ranting;
            actIn = 0f;
            onDone();
        }

        /// <summary>검표를 기다린다. 플레이어가 조준해 통과시키면 <paramref name="onPass"/>를 부른다.</summary>
        public void AwaitCheck(string prompt, Action onCheck) => Await(InteractKey.E, prompt, null, _ => onCheck());

        /// <summary>
        /// 플레이어의 응대를 기다린다. <paramref name="can"/>이 참일 때(null이면 언제나) 조준하면 <paramref name="prompt"/>가 뜨고,
        /// <paramref name="key"/>를 누르면 <paramref name="onServed"/>를 부른다.
        /// </summary>
        public void Await(InteractKey key, string prompt, Func<PlayerHands, bool> can, Action<PlayerHands> onServed)
        {
            serveKey = key;
            servePrompt = prompt;
            canServe = can;
            served = onServed;
            body.isTrigger = false;
        }

        public void CancelAwait()
        {
            served = null;
            canServe = null;
            request.Hide();
            body.isTrigger = true;
        }

        /// <summary>
        /// <paramref name="stand"/>까지 걸어가 <paramref name="look"/>을 보고 돌아선 뒤 <paramref name="seat"/>에 앉고,
        /// 두 손을 팔걸이의 손목 위치에 올린다. 앉기 시작할 때 <paramref name="onSat"/>을 부른다.
        /// </summary>
        public void Sit(Vector3 stand, Vector3 seat, Quaternion look, Vector3 leftWrist, Vector3 rightWrist, float slideSeconds,
            Action onSat) =>
            Walk(CustomerState.Walking, stand, look, () => StartCoroutine(SitDown(seat, look, leftWrist, rightWrist, slideSeconds, onSat)));

        /// <summary>일어나 <paramref name="stand"/>로 나온 뒤 <paramref name="onStood"/>를 부른다.</summary>
        public void StandUp(Vector3 stand, float slideSeconds, Action onStood)
        {
            StopAllCoroutines();
            StartCoroutine(Slide(stand, slideSeconds));
            arms.Release(slideSeconds);
            animator.Interrupt(() =>
            {
                StopAllCoroutines();
                transform.position = stand;
                agent.enabled = true;
                agent.Warp(stand);
                onStood();
            });
        }

        private IEnumerator SitDown(Vector3 seat, Quaternion look, Vector3 leftWrist, Vector3 rightWrist, float slideSeconds,
            Action onSat)
        {
            while (!TurnTo(look)) yield return null;

            State = CustomerState.Seated;
            onSat();
            animator.Moving = false;
            // 의자 위치는 NavMesh 밖이므로 직접 옮긴다.
            agent.enabled = false;
            animator.Play(animations.Sit, null);
            arms.Rest(leftWrist, rightWrist, slideSeconds);
            yield return Slide(seat, slideSeconds);
        }

        private IEnumerator Slide(Vector3 to, float seconds)
        {
            Vector3 from = transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            transform.position = to;
        }

        /// <summary>호출에 반응한 뒤 픽업대로 걸어온다. 도착하면 <paramref name="onArrived"/>를 한 번 부른다.</summary>
        public void CallToCounter(Vector3 point, Quaternion look, Action onArrived)
        {
            State = CustomerState.ToPickup;
            Stop();
            animator.Interrupt(() => animator.Play(CustomerAnimationSet.Pick(animations.Called, false, held == null),
                () => Walk(CustomerState.ToPickup, point, look, onArrived)));
        }

        /// <summary>출구로 나간다. 도착하면 <paramref name="onExited"/>를 부른다.</summary>
        public void Leave(Vector3 exitPoint, Action<Customer> onExited)
        {
            // 자리에 앉으러 가던 중이면 그만둔다.
            StopAllCoroutines();
            StopFollow();
            partner = null;
            exit = exitPoint;
            exited = onExited;
            if (kitchen != null)
            {
                StartCoroutine(LeaveKitchen());
                return;
            }
            // 반응(Farewell)이 이어서 정해질 수 있으므로 다음 Update에서 움직인다.
            leaving = true;
        }

        /// <summary>같은 프레임에 부른 <see cref="Leave"/>를 물린다. 이어서 <see cref="Rant"/>나 <see cref="Intrude"/>를 부른다.</summary>
        public void StayBehind()
        {
            leaving = false;
            exited = null;
            farewell = null;
            State = CustomerState.Walking;
            Stop();
        }

        /// <summary>출구로 뛰어 나간다. 도착하면 <paramref name="onExited"/>를 부른다.</summary>
        public void Flee(Vector3 exitPoint, Action<Customer> onExited)
        {
            agent.speed = settings.FleeSpeed;
            animator.Running = true;
            Leave(exitPoint, onExited);
        }

        /// <summary>떠나기 전에 할 반응을 정한다. <see cref="Leave"/>와 같은 프레임에 부른다.</summary>
        public void Farewell(bool satisfied) => farewell = satisfied ? animations.Thanks : animations.Angry;

        /// <summary>트레이를 받은 결과를 머리 위에 띄운다.</summary>
        public void ShowResult(bool success) => resultPopup.Show(success);

        private void StartLeaving()
        {
            leaving = false;
            State = CustomerState.Receiving;
            Stop();
            var reaction = farewell != null ? CustomerAnimationSet.Pick(farewell, false, held == null) : null;
            animator.Interrupt(() => animator.Play(reaction, WalkOut));
        }

        private void WalkOut() => Walk(CustomerState.Leaving, exit, transform.rotation, () => exited?.Invoke(this));

        private void Stop()
        {
            arrived = null;
            departing = false;
            animator.TurnDirection = 0;
            if (agent.enabled) agent.ResetPath();
        }

        private void Walk(CustomerState next, Vector3 destination, Quaternion look, Action onArrived)
        {
            State = next;
            Settled = false;
            facing = look;
            arrived = onArrived;
            travelled = 0f;
            departing = true;
            GiveBackSpace();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.SetDestination(destination);
        }

        // 갈 방향과 많이 어긋나 있으면 제자리에서 돌고 나서 출발한다.
        private void Depart()
        {
            if (agent.pathPending) return;

            Vector3 to = agent.steeringTarget - transform.position;
            to.y = 0f;
            // 도망갈 때는 제자리에서 돌지 않고 뛰면서 방향을 튼다.
            if (!animator.Running && to.sqrMagnitude > 0.01f)
            {
                var heading = Quaternion.LookRotation(to);
                if (Quaternion.Angle(transform.rotation, heading) > animations.StepTurnAbove)
                {
                    TurnTo(heading);
                    return;
                }
            }
            departing = false;
            animator.TurnDirection = 0;
            agent.isStopped = false;
        }

        // 크게 돌 때는 발을 옮기고, 조금이면 그냥 돌린다. 다 돌았으면 true.
        private bool TurnTo(Quaternion target)
        {
            float angle = Mathf.DeltaAngle(transform.eulerAngles.y, target.eulerAngles.y);
            if (Mathf.Abs(angle) <= FacedAngle)
            {
                animator.TurnDirection = 0;
                return true;
            }

            if (animator.TurnDirection != 0 || Mathf.Abs(angle) > animations.StepTurnAbove)
                animator.TurnDirection = angle < 0f ? -1 : 1;
            float speed = animator.TurnDirection != 0 ? animations.TurnDegreesPerSecond : settings.LookTurnSpeed;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, speed * Time.deltaTime);
            return false;
        }

        private void Update()
        {
            // 앉아 있거나 주방에 있는 동안은 에이전트를 끄고 코루틴이 움직인다.
            if (!agent.enabled) return;
            TickGawk();
            if (leaving) StartLeaving();
            if (State == CustomerState.Following)
            {
                TickFollow();
                return;
            }

            animator.Moving = !agent.isStopped && agent.velocity.sqrMagnitude > MovingSpeed * MovingSpeed;

            if (departing)
            {
                Depart();
                return;
            }

            if (arrived != null)
            {
                travelled += Time.deltaTime;
                float reach = State == CustomerState.Leaving ? settings.ExitRadius : agent.stoppingDistance + ArriveTolerance;
                bool there = !agent.pathPending && agent.remainingDistance <= reach;
                if (there || travelled >= settings.TravelTimeoutSeconds)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                    // 픽업대에서는 카운터를 정면으로 본 뒤에 받는다. 인사가 걸어온 방향으로 비뚤어지지 않게.
                    if (State == CustomerState.ToPickup && !TurnTo(facing)) return;

                    var callback = arrived;
                    arrived = null;
                    callback();
                }
                return;
            }

            if (animator.Busy) return;
            if (State == CustomerState.Waiting) TickWaiting();
            if (State == CustomerState.Ranting) TickRanting();
            // 걸음이 끝났으면 바라볼 방향으로 돌아선다.
            if (State == CustomerState.Waiting || State == CustomerState.Queueing || State == CustomerState.ToPickup)
            {
                if (!animator.Moving) TurnTo(facing);
            }
        }

        // 카운터 쪽으로 돌아선 뒤에 시작한다.
        private void TickRanting()
        {
            if (animator.Moving || !TurnTo(facing)) return;

            actIn -= Time.deltaTime;
            if (actIn > 0f) return;
            actIn = UnityEngine.Random.Range(rantPause.x, rantPause.y);
            animator.Play(CustomerAnimationSet.Pick(rants, true), null);
        }

        private void TickWaiting()
        {
            lookIn -= Time.deltaTime;
            if (lookIn <= 0f)
            {
                lookIn = settings.NextLookInterval();
                facing = UnityEngine.Random.value < settings.GawkTurnChance && CanGawk()
                    ? Facing(spectacle.transform.position - transform.position)
                    : lookFrom(transform.position);
            }

            actIn -= Time.deltaTime;
            if (actIn > 0f || animator.TurnDirection != 0) return;

            bool impatient = patienceLeft() < animations.ImpatientBelow;
            actIn = animations.NextInterval(impatient);
            bool hasRoom = crowd.HasRoom(this, animations.SpaceRadius);
            animator.Play(CustomerAnimationSet.Pick(impatient ? animations.Impatient : animations.Fidgets, hasRoom, held == null), null);
        }
    }
}
