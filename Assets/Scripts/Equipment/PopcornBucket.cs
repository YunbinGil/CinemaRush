using System;
using System.Collections;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 팝콘통. 팝퍼기에서 [F]를 누르고 있는 시간만큼 퍼담는 미니게임을 해서 채운다.
    /// 한 번 퍼담을 때마다 구역에 따라 1/횟수 만큼 차고, 가득 차면 팝콘통이 완성된다.
    /// 통 안의 팝콘은 담긴 양에 맞춰 올라오는 윗면을 알갱이(<see cref="PopcornPiece"/>)로 덮어 보여 준다. 줍기·내려놓기는 <see cref="ItemPickup"/>이 맡는다.
    /// </summary>
    public class PopcornBucket : MonoBehaviour, ICarryable
    {
        [SerializeField] private BucketSize size = BucketSize.Large;
        [Tooltip("가득 차면 이 품목(주문 메뉴)이 된다. 비워 두면 통 그대로")]
        [SerializeField] private ItemData filledItem;

        [Header("통 안쪽 치수(팝콘 모양 생성용, 통 로컬 좌표 m)")]
        [SerializeField, Min(0.01f)] private float innerBottomRadius = 0.12f;
        [SerializeField, Min(0.01f)] private float innerTopRadius = 0.16f;
        [Tooltip("안쪽 바닥의 높이")]
        [SerializeField, Min(0f)] private float floorHeight = 0.012f;
        [Tooltip("입구 높이")]
        [SerializeField, Min(0.01f)] private float rimHeight = 0.31f;
        [Tooltip("가득 찼을 때 입구 위로 봉긋하게 솟는 높이")]
        [SerializeField, Min(0f)] private float domeHeight = 0.07f;

        [Header("팝콘 모양")]
        [Tooltip("알갱이 밑을 메우는 속 덩어리. MeshFilter·MeshRenderer가 있는 자식. 알갱이도 이 오브젝트의 자식으로 생긴다")]
        [SerializeField] private MeshFilter fillFilter;
        [Tooltip("윗면을 덮는 팝콘 알갱이. 비워 두면 속 덩어리만 보인다")]
        [SerializeField] private PopcornPiece piecePrefab;
        [Tooltip("윗면을 덮는 알갱이 수")]
        [SerializeField, Min(0)] private int pieceCount = 100;
        [Tooltip("알갱이 하나의 크기(m) 범위")]
        [SerializeField] private Vector2 pieceSize = new Vector2(0.05f, 0.065f);

        [Header("퍼담는 동작")]
        [SerializeField, Min(0.05f)] private float approachSeconds = 0.3f;
        [SerializeField, Min(0.05f)] private float dipSeconds = 0.35f;
        [SerializeField, Min(0.05f)] private float returnSeconds = 0.3f;
        [Tooltip("퍼담을 때 통을 팝콘 쪽으로 기울이는 각도(도)")]
        [SerializeField, Range(0f, 90f)] private float tiltDegrees = 25f;

        private const int Segments = 24;
        private Mesh fillMesh;
        private Vector3[] vertices;
        private Transform[] pieces;
        private Vector2[] pieceSpots;   // 윗면 원(반지름 1) 안의 자리
        private float[] pieceSizes;
        private float[] pieceLifts;     // 윗면에서 위아래로 어긋나는 정도(알갱이 크기의 배수)
        private Coroutine motion;
        private Action pendingCommit;
        private float shownFill = -1f;

        public BucketSize Size => size;

        /// <summary>담긴 양 0~1.</summary>
        public float Fill { get; private set; }

        public bool IsFilled => Fill >= 0.999f;
        public bool IsPartial => Fill > 0f && !IsFilled;

        /// <summary>퍼담는 동작 중인지. 끝나기 전에는 다른 조작을 받지 않는다.</summary>
        public bool IsBusy => motion != null;

        /// <summary>가득 차 통이 완성될 때.</summary>
        public event Action Completed;

        private void Awake()
        {
            BuildFillMesh();
            Refresh();
        }

        /// <summary>양을 더한다(0~1). 가득 차면 true.</summary>
        public bool AddFill(float amount)
        {
            bool was = IsFilled;
            Fill = Mathf.Clamp01(Fill + Mathf.Max(0f, amount));
            Refresh();
            if (!was && IsFilled)
            {
                BecomeFilled();
                Completed?.Invoke();
            }
            return IsFilled;
        }

        private void BecomeFilled()
        {
            if (filledItem == null) return;
            if (TryGetComponent(out ItemPickup pickup)) pickup.SetItem(filledItem);
            var hands = GetComponentInParent<PlayerHands>();
            if (hands != null && hands.HasMainItem && hands.Inventory.MainSlot.View == gameObject)
                hands.ChangeMainData(filledItem);
        }

        public void Empty()
        {
            Fill = 0f;
            Refresh();
        }

        /// <summary>
        /// 손에 든 채 <paramref name="target"/>으로 다가가 팝콘을 푸고, 바닥에 닿는 순간 <paramref name="commit"/>을 실행한 뒤 돌아온다.
        /// 도중에 통이 내려지거나 숨겨져도 commit은 한 번 실행된다.
        /// </summary>
        public void PlayScoop(Vector3 target, Action commit)
        {
            if (motion != null || !isActiveAndEnabled || transform.parent == null)
            {
                commit?.Invoke();
                return;
            }
            pendingCommit = commit;
            motion = StartCoroutine(Motion(target));
        }

        private IEnumerator Motion(Vector3 target)
        {
            Transform hand = transform.parent;
            float total = approachSeconds + dipSeconds + returnSeconds;
            Vector3 above = target + Vector3.up * 0.15f;
            float time = 0f;
            while (time < total && transform.parent == hand)
            {
                time += Time.deltaTime;
                Vector3 position;
                float tilt;
                if (time < approachSeconds)
                {
                    float w = Mathf.SmoothStep(0f, 1f, time / approachSeconds);
                    position = Vector3.Lerp(hand.position, above, w);
                    tilt = tiltDegrees * w;
                }
                else if (time < approachSeconds + dipSeconds)
                {
                    float s = (time - approachSeconds) / dipSeconds;
                    position = Vector3.Lerp(above, target, Mathf.Sin(Mathf.PI * s));   // 내려갔다 올라온다
                    tilt = tiltDegrees;
                    if (s >= 0.5f) RunCommit();
                }
                else
                {
                    float w = Mathf.SmoothStep(0f, 1f, (time - approachSeconds - dipSeconds) / returnSeconds);
                    position = Vector3.Lerp(above, hand.position, w);
                    tilt = tiltDegrees * (1f - w);
                }

                transform.SetPositionAndRotation(position, Quaternion.AngleAxis(tilt, hand.forward) * hand.rotation);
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

        // ─── 팝콘 모양 ───────────────────────────────────────────────────────

        // 통 안쪽 원뿔을 따라 올라오는 윗면. 가운데는 담긴 양이 많을수록 봉긋하다. 양이 바뀔 때만 다시 만든다.
        // 윗면은 알갱이가 덮고, 그 밑의 속 덩어리는 알갱이 틈으로 바닥이 비치지 않게 한다.
        private void BuildFillMesh()
        {
            if (fillFilter == null) return;

            fillMesh = new Mesh { name = "PopcornFill" };
            fillMesh.MarkDynamic();
            vertices = new Vector3[Segments * 3 + 1];
            var triangles = new int[Segments * 6 * 2 + Segments * 3];
            int t = 0;
            for (int i = 0; i < Segments; i++)
            {
                int n = (i + 1) % Segments;
                int b0 = i, b1 = n, t0 = Segments + i, t1 = Segments + n, m0 = Segments * 2 + i, m1 = Segments * 2 + n, c = Segments * 3;
                triangles[t++] = b0; triangles[t++] = t0; triangles[t++] = b1;
                triangles[t++] = b1; triangles[t++] = t0; triangles[t++] = t1;
                triangles[t++] = t0; triangles[t++] = m0; triangles[t++] = t1;
                triangles[t++] = t1; triangles[t++] = m0; triangles[t++] = m1;
                triangles[t++] = m0; triangles[t++] = c; triangles[t++] = m1;
            }
            fillMesh.vertices = vertices;
            fillMesh.triangles = triangles;
            fillFilter.sharedMesh = fillMesh;
        }

        private void Refresh()
        {
            if (fillFilter == null || fillMesh == null || Mathf.Approximately(Fill, shownFill)) return;
            shownFill = Fill;

            bool visible = Fill > 0f;
            fillFilter.gameObject.SetActive(visible);
            if (!visible) return;

            float level = Mathf.Lerp(floorHeight, rimHeight, Fill);
            float dome = IsFilled ? domeHeight : domeHeight * Fill * Fill * 0.5f;
            // 알갱이에 덮이도록 속은 알갱이 반 개만큼 낮춘다. 알갱이가 없으면 속이 곧 윗면이다.
            ShapeCore(piecePrefab != null ? Mathf.Max(floorHeight, level - pieceSize.y * 0.5f) : level, dome);
            PlacePieces(level, dome);
        }

        private float RadiusAt(float height) =>
            Mathf.Lerp(innerBottomRadius, innerTopRadius, Mathf.InverseLerp(floorHeight, rimHeight, height));

        private void ShapeCore(float level, float dome)
        {
            float topRadius = RadiusAt(level);
            for (int i = 0; i < Segments; i++)
            {
                float a = (float)i / Segments * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices[i] = dir * innerBottomRadius * 0.98f + Vector3.up * floorHeight;
                vertices[Segments + i] = dir * topRadius * 0.98f + Vector3.up * level;
                vertices[Segments * 2 + i] = dir * topRadius * 0.6f + Vector3.up * (level + dome * 0.6f);
            }
            vertices[Segments * 3] = new Vector3(0f, level + dome, 0f);
            fillMesh.vertices = vertices;
            fillMesh.RecalculateNormals();
            fillMesh.RecalculateBounds();
        }

        // 알갱이를 윗면에 얹는다. 자리·방향·크기는 처음 한 번만 정하므로 양이 늘면 같은 더미가 위로 올라온다.
        private void PlacePieces(float level, float dome)
        {
            if (piecePrefab == null) return;
            if (pieces == null) CreatePieces();

            for (int i = 0; i < pieces.Length; i++)
            {
                float size = pieceSizes[i];
                float height = level + dome * (1f - pieceSpots[i].sqrMagnitude) + pieceLifts[i] * size;
                height = Mathf.Max(height, floorHeight + size * 0.5f);
                // 벽이 아래로 좁아지므로 알갱이 밑면 높이의 반지름 안에 둔다.
                Vector2 spot = pieceSpots[i] * Mathf.Max(0f, RadiusAt(height - size * 0.5f) - size * 0.4f);
                pieces[i].localPosition = new Vector3(spot.x, height, spot.y);
            }
        }

        // 팝콘이 처음 담길 때 만든다. 속 덩어리의 자식이라 비우면 함께 숨는다.
        private void CreatePieces()
        {
            pieces = new Transform[pieceCount];
            pieceSpots = new Vector2[pieceCount];
            pieceSizes = new float[pieceCount];
            pieceLifts = new float[pieceCount];
            // 가장자리에 속 덩어리가 드러나지 않도록 둘레를 먼저 한 바퀴 두르고, 남은 알갱이로 안쪽을 채운다.
            float spacing = Mathf.Max(0.01f, (pieceSize.x + pieceSize.y) * 0.35f);
            int ring = Mathf.Min(pieceCount, Mathf.CeilToInt(2f * Mathf.PI * (innerTopRadius - pieceSize.y * 0.5f) / spacing));
            for (int i = 0; i < pieceCount; i++)
            {
                PopcornPiece piece = Instantiate(piecePrefab, fillFilter.transform);
                pieces[i] = piece.transform;
                pieceSizes[i] = UnityEngine.Random.Range(pieceSize.x, pieceSize.y);
                pieceLifts[i] = UnityEngine.Random.Range(-0.35f, 0.15f);
                pieces[i].localScale = Vector3.one * piece.ScaleFor(pieceSizes[i]);
                pieces[i].localRotation = UnityEngine.Random.rotation;

                // 안쪽은 해바라기씨 배열(황금각)로 고르게 흩고, 규칙이 보이지 않게 조금 흔든다.
                bool onRing = i < ring;
                float distance = onRing ? UnityEngine.Random.Range(0.97f, 1f)
                    : Mathf.Sqrt((i - ring + 0.5f) / (pieceCount - ring)) * UnityEngine.Random.Range(0.8f, 0.9f);
                float angle = (onRing ? i * 2f * Mathf.PI / ring : i * 2.39996f) + UnityEngine.Random.Range(-0.1f, 0.1f);
                pieceSpots[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }
        }

        private void OnDestroy()
        {
            if (fillMesh != null) Destroy(fillMesh);
        }
    }
}
