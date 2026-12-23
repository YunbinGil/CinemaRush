using System.Collections.Generic;
using System.IO;
using System.Linq;
using CinemaRush.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 팝콘 머신의 재질 맵·유리, 조리 로커 스위치, 주방 Reflection Probe를 만든다.
    /// 다시 실행하면 같은 에셋과 오브젝트를 덮어쓴다(GUID 유지).
    /// </summary>
    public static class PopcornMachineLookBuilder
    {
        private const string Model = "Assets/Imported/0Selected/props/popcorn_machine.glb";
        // 외부 에셋에서 파생한 텍스처는 에셋 저장소 쪽에 둔다.
        private const string Generated = "Assets/Imported/0Selected/props/Generated";
        private const string PopperPrefab = "Assets/Prefabs/Equipment/Popper.prefab";
        private const string ProbeFolder = "Assets/Textures/ReflectionProbes";
        private const float GlassMinAlpha = 0.24f;

        [MenuItem("CinemaRush/팝콘 머신 재질 적용")]
        public static void BuildMaterials()
        {
            var textures = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Texture2D>().ToDictionary(t => t.name);
            Directory.CreateDirectory(Generated);

            Texture2D normal = Export(textures["image_2"], "PopcornMachine_Normal", TextureImporterType.NormalMap, false,
                c => new Color(c.r, c.g, c.b, 1f));
            // glTF는 G=거칠기, B=금속성. URP Lit은 R=금속성, A=매끄러움이다.
            Texture2D metallic = Export(textures["image_1"], "PopcornMachine_MetallicSmoothness", TextureImporterType.Default, false,
                c => new Color(c.b, c.b, c.b, 1f - c.g));
            Texture2D glass = Export(textures["image_0"], "PopcornMachine_GlassColor", TextureImporterType.Default, true,
                c => new Color(c.r, c.g, c.b, Mathf.Max(c.a, GlassMinAlpha)));

            foreach (string part in new[] { "Body", "Pot", "Trim", "Glass" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/PopcornMachine_{part}.mat");
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
                if (part == "Glass")
                {
                    material.SetTexture("_BaseMap", glass);
                    material.SetTexture("_MainTex", glass);
                }
                else
                {
                    material.SetTexture("_MetallicGlossMap", metallic);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    // 맵을 쓰면 이 값은 맵의 매끄러움에 곱하는 배율이 된다.
                    material.SetFloat("_Smoothness", 1f);
                }
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
        }

        private static Texture2D Export(Texture2D source, string name, TextureImporterType type, bool color,
            System.Func<Color, Color> convert)
        {
            // 원본은 읽기 불가라 RenderTexture로 옮겨 읽는다. 저장된 값이 그대로 나오게 색 공간을 원본에 맞춘다.
            bool srgb = GraphicsFormatUtility.IsSRGBFormat(source.graphicsFormat);
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32,
                srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            Graphics.Blit(source, target);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, !srgb);
            texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);

            texture.SetPixels(texture.GetPixels().Select(convert).ToArray());
            string path = $"{Generated}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = type;
            importer.sRGBTexture = color;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        [MenuItem("CinemaRush/조리 로커 스위치 만들기")]
        public static void BuildSwitch()
        {
            Material black = Lit("Switch_Bezel", new Color(0.03f, 0.03f, 0.035f), 0.55f, 0f);
            Material red = Lit("Switch_Rocker", new Color(0.82f, 0.04f, 0.03f), 0.7f, 0.12f);
            Material white = Lit("Switch_Mark", Color.white, 0.3f, 0.35f);

            GameObject root = PrefabUtility.LoadPrefabContents(PopperPrefab);
            Transform power = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "PowerSwitch");
            foreach (string old in new[] { "Base", "Button", "Bezel", "Rocker" })
            {
                Transform child = power.Find(old);
                if (child != null) Object.DestroyImmediate(child.gameObject);
            }

            // 스위치 로컬 좌표: +Y가 기계 바깥, -Z가 위쪽.
            var bezel = new GameObject("Bezel").transform;
            bezel.SetParent(power, false);
            Box(bezel, "Back", new Vector3(0f, 0.033f, 0f), new Vector3(0.084f, 0.012f, 0.116f), black);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(bezel, "Side", new Vector3(side * 0.035f, 0.049f, 0f), new Vector3(0.014f, 0.022f, 0.116f), black);
                Box(bezel, "End", new Vector3(0f, 0.049f, side * 0.051f), new Vector3(0.056f, 0.022f, 0.014f), black);
            }

            var rocker = new GameObject("Rocker").transform;
            rocker.SetParent(power, false);
            rocker.localPosition = new Vector3(0f, 0.052f, 0f);
            Box(rocker, "Body", Vector3.zero, new Vector3(0.052f, 0.022f, 0.084f), red);
            // I(켜짐)는 위, O(꺼짐)는 아래.
            Box(rocker, "MarkOn", new Vector3(0f, 0.0114f, -0.022f), new Vector3(0.006f, 0.001f, 0.024f), white);
            var ring = new GameObject("MarkOff", typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(rocker, false);
            ring.transform.localPosition = new Vector3(0f, 0.0116f, 0.022f);
            ring.GetComponent<MeshFilter>().sharedMesh = SaveRing();
            ring.GetComponent<MeshRenderer>().sharedMaterial = white;

            var view = power.GetComponent<PopperRockerSwitch>();
            if (view == null) view = power.gameObject.AddComponent<PopperRockerSwitch>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("popper").objectReferenceValue = root.GetComponentInChildren<Popper>(true);
            serialized.FindProperty("rocker").objectReferenceValue = rocker;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            rocker.localRotation = Quaternion.Euler(serialized.FindProperty("tiltDegrees").floatValue, 0f, 0f);

            var collider = power.GetComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.045f, 0f);
            collider.size = new Vector3(0.1f, 0.06f, 0.13f);

            PrefabUtility.SaveAsPrefabAsset(root, PopperPrefab);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
        }

        private static Material Lit(string name, Color color, float smoothness, float glow)
        {
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (glow > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", color * glow);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Mesh SaveRing()
        {
            const string path = "Assets/Meshes/Switch_Ring.asset";
            const int sides = 24;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * 2f * i / sides;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices.Add(direction * 0.012f);
                vertices.Add(direction * 0.0075f);
                int a = i * 2, b = (i + 1) % sides * 2;
                triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh { name = "Switch_Ring" };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            if (created) AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        [MenuItem("CinemaRush/주방 반사 프로브 배치")]
        public static void BuildProbes()
        {
            Transform lighting = GameObject.Find("Environment/Lighting").transform;
            Renderer[] renderers = GameObject.Find("Lobby/Kitchen").GetComponentsInChildren<Renderer>();
            Bounds area = renderers[0].bounds;
            foreach (Renderer renderer in renderers) area.Encapsulate(renderer.bounds);
            area.Expand(new Vector3(0.5f, 0f, 3f));
            area.SetMinMax(new Vector3(area.min.x, 0f, area.min.z), new Vector3(area.max.x, 3.5f, area.max.z));

            Directory.CreateDirectory(ProbeFolder);
            AssetDatabase.Refresh();

            // 주방이 옆으로 길어 둘로 나눠야 반사에 가까운 물건이 비친다.
            for (int i = 0; i < 2; i++)
            {
                string name = $"ReflectionProbe_Kitchen_{i + 1}";
                Transform existing = lighting.Find(name);
                GameObject holder = existing != null ? existing.gameObject : new GameObject(name, typeof(ReflectionProbe));
                holder.transform.SetParent(lighting, false);

                float width = area.size.x / 2f;
                var center = new Vector3(area.min.x + width * (i + 0.5f), area.center.y, area.center.z);
                var capture = new Vector3(center.x, 1.7f, 0f);
                holder.transform.position = capture;

                var probe = holder.GetComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Custom;
                // 주방 물건이 Static이 아니어도 비치게 한다.
                probe.renderDynamicObjects = true;
                probe.boxProjection = true;
                probe.center = center - capture;
                probe.size = new Vector3(width + 1f, area.size.y, area.size.z);
                probe.resolution = 128;
                probe.blendDistance = 0.5f;

                string path = $"{ProbeFolder}/{name}.exr";
                Lightmapping.BakeReflectionProbe(probe, path);
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                EditorUtility.SetDirty(probe);
            }

            EditorSceneManager.MarkSceneDirty(lighting.gameObject.scene);
            EditorSceneManager.SaveScene(lighting.gameObject.scene);
        }
    }
}
