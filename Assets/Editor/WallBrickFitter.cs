using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 벽돌 벽(SM_Bld_Base_Wall_01)을 늘리거나 줄이면 벽돌도 같이 눌린다. 이 메뉴는 U를 월드 거리로 다시 잡은 메시를
    /// 만들어, 폭과 상관없이 벽돌 크기가 같고 같은 줄의 벽끼리 이어지게 한다.
    /// 대상은 전에 맞춘 벽 전부와 지금 선택한 오브젝트 아래의 벽이다. 메시는 씬마다 Assets/Meshes/WallBricks_씬이름.asset에 모은다.
    /// 씬은 저장하지 않는다.
    /// </summary>
    internal static class WallBrickFitter
    {
        private const string MenuPath = "CinemaRush/벽돌 폭 맞추기";
        private const string SourceMeshName = "SM_Bld_Base_Wall_01";

        [MenuItem(MenuPath)]
        private static void Fit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("플레이 중에는 벽을 맞출 수 없습니다.");
                return;
            }

            var scene = SceneManager.GetActiveScene();
            string path = $"Assets/Meshes/WallBricks_{scene.name}.asset";

            var fitted = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshFilter>(true))
                .Where(filter => filter.sharedMesh != null && AssetDatabase.GetAssetPath(filter.sharedMesh) == path);
            var selected = Selection.gameObjects.Where(go => go.scene == scene)
                .SelectMany(go => go.GetComponentsInChildren<MeshFilter>(true));
            var walls = fitted.Concat(selected).Distinct().Where(filter => SourceMesh(filter) != null).ToList();
            if (walls.Count == 0)
            {
                Debug.Log("맞출 벽돌 벽이 없습니다. 벽이나 벽을 담은 오브젝트를 선택하고 다시 누르세요.");
                return;
            }

            var taken = new HashSet<Mesh>();
            int added = 0, updated = 0;
            foreach (var filter in walls)
            {
                var source = SourceMesh(filter);
                var uv = WorldUv(filter.transform, source);
                var mesh = filter.sharedMesh;
                // 복제한 벽은 원본과 메시를 같이 쓰고 있으므로, 두 번째부터는 새로 만든다.
                if (mesh != null && AssetDatabase.GetAssetPath(mesh) == path && taken.Add(mesh))
                {
                    if (Same(mesh.uv, uv)) continue;
                    Fill(mesh, source, uv);
                    EditorUtility.SetDirty(mesh);
                    updated++;
                    continue;
                }

                var created = new Mesh { name = $"Wall_{filter.name}" };
                Fill(created, source, uv);
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                {
                    created.name = Path.GetFileNameWithoutExtension(path);
                    AssetDatabase.CreateAsset(created, path);
                }
                else AssetDatabase.AddObjectToAsset(created, path);

                Undo.RecordObject(filter, "벽돌 폭 맞추기");
                filter.sharedMesh = created;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                taken.Add(created);
                added++;
            }

            AssetDatabase.SaveAssetIfDirty(new GUID(AssetDatabase.AssetPathToGUID(path)));
            if (added > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"벽돌 벽 {walls.Count}개를 확인했습니다. 새로 맞춤 {added}, 다시 맞춤 {updated}." + (added > 0 ? " 씬을 저장하세요." : ""));
        }

        /// <summary>벽돌 벽이면 눌리기 전의 원본 메시, 아니면 null.</summary>
        private static Mesh SourceMesh(MeshFilter filter)
        {
            var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(filter);
            var mesh = original != null ? original.sharedMesh : null;
            return mesh != null && mesh.name.StartsWith(SourceMeshName) ? mesh : null;
        }

        // 앞뒤와 위아래 면의 U를 벽을 따라 잰 월드 거리로 잡는다. 옆 끝면은 두께 방향이라 그대로 둔다.
        private static Vector2[] WorldUv(Transform wall, Mesh source)
        {
            var vertices = source.vertices;
            var normals = source.normals;
            var uv = source.uv;
            float tile = source.bounds.size.x; // 원본 벽 한 장의 폭이 텍스처 한 장이다.
            for (int i = 0; i < uv.Length; i++)
            {
                if (Mathf.Abs(normals[i].x) > 0.5f) continue;
                var tangent = Vector3.Cross(Vector3.up, wall.TransformDirection(normals[i]));
                if (tangent.sqrMagnitude < 0.5f) tangent = wall.right;
                uv[i].x = Vector3.Dot(wall.TransformPoint(vertices[i]), tangent.normalized) / tile;
            }
            if (Mathf.Abs(wall.lossyScale.y - 1f) > 0.01f) FitHeight(wall, source, uv);
            return uv;
        }

        // 높이를 늘리거나 줄인 벽은 V도 월드 높이로 다시 잡아, 벽돌 높이를 원본과 같게 둔다.
        private static void FitHeight(Transform wall, Mesh source, Vector2[] uv)
        {
            var vertices = source.vertices;
            var normals = source.normals;
            var original = source.uv;
            var faces = Enumerable.Range(0, uv.Length).Where(i => Mathf.Abs(normals[i].z) > 0.5f).ToList();
            int low = faces.OrderBy(i => vertices[i].y).First();
            int high = faces.OrderByDescending(i => vertices[i].y).First();
            float perMeter = (original[high].y - original[low].y) / (vertices[high].y - vertices[low].y);
            foreach (int i in faces)
                uv[i].y = original[i].y + perMeter * (wall.TransformPoint(vertices[i]).y - vertices[i].y);
        }

        private static void Fill(Mesh mesh, Mesh source, Vector2[] uv)
        {
            mesh.Clear();
            mesh.vertices = source.vertices;
            mesh.normals = source.normals;
            mesh.tangents = source.tangents;
            mesh.uv = uv;
            mesh.uv2 = source.uv2;
            mesh.colors = source.colors;
            mesh.subMeshCount = source.subMeshCount;
            for (int i = 0; i < source.subMeshCount; i++) mesh.SetTriangles(source.GetTriangles(i), i);
            mesh.RecalculateBounds();
        }

        private static bool Same(Vector2[] a, Vector2[] b) =>
            a.Length == b.Length && !a.Where((value, i) => (value - b[i]).sqrMagnitude > 1e-6f).Any();
    }
}
