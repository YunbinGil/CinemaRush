using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// Tilemap(GameObject Brush)으로 깐 바닥 타일들의 메시를 하나로 합치고
    /// 단일 MeshCollider를 만든다. 드로우콜과 콜라이더 수를 줄이기 위함.
    /// 원본 타일은 삭제하지 않고 비활성화하므로 Restore로 되돌릴 수 있다.
    /// 결과물은 자식 오브젝트 "CombinedFloor"에 만든다(Tilemap에는 TilemapRenderer가 있어
    /// MeshRenderer를 같은 오브젝트에 붙일 수 없다). 타일은 모두 같은 머티리얼을 쓴다고 가정한다.
    /// </summary>
    public class FloorMeshCombiner : MonoBehaviour
    {
        private const string ResultName = "CombinedFloor";

        [SerializeField, HideInInspector] private List<GameObject> mergedTiles = new List<GameObject>();
        [SerializeField, HideInInspector] private GameObject resultObject;

        [ContextMenu("Merge Floor Meshes & Collider")]
        public void CombineFloor()
        {
            if (mergedTiles.Count > 0)
            {
                Debug.LogWarning("이미 병합된 상태입니다. 타일을 수정하려면 Restore Floor Tiles 후 다시 병합하세요.", this);
                return;
            }

            var combineList = new List<CombineInstance>();
            var tiles = new List<GameObject>();
            Material material = null;

            // 비활성 자식은 의도적으로 끈 것이므로 제외한다.
            foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.gameObject == gameObject || mf.gameObject == resultObject || mf.sharedMesh == null)
                    continue;

                if (material == null)
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr != null) material = mr.sharedMaterial;
                }

                combineList.Add(new CombineInstance
                {
                    mesh = mf.sharedMesh,
                    transform = transform.worldToLocalMatrix * mf.transform.localToWorldMatrix
                });
                tiles.Add(mf.gameObject);
            }

            if (combineList.Count == 0)
            {
                Debug.LogWarning("합칠 자식 메시가 없습니다.", this);
                return;
            }

            var combined = new Mesh
            {
                name = "CombinedFloor",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 // 타일이 많아도 안전하게
            };
            combined.CombineMeshes(combineList.ToArray(), true, true);

            combined = SaveMeshAsset(combined);

            var result = new GameObject(ResultName);
            result.transform.SetParent(transform, false);
            result.layer = gameObject.layer;
            result.isStatic = true;
            resultObject = result;

            result.AddComponent<MeshFilter>().sharedMesh = combined;
            var resultRenderer = result.AddComponent<MeshRenderer>();
            if (material != null) resultRenderer.sharedMaterial = material;
            result.AddComponent<MeshCollider>().sharedMesh = combined;

            foreach (var tile in tiles)
            {
                tile.SetActive(false);
                mergedTiles.Add(tile);
            }

            MarkDirty();
            Debug.Log($"바닥 타일 {combineList.Count}개를 메시 1개, 콜라이더 1개로 병합했습니다.", this);
        }

        [ContextMenu("Restore Floor Tiles")]
        public void Restore()
        {
            foreach (var tile in mergedTiles)
                if (tile != null) tile.SetActive(true);
            mergedTiles.Clear();

            if (resultObject != null)
            {
                if (Application.isPlaying) Destroy(resultObject);
                else DestroyImmediate(resultObject);
            }
            resultObject = null;

            MarkDirty();
        }

        // 메시를 에셋으로 저장하지 않으면 씬을 다시 열 때 메시(와 콜라이더)가 사라진다.
        private Mesh SaveMeshAsset(Mesh mesh)
        {
#if UNITY_EDITOR
            if (Application.isPlaying) return mesh;
            string folder = "Assets/Meshes";
            if (!UnityEditor.AssetDatabase.IsValidFolder(folder)) UnityEditor.AssetDatabase.CreateFolder("Assets", "Meshes");
            string path = $"{folder}/CombinedFloor_{gameObject.scene.name}.asset";
            UnityEditor.AssetDatabase.DeleteAsset(path);
            UnityEditor.AssetDatabase.CreateAsset(mesh, path);
            UnityEditor.AssetDatabase.SaveAssets();
#endif
            return mesh;
        }

        private void MarkDirty()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            if (!Application.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }
    }
}
