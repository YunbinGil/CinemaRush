using System;
using System.Collections;
using CinemaRush.Data;
using CinemaRush.Screening;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Customers
{
    // 카운터를 넘어 주방에 들어온 진상. NavMesh 밖이므로 에이전트를 끄고 코루틴이 움직인다.
    public partial class Customer
    {
        // 카운터를 넘기 시작해서 로비로 돌아올 때까지. 그 밖에는 null.
        private KitchenRoute kitchen;
        private RudeCustomerData intruder;

        /// <summary>
        /// 카운터를 넘어 주방에 들어가 자리를 옮겨 다니며 훈수를 둔다. 떠나보낼 때까지 그치지 않는다.
        /// 주방에 내려서면 <paramref name="onStarted"/>를 한 번 부른다.
        /// </summary>
        public void Intrude(KitchenRoute route, RudeCustomerData kind, Action onStarted) =>
            animator.Interrupt(() =>
                Walk(CustomerState.Walking, route.Outside, transform.rotation, () => StartCoroutine(Heckle(route, kind, onStarted))));

        private IEnumerator Heckle(KitchenRoute route, RudeCustomerData kind, Action onStarted)
        {
            State = CustomerState.Ranting;
            kitchen = route;
            intruder = kind;
            agent.enabled = false;
            animator.Moving = false;

            // 내려설 자리에 플레이어가 있으면 잠깐 기다린다.
            for (float t = 0f; t < kind.LandingWait && Near(route.Player, route.Inside, kind.PersonalSpace); t += Time.deltaTime)
                yield return null;
            yield return Leap(route.Inside);
            onStarted();

            int spot = -1;
            while (true)
            {
                int next = Random.Range(0, route.SpotCount - (spot < 0 ? 0 : 1));
                spot = spot >= 0 && next >= spot ? next + 1 : next;
                if (partner == null) yield return WalkLane(route.Spot(spot), true);

                for (int left = kind.NextNagCount(); left > 0; left--)
                {
                    while (!TurnTo(Facing((partner != null ? partner.transform.position : route.Player) - transform.position))) yield return null;
                    animator.Play(CustomerAnimationSet.Pick(kind.Rants, true), null);
                    while (animator.Busy) yield return null;
                    yield return new WaitForSeconds(Random.Range(kind.RantPause.x, kind.RantPause.y));
                }
            }
        }

        // 카운터를 되넘어 로비로 나온 뒤 출구로 간다.
        private IEnumerator LeaveKitchen()
        {
            State = CustomerState.Receiving;
            animator.Moving = false;
            bool free = false;
            animator.Interrupt(() => free = true);
            while (!free) yield return null;

            State = CustomerState.Leaving;
            Vector3 inside = kitchen.Inside;
            if (Mathf.Abs(transform.position.z - inside.z) < 0.1f)
            {
                yield return WalkLane(inside, false);
                yield return Leap(kitchen.Outside);
            }
            // 뛰어넘던 중에 떠나게 되면 로비 쪽으로 내려선다.
            else if (transform.position != kitchen.Outside) transform.position = kitchen.Outside;

            kitchen = null;
            agent.enabled = true;
            agent.Warp(transform.position);
            leaving = true;
        }

        // 설비를 따라 한 줄로 걷는다. 플레이어가 앞을 막고 있으면 밀지 않고 그 자리에 멈춘다.
        private IEnumerator WalkLane(Vector3 to, bool stopForPlayer)
        {
            Vector3 direction = to - transform.position;
            if (direction.sqrMagnitude < 0.01f) yield break;

            Quaternion heading = Facing(direction);
            if (!animator.Running)
                while (!TurnTo(heading)) yield return null;

            while (transform.position != to && !(stopForPlayer && PlayerAhead(heading * Vector3.forward)))
            {
                animator.Moving = true;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, heading, agent.angularSpeed * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, to, agent.speed * Time.deltaTime);
                yield return null;
            }
            animator.Moving = false;
        }

        private bool PlayerAhead(Vector3 forward)
        {
            Vector3 to = kitchen.Player - transform.position;
            to.y = 0f;
            float ahead = Vector3.Dot(to, forward);
            return ahead > 0f && ahead < intruder.PersonalSpace && (to - forward * ahead).magnitude < body.radius * 2f;
        }

        // 발을 구른 뒤 카운터 위를 포물선으로 날아가 내려선다.
        private IEnumerator Leap(Vector3 to)
        {
            Vector3 from = transform.position;
            Quaternion heading = Facing(to - from);
            if (!animator.Running)
                while (!TurnTo(heading)) yield return null;

            bool landed = false;
            animator.Play(intruder.Jump, () => landed = true);
            yield return new WaitForSeconds(intruder.LeapDelay);

            float peak = kitchen.CounterHeight + intruder.LeapClearance;
            for (float t = 0f; t < 1f; t += Time.deltaTime / intruder.LeapSeconds)
            {
                Vector3 point = Vector3.Lerp(from, to, t);
                point.y += 4f * t * (1f - t) * peak;
                transform.position = point;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, heading, agent.angularSpeed * Time.deltaTime);
                yield return null;
            }
            transform.SetPositionAndRotation(to, heading);
            while (!landed) yield return null;
        }

        // 통로가 좁으므로 통로를 따라 넘어지게 돌려세운다.
        private IEnumerator TurnAlongLane()
        {
            Quaternion along = Quaternion.LookRotation(transform.forward.x < 0f ? Vector3.left : Vector3.right);
            while (transform.rotation != along)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, along, agent.angularSpeed * Time.deltaTime);
                yield return null;
            }
        }

        private static Quaternion Facing(Vector3 to)
        {
            to.y = 0f;
            return Quaternion.LookRotation(to);
        }

        private static bool Near(Vector3 a, Vector3 b, float distance)
        {
            a.y = b.y;
            return (a - b).sqrMagnitude < distance * distance;
        }
    }
}
