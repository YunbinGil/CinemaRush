using System;
using System.Collections;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Customers
{
    // 매니저처럼 손님의 몸을 쓰는 직원. 사무실은 손님의 NavMesh와 끊겨 있어 에이전트를 끄고 정해 준 지점을 따라간다.
    public partial class Customer
    {
        /// <summary>바로 <paramref name="seat"/>에 앉은 상태로 둔다.</summary>
        public void PlaceSeated(Vector3 seat, Quaternion look)
        {
            StopAllCoroutines();
            GoOffMesh();
            State = CustomerState.Seated;
            transform.SetPositionAndRotation(seat, look);
            animator.Play(animations.Sit, null);
        }

        /// <summary>NavMesh와 상관없이 <paramref name="position"/>에 세워 둔다.</summary>
        public void PlaceStanding(Vector3 position, Quaternion look)
        {
            StopAllCoroutines();
            GoOffMesh();
            transform.SetPositionAndRotation(position, look);
        }

        /// <summary>서 있는 자리에서 <paramref name="look"/>을 보고 돌아선 뒤 <paramref name="seat"/>에 앉고 <paramref name="onSat"/>을 부른다.</summary>
        public void SitBack(Vector3 seat, Quaternion look, float seconds, Action onSat)
        {
            StopAllCoroutines();
            StartCoroutine(LowerInto(seat, look, seconds, onSat));
        }

        /// <summary>의자에서 일어나 <paramref name="stand"/>에 서고 <paramref name="onStood"/>를 부른다.</summary>
        public void GetUp(Vector3 stand, float seconds, Action onStood)
        {
            StopAllCoroutines();
            StartCoroutine(RiseTo(stand, seconds, onStood));
        }

        /// <summary>
        /// <paramref name="points"/>를 차례로 지나 마지막 지점까지 걷고 <paramref name="onArrived"/>를 부른다.
        /// 지점 하나에 닿을 때마다 <paramref name="onPassed"/>에 순번을 넘긴다.
        /// </summary>
        public void WalkRoute(Vector3[] points, Action<int> onPassed, Action onArrived)
        {
            StopAllCoroutines();
            GoOffMesh();
            StartCoroutine(FollowRoute(points, onPassed, onArrived));
        }

        /// <summary>오른손으로 <paramref name="item"/>을 내민다. <see cref="Withdraw"/>까지 물건이 손을 따라온다.</summary>
        public void HoldOut(Transform item) => arms.Offer(item, OfferSeconds);

        public void Withdraw() => arms.Release(OfferSeconds);

        // 손님이 제 것으로 들고 다니는 물건. 다음에 이 손님을 다시 쓸 때 없앤다.
        private GameObject held;
        // 큰 물건이 턱을 가리지 않게, 내밀 때보다 이만큼(m) 낮춰 든다.
        private const float HeldDrop = 0.14f;

        /// <summary>
        /// <paramref name="item"/>을 손님에게 준다. 걷는 동안에도 오른손에 들고 있다.
        /// <paramref name="cup"/>이면 손 위에 얹지 않고 쥔다.
        /// </summary>
        public void Hold(GameObject item, bool cup = false)
        {
            held = item;
            item.transform.SetParent(transform, true);
            arms.Offer(item.transform, OfferSeconds, HeldDrop, cup);
        }

        private void DropHeld()
        {
            if (held != null) Destroy(held);
            held = null;
        }

        private const float OfferSeconds = 0.35f;

        /// <summary>길에서 벗어나 다시 NavMesh 위를 걷는다.</summary>
        public void ReturnToMesh()
        {
            agent.enabled = true;
            agent.Warp(transform.position);
        }

        /// <summary><paramref name="other"/>를 보고 돌아서 동작을 하나 한다.</summary>
        public void Gesture(Customer other, CustomerAnimationSet.Action action)
        {
            StopAllCoroutines();
            StartCoroutine(TurnAndAct(Facing(other.transform.position - transform.position), action));
        }

        private void GoOffMesh()
        {
            State = CustomerState.Walking;
            arrived = null;
            departing = false;
            animator.Moving = false;
            agent.enabled = false;
        }

        private IEnumerator LowerInto(Vector3 seat, Quaternion look, float seconds, Action onSat)
        {
            while (!TurnTo(look)) yield return null;
            State = CustomerState.Seated;
            animator.Play(animations.Sit, null);
            yield return Slide(seat, seconds);
            onSat();
        }

        private IEnumerator RiseTo(Vector3 stand, float seconds, Action onStood)
        {
            bool stood = false;
            animator.Interrupt(() => stood = true);
            yield return Slide(stand, seconds);
            while (!stood) yield return null;
            onStood();
        }

        private IEnumerator TurnAndAct(Quaternion look, CustomerAnimationSet.Action action)
        {
            while (!TurnTo(look)) yield return null;
            animator.Play(action, null);
        }

        private IEnumerator FollowRoute(Vector3[] points, Action<int> onPassed, Action onArrived)
        {
            bool free = false;
            animator.Interrupt(() => free = true);
            while (!free) yield return null;
            while (!TurnTo(Facing(points[0] - transform.position))) yield return null;

            for (int i = 0; i < points.Length; i++)
            {
                // 모퉁이에서는 서지 않고 걸으면서 돈다.
                while (transform.position != points[i])
                {
                    animator.Moving = true;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Facing(points[i] - transform.position), agent.angularSpeed * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, points[i], agent.speed * Time.deltaTime);
                    yield return null;
                }
                onPassed(i);
            }
            animator.Moving = false;
            onArrived();
        }
    }
}
