using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 대상의 외곽선만 강조한다.
    /// 일반 플레이의 호버는 흰색, 튜토리얼 안내는 노란색이며 둘이 겹치면 노란색이 우선한다.
    /// 원본 머티리얼은 건드리지 않고, 강조 중에만 매 프레임 외곽선 메시를 추가로 그린다.
    /// </summary>
    public class HighlightEffect : MonoBehaviour
    {
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int BoundsCenterId = Shader.PropertyToID("_BoundsCenterOS");
        private static readonly int SmoothId = Shader.PropertyToID("_Smooth");

        [Tooltip("비워두면 자식의 모든 MeshRenderer를 쓴다. 외부 에셋은 Visual 자식만 지정")]
        [SerializeField] private MeshRenderer[] renderers;
        [Tooltip("비워두면 PlayerInteractor 가 자기 설정을 넘겨준다")]
        [SerializeField] private InteractionSettings settings;
        [Tooltip("공용 외곽선 두께에 곱하는 값. 컵처럼 작은 물체는 1보다 작게 해서 윤곽선이 물체를 덮지 않게 한다")]
        [SerializeField, Min(0.01f)] private float widthScale = 1f;
        [Tooltip("모서리 보정(0 = 법선 방향, 1 = 중심에서 바깥). 음수면 공용 머티리얼 값을 쓴다. 속이 비고 안쪽 면이 보이는 물체(컵 등)는 0으로 둔다. 1이면 안쪽 면이 바깥으로 부풀어 겉면 전체가 빛난다")]
        [SerializeField, Range(-1f, 1f)] private float cornerSmoothing = -1f;

        private struct Part
        {
            public MeshRenderer Renderer;
            public Mesh Mesh;
            public MaterialPropertyBlock Block;   // 메시 중심(오브젝트 공간). 모서리 외곽선이 끊기지 않게 하는 데 쓴다
        }

        private readonly List<Part> parts = new List<Part>();
        private Material outline;
        private bool cached;
        private bool hovered;
        private bool tutorial;

        /// <summary>강조하는 부분의 월드 범위. 그릴 메시가 없으면 콜라이더, 그것도 없으면 위치를 쓴다.</summary>
        public Bounds WorldBounds
        {
            get
            {
                if (!cached) CacheParts();
                var bounds = new Bounds();
                bool any = false;
                for (int i = 0; i < parts.Count; i++)
                {
                    var renderer = parts[i].Renderer;
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    if (any) bounds.Encapsulate(renderer.bounds);
                    else bounds = renderer.bounds;
                    any = true;
                }
                if (any) return bounds;
                return TryGetComponent(out Collider area) ? area.bounds : new Bounds(transform.position, Vector3.zero);
            }
        }

        /// <summary>설정이 비어 있을 때만 채운다.</summary>
        public void Configure(InteractionSettings fallback)
        {
            if (settings == null) settings = fallback;
        }

        /// <summary>튜토리얼 안내 강조(노란색).</summary>
        public void SetYellow()
        {
            tutorial = true;
            Refresh();
        }

        /// <summary>일반 호버 강조(흰색). 튜토리얼 강조 중이면 노란색을 유지한다.</summary>
        public void SetWhite()
        {
            hovered = true;
            Refresh();
        }

        /// <summary>호버만 해제한다. 튜토리얼 강조는 유지.</summary>
        public void ClearHover()
        {
            hovered = false;
        }

        /// <summary>튜토리얼 강조만 해제한다. 호버 중이면 흰색으로 돌아간다.</summary>
        public void ClearTutorial()
        {
            tutorial = false;
            if (hovered) Refresh();
        }

        /// <summary>호버와 튜토리얼 강조를 모두 해제한다.</summary>
        public void Clear()
        {
            hovered = false;
            tutorial = false;
        }

        private void OnDisable()
        {
            hovered = false;
        }

        private void OnDestroy()
        {
            if (outline != null) Destroy(outline);
        }

        private void LateUpdate()
        {
            if (!hovered && !tutorial) return;
            if (outline == null) return;

            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part.Renderer == null || part.Mesh == null) continue;
                if (!part.Renderer.enabled || !part.Renderer.gameObject.activeInHierarchy) continue;

                // 서브메시마다 한 번씩 그려야 재질이 여러 개인 모델도 전체가 강조된다.
                for (int sub = 0; sub < part.Mesh.subMeshCount; sub++)
                {
                    Graphics.DrawMesh(part.Mesh, part.Renderer.localToWorldMatrix, outline,
                        part.Renderer.gameObject.layer, null, sub, part.Block);
                }
            }
        }

        // 색이 바뀔 수 있는 시점(켤 때)에만 머티리얼 값을 갱신한다.
        private void Refresh()
        {
            if (settings == null || settings.OutlineMaterial == null)
            {
                Debug.LogWarning("HighlightEffect: InteractionSettings 또는 외곽선 머티리얼이 없어 강조할 수 없습니다.", this);
                return;
            }

            if (!cached) CacheParts();

            if (outline == null) outline = new Material(settings.OutlineMaterial);
            outline.SetColor(OutlineColorId, tutorial ? settings.TutorialColor : settings.HoverColor);
            outline.SetFloat(OutlineWidthId, settings.OutlineWidth);

            // 물체별 두께·모서리 보정은 부품별 속성 블록에 넣어 공용 머티리얼을 건드리지 않는다.
            for (int i = 0; i < parts.Count; i++)
            {
                parts[i].Block.SetFloat(OutlineWidthId, settings.OutlineWidth * widthScale);
                if (cornerSmoothing >= 0f) parts[i].Block.SetFloat(SmoothId, cornerSmoothing);
            }
        }

        private void CacheParts()
        {
            cached = true;

            var targets = renderers != null && renderers.Length > 0
                ? renderers
                : GetComponentsInChildren<MeshRenderer>();

            foreach (var target in targets)
            {
                if (target == null) continue;
                var filter = target.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var block = new MaterialPropertyBlock();
                block.SetVector(BoundsCenterId, filter.sharedMesh.bounds.center);
                parts.Add(new Part { Renderer = target, Mesh = filter.sharedMesh, Block = block });
            }
        }
    }
}
