using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace CinemaRush.Customers
{
    // 플레이어를 따라 걷는다(길 안내).
    public partial class Customer
    {
        private const float RepathSeconds = 0.2f;
        // 상대의 발밑에서 이 거리(m) 안에 갈 수 있는 바닥이 있어야 곧장 따라간다.
        private const float LeaderSnap = 0.6f;
        private const float MeetTolerance = 0.3f;
        // 서는 거리에 이만큼(m)을 더한 안에 들어오면 합류한 것으로 본다.
        private const float JoinSlack = 0.6f;

        private Transform leader;
        private float followNear;
        private float followFar;
        private float repathIn;
        private Vector3 meetPoint;
        // 상대가 손님이 갈 수 없는 곳(주방)에 있지 않은지.
        private bool reachable;
        // 한 번이라도 합류했는지. 그전에는 멀어도 계속 찾아간다.
        private bool joined;
        private Vector3 heading;
        private NavMeshPath probe;

        /// <summary>몸을 감추거나 다시 보인다(화장실에 들어간 동안). 켜고 꺼 둔 부품은 그대로다.</summary>
        public void SetVisible(bool visible)
        {
            foreach (var part in GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !visible;
        }

        /// <summary>따라가던 상대가 멀어져 멈춰 서 있는지.</summary>
        public bool LostLeader { get; private set; }

        /// <summary>
        /// <paramref name="target"/>을 따라 걷는다. <paramref name="near"/>(m) 안이면 서서 바라보고,
        /// <paramref name="far"/>(m)보다 멀어지면 다시 가까워질 때까지 제자리에서 기다린다.
        /// 처음 합류하기 전에는 멀어도 멈추지 않고 찾아가며, 상대가 갈 수 없는 곳에 있으면 <paramref name="meet"/>에 먼저 가서 기다린다.
        /// </summary>
        public void Follow(Transform target, float speed, float near, float far, Vector3 meet)
        {
            CancelAwait();
            Stop();
            leader = target;
            followNear = near;
            followFar = far;
            meetPoint = meet;
            repathIn = 0f;
            joined = false;
            LostLeader = false;
            agent.speed = speed;
            State = CustomerState.Following;
        }

        /// <summary>따라 걷기를 그만두고 선다. 따라 걷는 중이 아니어도 된다.</summary>
        public void StopFollow()
        {
            if (leader == null) return;
            leader = null;
            LostLeader = false;
            agent.speed = settings.WalkSpeed;
            if (agent.enabled) agent.ResetPath();
        }

        /// <summary>
        /// NavMesh로 지날 수 없는 문을 <paramref name="point"/>까지 곧장 걸어 지난다. 다 지난 뒤에도 에이전트는 꺼져 있으므로
        /// 다시 걷게 하려면 <see cref="EndStepThrough"/>를 부른다.
        /// </summary>
        public IEnumerator StepThrough(Vector3 point)
        {
            agent.enabled = false;
            point.y = transform.position.y;
            var look = Facing(point - transform.position);
            while (!TurnTo(look)) yield return null;

            animator.Moving = true;
            while ((transform.position - point).sqrMagnitude > 0.0004f)
            {
                transform.position = Vector3.MoveTowards(transform.position, point, settings.WalkSpeed * Time.deltaTime);
                yield return null;
            }
            animator.Moving = false;
        }

        /// <summary><paramref name="at"/>에 세우고 에이전트를 다시 켠다.</summary>
        public void EndStepThrough(Vector3 at)
        {
            animator.Moving = false;
            animator.TurnDirection = 0;
            transform.position = at;
            agent.enabled = true;
            agent.Warp(at);
        }

        private void TickFollow()
        {
            if (animator.Busy) return;

            repathIn -= Time.deltaTime;
            bool repath = repathIn <= 0f;
            if (repath)
            {
                repathIn = RepathSeconds;
                if (probe == null) probe = new NavMeshPath();
                reachable = NavMesh.SamplePosition(leader.position, out var floor, LeaderSnap, agent.areaMask)
                    && agent.CalculatePath(floor.position, probe) && probe.status == NavMeshPathStatus.PathComplete;
                heading = reachable ? floor.position : meetPoint;
            }

            Vector3 to = leader.position - transform.position;
            to.y = 0f;
            bool wait;
            if (reachable)
            {
                float distance = to.magnitude;
                joined |= distance <= followNear + JoinSlack;
                LostLeader = joined && distance > followFar;
                wait = distance <= followNear || LostLeader;
            }
            else
            {
                Vector3 left = meetPoint - transform.position;
                left.y = 0f;
                // 만나는 자리에 닿으면 상대를 놓친 것으로 친다(인내심이 줄어든다).
                wait = left.magnitude <= MeetTolerance;
                LostLeader = wait;
            }

            if (wait)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                animator.Moving = false;
                if (to.sqrMagnitude > 0.01f) TurnTo(Facing(to));
                return;
            }

            animator.TurnDirection = 0;
            if (repath || agent.isStopped)
            {
                agent.isStopped = false;
                agent.SetDestination(heading);
            }
            animator.Moving = agent.velocity.sqrMagnitude > MovingSpeed * MovingSpeed;
        }
    }
}
