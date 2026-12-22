using System.Collections.Generic;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 설비를 바라보는 동안 그 설비의 타이머를 설비 중앙의 화면 위치에 띄우고 따라다닌다(키 안내 호버와 같은 방식).
    /// 조준선이 설비 전체 영역(유리·솥·바닥·천장 포함)을 지나면 보인다. 유리처럼 충돌체가 없는 부분을 봐도 나온다.
    /// 위치는 시작할 때 한 번 계산한 설비 영역의 중앙이라 솥이 흔들려도 타이머는 움직이지 않는다.
    /// 링 모양은 씬의 <see cref="RadialTimer"/>가 그리고, 여기서는 대상 연결과 위치·보이기만 다룬다.
    /// 설비가 작동 중(시간이 흐르는 단계)일 때만 보인다.
    /// </summary>
    public class AimedEquipmentTimer : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private RadialTimer timer;
        [Tooltip("보이기·숨기기와 위치 이동을 할 루트. 이 컴포넌트가 붙은 오브젝트가 아니어야 계속 Update가 돈다")]
        [SerializeField] private RectTransform content;
        [Tooltip("설비 중앙에서 화면상으로 얼마나 띄울지(캔버스 단위)")]
        [SerializeField] private Vector2 screenOffset = Vector2.zero;
        [Tooltip("화면 가장자리에서 띄울 여백")]
        [SerializeField, Min(0f)] private float edgeMargin = 20f;
        [Tooltip("이 거리(m) 안에서 설비를 바라볼 때만 보인다")]
        [SerializeField, Min(0.5f)] private float maxDistance = 3f;

        private struct Entry
        {
            public Equipment equipment;
            public Bounds bounds;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private RectTransform canvasRect;
        private Equipment current;
        private Bounds currentBounds;
        private bool shown;

        private void Awake()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvasRect = (RectTransform)canvas.rootCanvas.transform;
            SetShown(false);
        }

        private void Start()
        {
            // 설비는 움직이지 않으므로 영역을 한 번만 계산한다. 팝콘 알갱이·솥 흔들림은 영향을 주지 않게 알갱이는 제외한다.
            foreach (var equipment in FindObjectsByType<Equipment>(FindObjectsSortMode.None))
            {
                Bounds bounds = new Bounds(equipment.transform.position, Vector3.zero);
                foreach (var c in equipment.GetComponentsInChildren<Collider>())
                {
                    if (c.enabled) bounds.Encapsulate(c.bounds);   // 꺼진 콜라이더의 bounds는 원점이라 영역이 부풀어난다
                }
                foreach (var r in equipment.GetComponentsInChildren<Renderer>())
                {
                    if (r.GetComponentInParent<PopcornPiece>() != null) continue;
                    bounds.Encapsulate(r.bounds);
                }
                entries.Add(new Entry { equipment = equipment, bounds = bounds });
            }
        }

        private void Update()
        {
            Equipment found = FindLookedEquipment(out Bounds bounds);
            if (found != current)
            {
                current = found;
                timer.Bind(current);
            }
            currentBounds = bounds;

            SetShown(current != null && current.TimerSeconds >= 0 && Follow());
        }

        // 카메라 정면 광선이 설비 영역을 지나는 가장 가까운 설비. 충돌체 조준(조준 중인 충돌체의 설비)도 인정한다.
        private Equipment FindLookedEquipment(out Bounds bounds)
        {
            bounds = default;
            if (viewCamera == null) return null;

            Collider aimed = interactor != null ? interactor.AimedCollider : null;
            Equipment aimedEquipment = aimed != null ? aimed.GetComponentInParent<Equipment>() : null;

            Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            Equipment best = null;
            float bestDistance = maxDistance;
            foreach (var entry in entries)
            {
                // 충돌체로 이미 조준 중인 설비가 우선이다.
                if (entry.equipment == aimedEquipment)
                {
                    bounds = entry.bounds;
                    return entry.equipment;
                }
                if (entry.bounds.IntersectRay(ray, out float distance) && distance <= bestDistance)
                {
                    best = entry.equipment;
                    bounds = entry.bounds;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // 설비 영역 중앙이 화면에 보이는 위치로 옮긴다. 카메라 뒤쪽이면 false.
        private bool Follow()
        {
            if (viewCamera == null || canvasRect == null) return false;

            Vector3 screen = viewCamera.WorldToScreenPoint(currentBounds.center + current.TimerAnchorOffset);
            if (screen.z <= 0f) return false;

            // 이 캔버스는 Screen Space Overlay 이므로 카메라 인자는 null. 앵커는 중앙(0.5, 0.5)이라고 가정한다.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            content.anchoredPosition = Clamp(local + screenOffset);
            return true;
        }

        private Vector2 Clamp(Vector2 position)
        {
            Rect canvas = canvasRect.rect;
            Vector2 half = content.rect.size * 0.5f;
            float minX = canvas.xMin + edgeMargin + half.x, maxX = canvas.xMax - edgeMargin - half.x;
            float minY = canvas.yMin + edgeMargin + half.y, maxY = canvas.yMax - edgeMargin - half.y;
            return new Vector2(Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX)), Mathf.Clamp(position.y, minY, Mathf.Max(minY, maxY)));
        }

        private void SetShown(bool value)
        {
            if (shown == value && content.gameObject.activeSelf == value) return;
            shown = value;
            content.gameObject.SetActive(value);
        }
    }
}
