using System;
using System.Collections;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 사무실 의자에 앉아 있는 매니저. 난동 중에 플레이어가 [E]로 부르면 일어나 진상에게 가서 몇 마디 나누고 돌려보낸 뒤 돌아와 다시 앉는다.
    /// </summary>
    public class ManagerNPC : MonoBehaviour
    {
        [SerializeField] private ManagerData data;
        [SerializeField] private RudeCustomerManager rudeCustomers;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Customer body;
        [SerializeField] private CustomerSettings settings;
        [SerializeField] private CustomerAnimationSet animations;
        [Tooltip("앉는 의자. +Z가 앉아서 보는 방향이다. 일어날 때 뒤로 밀린다")]
        [SerializeField] private Transform chair;
        [Tooltip("의자에서 로비까지 지나는 지점. 마지막은 문 밖의 손님이 걷는 바닥(NavMesh) 위여야 한다")]
        [SerializeField] private Transform[] route;
        [SerializeField] private CabinetDoors door;
        [Tooltip("문 앞에 닿는 지점의 순번(0부터). 다음 지점은 문 너머여야 한다")]
        [SerializeField, Min(0)] private int doorPoint;

        // 플레이어를 비켜 지나갈 때 띄우는 거리(m).
        private const float Clearance = 0.9f;

        // 책상에 붙인 자리와 일어날 때 밀려난 자리.
        private Vector3 chairIn;
        private Vector3 chairOut;
        private Vector3[] wayOut;
        private Vector3[] wayBack;
        private bool openedDoor;

        /// <summary>불려서 자리를 비운 중인지.</summary>
        public bool Away { get; private set; }

        public Customer Body => body;

        /// <summary>플레이어가 불러서 출발할 때.</summary>
        public event Action Called;

        private void Awake()
        {
            chairIn = chair.position;
            chairOut = chairIn - chair.forward * data.PushBack;
            wayOut = Array.ConvertAll(route, point => point.position);
            wayBack = new Vector3[route.Length];
            for (int i = 0; i < route.Length - 1; i++) wayBack[i] = wayOut[route.Length - 2 - i];
            wayBack[^1] = chairOut + chair.forward * data.StandDistance;
        }

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        private void Start() => Settle();

        // 다음 날 준비 때는 어디에 있었든 자리로 돌아와 있다.
        private void HandleState(DayState next)
        {
            if (next == DayState.Prep) Settle();
        }

        private void Settle()
        {
            StopAllCoroutines();
            CloseDoor();
            chair.position = chairIn;
            body.Spawn(settings, animations, null, Seat, chair.rotation);
            body.SetGait(data.WalkClip, data.WalkSpeed, data.WalkPlaybackSpeed);
            body.PlaceSeated(Seat, chair.rotation);
            Wait();
        }

        /// <summary>자리를 비우고 <paramref name="spot"/>에 선다(첫 출근 맞이).</summary>
        public void StandAt(Transform spot)
        {
            StopAllCoroutines();
            CloseDoor();
            Away = true;
            chair.position = chairOut;
            // Settle과 달리 앉히지 않는다. Spawn이 서 있는 동작으로 되돌린다.
            body.Spawn(settings, animations, null, spot.position, spot.rotation);
            body.SetGait(data.WalkClip, data.WalkSpeed, data.WalkPlaybackSpeed);
            body.PlaceStanding(spot.position, spot.rotation);
        }

        /// <summary>
        /// <see cref="StandAt"/>으로 선 곳에서 문 안쪽 길을 따라 자리로 돌아간다. 맞이 자리는 문 안쪽이어야 한다.
        /// <paramref name="blocker"/>(플레이어)가 길을 막고 서 있으면 옆으로 돌아간다.
        /// </summary>
        public void ReturnFromGreeting(Vector3 blocker)
        {
            var way = new List<Vector3>();
            Vector3 from = body.transform.position;
            Vector3 to = wayBack[wayBack.Length - 1 - doorPoint];
            Vector3 along = to - from;
            along.y = 0f;
            float length = along.magnitude;
            along /= length;
            Vector3 side = Vector3.Cross(Vector3.up, along);
            Vector3 offset = blocker - from;
            offset.y = 0f;
            float ahead = Vector3.Dot(offset, along);
            float aside = Vector3.Dot(offset, side);
            if (ahead > 0f && ahead < length && Mathf.Abs(aside) < Clearance)
            {
                // 길에서 플레이어가 치우친 쪽의 반대로 비켜 지나간다.
                Vector3 pass = from + side * (aside + (aside > 0f ? -Clearance : Clearance));
                way.Add(pass + along * Mathf.Max(0f, ahead - Clearance));
                way.Add(pass + along * (ahead + Clearance));
            }
            for (int i = wayBack.Length - 1 - doorPoint; i < wayBack.Length; i++) way.Add(wayBack[i]);
            body.WalkRoute(way.ToArray(), _ => { }, SitDown);
        }

        /// <summary>다른 용건(명찰 건네기)을 마치고 다시 호출을 기다린다.</summary>
        public void ResumeWaiting()
        {
            body.CancelAwait();
            Wait();
        }

        private Vector3 Seat => chair.position + chair.rotation * data.SitOffset;

        private void Wait()
        {
            Away = false;
            body.Await(InteractKey.E, data.CallPrompt, _ => rudeCustomers.IsRanting, _ => GoOut());
        }

        private void GoOut()
        {
            Away = true;
            body.CancelAwait();
            Called?.Invoke();
            StartCoroutine(Roll(chairOut, () => body.GetUp(wayBack[^1], data.SitSeconds, () =>
                body.WalkRoute(wayOut, i => PassDoor(i, doorPoint), () =>
                {
                    body.ReturnToMesh();
                    StartCoroutine(HandleRude());
                }))));
        }

        private void GoHome() => body.WalkTo(wayOut[^1], body.transform.rotation, () =>
            body.WalkRoute(wayBack, i => PassDoor(i, wayBack.Length - 3 - doorPoint), SitDown));

        private void SitDown() => body.SitBack(Seat, chair.rotation, data.SitSeconds, () => StartCoroutine(Roll(chairIn, Wait)));

        // 앉은 채로 의자를 밀거나 당긴다.
        private IEnumerator Roll(Vector3 to, Action onDone)
        {
            Vector3 from = chair.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / data.RollSeconds)
            {
                chair.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                body.transform.position = Seat;
                yield return null;
            }
            chair.position = to;
            body.transform.position = Seat;
            onDone();
        }

        // 문 앞에서 닫혀 있으면 열고, 자기가 열었으면 지나간 뒤 닫는다.
        private void PassDoor(int passed, int before)
        {
            if (passed == before && !door.IsOpen)
            {
                door.SetOpen(true);
                openedDoor = true;
            }
            else if (passed == before + 1) CloseDoor();
        }

        private void CloseDoor()
        {
            if (openedDoor && door.IsOpen) door.SetOpen(false);
            openedDoor = false;
        }

        // 가는 동안 맞고 도망가거나 제풀에 떠났으면 그냥 돌아온다.
        private IEnumerator HandleRude()
        {
            // 난동 중인 진상이 여럿이면 온 순서대로 한 명씩 돌려보낸다.
            while (rudeCustomers.Next is { } target)
            {
                if (target.CanTalk && Near(target))
                {
                    yield return Talk(target);
                    continue;
                }

                bool arrived = false;
                Vector3 spot = rudeCustomers.SpotBeside(target, data.StandBeside);
                body.WalkTo(spot, body.transform.rotation, () => arrived = true);
                // 진상이 드러누우러 옮기면 그쪽으로 다시 간다.
                while (!arrived && target.IsRanting
                       && (rudeCustomers.SpotBeside(target, data.StandBeside) - spot).sqrMagnitude < 1f) yield return null;
                // 다른 손님에 막혀 서지 못했어도 말이 닿으면 시작한다.
                if (arrived && target.CanTalk && InTalkRange(target)) yield return Talk(target);
                yield return null;
            }
            GoHome();
        }

        private bool Near(RudeVisitor target) =>
            (rudeCustomers.SpotBeside(target, data.StandBeside) - body.transform.position).magnitude < 0.6f
            && InTalkRange(target);

        private bool InTalkRange(RudeVisitor target) =>
            (target.Position - body.transform.position).magnitude <= data.TalkDistance;

        private IEnumerator Talk(RudeVisitor target)
        {
            var rude = rudeCustomers.BeginTalk(target, body);
            for (int round = 0; round < data.Rounds; round++)
            {
                body.Gesture(rude, CustomerAnimationSet.Pick(data.Gestures, true));
                yield return Speak(target, body, data.ManagerLines);
                yield return Speak(target, rude, data.RudeLines);
                // 대화 중에 영업이 끝나면 진상은 이미 떠나고 있다.
                if (!target.IsRanting) yield break;
            }
            rudeCustomers.ResolveByManager(target);
        }

        private IEnumerator Speak(RudeVisitor target, Customer speaker, string[] lines)
        {
            if (!target.IsRanting) yield break;
            speaker.Say(lines[Random.Range(0, lines.Length)], data.LineSeconds);
            yield return new WaitForSeconds(data.LineSeconds + data.LinePause);
        }

        private void OnDrawGizmosSelected()
        {
            if (chair == null || route == null) return;
            Gizmos.color = Color.cyan;
            Vector3 from = chair.position;
            foreach (var point in route)
            {
                if (point == null) continue;
                Gizmos.DrawLine(from, point.position);
                from = point.position;
            }
        }
    }
}
