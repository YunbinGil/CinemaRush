using CinemaRush.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 검회색 유리문 냉장고(1문형 여닫이·2문형 미닫이) 프리팹을 큐브 조각으로 만든다.
    /// 크기와 선반 높이는 jarst_drinks_holder 계열을 참고했고, 1문형 1층은 빵 상자(높이 0.5m)가 들어가게 높였다.
    /// 원점은 바닥 중앙, 앞면은 +Z. 치수를 바꾸면 메뉴를 다시 실행한다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FridgeBuilder
    {
        private const string PrefabFolder = "Assets/Prefabs/Furniture";
        private const string DoubleSource = "Assets/Imported/Low_poly_shop/Prefabs/ready-made_shelving/jarst_drinks_holder.prefab";

        private const float Depth = 0.78f;
        private const float Height = 2.225f;
        private const float Wall = 0.04f;          // 옆·뒷벽 두께
        private const float CavityBottom = 0.44f;
        private const float CavityTop = 1.89f;
        private const float DoorThickness = 0.05f;
        private const float DoorFrame = 0.05f;
        private const float DoorZ = 0.335f;        // 문 뒷면
        private const float ShelfThickness = 0.03f;

        private static Material body, liner, glass;

        [MenuItem("CinemaRush/검회색 냉장고 프리팹 만들기")]
        public static void Build()
        {
            body = Opaque("Fridge_Body", new Color(0.135f, 0.145f, 0.16f), 0.35f, Color.black);
            liner = Opaque("Fridge_Liner", new Color(0.86f, 0.89f, 0.92f), 0.2f, new Color(0.12f, 0.13f, 0.14f));
            glass = Transparent("Fridge_Glass", new Color(0.8f, 0.92f, 1f, 0.1f), 0.92f);

            // 선반 값은 윗면 높이
            Create("Fridge_Single", 0.902f, 1, 0.49f, new[] { 1.3f, 1.62f }, false);
            Create("Fridge_Double", 1.773f, 2, 0.463f, new[] { 0.939f, 1.458f }, true);
            AssetDatabase.SaveAssets();
        }

        private static void Create(string name, float width, int doorCount, float floorTop, float[] shelfTops, bool drinks)
        {
            bool sliding = doorCount == 2;   // 2문형은 좌우로 미는 문
            string path = $"{PrefabFolder}/{name}.prefab";
            var root = new GameObject(name);
            try
            {
                float half = width * 0.5f;
                float back = -Depth * 0.5f;
                float front = Depth * 0.5f;
                float inner = half - Wall;
                Transform t = root.transform;

                Box(t, "Base", new Vector3(-half, 0.04f, back), new Vector3(half, CavityBottom, front - 0.02f), body, true);
                foreach (float x in new[] { -half + 0.05f, half - 0.11f })
                    foreach (float z in new[] { back + 0.05f, front - 0.13f })
                        Box(t, "Foot", new Vector3(x, 0f, z), new Vector3(x + 0.06f, 0.04f, z + 0.06f), body, false);
                Box(t, "Header", new Vector3(-half, CavityTop, back), new Vector3(half, Height, front), body, true);
                Box(t, "Back", new Vector3(-half, CavityBottom, back), new Vector3(half, CavityTop, back + Wall), body, true);
                Box(t, "Side_L", new Vector3(-half, CavityBottom, back + Wall), new Vector3(-inner, CavityTop, sliding ? front : DoorZ), body, true);
                Box(t, "Side_R", new Vector3(inner, CavityBottom, back + Wall), new Vector3(half, CavityTop, sliding ? front : DoorZ), body, true);

                const float skin = 0.004f;
                float innerBack = back + Wall;
                Box(t, "Floor", new Vector3(-inner, CavityBottom, innerBack), new Vector3(inner, floorTop, DoorZ - 0.01f), liner, true);
                Box(t, "Liner_Back", new Vector3(-inner, floorTop, innerBack), new Vector3(inner, CavityTop, innerBack + skin), liner, false);
                Box(t, "Liner_L", new Vector3(-inner, floorTop, innerBack), new Vector3(-inner + skin, CavityTop, DoorZ - 0.01f), liner, false);
                Box(t, "Liner_R", new Vector3(inner - skin, floorTop, innerBack), new Vector3(inner, CavityTop, DoorZ - 0.01f), liner, false);
                Box(t, "Liner_Top", new Vector3(-inner, CavityTop - skin, innerBack), new Vector3(inner, CavityTop, DoorZ - 0.01f), liner, false);
                for (int i = 0; i < shelfTops.Length; i++)
                    Box(t, $"Shelf_{i}", new Vector3(-inner, shelfTops[i] - ShelfThickness, innerBack),
                        new Vector3(inner, shelfTops[i], DoorZ - 0.025f), liner, true);

                // 안이 그늘지지 않게 천장 앞쪽에 작은 실내등(그림자 없음)
                for (int i = 0; i < doorCount; i++)
                {
                    var lamp = new GameObject(doorCount == 1 ? "Lamp" : $"Lamp_{i}").AddComponent<Light>();
                    lamp.transform.SetParent(t, false);
                    lamp.transform.localPosition = new Vector3((i - (doorCount - 1) * 0.5f) * inner, CavityTop - 0.12f, DoorZ - 0.08f);
                    lamp.type = LightType.Point;
                    lamp.color = new Color(0.92f, 0.96f, 1f);
                    lamp.intensity = 0.45f;
                    lamp.range = 1.6f;
                    lamp.shadows = LightShadows.None;
                }

                var pivots = new Transform[doorCount];
                var angles = new float[doorCount];
                float doorWidth = (width - 0.02f) / doorCount;
                for (int i = 0; i < doorCount && !sliding; i++)
                {
                    // 경첩은 바깥쪽. 1문형은 앞에서 볼 때 오른쪽(-X)이 경첩이다.
                    bool hingeMin = i == 0;
                    float hingeX = hingeMin ? -half + 0.01f : half - 0.01f;
                    pivots[i] = Door(t, doorCount == 1 ? "Door" : $"Door_{i}", hingeX, hingeMin ? 1f : -1f, doorWidth);
                    angles[i] = hingeMin ? -100f : 100f;
                }

                if (sliding) SlidingDoors(t, inner);
                else AddDoorControl(root, pivots, angles, Vector3.zero);

                if (drinks) AddDrinks(t, path);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddDoorControl(GameObject owner, Transform[] pivots, float[] angles, Vector3 slide)
        {
            var doors = owner.AddComponent<CabinetDoors>();
            var so = new SerializedObject(doors);
            var list = so.FindProperty("doors");
            list.arraySize = pivots.Length;
            for (int i = 0; i < pivots.Length; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("pivot").objectReferenceValue = pivots[i];
                entry.FindPropertyRelative("openAngle").floatValue = angles[i];
                entry.FindPropertyRelative("slideOffset").vector3Value = slide;
            }
            so.FindProperty("openDescription").stringValue = "냉장고 문 열기";
            so.FindProperty("closeDescription").stringValue = "냉장고 문 닫기";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 앞뒤 두 레일의 유리문. 문짝마다 CabinetDoors를 붙여 조준한 문만 움직인다.
        private static void SlidingDoors(Transform parent, float inner)
        {
            const float thickness = 0.03f;
            const float overlap = 0.05f;               // 닫았을 때 가운데에서 겹치는 폭
            const float bottom = CavityBottom + 0.02f;
            const float top = CavityTop - 0.02f;
            float width = inner + overlap * 0.5f;
            float front = Depth * 0.5f;

            Box(parent, "Rail_Bottom", new Vector3(-inner, CavityBottom, DoorZ - 0.02f), new Vector3(inner, bottom, front), body, true);
            Box(parent, "Rail_Top", new Vector3(-inner, top, DoorZ - 0.02f), new Vector3(inner, CavityTop, front), body, true);

            for (int i = 0; i < 2; i++)
            {
                float direction = i == 0 ? 1f : -1f;   // 문틀 쪽에서 가운데로 가는 방향
                var door = new GameObject($"Door_{i}").transform;
                door.SetParent(parent, false);
                door.localPosition = new Vector3(-inner * direction, 0f, i == 0 ? DoorZ + 0.018f : DoorZ - 0.018f);

                void Part(string part, float x0, float x1, float y0, float y1, float z0, float z1, Material material) =>
                    Box(door, part, new Vector3(Mathf.Min(x0 * direction, x1 * direction), y0, z0),
                        new Vector3(Mathf.Max(x0 * direction, x1 * direction), y1, z1), material, false);

                Part("Frame_Outer", 0f, DoorFrame, bottom, top, 0f, thickness, body);
                Part("Frame_Inner", width - DoorFrame, width, bottom, top, 0f, thickness, body);
                Part("Frame_Bottom", DoorFrame, width - DoorFrame, bottom, bottom + DoorFrame, 0f, thickness, body);
                Part("Frame_Top", DoorFrame, width - DoorFrame, top - DoorFrame, top, 0f, thickness, body);
                Part("Glass", DoorFrame, width - DoorFrame, bottom + DoorFrame, top - DoorFrame, 0.012f, 0.018f, glass);
                // 뒤 문이 앞 문에 걸리지 않게 손잡이는 거의 튀어나오지 않는다.
                Part("Handle", 0.012f, 0.038f, 0.95f, 1.35f, thickness, thickness + 0.004f, liner);

                var collider = door.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(width * 0.5f * direction, (bottom + top) * 0.5f, thickness * 0.5f);
                collider.size = new Vector3(width, top - bottom, thickness);

                var slide = new Vector3((inner * 2f - width) * direction, 0f, 0f);
                AddDoorControl(door.gameObject, new[] { door }, new[] { 0f }, slide);
            }
        }

        // direction: 경첩에서 문의 반대쪽 끝으로 가는 X 방향(+1/-1)
        private static Transform Door(Transform parent, string name, float hingeX, float direction, float width)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(hingeX, 0f, DoorZ);

            const float bottom = CavityBottom + 0.005f;
            const float top = CavityTop - 0.005f;
            void Part(string part, float x0, float x1, float y0, float y1, float z0, float z1, Material material) =>
                Box(pivot, part, new Vector3(Mathf.Min(x0 * direction, x1 * direction), y0, z0),
                    new Vector3(Mathf.Max(x0 * direction, x1 * direction), y1, z1), material, false);

            Part("Frame_Hinge", 0f, DoorFrame, bottom, top, 0f, DoorThickness, body);
            Part("Frame_Free", width - DoorFrame, width, bottom, top, 0f, DoorThickness, body);
            Part("Frame_Bottom", DoorFrame, width - DoorFrame, bottom, bottom + DoorFrame, 0f, DoorThickness, body);
            Part("Frame_Top", DoorFrame, width - DoorFrame, top - DoorFrame, top, 0f, DoorThickness, body);
            Part("Glass", DoorFrame, width - DoorFrame, bottom + DoorFrame, top - DoorFrame, 0.022f, 0.028f, glass);
            Part("Handle", width - 0.04f, width - 0.015f, 0.95f, 1.35f, DoorThickness, DoorThickness + 0.03f, body);

            var collider = pivot.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(width * 0.5f * direction, (bottom + top) * 0.5f, DoorThickness * 0.5f);
            collider.size = new Vector3(width, top - bottom, DoorThickness);
            return pivot;
        }

        private static void Box(Transform parent, string name, Vector3 min, Vector3 max, Material material, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (min + max) * 0.5f;
            go.transform.localScale = max - min;
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (material == glass) renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (collide) go.AddComponent<BoxCollider>();
        }

        // 음료는 원본 진열장의 것만 옮겨 담는다(가격표·안내판·문은 뺀다).
        private static void AddDrinks(Transform parent, string prefabPath)
        {
            // 이미 만든 프리팹의 음료는 그대로 옮긴다(원본 진열장을 씬에서 치운 뒤에 다시 만들어도 배치가 유지된다).
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var kept = existing != null ? existing.transform.Find("Drinks") : null;
            if (kept != null)
            {
                Object.Instantiate(kept.gameObject, parent, false).name = "Drinks";
                return;
            }

            var source = GameObject.Find("jarst_drinks_holder");
            if (source == null) source = AssetDatabase.LoadAssetAtPath<GameObject>(DoubleSource);
            if (source == null)
            {
                Debug.LogWarning("FridgeBuilder: 음료 원본이 없어 빈 냉장고로 만듭니다.");
                return;
            }

            var group = new GameObject("Drinks").transform;
            group.SetParent(parent, false);
            Vector3 origin = source.transform.position;
            // 원본의 중심(x -0.71, z +0.10)을 새 냉장고 중심에 맞추고, 유리에 닿지 않게 살짝 뒤로.
            var offset = new Vector3(0.71f, 0f, -0.124f);

            foreach (var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.name.StartsWith("jarst_") || filter.transform == source.transform) continue;
                if (filter.name.Contains("price_tag") || filter.name.Contains("sign")) continue;

                var copy = new GameObject(filter.name).transform;
                copy.SetParent(group, false);
                copy.localPosition = filter.transform.position - origin + offset;
                copy.localRotation = filter.transform.rotation;
                copy.localScale = filter.transform.lossyScale;
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                copy.gameObject.AddComponent<MeshRenderer>().sharedMaterials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            }
        }

        internal static Material Load(string name)
        {
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Material Opaque(string name, Color color, float smoothness, Color emission)
        {
            var material = Load(name);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (emission != Color.black)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                material.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material Transparent(string name, Color color, float smoothness)
        {
            var material = Load(name);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
