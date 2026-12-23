using System.Collections.Generic;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 노란 강조 대상을 화살표로 가리킨다. 화면 안이면 대상 위에서 아래를 가리키고, 화면 밖이면 가장자리에서 방향을 가리킨다.
    /// 가까이 있는 대상은 화살표 하나로 묶고, 멀어서 화면에서만 겹치는 화살표는 좌우로 벌린다. 화살표 오브젝트는 씬에 미리 두며, 원본 그림은 오른쪽(&gt;)을 향한다.
    /// </summary>
    public class TutorialIndicator : MonoBehaviour
    {
        [SerializeField] private TutorialManager tutorial;
        [SerializeField] private Camera viewCamera;
        [Tooltip("화면 전체를 덮는 영역")]
        [SerializeField] private RectTransform area;
        [SerializeField] private RectTransform[] arrows;

        [Tooltip("이 수평 거리(m) 안의 대상은 화살표 하나로 가리킨다")]
        [SerializeField, Min(0f)] private float mergeDistance = 1.2f;
        [Tooltip("대상 윗면에서 화살표까지의 화면 거리(캔버스 단위)")]
        [SerializeField, Min(0f)] private float lift = 70f;
        [Tooltip("화면 안 화살표끼리 이보다 가까우면 좌우로 벌린다(캔버스 단위)")]
        [SerializeField, Min(0f)] private float arrowSpacing = 84f;
        [Tooltip("화면 밖 대상을 가리킬 때 가장자리에서 띄우는 거리(캔버스 단위)")]
        [SerializeField, Min(0f)] private float edgeMargin = 90f;
        [SerializeField, Min(0f)] private float bobDistance = 14f;
        [SerializeField, Min(0f)] private float bobPerSecond = 1.6f;

        private const int SpreadIterations = 20;

        private readonly List<Bounds> clusters = new List<Bounds>();
        private Vector2[] positions;
        private Vector2[] directions;
        private bool[] onScreens;

        private void Awake()
        {
            positions = new Vector2[arrows.Length];
            directions = new Vector2[arrows.Length];
            onScreens = new bool[arrows.Length];
        }

        private void LateUpdate()
        {
            clusters.Clear();
            if (tutorial.IsRunning && !MonitorZoomView.IsOpen && !SettingsMenuUI.IsOpen) Collect();

            int count = Mathf.Min(clusters.Count, arrows.Length);
            for (int i = 0; i < count; i++) Project(i, clusters[i]);
            Spread(count);

            float bob = Mathf.Sin(Time.unscaledTime * bobPerSecond * Mathf.PI * 2f) * bobDistance;
            for (int i = 0; i < arrows.Length; i++)
            {
                bool used = i < count;
                if (arrows[i].gameObject.activeSelf != used) arrows[i].gameObject.SetActive(used);
                if (used) Place(arrows[i], positions[i], directions[i], bob);
            }
        }

        private void Collect()
        {
            foreach (HighlightEffect effect in tutorial.Highlighted)
            {
                if (effect == null || !effect.isActiveAndEnabled) continue;
                Bounds bounds = effect.WorldBounds;
                // 안에 든 대상이 함께 강조돼 있으면 화살표는 내용물만 가리킨다(냉장고 속 소시지).
                if (HoldsAnother(effect, bounds)) continue;

                int near = -1;
                for (int i = 0; i < clusters.Count && near < 0; i++)
                {
                    Vector3 gap = clusters[i].center - bounds.center;
                    gap.y = 0f;
                    if (gap.magnitude <= mergeDistance) near = i;
                }
                if (near < 0)
                {
                    clusters.Add(bounds);
                    continue;
                }
                Bounds merged = clusters[near];
                merged.Encapsulate(bounds);
                clusters[near] = merged;
            }
        }

        private bool HoldsAnother(HighlightEffect container, Bounds bounds)
        {
            foreach (HighlightEffect other in tutorial.Highlighted)
            {
                if (other == null || other == container || !other.isActiveAndEnabled) continue;
                Bounds inner = other.WorldBounds;
                if (bounds.Contains(inner.center) && inner.size.sqrMagnitude < bounds.size.sqrMagnitude) return true;
            }
            return false;
        }

        private void Project(int index, Bounds bounds)
        {
            var top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            Vector3 local = viewCamera.transform.InverseTransformPoint(top);
            Rect rect = area.rect;
            Vector2 half = rect.size * 0.5f - Vector2.one * edgeMargin;

            Vector2 position = default;
            bool onScreen = local.z > viewCamera.nearClipPlane;
            if (onScreen)
            {
                Vector3 view = viewCamera.WorldToViewportPoint(top);
                position = new Vector2((view.x - 0.5f) * rect.width, (view.y - 0.5f) * rect.height);
                onScreen = Mathf.Abs(position.x) <= half.x && Mathf.Abs(position.y) <= half.y;
            }

            Vector2 direction;
            if (onScreen)
            {
                direction = Vector2.down;
                position.y = Mathf.Min(position.y + lift, half.y);
            }
            else
            {
                direction = new Vector2(local.x, local.y);
                // 정확히 뒤에 있으면 돌아볼 쪽이 없으므로 아래를 가리킨다.
                direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
                float reach = Mathf.Min(half.x / Mathf.Max(Mathf.Abs(direction.x), 0.0001f),
                    half.y / Mathf.Max(Mathf.Abs(direction.y), 0.0001f));
                position = direction * reach;
            }

            positions[index] = position;
            directions[index] = direction;
            onScreens[index] = onScreen;
        }

        // 겹친 두 화살표를 겹친 만큼의 절반씩 밀어내기를 되풀이한다. 가장자리의 방향 화살표는 옮기지 않는다.
        private void Spread(int count)
        {
            float limit = area.rect.width * 0.5f - edgeMargin;
            for (int pass = 0; pass < SpreadIterations; pass++)
            {
                bool moved = false;
                for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    if (!onScreens[i] || !onScreens[j]) continue;
                    Vector2 gap = positions[j] - positions[i];
                    float overlap = arrowSpacing - Mathf.Abs(gap.x);
                    if (overlap <= 0.5f || Mathf.Abs(gap.y) >= arrowSpacing) continue;

                    float push = (gap.x >= 0f ? overlap : -overlap) * 0.5f;
                    positions[i].x = Mathf.Clamp(positions[i].x - push, -limit, limit);
                    positions[j].x = Mathf.Clamp(positions[j].x + push, -limit, limit);
                    moved = true;
                }
                if (!moved) return;
            }
        }

        private void Place(RectTransform arrow, Vector2 position, Vector2 direction, float bob)
        {
            arrow.anchoredPosition = position + direction * bob;
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
    }
}
