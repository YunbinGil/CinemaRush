using System;
using System.Collections;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 옥수수 컵. 상자에서 퍼담을 때마다 미니게임 결과만큼 양이 차고, 가득 차면 팝퍼기 솥에 넣을 수 있다.
    /// 솥에 넣으면 다시 빈다. 컵 1회 = 팝퍼기 1회 조리. 줍기·내려놓기는 <see cref="ItemPickup"/>이 맡는다.
    /// </summary>
    public class CornCup : MonoBehaviour, ICarryable, IOwnIcon, IHeldBusy
    {
        [Tooltip("비었을 때 손 슬롯에 띄우는 그림. 담겨 있으면 품목 그림(가득 찬 컵)을 쓴다")]
        [SerializeField] private Sprite emptyIcon;
        [Tooltip("옥수수가 담겼을 때만 보이는 컵 안의 옥수수 윗면. 가득 찼을 때의 자리에 두면 담긴 양에 따라 아래로 내려간다")]
        [SerializeField] private GameObject cornVisual;
        [Tooltip("컵이 비었을 때 기준으로 윗면이 가득 찬 자리에서 내려가는 깊이(m)")]
        [SerializeField, Min(0f)] private float emptyDepth = 0.11f;
        [Tooltip("컵 바닥 쪽 너비 ÷ 가득 찬 높이의 너비. 컵이 아래로 좁아지는 만큼 윗면도 좁힌다")]
        [SerializeField, Range(0.1f, 1f)] private float bottomWidthRatio = 0.75f;

        [Header("동작 연출(손에 든 채로 상자·솥 쪽으로 기울여 내밀었다가 돌아온다)")]
        [Tooltip("목표 지점까지 다가가는 시간(초). 도착하는 순간 담기·붓기가 실제로 적용된다")]
        [SerializeField, Min(0.05f)] private float reachSeconds = 0.35f;
        [Tooltip("적용 직후 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float holdSeconds = 0.12f;
        [Tooltip("손 자리로 돌아오는 시간(초)")]
        [SerializeField, Min(0.05f)] private float returnSeconds = 0.3f;

        [Header("퍼담기 U자 동작(오른쪽 위 → 상자 안에서 담기 → 왼쪽 위)")]
        [Tooltip("U자를 한 번 그리는 데 걸리는 시간(초). 정중앙(상자 안)에서 담기가 적용된다")]
        [SerializeField, Min(0.1f)] private float sweepSeconds = 0.8f;
        [Tooltip("손에서 상자 오른쪽 위까지 다가가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float approachSeconds = 0.3f;
        [Tooltip("상자 중심에서 U자 좌우 끝까지의 거리(m)")]
        [SerializeField, Min(0f)] private float sweepDistance = 0.2f;
        [Tooltip("U자 좌우 끝이 상자 위 목표 지점보다 올라가는 높이(m). 클수록 U자가 깊다")]
        [SerializeField, Min(0f)] private float sweepHeight = 0.1f;

        private bool sweepLeft;
        private Vector3 visualFullPosition;
        private Vector3 visualFullScale = Vector3.one;
        private Coroutine motion;
        private Action pendingCommit;

        /// <summary>내미는 동작 중인지. 동작이 끝나기 전에는 다른 조작을 받지 않는다.</summary>
        public bool IsBusy => motion != null;

        /// <summary>지금까지 담긴 양.</summary>
        public int Points { get; private set; }

        /// <summary>가득 차는 데 필요한 양(옥수수 상자가 설정에서 넘겨 준다).</summary>
        public int Capacity { get; private set; } = 2;

        public bool IsFilled => Points >= Capacity;
        public bool IsPartial => Points > 0 && Points < Capacity;
        public Sprite Icon => Points > 0 ? null : emptyIcon;

        private void Awake()
        {
            if (cornVisual != null)
            {
                visualFullPosition = cornVisual.transform.localPosition;
                visualFullScale = cornVisual.transform.localScale;
            }
            Refresh();
        }

        /// <summary>한 번 퍼담는다. 가득 차면 true.</summary>
        public bool Scoop(int points, int capacity)
        {
            Capacity = Mathf.Max(1, capacity);
            Points = Mathf.Min(Capacity, Points + Mathf.Max(1, points));
            Refresh();
            return IsFilled;
        }

        /// <summary>한 번에 가득 채운다(디버그·테스트용).</summary>
        public void Fill() => Scoop(Capacity, Capacity);

        public void Empty()
        {
            Points = 0;
            Refresh();
        }

        /// <summary>
        /// 컵을 <paramref name="target"/> 쪽으로 <paramref name="tiltDegrees"/>만큼 기울여 내밀고,
        /// 도착하는 순간 <paramref name="commit"/>을 실행한 뒤 손 자리로 돌아온다. 도중에 컵이 내려지거나 숨겨져도 commit은 한 번 실행된다.
        /// </summary>
        public void PlayMotion(Vector3 target, float tiltDegrees, Action commit, bool sweepLeft = false)
        {
            this.sweepLeft = sweepLeft;
            if (motion != null || !isActiveAndEnabled || transform.parent == null)
            {
                commit?.Invoke();
                return;
            }
            pendingCommit = commit;
            motion = StartCoroutine(Motion(target, tiltDegrees));
        }

        private IEnumerator Motion(Vector3 target, float tiltDegrees)
        {
            Transform hand = transform.parent;
            float total = sweepLeft
                ? approachSeconds + sweepSeconds + returnSeconds
                : reachSeconds + holdSeconds + returnSeconds;
            float time = 0f;
            while (time < total && transform.parent == hand)
            {
                time += Time.deltaTime;
                Vector3 position;
                float tilt;
                if (sweepLeft)
                {
                    // 퍼담기: ① 손에서 상자 오른쪽 위로 다가가고(컵은 서 있음)
                    //        ② 오른쪽 위 → 상자 안(바닥, 이때 담김) → 왼쪽 위로 U자를 그리며 기울었다 다시 서고
                    //        ③ 손 자리로 돌아온다.
                    Vector3 sideDir = Vector3.ProjectOnPlane(hand.right, Vector3.up).normalized;
                    Vector3 rightTop = target + sideDir * sweepDistance + Vector3.up * sweepHeight;
                    Vector3 leftTop = target - sideDir * sweepDistance + Vector3.up * sweepHeight;
                    if (time < approachSeconds)
                    {
                        float w = Mathf.SmoothStep(0f, 1f, time / approachSeconds);
                        position = Vector3.Lerp(hand.position, rightTop, w);
                        tilt = 0f;
                    }
                    else if (time < approachSeconds + sweepSeconds)
                    {
                        float s = Mathf.SmoothStep(0f, 1f, (time - approachSeconds) / sweepSeconds);
                        Vector3 control = 2f * target - 0.5f * (rightTop + leftTop);
                        position = (1f - s) * (1f - s) * rightTop + 2f * (1f - s) * s * control + s * s * leftTop;
                        tilt = tiltDegrees * Mathf.Clamp01(Mathf.Sin(Mathf.PI * s) * 1.8f);   // 바닥 근처에서는 기울기를 최대로 유지
                        if (s >= 0.5f) RunCommit();
                    }
                    else
                    {
                        float w = Mathf.SmoothStep(0f, 1f, (time - approachSeconds - sweepSeconds) / returnSeconds);
                        position = Vector3.Lerp(leftTop, hand.position, w);
                        tilt = 0f;
                    }
                }
                else
                {
                    // 붓기: 목표 지점으로 다가가며 기울고, 도착하면 적용한 뒤 되돌아온다.
                    if (time >= reachSeconds) RunCommit();
                    if (time < reachSeconds)
                    {
                        float w = Mathf.SmoothStep(0f, 1f, time / reachSeconds);
                        position = Vector3.Lerp(hand.position, target, w);
                        tilt = tiltDegrees * w;
                    }
                    else if (time < reachSeconds + holdSeconds)
                    {
                        position = target;
                        tilt = tiltDegrees;
                    }
                    else
                    {
                        float w = Mathf.SmoothStep(0f, 1f, (time - reachSeconds - holdSeconds) / returnSeconds);
                        position = Vector3.Lerp(target, hand.position, w);
                        tilt = tiltDegrees * (1f - w);
                    }
                }

                transform.SetPositionAndRotation(position,
                    Quaternion.AngleAxis(tilt, hand.forward) * hand.rotation);
                yield return null;
            }
            Finish();
        }

        private void RunCommit()
        {
            var commit = pendingCommit;
            pendingCommit = null;
            commit?.Invoke();
        }

        private void Finish()
        {
            RunCommit();
            motion = null;
            if (transform.parent != null)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
        }

        private void OnDisable()
        {
            if (motion == null) return;
            StopCoroutine(motion);
            Finish();
        }

        public void OnPicked() { }

        public void OnDropped()
        {
            if (motion == null) return;
            StopCoroutine(motion);
            RunCommit();
            motion = null;
        }

        private void Refresh()
        {
            if (cornVisual == null) return;
            cornVisual.SetActive(Points > 0);
            if (Points <= 0) return;

            // 알갱이가 눌려 보이지 않게 높이 스케일은 두고 윗면의 위치만 옮긴다.
            float ratio = Mathf.Clamp01((float)Points / Capacity);
            float width = Mathf.Lerp(bottomWidthRatio, 1f, ratio);
            cornVisual.transform.localPosition = visualFullPosition + Vector3.down * (emptyDepth * (1f - ratio));
            cornVisual.transform.localScale = Vector3.Scale(visualFullScale, new Vector3(width, 1f, width));
        }
    }
}
