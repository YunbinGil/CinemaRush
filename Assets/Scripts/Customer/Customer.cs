using System;
using CinemaRush.Data;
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
        /// <summary>트레이를 받고 잠깐 서 있는다.</summary>
        Receiving,
        /// <summary>출구로 걸어간다.</summary>
        Leaving,
    }

    /// <summary>
    /// 손님 한 명의 이동 상태. 어디로 갈지는 <see cref="CustomerSpawner"/>가 정하고,
    /// 걷기 애니메이션은 실제 속도를 보는 CharacterLocomotionAnimator가 맡는다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Customer : MonoBehaviour
    {
        private const float ArriveTolerance = 0.05f;

        [SerializeField] private NavMeshAgent agent;

        private CustomerSettings settings;
        private Action arrived;
        private Quaternion facing;
        private float travelled;
        private float leaveIn;
        private float lookIn;
        private Func<Vector3, Quaternion> lookFrom;
        private Vector3 exit;
        private Action<Customer> exited;

        public CustomerState State { get; private set; }

        /// <summary>풀에서 꺼낸 직후 부른다. 입구에 놓고 켠다.</summary>
        public void Spawn(CustomerSettings customerSettings, Vector3 position, Quaternion rotation)
        {
            settings = customerSettings;
            arrived = null;
            exited = null;
            // 켜기 전에 옮겨야 이동 애니메이션이 순간이동을 속도로 읽지 않는다.
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
            agent.Warp(position);
            agent.speed = settings.WalkSpeed;
        }

        /// <summary>
        /// 대기 자리로 간다. <paramref name="look"/>은 서 있는 위치에서 바라볼 방향을 주며, 기다리는 동안 가끔 다시 묻는다.
        /// </summary>
        public void Enter(Vector3 spot, Func<Vector3, Quaternion> look)
        {
            lookFrom = look;
            Walk(CustomerState.Entering, spot, look(spot), () =>
            {
                State = CustomerState.Waiting;
                lookIn = settings.NextLookInterval();
            });
        }

        /// <summary>줄의 자리로 옮겨 선다.</summary>
        public void Queue(Vector3 slot, Quaternion look) => Walk(CustomerState.Queueing, slot, look, null);

        /// <summary>픽업대로 걸어온다. 도착하면 <paramref name="onArrived"/>를 한 번 부른다.</summary>
        public void CallToCounter(Vector3 point, Quaternion look, Action onArrived) =>
            Walk(CustomerState.ToPickup, point, look, onArrived);

        /// <summary>출구로 나간다. 도착하면 <paramref name="onExited"/>를 부른다.</summary>
        public void Leave(Vector3 exitPoint, Action<Customer> onExited)
        {
            exit = exitPoint;
            exited = onExited;
            // 픽업대에 도착해서 받은 경우에만 잠깐 멈췄다가 돌아선다.
            if (State == CustomerState.ToPickup && arrived == null)
            {
                State = CustomerState.Receiving;
                leaveIn = settings.ReceiveSeconds;
                return;
            }
            WalkOut();
        }

        private void WalkOut() => Walk(CustomerState.Leaving, exit, transform.rotation, () => exited?.Invoke(this));

        private void Walk(CustomerState next, Vector3 destination, Quaternion look, Action onArrived)
        {
            State = next;
            facing = look;
            arrived = onArrived;
            travelled = 0f;
            agent.isStopped = false;
            agent.SetDestination(destination);
        }

        private void Update()
        {
            if (State == CustomerState.Receiving)
            {
                leaveIn -= Time.deltaTime;
                if (leaveIn <= 0f) WalkOut();
                return;
            }

            travelled += Time.deltaTime;
            bool stopped = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + ArriveTolerance;
            if (!stopped && !(arrived != null && travelled >= settings.TravelTimeoutSeconds))
                return;

            float turnSpeed = agent.angularSpeed;
            if (State == CustomerState.Waiting)
            {
                turnSpeed = settings.LookTurnSpeed;
                lookIn -= Time.deltaTime;
                if (lookIn <= 0f)
                {
                    lookIn = settings.NextLookInterval();
                    facing = lookFrom(transform.position);
                }
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
            if (arrived == null) return;

            var callback = arrived;
            arrived = null;
            agent.isStopped = true;
            callback();
        }
    }
}
