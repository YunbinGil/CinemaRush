using System.Collections.Generic;
using System.IO;
using CinemaRush.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// <see cref="LowPolyIconModels"/>의 아이콘 전용 모델을 low poly 아이콘 팩과 비슷한 조명으로 찍어 투명 PNG로 저장하고 ItemData.icon에 연결한다.
    /// 직접 지정한 그림은 건드리지 않는다. 비어 있거나 이 도구가 만든 그림(<see cref="OutputFolder"/>)만 다시 굽는다.
    /// </summary>
    public static class ItemIconBaker
    {
        private const string ItemFolder = "Assets/Data/Items";
        private const string MenuFolder = "Assets/Data/Menus";
        private const string OutputFolder = "Assets/Imported/0Selected/UI/Inventory/Generated";
        private const int Size = 512;
        // 품목(ItemData)이 없는 그림. 파일만 굽고, 쓰는 쪽(PopperSettings 등)에서 직접 지정한다.
        private static readonly string[] LooseIcons = { "popcorn_burnt", "corn_cup_empty" };
        // 코드로 만든 모델 대신 게임 속 프리팹을 그대로 찍는 품목.
        private static readonly string[] PrefabIcons =
        {
            "Menu_zero_cola", "Menu_sprite", "Menu_water", "Menu_orange_juice", "Menu_fanta_pineapple", "Menu_beer",
            "Menu_nacho", "Menu_potato_chips", "Item_name_tag", "Item_name_tag_staff",
        };
        // 프리팹을 찍을 때의 자세. 정면이면 봉지가 납작해 보여 윗면과 옆면이 보이게 돌리고 살짝 기울인다.
        private static readonly Vector3 PrefabTurn = new(-12f, 24f, 0f);
        private const float PrefabRoll = -12f;
        private const float Margin = 1.08f;

        [MenuItem("CinemaRush/아이템 아이콘 굽기")]
        public static void Bake()
        {
            Directory.CreateDirectory(OutputFolder);
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ItemData", new[] { ItemFolder, MenuFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.Icon != null && !AssetDatabase.GetAssetPath(item.Icon).StartsWith(OutputFolder)) continue;
                if (BakeItem(item)) count++;
            }
            foreach (string name in LooseIcons)
            {
                string path = $"{OutputFolder}/Icon_{name}.png";
                File.WriteAllBytes(path, Render(LowPolyIconModels.Create(name)));
                Import(path);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"ItemIconBaker: 아이콘 {count}개를 {OutputFolder}에 저장했습니다.");
        }

        /// <summary>품목 하나의 아이콘을 구워 지정한다. 모델도 프리팹 지정도 없는 품목이면 false.</summary>
        internal static bool BakeItem(ItemData item)
        {
            byte[] png;
            if (System.Array.IndexOf(PrefabIcons, item.name) >= 0) png = Render(item.Prefab);
            else
            {
                LowPolyModel model = LowPolyIconModels.Create(item.name);
                if (model == null) return false;
                png = Render(model);
            }

            string path = $"{OutputFolder}/Icon_{item.name}.png";
            File.WriteAllBytes(path, png);
            Import(path);
            Assign(item, AssetDatabase.LoadAssetAtPath<Sprite>(path));
            return true;
        }

        /// <summary>프리팹을 <paramref name="prepare"/>로 손본 모습을 <see cref="OutputFolder"/>의 <paramref name="name"/>으로 굽는다.</summary>
        internal static Sprite BakeVariant(GameObject prefab, string name, System.Action<GameObject> prepare)
        {
            string path = $"{OutputFolder}/{name}.png";
            File.WriteAllBytes(path, Render(prefab, prepare));
            Import(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;   // 작은 슬롯에 줄여 그릴 때 계단이 지지 않게
            importer.SaveAndReimport();
        }

        private static void Assign(ItemData item, Sprite sprite)
        {
            var serialized = new SerializedObject(item);
            serialized.FindProperty("icon").objectReferenceValue = sprite;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static byte[] Render(LowPolyModel model) => Render((scene, created) => Spawn(scene, model, created));

        // 손에 들었을 때 보이는 면(-Z)을 비스듬히 찍는다.
        private static byte[] Render(GameObject prefab, System.Action<GameObject> prepare = null) => Render((scene, created) =>
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            prepare?.Invoke(go);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(PrefabTurn) * Quaternion.Euler(0f, 0f, PrefabRoll));
            // 기울인 물건은 경계 상자가 실제 모양보다 커서, 꼭짓점으로 화면을 맞춘다.
            var points = new List<Vector3>();
            // 3D 글자는 렌더하기 전에 메시를 만들어 둔다.
            foreach (var text in go.GetComponentsInChildren<TMPro.TMP_Text>()) text.ForceMeshUpdate();
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null)
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                    points.Add(filter.transform.TransformPoint(vertex));
            return points;
        });

        private static byte[] Render(System.Func<Scene, List<Object>, List<Vector3>> spawn)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var created = new List<Object> { target };
            try
            {
                List<Vector3> points = spawn(scene, created);
                Camera camera = CreateCamera(scene);
                camera.targetTexture = target;
                CreateLight(scene, new Vector3(42f, 38f, 0f), 1.15f, new Color(1f, 0.95f, 0.86f));
                CreateLight(scene, new Vector3(5f, -65f, 0f), 0.3f, new Color(0.8f, 0.85f, 1f));
                Frame(camera, points);

                // 검은 배경과 흰 배경의 차이로 투명도를 구한다. 렌더 파이프라인이 알파를 남기지 않아도 된다.
                Color[] onBlack = Capture(camera, Color.black);
                Color[] onWhite = Capture(camera, Color.white);
                return Encode(onBlack, onWhite);
            }
            finally
            {
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (Object asset in created) Object.DestroyImmediate(asset);
            }
        }

        // 색마다 메시 하나. 꼭짓점을 공유하지 않으므로 법선이 면 단위가 된다.
        internal static List<Vector3> Spawn(Scene scene, LowPolyModel model, List<Object> created)
        {
            var points = new List<Vector3>();
            foreach (var (color, vertices) in model.Parts)
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                var triangles = new int[vertices.Count];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0f);
                material.SetFloat("_SpecularHighlights", 0f);
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                // 알파가 1보다 작은 색은 비닐처럼 비쳐 보이게 그린다.
                if (color.a < 1f)
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)RenderQueue.Transparent;
                }

                var go = new GameObject("IconPart");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;

                created.Add(mesh);
                created.Add(material);
                points.AddRange(vertices);
            }
            return points;
        }

        internal static Camera CreateCamera(Scene scene)
        {
            var go = new GameObject("IconCamera");
            SceneManager.MoveGameObjectToScene(go, scene);
            var camera = go.AddComponent<Camera>();
            camera.scene = scene;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100f;
            return camera;
        }

        internal static void CreateLight(Scene scene, Vector3 euler, float intensity, Color color)
        {
            var go = new GameObject("IconLight");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.rotation = Quaternion.Euler(euler);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
        }

        // 화면에 보이는 정점 범위에 딱 맞춰 카메라를 놓는다. 카메라는 +Z를 본다.
        private static void Frame(Camera camera, List<Vector3> points)
        {
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points) bounds.Encapsulate(point);

            camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * Margin;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 1f);
        }

        internal static Color[] Capture(Camera camera, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();

            RenderTexture target = camera.targetTexture;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            Color[] pixels = texture.GetPixels();
            Object.DestroyImmediate(texture);
            return pixels;
        }

        internal static byte[] Encode(Color[] onBlack, Color[] onWhite, int width = Size, int height = Size)
        {
            var pixels = new Color[onBlack.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color black = onBlack[i].linear;
                Color white = onWhite[i].linear;
                float alpha = Mathf.Clamp01(1f - (white.g - black.g));
                if (alpha < 0.004f) continue;

                Color color = new Color(black.r / alpha, black.g / alpha, black.b / alpha).gamma;
                color.a = alpha;
                pixels[i] = color;
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return png;
        }
    }
}
