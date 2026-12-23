using System.Collections.Generic;
using System.Linq;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 재료 공급처(소시지 반찬통, 포장 핫도그빵 상자)와 포장빵·비닐 품목의 메시·재질·프리팹·데이터를 만든다.
    /// 다시 실행하면 같은 에셋을 덮어쓴다(GUID 유지).
    /// </summary>
    public static class IngredientSupplyBuilder
    {
        private const string ItemPrefabs = "Assets/Prefabs/Items";
        private const string SupplyPrefabs = "Assets/Prefabs/Supplies";
        private const string Items = "Assets/Data/Items";
        private const string Meshes = "Assets/Meshes";

        [MenuItem("CinemaRush/재료 공급처 만들기")]
        public static void Build()
        {
            var sausage = AssetDatabase.LoadAssetAtPath<ItemData>($"{Items}/Item_sausage_raw.asset");
            var bun = AssetDatabase.LoadAssetAtPath<ItemData>($"{Items}/Item_bun_raw.asset");
            var packed = Item("Item_bun_packed", "bun_packed", "포장 핫도그빵", ItemKind.Food);
            var wrapper = Item("Item_bun_wrapper", "bun_wrapper", "빵 비닐", ItemKind.Container);

            var film = Film("BunFilm", new Color(0.95f, 0.98f, 1f, 0.12f), 0.65f);
            var crumpled = Film("BunFilm_Crumpled", new Color(0.9f, 0.95f, 1f, 0.32f), 0.8f);
            var label = Film("BunFilm_Label", Color.white, 0.6f);
            label.SetTexture("_BaseMap", LabelTexture());
            var plastic = Film("Container_Plastic", new Color(0.94f, 0.96f, 0.98f, 0.3f), 0.8f);
            var rim = Film("Container_Rim", new Color(0.95f, 0.97f, 1f, 0.75f), 0.8f);

            Mesh filmMesh = Save(PillowMesh(), "BunFilm_Mesh");
            Mesh labelMesh = Save(LabelMesh(0.1f, 0.165f, 0.0495f), "BunFilm_Label_Mesh");
            Mesh crumpledMesh = Save(CrumpledMesh(), "BunFilm_Crumpled_Mesh");

            Transform bunVisual = bun.Prefab.transform.Find("Visual");
            Transform PackedVisual(Transform parent)
            {
                var group = Child(parent, "Pack", Vector3.zero);
                Copy(bunVisual, group, "Bun", bunVisual.localPosition);
                Part(group, "Film", filmMesh, film, Vector3.zero);
                Part(group, "Label", labelMesh, label, Vector3.zero);
                return group;
            }

            // 손에 드는 포장빵
            var packedPrefab = Prefab($"{ItemPrefabs}/Item_Bun_Packed.prefab", "Item_Bun_Packed", root =>
            {
                var group = PackedVisual(root);
                Collider(root, new Vector3(0f, 0f, 0f), new Vector3(0.19f, 0.095f, 0.44f));
                // 비닐에 외곽선을 그리면 안이 하얗게 덮이므로 빵만 강조한다.
                Outline(root.gameObject, group.Find("Bun").GetComponent<MeshRenderer>());
                Set(root.gameObject.AddComponent<ItemPickup>(), ("item", packed));
                Set(root.gameObject.AddComponent<Packaged>(), ("contents", bun), ("wrapper", wrapper));
            });
            var wrapperPrefab = Prefab($"{ItemPrefabs}/Item_Bun_Wrapper.prefab", "Item_Bun_Wrapper", root =>
            {
                var sheet = Part(root, "Visual", crumpledMesh, crumpled, Vector3.zero);
                Collider(root, Vector3.zero, new Vector3(0.17f, 0.045f, 0.13f));
                Outline(root.gameObject, sheet);
                Set(root.gameObject.AddComponent<ItemPickup>(), ("item", wrapper));
            });
            Set(packed, ("prefab", packedPrefab));
            Set(wrapper, ("prefab", wrapperPrefab));

            var everyPiece = PileSettings();
            SausageContainer(sausage, everyPiece, plastic, rim);
            BunBox(packed, everyPiece, PackedVisual);
            Stock(packed, bun, sausage);

            foreach (var material in new[] { film, crumpled, label, plastic, rim }) EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        // 5개씩 2단. 안쪽 길이가 소시지 길이에 맞는다.
        private static void SausageContainer(ItemData sausage, StockPileSettings settings, Material plastic, Material rim)
        {
            Mesh tub = Save(TubMesh(0.28f, 0.36f, 0.115f, 0.035f, 0.006f), "SideDishContainer_Mesh");
            Mesh edge = Save(RingMesh(0.28f, 0.36f, 0.035f, 0.009f, 0.106f, 0.12f), "SideDishContainer_Rim_Mesh");
            Transform source = sausage.Prefab.transform.Find("Visual");

            Prefab($"{SupplyPrefabs}/Pile_Sausage_Container.prefab", "Pile_Sausage_Container", root =>
            {
                var pieces = new List<GameObject>();
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < 5; i++)
                        pieces.Add(Copy(source, root, $"Sausage_{layer * 5 + i}",
                            new Vector3((i - 2) * 0.049f, 0.031f + layer * 0.047f, 0f)).gameObject);

                Part(root, "Tub", tub, plastic, Vector3.zero);
                var rimRenderer = Part(root, "Rim", edge, rim, Vector3.zero);
                Collider(root, new Vector3(0f, 0.062f, 0f), new Vector3(0.3f, 0.124f, 0.38f));
                Outline(root.gameObject, rimRenderer);
                Supply(root.gameObject, sausage, settings, pieces);
            });
        }

        // 열린 상자 안에 2줄 × 5단(원점은 상자 바닥 중앙). 상자는 외부 에셋 프리팹을 그대로 중첩해 쓴다.
        private static void BunBox(ItemData packed, StockPileSettings settings, System.Func<Transform, Transform> visual)
        {
            Prefab($"{SupplyPrefabs}/Pile_Bun_Box.prefab", "Pile_Bun_Box", root =>
            {
                var box = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Imported/Burger_shop/Prefabs/props/SM_box2.prefab"), root);
                box.transform.localPosition = new Vector3(0f, -0.005f, 0f);
                box.transform.localScale = new Vector3(1.414f, 1f, 1.507f);

                var random = new System.Random(72);
                var pieces = new List<GameObject>();
                for (int layer = 0; layer < 5; layer++)
                    for (int column = 0; column < 2; column++)
                    {
                        Transform pack = visual(root);
                        pack.name = $"Pack_{layer * 2 + column}";
                        pack.localPosition = new Vector3((column - 0.5f) * 0.2f, 0.06f + layer * 0.074f, 0f);
                        // 상표 글자가 냉장고 앞에 선 사람 쪽으로 바로 서게 돌려 둔다.
                        pack.localRotation = Quaternion.Euler(0f, 180f + ((float)random.NextDouble() - 0.5f) * 8f, 0f);
                        pieces.Add(pack.gameObject);
                    }

                Collider(root, new Vector3(0f, 0.21f, 0f), new Vector3(0.47f, 0.42f, 0.5f));
                Outline(root.gameObject, pieces.Select(p => p.transform.Find("Bun").GetComponent<MeshRenderer>()).ToArray());
                Supply(root.gameObject, packed, settings, pieces);
            });
        }

        // ─── 데이터 ──────────────────────────────────────────────────────────

        private static ItemData Item(string file, string id, string displayName, ItemKind kind)
        {
            string path = $"{Items}/{file}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, path);
            }
            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        // 통·상자는 남은 개수를 그대로 보여 준다.
        private static StockPileSettings PileSettings()
        {
            const string path = "Assets/Data/StockPileSettings_Container.asset";
            var settings = AssetDatabase.LoadAssetAtPath<StockPileSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<StockPileSettings>();
                AssetDatabase.CreateAsset(settings, path);
                var so = new SerializedObject(settings);
                so.FindProperty("fullMin").intValue = 10;
                so.FindProperty("partialMin").intValue = 10;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return settings;
        }

        // 빵은 포장된 채로 재고를 센다. 생소시지·포장빵 항목이 없으면 10개 단위로 추가한다.
        private static void Stock(ItemData packed, ItemData unpacked, ItemData sausage)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<StockSettings>("Assets/Data/StockSettings.asset"));
            var entries = so.FindProperty("entries");
            for (int i = entries.arraySize - 1; i >= 0; i--)
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue == unpacked)
                    entries.DeleteArrayElementAtIndex(i);

            foreach (var item in new[] { sausage, packed })
            {
                bool found = Enumerable.Range(0, entries.arraySize).Any(i =>
                    entries.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue == item);
                if (found) continue;

                entries.arraySize++;
                var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("item").objectReferenceValue = item;
                entry.FindPropertyRelative("purchaseUnit").intValue = 10;
                entry.FindPropertyRelative("initialStock").intValue = 10;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ─── 조립 ────────────────────────────────────────────────────────────

        private static GameObject Prefab(string path, string name, System.Action<Transform> assemble)
        {
            var root = new GameObject(name);
            try
            {
                assemble(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
        {
            var child = Child(parent, name, position);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (material.renderQueue >= (int)RenderQueue.Transparent) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // 품목 프리팹의 Visual(메시·재질·자세)을 콜라이더 없이 옮겨 온다.
        private static Transform Copy(Transform source, Transform parent, string name, Vector3 position)
        {
            var renderer = Part(parent, name, source.GetComponent<MeshFilter>().sharedMesh,
                source.GetComponent<MeshRenderer>().sharedMaterial, position);
            renderer.transform.localRotation = source.localRotation;
            renderer.transform.localScale = source.localScale;
            return renderer.transform;
        }

        private static void Collider(Transform parent, Vector3 center, Vector3 size)
        {
            var collider = Child(parent, "Collider", Vector3.zero).gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        private static void Outline(GameObject root, params MeshRenderer[] renderers)
        {
            var highlight = root.AddComponent<HighlightEffect>();
            var so = new SerializedObject(highlight);
            var list = so.FindProperty("renderers");
            list.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            so.FindProperty("widthScale").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Supply(GameObject root, ItemData item, StockPileSettings settings, List<GameObject> pieces)
        {
            var pile = root.AddComponent<SupplyPile>();
            var so = new SerializedObject(pile);
            so.FindProperty("item").objectReferenceValue = item;
            so.FindProperty("settings").objectReferenceValue = settings;
            var list = so.FindProperty("pile");
            list.arraySize = pieces.Count;
            for (int i = 0; i < pieces.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, params (string name, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields) so.FindProperty(name).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ─── 재질·메시 ───────────────────────────────────────────────────────

        private static Material Film(string name, Color color, float smoothness)
        {
            var material = FridgeBuilder.Transparent(name, color, smoothness);
            material.SetFloat("_Cull", (float)CullMode.Off);
            return material;
        }

        private static Mesh Save(Mesh mesh, string name)
        {
            string path = $"{Meshes}/{name}.asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            return existing;
        }

        // 삼각형마다 정점을 따로 둬 각진(low poly) 음영을 낸다.
        private static Mesh Flat(List<Vector3> triangles)
        {
            var mesh = new Mesh();
            mesh.SetVertices(triangles);
            mesh.SetTriangles(Enumerable.Range(0, triangles.Count).ToArray(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Bridge(List<Vector3> t, Vector3[] from, Vector3[] to)
        {
            for (int i = 0; i < from.Length; i++)
            {
                int j = (i + 1) % from.Length;
                t.AddRange(new[] { from[i], to[i], to[j], from[i], to[j], from[j] });
            }
        }

        private static void Cap(List<Vector3> t, Vector3[] ring, bool up)
        {
            Vector3 center = ring.Aggregate(Vector3.zero, (a, b) => a + b) / ring.Length;
            for (int i = 0; i < ring.Length; i++)
            {
                int j = (i + 1) % ring.Length;
                t.AddRange(up ? new[] { center, ring[j], ring[i] } : new[] { center, ring[i], ring[j] });
            }
        }

        // 둥근 모서리 사각형 고리(XZ 평면, 위에서 볼 때 반시계)
        private static Vector3[] Rounded(float width, float length, float radius, float y)
        {
            var points = new List<Vector3>();
            var corners = new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) };
            for (int c = 0; c < 4; c++)
                for (int step = 0; step <= 3; step++)
                {
                    float angle = (c * 90f + step * 30f) * Mathf.Deg2Rad;
                    points.Add(new Vector3(corners[c].x * (width * 0.5f - radius) + Mathf.Cos(angle) * radius, y,
                        corners[c].y * (length * 0.5f - radius) + Mathf.Sin(angle) * radius));
                }
            return points.ToArray();
        }

        private static Mesh TubMesh(float width, float length, float height, float radius, float wall)
        {
            var t = new List<Vector3>();
            var outerBottom = Rounded(width - 0.012f, length - 0.012f, radius, 0f);
            var outerTop = Rounded(width, length, radius, height);
            var innerTop = Rounded(width - wall * 2f, length - wall * 2f, radius - wall, height);
            var innerBottom = Rounded(width - 0.012f - wall * 2f, length - 0.012f - wall * 2f, radius - wall, wall);
            Cap(t, outerBottom, false);
            Bridge(t, outerBottom, outerTop);
            Bridge(t, outerTop, innerTop);
            Bridge(t, innerTop, innerBottom);
            Cap(t, innerBottom, true);
            return Flat(t);
        }

        // 통 위 테두리
        private static Mesh RingMesh(float width, float length, float radius, float flange, float low, float high)
        {
            var t = new List<Vector3>();
            var outerLow = Rounded(width + flange * 2f, length + flange * 2f, radius + flange, low);
            var outerHigh = Rounded(width + flange * 2f, length + flange * 2f, radius + flange, high);
            var innerHigh = Rounded(width - 0.012f, length - 0.012f, radius - 0.006f, high);
            var innerLow = Rounded(width - 0.012f, length - 0.012f, radius - 0.006f, low);
            Bridge(t, outerLow, outerHigh);
            Bridge(t, outerHigh, innerHigh);
            Bridge(t, innerHigh, innerLow);
            Bridge(t, innerLow, outerLow);
            return Flat(t);
        }

        // 양 끝이 눌려 붙은 비닐 봉지(길이 방향 Z)
        private static Mesh PillowMesh()
        {
            // (z, 반폭, 반높이)
            var sections = new[]
            {
                new Vector3(-0.22f, 0.088f, 0.001f), new Vector3(-0.198f, 0.084f, 0.002f), new Vector3(-0.176f, 0.086f, 0.03f),
                new Vector3(-0.13f, 0.095f, 0.048f), new Vector3(0f, 0.093f, 0.048f), new Vector3(0.13f, 0.095f, 0.048f),
                new Vector3(0.176f, 0.086f, 0.03f), new Vector3(0.198f, 0.084f, 0.002f), new Vector3(0.22f, 0.088f, 0.001f),
            };
            const int sides = 14;
            var rings = sections.Select((s, index) => Enumerable.Range(0, sides).Select(i =>
            {
                float angle = i * Mathf.PI * 2f / sides;
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                // 끝단은 톱니 모양
                bool end = index == 0 || index == sections.Length - 1;
                float zig = end && i % 2 == 0 ? Mathf.Sign(s.x) * 0.007f : 0f;
                return new Vector3(Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.7f) * s.y,
                    Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.8f) * s.z, s.x + zig);
            }).ToArray()).ToArray();

            var t = new List<Vector3>();
            for (int i = 0; i < rings.Length - 1; i++) Bridge(t, rings[i + 1], rings[i]);
            return Flat(t);
        }

        private static Mesh CrumpledMesh()
        {
            const int columns = 6, rows = 5;
            var random = new System.Random(75);
            float Jitter(float range) => ((float)random.NextDouble() - 0.5f) * range;
            var points = new Vector3[columns, rows];
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                    points[x, z] = new Vector3((x / (columns - 1f) - 0.5f) * 0.16f + Jitter(0.018f), Jitter(0.04f),
                        (z / (rows - 1f) - 0.5f) * 0.12f + Jitter(0.018f));

            var t = new List<Vector3>();
            for (int x = 0; x < columns - 1; x++)
                for (int z = 0; z < rows - 1; z++)
                    t.AddRange(new[]
                    {
                        points[x, z], points[x, z + 1], points[x + 1, z + 1],
                        points[x, z], points[x + 1, z + 1], points[x + 1, z],
                    });
            return Flat(t);
        }

        private static Mesh LabelMesh(float width, float length, float y)
        {
            float x = width * 0.5f, z = length * 0.5f;
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-x, y, -z), new Vector3(-x, y, z), new Vector3(x, y, z), new Vector3(x, y, -z) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 상표 그림("핫도그빵")은 저장해 둔 PNG를 쓴다. 글자를 바꾸려면 PNG를 바꾼다.
        private static Texture2D LabelTexture()
        {
            const string path = "Assets/Textures/BunWrapper_Label.png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
