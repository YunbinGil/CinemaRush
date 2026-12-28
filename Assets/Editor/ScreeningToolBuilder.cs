using System;
using System.Collections.Generic;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Screening;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 상영 중 점검에 쓰는 무전기, 적외선 온도계, 거치대를 만든다(메시, 머티리얼, 프리팹, ItemData).
    /// 단위는 m이고 화면이 있는 앞면이 -Z를 본다. 손에 들면 그대로 화면이 보인다. 아이콘도 같은 모델로 굽는다.
    /// </summary>
    public static class ScreeningToolBuilder
    {
        private const string MeshFolder = "Assets/Imported/Generated";
        private const string PrefabFolder = "Assets/Prefabs/Items";
        private const string DockPath = "Assets/Prefabs/Furniture/ToolDock.prefab";
        private const string FontPath = "Assets/Imported/Fonts/NanumGothicBold SDF.asset";
        // LowPolyModel은 아주 작은 삼각형을 버리므로 크게 만들고 메시로 옮길 때 되돌린다.
        internal const float ModelScale = 100f;
        private const float FaceTilt = 20f;          // 온도계 뒷면이 위를 보는 각도

        private static readonly Color Black = Hex("26272B");
        private static readonly Color Dark = Hex("131417");
        private static readonly Color Gray = Hex("4A4C53");
        private static readonly Color Yellow = Hex("F5B71E");
        private static readonly Color Lcd = Hex("A9BFA0");
        private static readonly Color BacklightColor = Hex("7F8CFF");
        private static readonly Color Lens = Hex("8E1B1B");

        internal static readonly Dictionary<Color, string> MaterialNames = new Dictionary<Color, string>
        {
            { Black, "Tool_Black" }, { Dark, "Tool_Dark" }, { Gray, "Tool_Gray" },
            { Yellow, "Tool_Yellow" }, { Lcd, "Tool_Lcd" }, { Lens, "Tool_Lens" },
        };

        private static readonly Vector3 FaceCenter = new Vector3(0f, 0.137f, -0.0445f);

        [MenuItem("CinemaRush/점검 도구 만들기 (무전기, 온도계)")]
        public static void Build()
        {
            var radio = BuildRadio();
            var thermometer = BuildThermometer();
            MakeItem("Item_radio", "radio", "무전기", radio);
            MakeItem("Item_thermometer", "thermometer", "온도계", thermometer);
            BuildDock();
            AssetDatabase.SaveAssets();
        }

        internal static LowPolyModel RadioIcon()
        {
            var m = RadioModel();
            m.Rotate(Quaternion.Euler(-12f, 28f, 0f) * Quaternion.Euler(0f, 0f, -14f));
            return m;
        }

        internal static LowPolyModel ThermometerIcon()
        {
            var m = ThermometerModel();
            m.Rotate(Quaternion.Euler(-14f, 52f, 0f));
            return m;
        }

        // ─── 무전기 ──────────────────────────────────────────────────────────

        private static LowPolyModel RadioModel()
        {
            var m = new LowPolyModel();
            const float front = -0.0145f;

            // 몸체: 모서리를 깎은 상자. 위로 갈수록 살짝 좁아진다.
            Loft(m, Black, true, true,
                Slab(0f, 0.058f, 0.022f, 0.006f), Slab(0.005f, 0.066f, 0.029f, 0.006f),
                Slab(0.122f, 0.066f, 0.029f, 0.006f), Slab(0.138f, 0.062f, 0.027f, 0.006f),
                Slab(0.143f, 0.056f, 0.022f, 0.005f));

            // 스피커 구멍 3줄 5칸
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 5; column++)
                {
                    float x = (column - 2) * 0.0106f;
                    float y = 0.093f + row * 0.0105f;
                    Box(m, Dark, new Vector3(x - 0.004f, y - 0.0017f, front - 0.0006f), new Vector3(x + 0.004f, y + 0.0017f, front + 0.001f));
                }
            // 액정이 있는 어두운 창과 아래쪽 홈
            Box(m, Dark, new Vector3(-0.023f, 0.053f, front - 0.0005f), new Vector3(0.023f, 0.077f, front + 0.001f));
            Box(m, Gray, new Vector3(-0.014f, 0.02f, front - 0.0005f), new Vector3(0.014f, 0.0215f, front + 0.001f));

            // 옆면의 송신 버튼. 노란 테두리 안에 검은 버튼
            Box(m, Yellow, new Vector3(-0.0355f, 0.068f, -0.0095f), new Vector3(-0.031f, 0.118f, 0.0095f));
            Box(m, Black, new Vector3(-0.0375f, 0.072f, -0.0065f), new Vector3(-0.034f, 0.114f, 0.0065f));
            Box(m, Dark, new Vector3(-0.0345f, 0.044f, -0.006f), new Vector3(-0.032f, 0.058f, 0.006f));

            // 윗면: 전원 버튼, 채널 스위치, 안테나
            Cylinder(m, Gray, new Vector3(-0.019f, 0.142f, 0f), 0.0068f, 0.0068f, 0.0045f, 10);
            Cylinder(m, Dark, new Vector3(-0.019f, 0.1465f, 0f), 0.0045f, 0.0045f, 0.0008f, 10);
            Box(m, Dark, new Vector3(-0.008f, 0.142f, -0.0075f), new Vector3(0.0085f, 0.1455f, 0.0075f));
            Box(m, Yellow, new Vector3(-0.0065f, 0.1455f, -0.0025f), new Vector3(0.007f, 0.1485f, 0.0025f));
            Cylinder(m, Dark, new Vector3(0.0205f, 0.14f, 0f), 0.0085f, 0.0075f, 0.01f, 10);
            Cylinder(m, Black, new Vector3(0.0205f, 0.15f, 0f), 0.0062f, 0.0072f, 0.05f, 10);
            Cylinder(m, Black, new Vector3(0.0205f, 0.2f, 0f), 0.0072f, 0.0035f, 0.006f, 10);

            // 뒷면의 벨트 클립
            Box(m, Dark, new Vector3(-0.011f, 0.045f, 0.018f), new Vector3(0.011f, 0.12f, 0.021f));
            Box(m, Dark, new Vector3(-0.011f, 0.108f, 0.013f), new Vector3(0.011f, 0.12f, 0.019f));
            return m;
        }

        private static GameObject BuildRadio()
        {
            var root = new GameObject("Item_Radio");
            try
            {
                var visual = Visual(root.transform, "Radio", RadioModel());
                AddCollider(visual, new Vector3(0f, 0.0725f, 0f), new Vector3(0.07f, 0.145f, 0.034f));
                AddCollider(visual, new Vector3(0.0205f, 0.175f, 0f), new Vector3(0.016f, 0.062f, 0.016f));
                var text = Text(root.transform, new Vector3(0f, 0.065f, -0.0155f), Quaternion.identity, new Vector2(0.044f, 0.022f), 0.16f, "CH2", Color.white);

                Holdable(root, visual, new Vector3(-0.02f, -0.02f, -0.05f), new Vector3(14f, 14f, 0f));
                var radio = root.AddComponent<Radio>();
                Set(radio, "display", text);
                Set(radio, "handOffset", new Vector3(0.03f, -0.04f, 0.08f));
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Item_Radio.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ─── 온도계 ──────────────────────────────────────────────────────────

        private static LowPolyModel ThermometerModel()
        {
            var m = new LowPolyModel();

            // 손잡이: 아래로 갈수록 사용자 쪽으로 기운다.
            Loft(m, Black, true, true,
                Slab(0f, 0.034f, 0.046f, 0.008f, -0.02f), Slab(0.006f, 0.038f, 0.05f, 0.009f, -0.02f),
                Slab(0.05f, 0.033f, 0.042f, 0.009f, -0.011f), Slab(0.11f, 0.034f, 0.046f, 0.009f, -0.002f));
            // 방아쇠와 받침
            Box(m, Yellow, new Vector3(-0.006f, 0.074f, 0.014f), new Vector3(0.006f, 0.1f, 0.028f));

            // 머리 뒤쪽의 노란 테두리. 뒷면은 위를 보게 기울어 있다.
            Loft(m, Yellow, true, true,
                Ring(0.137f, 0.056f, 0.072f, 0.007f, -0.0445f, true), Ring(0.137f, 0.062f, 0.078f, 0.01f, -0.037f, true),
                Ring(0.137f, 0.062f, 0.076f, 0.012f, 0.012f, false), Ring(0.137f, 0.054f, 0.066f, 0.01f, 0.018f, false));
            // 앞으로 뻗은 검은 몸통과 노란 앞마개
            Loft(m, Black, true, true,
                Ring(0.137f, 0.056f, 0.066f, 0.01f, 0.014f, false), Ring(0.139f, 0.05f, 0.056f, 0.01f, 0.07f, false));
            Loft(m, Yellow, true, true,
                Ring(0.139f, 0.052f, 0.058f, 0.01f, 0.068f, false), Ring(0.139f, 0.05f, 0.055f, 0.01f, 0.086f, false),
                Ring(0.139f, 0.044f, 0.048f, 0.01f, 0.09f, false));
            for (int i = 0; i < 4; i++)
                foreach (float side in new[] { -1f, 1f })
                {
                    float z = 0.03f + i * 0.009f;
                    float x = side * 0.0265f;
                    Box(m, Dark, new Vector3(x - 0.0025f, 0.127f, z), new Vector3(x + 0.0025f, 0.151f, z + 0.0035f));
                }
            // 렌즈 구멍과 레이저
            Tube(m, Dark, new Vector3(0f, 0.133f, 0.0895f), 0.014f, 0.0015f);
            Tube(m, Gray, new Vector3(0f, 0.133f, 0.0905f), 0.009f, 0.0012f);
            Tube(m, Lens, new Vector3(0f, 0.153f, 0.0895f), 0.0035f, 0.0015f);

            // 뒷면: 액정과 버튼 세 개
            var face = Matrix4x4.TRS(FaceCenter, Quaternion.Euler(FaceTilt, 0f, 0f), Vector3.one);
            Box(m, Dark, new Vector3(-0.022f, -0.01f, -0.0012f), new Vector3(0.022f, 0.03f, 0.002f), face);
            Box(m, Lcd, new Vector3(-0.019f, -0.007f, -0.0018f), new Vector3(0.019f, 0.027f, 0.001f), face);
            for (int i = -1; i <= 1; i++)
                Box(m, Black, new Vector3(i * 0.013f - 0.0048f, -0.025f + (i == 0 ? -0.002f : 0f), -0.003f),
                    new Vector3(i * 0.013f + 0.0048f, -0.0165f + (i == 0 ? -0.002f : 0f), 0.002f), face);
            return m;
        }

        private static GameObject BuildThermometer()
        {
            var root = new GameObject("Item_Thermometer");
            try
            {
                var visual = Visual(root.transform, "Thermometer", ThermometerModel());
                AddCollider(visual, new Vector3(0f, 0.137f, 0.022f), new Vector3(0.062f, 0.078f, 0.138f));
                AddCollider(visual, new Vector3(0f, 0.05f, -0.01f), new Vector3(0.038f, 0.1f, 0.062f));

                Quaternion tilt = Quaternion.Euler(FaceTilt, 0f, 0f);
                // 켜졌을 때만 보이는 것들. 꺼지면 빈 액정만 남는다.
                var screen = new GameObject("Screen");
                screen.transform.SetParent(root.transform, false);
                Backlight(screen.transform, tilt);
                var reading = Text(screen.transform, FaceCenter + tilt * new Vector3(0f, 0.006f, -0.0025f), tilt,
                    new Vector2(0.036f, 0.02f), 0.17f, "--.-", Dark);
                Text(screen.transform, FaceCenter + tilt * new Vector3(0.0135f, 0.0215f, -0.0025f), tilt,
                    new Vector2(0.01f, 0.01f), 0.055f, "°C", Dark).name = "Unit";

                var muzzle = new GameObject("Muzzle").transform;
                muzzle.SetParent(root.transform, false);
                muzzle.localPosition = new Vector3(0f, 0.153f, 0.092f);
                var laser = muzzle.gameObject.AddComponent<LineRenderer>();
                laser.positionCount = 2;
                laser.useWorldSpace = true;
                laser.startWidth = laser.endWidth = 0.003f;
                laser.shadowCastingMode = ShadowCastingMode.Off;
                laser.receiveShadows = false;
                laser.sharedMaterial = Unlit("Tool_Laser", new Color(1f, 0.05f, 0.05f));
                laser.enabled = false;

                Holdable(root, visual, new Vector3(-0.03f, -0.03f, -0.04f), Vector3.zero);
                var thermometer = root.AddComponent<Thermometer>();
                Set(thermometer, "display", reading);
                Set(thermometer, "laser", laser);
                Set(thermometer, "screen", screen);
                screen.SetActive(false);
                Set(thermometer, "muzzle", muzzle);
                Set(thermometer, "handOffset", new Vector3(-0.012f, -0.04f, -0.02f));
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Item_Thermometer.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // 액정을 덮는 파란 판과, 테두리와 손을 살짝 비추는 빛
        private static void Backlight(Transform parent, Quaternion tilt)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Backlight";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = FaceCenter + tilt * new Vector3(0f, 0.01f, -0.0022f);
            panel.transform.localRotation = tilt;
            panel.transform.localScale = new Vector3(0.0388f, 0.0348f, 1f);
            var renderer = panel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Unlit("Tool_LcdBacklight", BacklightColor);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(panel.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            glow.type = LightType.Point;
            glow.color = BacklightColor;
            glow.intensity = 0.004f;
            glow.range = 0.25f;
            glow.shadows = LightShadows.None;
        }

        // ─── 거치대 ──────────────────────────────────────────────────────────

        private static void BuildDock()
        {
            var m = new LowPolyModel();
            Loft(m, Black, true, true, Slab(0f, 0.25f, 0.12f, 0.012f), Slab(0.012f, 0.25f, 0.12f, 0.012f), Slab(0.018f, 0.24f, 0.11f, 0.01f));
            // 도구를 감싸는 낮은 벽. 앞은 화면이 보이게 더 낮다.
            Holder(m, -0.062f, 0.078f, 0.041f, 0f);
            Holder(m, 0.062f, 0.05f, 0.062f, -0.02f);
            Box(m, Yellow, new Vector3(-0.118f, 0.0165f, -0.054f), new Vector3(0.118f, 0.0185f, -0.0515f));

            var root = new GameObject("ToolDock");
            try
            {
                var visual = Visual(root.transform, "ToolDock", m);
                AddCollider(visual, new Vector3(0f, 0.009f, 0f), new Vector3(0.25f, 0.018f, 0.12f));
                AddCollider(visual, new Vector3(-0.062f, 0.034f, 0f), new Vector3(0.09f, 0.034f, 0.053f));
                AddCollider(visual, new Vector3(0.062f, 0.034f, -0.02f), new Vector3(0.062f, 0.034f, 0.074f));
                foreach (var (name, x) in new[] { ("RadioHome", -0.062f), ("ThermometerHome", 0.062f) })
                {
                    var home = new GameObject(name).transform;
                    home.SetParent(root.transform, false);
                    home.localPosition = new Vector3(x, 0.0185f, 0f);
                }
                Highlight(root, visual);
                root.AddComponent<ToolDock>();
                PrefabUtility.SaveAsPrefabAsset(root, DockPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Holder(LowPolyModel m, float x, float width, float depth, float z)
        {
            const float wall = 0.006f;
            const float floor = 0.017f;
            float right = width * 0.5f, back = depth * 0.5f;
            Box(m, Gray, new Vector3(x - right - wall, floor, z - back - wall), new Vector3(x + right + wall, 0.034f, z - back));
            Box(m, Gray, new Vector3(x - right - wall, floor, z + back), new Vector3(x + right + wall, 0.051f, z + back + wall));
            Box(m, Gray, new Vector3(x - right - wall, floor, z - back), new Vector3(x - right, 0.044f, z + back));
            Box(m, Gray, new Vector3(x + right, floor, z - back), new Vector3(x + right + wall, 0.044f, z + back));
        }

        // ─── 프리팹 공통 ─────────────────────────────────────────────────────

        internal static GameObject Visual(Transform parent, string name, LowPolyModel model)
        {
            var vertices = new List<Vector3>();
            var materials = new List<Material>();
            var parts = new List<int[]>();
            foreach (var (color, points) in model.Parts)
            {
                var triangles = new int[points.Count];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = vertices.Count + i;
                foreach (Vector3 point in points) vertices.Add(point / ModelScale);
                parts.Add(triangles);
                materials.Add(ToolMaterial(color));
            }

            string path = $"{MeshFolder}/{name}_Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) AssetDatabase.CreateAsset(mesh = new Mesh(), path);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(parts[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(parent, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            return visual;
        }

        internal static void AddCollider(GameObject target, Vector3 center, Vector3 size)
        {
            var box = target.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static TMP_Text Text(Transform parent, Vector3 position, Quaternion rotation, Vector2 size, float fontSize, string content, Color color)
        {
            var go = new GameObject("Display");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = size;
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = color;
            text.text = content;
            text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return text;
        }

        internal static void Highlight(GameObject root, GameObject visual)
        {
            var serialized = new SerializedObject(root.AddComponent<HighlightEffect>());
            var renderers = serialized.FindProperty("renderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = visual.GetComponent<MeshRenderer>();
            serialized.FindProperty("widthScale").floatValue = 0.3f;
            serialized.FindProperty("cornerSmoothing").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void Holdable(GameObject root, GameObject visual, Vector3 position, Vector3 euler)
        {
            Highlight(root, visual);
            root.AddComponent<ItemPickup>();
            var pose = root.AddComponent<HeldPose>();
            Set(pose, "position", position);
            Set(pose, "euler", euler);
        }

        internal static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (value is Vector3 vector) property.vector3Value = vector;
            else property.objectReferenceValue = (Object)value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void MakeItem(string file, string id, string displayName, GameObject prefab, ItemKind kind = ItemKind.Tool)
        {
            string path = $"Assets/Data/Items/{file}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null) AssetDatabase.CreateAsset(item = ScriptableObject.CreateInstance<ItemData>(), path);
            var serialized = new SerializedObject(item);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("prefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Set(prefab.GetComponent<ItemPickup>(), "item", item);
            PrefabUtility.SavePrefabAsset(prefab);
        }

        private static Material ToolMaterial(Color color)
        {
            var material = FridgeBuilder.Load(MaterialNames[color]);
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", color == Lcd || color == Lens ? 0.6f : color == Yellow ? 0.35f : 0.25f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Unlit(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Universal Render Pipeline/Unlit")), path);
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ─── 도형 ────────────────────────────────────────────────────────────

        // 모서리를 깎은 사각형의 여덟 점. 앞의 두 값은 가로·세로 전체 길이다.
        private static Vector2[] Octagon(float width, float height, float cut)
        {
            float x = width * 0.5f, y = height * 0.5f;
            return new[]
            {
                new Vector2(-x + cut, -y), new Vector2(x - cut, -y), new Vector2(x, -y + cut), new Vector2(x, y - cut),
                new Vector2(x - cut, y), new Vector2(-x + cut, y), new Vector2(-x, y - cut), new Vector2(-x, -y + cut),
            };
        }

        // 높이 y에 누운 단면
        internal static Vector3[] Slab(float y, float width, float depth, float cut, float z = 0f) =>
            Array.ConvertAll(Octagon(width, depth, cut), p => new Vector3(p.x, y, p.y + z));

        // 앞뒤 위치 z에 선 단면. tilted면 뒷면 각도만큼 눕힌다.
        private static Vector3[] Ring(float y, float width, float height, float cut, float z, bool tilted)
        {
            Quaternion turn = tilted ? Quaternion.Euler(FaceTilt, 0f, 0f) : Quaternion.identity;
            return Array.ConvertAll(Octagon(width, height, cut), p => new Vector3(0f, y, z) + turn * new Vector3(p.x, p.y, 0f));
        }

        // 단면을 차례로 이어 붙인다. 단면의 점 수와 순서는 같아야 한다.
        internal static void Loft(LowPolyModel m, Color color, bool capStart, bool capEnd, params Vector3[][] rings)
        {
            rings = Array.ConvertAll(rings, ring => Array.ConvertAll(ring, point => point * ModelScale));

            Vector3 Center(Vector3[] ring)
            {
                Vector3 sum = Vector3.zero;
                foreach (var point in ring) sum += point;
                return sum / ring.Length;
            }

            for (int r = 0; r < rings.Length - 1; r++)
            {
                Vector3 middle = (Center(rings[r]) + Center(rings[r + 1])) * 0.5f;
                for (int i = 0; i < rings[r].Length; i++)
                {
                    int next = (i + 1) % rings[r].Length;
                    Vector3 a = rings[r][i], b = rings[r][next], c = rings[r + 1][next], d = rings[r + 1][i];
                    m.Quad(a, b, c, d, color, (a + b + c + d) * 0.25f - middle);
                }
            }

            void Cap(Vector3[] ring, Vector3 outward)
            {
                for (int i = 1; i < ring.Length - 1; i++) m.Triangle(ring[0], ring[i], ring[i + 1], color, outward);
            }
            Vector3 axis = Center(rings[rings.Length - 1]) - Center(rings[0]);
            if (capStart) Cap(rings[0], -axis);
            if (capEnd) Cap(rings[rings.Length - 1], axis);
        }

        internal static void Box(LowPolyModel m, Color color, Vector3 min, Vector3 max) => Box(m, color, min, max, Matrix4x4.identity);

        internal static void Box(LowPolyModel m, Color color, Vector3 min, Vector3 max, Matrix4x4 matrix)
        {
            Vector3[] Level(float y) => Array.ConvertAll(new[]
            {
                new Vector3(min.x, y, min.z), new Vector3(max.x, y, min.z), new Vector3(max.x, y, max.z), new Vector3(min.x, y, max.z),
            }, p => matrix.MultiplyPoint3x4(p));
            Loft(m, color, true, true, Level(min.y), Level(max.y));
        }

        private static Vector3[] Circle(Vector3 center, float radius, int sides, Vector3 right, Vector3 up)
        {
            var points = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                points[i] = center + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        internal static void Cylinder(LowPolyModel m, Color color, Vector3 bottom, float radiusBottom, float radiusTop, float height, int sides) =>
            Loft(m, color, true, true, Circle(bottom, radiusBottom, sides, Vector3.right, Vector3.forward),
                Circle(bottom + Vector3.up * height, radiusTop, sides, Vector3.right, Vector3.forward));

        // 앞(+Z)을 보는 원판
        private static void Tube(LowPolyModel m, Color color, Vector3 back, float radius, float length) =>
            Loft(m, color, true, true, Circle(back, radius, 12, Vector3.right, Vector3.up),
                Circle(back + Vector3.forward * length, radius, 12, Vector3.right, Vector3.up));

        internal static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
    }
}
