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
    }

    /// <summary>
    /// 손님 한 명의 상태. 어디로 갈지는 <see cref="CustomerSpawner"/>가 정하고,
    /// 외형은 <see cref="CustomerAppearance"/>, 클립 재생은 <see cref="CustomerAnimator"/>가 맡는다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public class Customer : MonoBehaviour, IInteractable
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

        private CustomerSettings settings;
        private CustomerAnimationSet animations;
        private PickupCrowd crowd;
        private Func<float> patienceLeft;
        private Func<Vector3, Quaternion> lookFrom;
        private Action arrived;
        private Quaternion facing;
        private float travelled;
        private float lookIn;
        private float actIn;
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

        /// <summary>줄의 자리에 다 걸어가 섰는지.</summary>
        public bool Settled { get; private set; }

        public string KeyHint => serveKey == InteractKey.F ? "F" : "E";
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
            Vector3 position, Quaternion rotation)
        {
            settings = customerSettings;
            animations = animationSet;
            crowd = pickupCrowd;
            arrived = null;
            exited = null;
            leaving = false;
            farewell = null;
            State = CustomerState.Entering;
            Settled = false;
            StopAllCoroutines();
            CancelAwait();
            agent.enabled = true;
            arms.Clear();

            resultPopup.Hide();
            appearance.Randomize();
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

        /// <summary>검표를 기다린다. 플레이어가 조준해 통과시키면 <paramref name="onPass"/>를 부른다.</summary>
        public void AwaitCheck(Action onPass) => Await(InteractKey.E, "티켓 확인 후 통과", null, _ => onPass());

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
            animator.Interrupt(() => animator.Play(CustomerAnimationSet.Pick(animations.Called, false),
                () => Walk(CustomerState.ToPickup, point, look, onArrived)));
        }

        /// <summary>출구로 나간다. 도착하면 <paramref name="onExited"/>를 부른다.</summary>
        public void Leave(Vector3 exitPoint, Action<Customer> onExited)
        {
            // 자리에 앉으러 가던 중이면 그만둔다.
            StopAllCoroutines();
            exit = exitPoint;
            exited = onExited;
            // 반응(Farewell)이 이어서 정해질 수 있으므로 다음 Update에서 움직인다.
            leaving = true;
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
            var reaction = farewell != null ? CustomerAnimationSet.Pick(farewell, false) : null;
            animator.Interrupt(() => animator.Play(reaction, WalkOut));
        }

        private void WalkOut() => Walk(CustomerState.Leaving, exit, transform.rotation, () => exited?.Invoke(this));

        private void Stop()
        {
            arrived = null;
            departing = false;
            animator.TurnDirection = 0;
            agent.ResetPath();
        }

        private void Walk(CustomerState next, Vector3 destination, Quaternion look, Action onArrived)
        {
            State = next;
            Settled = false;
            facing = look;
            arrived = onArrived;
            travelled = 0f;
            departing = true;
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
            if (to.sqrMagnitude > 0.01f)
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
            // 앉아 있는 동안은 에이전트를 끄고 코루틴이 움직인다.
            if (!agent.enabled) return;
            if (leaving) StartLeaving();

            animator.Moving = !agent.isStopped && agent.velocity.sqrMagnitude > MovingSpeed * MovingSpeed;

            if (departing)
            {
                Depart();
                return;
            }

            if (arrived != null)
            {
                travelled += Time.deltaTime;
                bool there = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + ArriveTolerance;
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
            // 걸음이 끝났으면 바라볼 방향으로 돌아선다.
            if (State == CustomerState.Waiting || State == CustomerState.Queueing || State == CustomerState.ToPickup)
            {
                if (!animator.Moving) TurnTo(facing);
            }
        }

        private void TickWaiting()
        {
            lookIn -= Time.deltaTime;
            if (lookIn <= 0f)
            {
                lookIn = settings.NextLookInterval();
                facing = lookFrom(transform.position);
            }

            actIn -= Time.deltaTime;
            if (actIn > 0f || animator.TurnDirection != 0) return;

            bool impatient = patienceLeft() < animations.ImpatientBelow;
            actIn = animations.NextInterval(impatient);
            bool hasRoom = crowd.HasRoom(this, animations.SpaceRadius);
            animator.Play(CustomerAnimationSet.Pick(impatient ? animations.Impatient : animations.Fidgets, hasRoom), null);
        }
    }
}
