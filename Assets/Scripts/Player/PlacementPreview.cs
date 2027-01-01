using System.Collections.Generic;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 손에 든 물건을 내려놓을 위치에 반투명 미리보기를 띄운다.
    /// 놓을 수 있으면 초록, 없으면 빨강. 제자리로 가져오기를 조준하면 돌아올 자리에도 띄운다. 판정은 표면 기울기, 금지 영역(<see cref="NoPlacementZone"/>), 다른 물체와의 겹침으로 한다.
    /// </summary>
    public class PlacementPreview : MonoBehaviour
    {
        [SerializeField] private Material validMaterial;
        [SerializeField] private Material invalidMaterial;
        [Tooltip("표면 법선의 위쪽 성분이 이 값 이상이어야 놓을 수 있다(1=수평, 0=수직). 벽은 불가")]
        [SerializeField, Range(0f, 1f)] private float minUpDot = 0.7f;
        [Tooltip("겹침 검사에서 물건 크기를 줄이는 거리(m). 표면에 닿아 있는 것을 겹침으로 보지 않게 한다")]
        [SerializeField, Min(0f)] private float overlapSkin = 0.02f;

        private GameObject root;
        private Renderer[] renderers;
        private ItemInstance shownItem;
        private int colorState = -1;   // -1 미설정, 0 불가, 1 가능

        private readonly List<HomePose> homePoses = new List<HomePose>();
        private readonly List<GameObject> homeGhosts = new List<GameObject>();
        private IHomePreview shownHomes;

        public bool IsShowing => root != null && root.activeSelf;

        /// <summary>
        /// 미리보기를 지정 표면 위로 옮기고 색을 갱신한다. 놓을 수 있으면 true.
        /// 위치·회전은 <see cref="PlayerHands.GetPlacementPose"/>가 정한다.
        /// </summary>
        public bool Show(PlayerHands hands, ItemInstance item, Vector3 point, Vector3 normal, LayerMask mask)
        {
            if (shownItem != item) Rebuild(item);
            if (root == null) return false;

            hands.GetPlacementPose(item, point, normal, out Vector3 position, out Quaternion rotation, out Bounds bounds);
            root.transform.SetPositionAndRotation(position, rotation);
            root.SetActive(true);

            bool valid = normal.y >= minUpDot && !NoPlacementZone.Blocks(point) && !Overlaps(bounds, mask, hands);
            SetColor(valid);
            return valid;
        }

        /// <summary>
        /// <paramref name="source"/>가 가져올 물건들이 돌아올 자리에 미리보기를 띄운다. null이면 지운다.
        /// </summary>
        public void ShowHomes(IHomePreview source, Material material)
        {
            homePoses.Clear();
            source?.AddHomePoses(homePoses);
            // 대상이나 가져올 개수가 바뀔 때만 다시 만든다.
            if (ReferenceEquals(source, shownHomes) && homePoses.Count == homeGhosts.Count) return;

            ClearHomes();
            shownHomes = source;
            if (material == null) return;

            var parts = new List<Renderer>();
            foreach (var pose in homePoses)
            {
                parts.Clear();
                GameObject ghost = Copy(pose.Item, parts);
                ghost.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
                Paint(parts, material);
                homeGhosts.Add(ghost);
            }
        }

        private void ClearHomes()
        {
            foreach (var ghost in homeGhosts) Destroy(ghost);
            homeGhosts.Clear();
            shownHomes = null;
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        private bool Overlaps(Bounds bounds, LayerMask mask, PlayerHands hands)
        {
            Vector3 extents = bounds.extents - Vector3.one * overlapSkin;
            if (extents.x <= 0f || extents.y <= 0f || extents.z <= 0f) return false;

            // 바닥에 닿은 면을 겹침으로 세지 않도록 skin 만큼 띄워서 검사한다.
            Vector3 center = bounds.center + Vector3.up * overlapSkin;
            var hits = Physics.OverlapBox(center, extents, Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.GetComponentInParent<PlayerHands>() == hands) continue;   // 플레이어 자신은 무시
                return true;
            }
            return false;
        }

        private void SetColor(bool valid)
        {
            int state = valid ? 1 : 0;
            if (state == colorState) return;

            colorState = state;
            Paint(renderers, valid ? validMaterial : invalidMaterial);
        }

        private static void Paint(IEnumerable<Renderer> renderers, Material material)
        {
            foreach (var r in renderers)
            {
                var materials = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                r.sharedMaterials = materials;
            }
        }

        private void Rebuild(ItemInstance item)
        {
            if (root != null) Destroy(root);
            root = null;
            renderers = null;
            colorState = -1;
            shownItem = item;
            if (item == null) return;

            var list = new List<Renderer>();
            root = Copy(item.View.transform, list);
            renderers = list.ToArray();
            root.SetActive(false);
        }

        // 원본 오브젝트를 복제하면 스크립트·콜라이더까지 따라오므로, 메시와 렌더러만 같은 배치로 복사한다.
        private static GameObject Copy(Transform source, List<Renderer> list)
        {
            var root = new GameObject("PlacementPreview");
            root.transform.localScale = source.lossyScale;

            foreach (var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                var sourceRenderer = filter.GetComponent<MeshRenderer>();
                if (sourceRenderer == null || filter.sharedMesh == null) continue;

                var part = new GameObject(filter.name);
                part.transform.SetParent(root.transform, false);
                // 원본의 루트 기준 상대 배치를 그대로 옮긴다.
                part.transform.localPosition = source.InverseTransformPoint(filter.transform.position);
                part.transform.localRotation = Quaternion.Inverse(source.rotation) * filter.transform.rotation;
                part.transform.localScale = Vector3.Scale(
                    filter.transform.lossyScale, InverseScale(source.lossyScale));

                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = sourceRenderer.sharedMaterials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                list.Add(renderer);
            }
            return root;
        }

        private static Vector3 InverseScale(Vector3 s) => new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        private void OnDisable()
        {
            Hide();
            ClearHomes();
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root);
            ClearHomes();
        }
    }
}
