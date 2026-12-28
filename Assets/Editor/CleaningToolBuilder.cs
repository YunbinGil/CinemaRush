using System;
using System.Collections.Generic;
using System.IO;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Screening;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static CinemaRush.EditorTools.ScreeningToolBuilder;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 퇴장 청소에 쓰는 것(빗자루·쓰레받기 세트와 거치대, 시트와 보관함, 분실물과 보관함, 바닥에 남는 것)을 만든다.
    /// 단위는 m이고, 가구는 앞면이 -Z를 본다. 수치(<see cref="CleaningSettings"/>)는 처음 한 번만 채운다.
    /// </summary>
    public static class CleaningToolBuilder
    {
        private const string ItemFolder = "Assets/Prefabs/Items";
        private const string FurnitureFolder = "Assets/Prefabs/Furniture";
        private const string MessFolder = "Assets/Prefabs/Mess";
        /// <summary>바닥에 남는 것은 서서도 잘 보이게 실제보다 크게 둔다.</summary>
        private const float MessScale = 1.75f;
        private const string SettingsPath = "Assets/Data/CleaningSettings.asset";
        private const string IconFolder = "Assets/Imported/0Selected/UI/Inventory/Generated";

        private static readonly Color Black = Hex("26272B");
        private static readonly Color Gray = Hex("4A4C53");
        private static readonly Color Yellow = Hex("F5B71E");
        private static readonly Color Leather = Hex("1D1C20");
        private static readonly Color Seam = Hex("3B3A41");
        private static readonly Color Steel = Hex("2E2F34");
        private static readonly Color Bristle = Hex("D9A94E");
        private static readonly Color Blue = Hex("3F6E9E");
        private static readonly Color BlueDark = Hex("2F5478");
        private static readonly Color Corn = Hex("F6E7B8");
        private static readonly Color CornDark = Hex("E5B94C");
        private static readonly Color Cola = Hex("4B2618");
        private static readonly Color Red = Hex("B02A32");
        private static readonly Color Cream = Hex("EDE6DA");
        private static readonly Color Paper = Hex("D8D3C8");

        // 시트 크기. 보관함에는 두께 방향으로 세워 꽂는다.
        private const float SheetWidth = 0.4f;
        private const float SheetThickness = 0.11f;

        [MenuItem("CinemaRush/청소 도구 만들기 (빗자루, 시트, 보관함, 분실물)")]
        public static void Build()
        {
            foreach (var (color, name) in new[]
            {
                (Leather, "Clean_Leather"), (Seam, "Clean_Seam"), (Steel, "Clean_Steel"), (Bristle, "Clean_Bristle"),
                (Blue, "Clean_Blue"), (BlueDark, "Clean_BlueDark"), (Corn, "Clean_Corn"), (CornDark, "Clean_CornDark"),
                (Cola, "Clean_Cola"), (Red, "Clean_Red"), (Cream, "Clean_Cream"), (Paper, "Clean_Paper"),
            }) MaterialNames[color] = name;
            if (!AssetDatabase.IsValidFolder(MessFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Mess");

            var broom = Item("Item_broom", "broom", "빗자루 세트", BuildBroom(), ItemKind.Tool, new Vector3(18f, 150f, 0f));
            var sheet = Item("Item_sheet", "sheet", "시트", BuildSheet(), ItemKind.Sheet, new Vector3(28f, 212f, 0f));
            var lost = new[]
            {
                Item("Item_lost_phone", "lost_phone", "휴대폰", BuildLost("Item_Lost_Phone",
                    "Assets/Imported/0Selected/props/SM_Prop_Cellphone_01.prefab", 0.75f), ItemKind.LostItem, new Vector3(50f, 210f, 0f)),
                Item("Item_lost_toy", "lost_toy", "장난감", BuildLost("Item_Lost_Toy",
                    "Assets/Imported/Burger_shop/Prefabs/props/SM_toy3.prefab", 1.8f), ItemKind.LostItem, new Vector3(15f, 150f, 0f)),
                Item("Item_lost_glasses", "lost_glasses", "안경", BuildLost("Item_Lost_Glasses",
                    "Assets/Imported/Prof_Rooms/Prefabs/Interiors/Art_Galery_Glasses_1 Variant.prefab", 0.55f), ItemKind.LostItem, new Vector3(20f, 150f, 0f)),
            };
            BuildStand();
            BuildRack();
            BuildBox();
            MakeSettings(sheet, lost,
                BuildMess("Mess_Popcorn", SeatEventKind.Popcorn, "팝콘 쓸기", PopcornModel(), new Vector3(0.36f, 0.06f, 0.36f)),
                BuildMess("Mess_Drink", SeatEventKind.Drink, "음료 닦기", DrinkModel(), new Vector3(0.4f, 0.09f, 0.36f)),
                BuildMess("Mess_Trash", SeatEventKind.Trash, "쓰레기 쓸어 담기", TrashModel(), new Vector3(0.34f, 0.12f, 0.3f)));

            Shine("Clean_Leather", 0.5f);
            Shine("Clean_Cola", 0.9f);
            AssetDatabase.SaveAssets();
        }

        // ─── 빗자루 세트 ─────────────────────────────────────────────────────

        private const float HandleTop = 0.72f;

        private static LowPolyModel PanModel()
        {
            var m = new LowPolyModel();
            // 앞(+Z)이 열린 쓰레받기
            Box(m, Black, new Vector3(-0.13f, 0f, -0.1f), new Vector3(0.13f, 0.008f, 0.11f));
            Box(m, Black, new Vector3(-0.13f, 0.006f, -0.1f), new Vector3(0.13f, 0.12f, -0.09f));
            foreach (float side in new[] { -1f, 1f })
                Loft(m, Black, true, true, Side(side * 0.13f), Side(side * 0.122f));
            Box(m, Yellow, new Vector3(-0.13f, 0.0005f, 0.108f), new Vector3(0.13f, 0.0095f, 0.118f));
            Box(m, Gray, new Vector3(-0.03f, 0.1f, -0.112f), new Vector3(0.03f, 0.15f, -0.088f));
            Cylinder(m, Gray, new Vector3(0f, 0.14f, -0.1f), 0.009f, 0.009f, HandleTop - 0.2f, 8);
            Cylinder(m, Black, new Vector3(0f, HandleTop - 0.12f, -0.1f), 0.013f, 0.013f, 0.12f, 8);
            return m;

            Vector3[] Side(float x) => new[]
            {
                new Vector3(x, 0.004f, -0.1f), new Vector3(x, 0.004f, 0.11f), new Vector3(x, 0.03f, 0.11f), new Vector3(x, 0.12f, -0.09f), new Vector3(x, 0.12f, -0.1f),
            };
        }

        // 손잡이 위쪽을 축으로 흔들리도록 원점을 거기에 둔다.
        private static LowPolyModel BrushModel()
        {
            var m = new LowPolyModel();
            Cylinder(m, Gray, new Vector3(0f, -HandleTop + 0.15f, 0f), 0.008f, 0.008f, HandleTop - 0.2f, 8);
            Cylinder(m, Yellow, new Vector3(0f, -0.12f, 0f), 0.012f, 0.012f, 0.12f, 8);
            Loft(m, Yellow, true, true, Slab(-HandleTop + 0.12f, 0.19f, 0.034f, 0.008f), Slab(-HandleTop + 0.15f, 0.17f, 0.03f, 0.008f),
                Slab(-HandleTop + 0.17f, 0.04f, 0.024f, 0.006f));
            Loft(m, Bristle, true, true, Slab(-HandleTop + 0.02f, 0.225f, 0.05f, 0.01f), Slab(-HandleTop + 0.122f, 0.18f, 0.03f, 0.007f));
            return m;
        }

        private static GameObject BuildBroom()
        {
            var root = new GameObject("Item_Broom");
            try
            {
                Visual(root.transform, "Clean_Dustpan", PanModel()).name = "Dustpan";
                var brush = Visual(root.transform, "Clean_Brush", BrushModel());
                brush.name = "Brush";
                brush.transform.localPosition = new Vector3(0f, HandleTop + 0.01f, 0.02f);
                AddCollider(root, new Vector3(0f, 0.06f, 0f), new Vector3(0.26f, 0.12f, 0.22f));
                AddCollider(root, new Vector3(0f, 0.42f, -0.04f), new Vector3(0.06f, 0.62f, 0.16f));

                Outline(root, 0.4f);
                root.AddComponent<ItemPickup>();
                var pose = root.AddComponent<HeldPose>();
                Set(pose, "position", new Vector3(-0.05f, -0.2f, 0.5f));
                Set(pose, "euler", new Vector3(-62f, 0f, 0f));
                Set(root.AddComponent<Broom>(), "brush", brush.transform);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ItemFolder}/Item_Broom.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildStand()
        {
            var m = new LowPolyModel();
            Box(m, Steel, new Vector3(-0.17f, 0f, -0.16f), new Vector3(0.17f, 0.012f, 0.16f));
            foreach (float side in new[] { -1f, 1f })
                Box(m, Steel, new Vector3(side * 0.17f - 0.006f, 0f, -0.16f), new Vector3(side * 0.17f + 0.006f, 0.035f, 0.16f));
            Box(m, Steel, new Vector3(-0.17f, 0f, 0.15f), new Vector3(0.17f, 0.035f, 0.16f));
            Box(m, Steel, new Vector3(-0.012f, 0f, 0.14f), new Vector3(0.012f, 0.62f, 0.158f));
            foreach (float side in new[] { -1f, 1f })
                Box(m, Yellow, new Vector3(side * 0.022f - 0.005f, 0.585f, 0.07f), new Vector3(side * 0.022f + 0.005f, 0.605f, 0.158f));
            Box(m, Yellow, new Vector3(-0.027f, 0.585f, 0.14f), new Vector3(0.027f, 0.605f, 0.158f));

            var root = new GameObject("BroomStand");
            try
            {
                var visual = Visual(root.transform, "BroomStand", m);
                AddCollider(visual, new Vector3(0f, 0.018f, 0f), new Vector3(0.35f, 0.035f, 0.32f));
                AddCollider(visual, new Vector3(0f, 0.31f, 0.149f), new Vector3(0.05f, 0.62f, 0.02f));
                var home = new GameObject("BroomHome").transform;
                home.SetParent(root.transform, false);
                // 손잡이가 벽 쪽 집게에 걸리게 돌려놓는다.
                home.localPosition = new Vector3(0f, 0.0125f, 0.0f);
                home.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Outline(root, 0.4f);
                root.AddComponent<ToolDock>();
                PrefabUtility.SaveAsPrefabAsset(root, $"{FurnitureFolder}/BroomStand.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ─── 시트와 보관함 ───────────────────────────────────────────────────

        // 가죽 방석. 바닥 가운데가 원점이고, 손잡이 끈은 앞(+Z) 옆면에 있다.
        private static LowPolyModel SheetModel()
        {
            var m = new LowPolyModel();
            const float t = SheetThickness, w = SheetWidth;
            Loft(m, Leather, true, true, Slab(0f, w - 0.02f, w - 0.02f, 0.03f), Slab(0.012f, w, w, 0.03f),
                Slab(t - 0.012f, w, w, 0.03f), Slab(t, w - 0.02f, w - 0.02f, 0.03f));
            // 옆면을 도는 지퍼 선
            Loft(m, Seam, false, false, Slab(t * 0.5f - 0.003f, w + 0.003f, w + 0.003f, 0.031f), Slab(t * 0.5f + 0.003f, w + 0.003f, w + 0.003f, 0.031f));
            // 손잡이 끈
            float face = w * 0.5f;
            Box(m, Seam, new Vector3(-0.055f, 0.03f, face + 0.012f), new Vector3(0.055f, 0.05f, face + 0.018f));
            foreach (float side in new[] { -1f, 1f })
                Box(m, Seam, new Vector3(side * 0.055f - 0.007f, 0.028f, face - 0.002f), new Vector3(side * 0.055f + 0.007f, 0.052f, face + 0.018f));
            return m;
        }

        private static GameObject BuildSheet()
        {
            var root = new GameObject("Item_Sheet");
            try
            {
                var visual = Visual(root.transform, "Clean_Sheet", SheetModel());
                AddCollider(visual, new Vector3(0f, SheetThickness * 0.5f, 0f), new Vector3(SheetWidth, SheetThickness, SheetWidth));
                Outline(root, 0.5f);
                root.AddComponent<ItemPickup>();
                var pose = root.AddComponent<HeldPose>();
                Set(pose, "position", new Vector3(-0.08f, -0.1f, 0.15f));
                Set(pose, "euler", new Vector3(-20f, 15f, 0f));
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ItemFolder}/Item_Sheet.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildRack()
        {
            const float width = 1.4f, depth = 0.46f, height = 2.06f, post = 0.035f;
            float x = width * 0.5f, z = depth * 0.5f;
            float[] shelves = { 0.14f, 0.62f, 1.1f, 1.58f };
            var m = new LowPolyModel();
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    var corner = new Vector3(sx * (x - post * 0.5f), 0f, sz * (z - post * 0.5f));
                    Box(m, Steel, corner + new Vector3(-post, 0.16f, -post) * 0.5f, corner + new Vector3(post * 0.5f, height, post * 0.5f));
                    // 바퀴
                    Box(m, Gray, corner + new Vector3(-0.018f, 0.05f, -0.018f), corner + new Vector3(0.018f, 0.09f, 0.018f));
                    Cylinder(m, Black, corner, 0.026f, 0.026f, 0.055f, 10);
                }
            foreach (float y in shelves) Box(m, Steel, new Vector3(-x, y - 0.03f, -z), new Vector3(x, y, z));
            Box(m, Steel, new Vector3(-x, height - 0.13f, -z), new Vector3(x, height, z));
            // 옆면의 X자 버팀대
            foreach (float side in new[] { -1f, 1f })
                foreach (float lean in new[] { -1f, 1f })
                {
                    Vector3 from = new Vector3(side * (x - 0.01f), 0.14f, -lean * (z - 0.02f)), to = new Vector3(from.x, height - 0.13f, -from.z);
                    var matrix = Matrix4x4.TRS((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one);
                    float half = (to - from).magnitude * 0.5f;
                    Box(m, Steel, new Vector3(-0.004f, -half, -0.007f), new Vector3(0.004f, half, 0.007f), matrix);
                }

            var root = new GameObject("SheetRack");
            try
            {
                var frame = Visual(root.transform, "SheetRack", m);
                frame.name = "Frame";
                var body = root.AddComponent<BoxCollider>();
                body.center = new Vector3(0f, height * 0.5f, 0f);
                body.size = new Vector3(width, height, depth);
                var obstacle = root.AddComponent<NavMeshObstacle>();
                obstacle.center = body.center;
                obstacle.size = body.size;
                obstacle.carving = true;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ItemFolder}/Item_Sheet.prefab");
                var source = prefab.GetComponentInChildren<MeshFilter>();
                var random = new Random(21);
                var empty = new List<GameObject>();
                const int columns = 10;
                // 비워 두었다가 플레이어가 꽂으면 채우는 칸. 눈높이 줄부터 찬다.
                int[] gaps = { 23, 24, 27, 13, 16, 17, 34, 35, 5, 6 };
                var slots = new GameObject[columns * shelves.Length];
                for (int i = 0; i < slots.Length; i++)
                {
                    var sheet = slots[i] = new GameObject($"Sheet_{i:00}");
                    sheet.transform.SetParent(root.transform, false);
                    // 세워서 손잡이가 앞을 보게 한다. 두께 방향이 X다.
                    float spread = (width - 2f * post - 0.02f) / columns;
                    float left = -(width * 0.5f - post - 0.01f) + spread * (i % columns);
                    sheet.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.right);
                    sheet.transform.localPosition = new Vector3(left + (spread - SheetThickness) * 0.5f, shelves[i / columns] + SheetWidth * 0.5f,
                        -0.01f + (float)random.NextDouble() * 0.025f);
                    sheet.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    sheet.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                }
                foreach (int gap in gaps)
                {
                    slots[gap].SetActive(false);
                    empty.Add(slots[gap]);
                }

                Outline(root, 0.5f, frame);
                Fill(root.AddComponent<SheetRack>(), "emptySlots", empty.ToArray());
                PrefabUtility.SaveAsPrefabAsset(root, $"{FurnitureFolder}/SheetRack.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ─── 분실물 ──────────────────────────────────────────────────────────

        private static GameObject BuildLost(string name, string modelPath, float scale)
        {
            var root = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
                model.transform.localScale *= scale;
                foreach (var old in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
                // 바닥 가운데를 원점에 맞춘다.
                Bounds bounds = BoundsOf(root);
                model.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                AddCollider(root, new Vector3(0f, bounds.extents.y, 0f), Vector3.Max(bounds.size, Vector3.one * 0.05f));

                Outline(root, 0.3f);
                root.AddComponent<ItemPickup>();
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ItemFolder}/{name}.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // 앞면은 당기는 손잡이, 안쪽은 넣는 곳이다. 넣은 물건은 안쪽 바닥보다 위에 있어 따로 조준된다.
        private static void BuildBox()
        {
            const float x = 0.28f, z = 0.16f, height = 0.17f, wall = 0.01f;
            var m = new LowPolyModel();
            Box(m, BlueDark, new Vector3(-x, 0f, -z), new Vector3(x, 0.012f, z));
            Box(m, Blue, new Vector3(-x, 0.01f, -z), new Vector3(x, height, -z + wall));
            Box(m, Blue, new Vector3(-x, 0.01f, z - wall), new Vector3(x, height, z));
            Box(m, Blue, new Vector3(-x, 0.01f, -z + wall), new Vector3(-x + wall, height, z - wall));
            Box(m, Blue, new Vector3(x - wall, 0.01f, -z + wall), new Vector3(x, height, z - wall));
            // 두꺼운 테두리
            foreach (float side in new[] { -1f, 1f })
            {
                Box(m, BlueDark, new Vector3(-x - 0.008f, height - 0.02f, side * z - 0.012f), new Vector3(x + 0.008f, height + 0.004f, side * z + 0.012f));
                Box(m, BlueDark, new Vector3(side * x - 0.012f, height - 0.02f, -z), new Vector3(side * x + 0.012f, height + 0.004f, z));
            }

            var root = new GameObject("LostAndFoundBox");
            try
            {
                var visual = Visual(root.transform, "LostAndFoundBox", m);
                AddCollider(visual, new Vector3(0f, height * 0.5f, -z), new Vector3(x * 2f + 0.02f, height, 0.026f));
                var inside = new GameObject("Inside");
                inside.transform.SetParent(root.transform, false);
                AddCollider(inside, new Vector3(0f, 0.006f, wall), new Vector3(x * 2f, 0.012f, z * 2f - wall * 2f));
                var places = new Transform[6];
                for (int i = 0; i < places.Length; i++)
                {
                    places[i] = new GameObject($"Place_{i}").transform;
                    places[i].SetParent(inside.transform, false);
                    places[i].localPosition = new Vector3((i % 3 - 1) * 0.165f, i < 3 ? 0.013f : 0.1f, 0f);
                    places[i].localRotation = Quaternion.Euler(0f, 168f + i * 11f % 24f, 0f);
                }
                Outline(root, 0.4f, visual);
                Set(root.AddComponent<DrawerBox>(), "slideOffset", new Vector3(0f, 0f, -0.26f));
                Outline(inside, 0.4f, visual);
                Fill(inside.AddComponent<LostAndFoundBox>(), "places", places);
                PrefabUtility.SaveAsPrefabAsset(root, $"{FurnitureFolder}/LostAndFoundBox.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ─── 바닥에 남는 것 ──────────────────────────────────────────────────

        private static LowPolyModel PopcornModel()
        {
            var m = new LowPolyModel();
            var random = new Random(7);
            float Next(float range) => ((float)random.NextDouble() * 2f - 1f) * range;
            for (int i = 0; i < 26; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f, far = Mathf.Sqrt((float)random.NextDouble()) * 0.17f;
                var center = new Vector3(Mathf.Cos(angle) * far, 0.011f, Mathf.Sin(angle) * far);
                // 알갱이 하나는 부푼 덩어리 셋이다.
                for (int part = 0; part < 3; part++)
                    m.Rock((center + new Vector3(Next(0.008f), Next(0.003f), Next(0.008f))) * ModelScale,
                        Vector3.one * (0.009f + (float)random.NextDouble() * 0.004f) * ModelScale, part == 0 ? CornDark : Corn, random, 0.2f);
            }
            return m;
        }

        private static LowPolyModel DrinkModel()
        {
            var m = new LowPolyModel();
            var random = new Random(3);
            Puddle(new Vector3(0.02f, 0f, 0f), 0.15f, 14);
            Puddle(new Vector3(-0.15f, 0f, 0.12f), 0.035f, 9);
            Puddle(new Vector3(0.17f, 0f, -0.13f), 0.025f, 8);

            // 쓰러진 컵
            var lying = Matrix4x4.TRS(new Vector3(-0.13f, 0.038f, -0.06f) * ModelScale, Quaternion.Euler(0f, 25f, 0f) * Quaternion.Euler(0f, 0f, -90f), Vector3.one * ModelScale);
            m.Lathe(new Vector2[] { new(0f, 0f), new(0.027f, 0f), new(0.036f, 0.11f) }, 12, (_, _) => Red, lying, Vector3.one, 0f);
            m.Lathe(new Vector2[] { new(0.036f, 0.11f), new(0.039f, 0.112f), new(0.039f, 0.118f), new(0.034f, 0.118f), new(0.026f, 0.006f), new(0f, 0.006f) },
                12, (_, _) => Cream, lying, Vector3.one, 0f);
            return m;

            void Puddle(Vector3 center, float radius, int sides)
            {
                var bottom = new Vector3[sides];
                var top = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides, far = radius * (0.78f + (float)random.NextDouble() * 0.35f);
                    var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    bottom[i] = center + way * far;
                    top[i] = center + way * (far - 0.006f) + Vector3.up * 0.004f;
                }
                Loft(m, Cola, false, true, bottom, top);
            }
        }

        private static LowPolyModel TrashModel()
        {
            var m = new LowPolyModel();
            var random = new Random(11);
            foreach (var (x, z, size) in new[] { (-0.1f, 0.07f, 0.036f), (0.09f, 0.1f, 0.028f), (0.12f, -0.04f, 0.022f) })
                m.Rock(new Vector3(x, size * 0.75f, z) * ModelScale, new Vector3(size, size * 0.8f, size) * ModelScale, Paper, random, 0.3f);

            // 쓰러진 빈 팝콘통
            var lying = Matrix4x4.TRS(new Vector3(-0.09f, 0.052f, -0.07f) * ModelScale, Quaternion.Euler(0f, -20f, 0f) * Quaternion.Euler(0f, 0f, -84f), Vector3.one * ModelScale);
            m.Lathe(new Vector2[] { new(0f, 0f), new(0.036f, 0f), new(0.05f, 0.14f) }, 12, (_, side) => side % 2 == 0 ? Red : Cream, lying, Vector3.one, 0f);
            m.Lathe(new Vector2[] { new(0.05f, 0.14f), new(0.047f, 0.14f), new(0.034f, 0.005f), new(0f, 0.005f) }, 12, (_, _) => Cream, lying, Vector3.one, 0f);
            return m;
        }

        private static SeatMess BuildMess(string name, SeatEventKind kind, string label, LowPolyModel model, Vector3 size)
        {
            var root = new GameObject(name);
            try
            {
                var visual = Visual(root.transform, name, model);
                AddCollider(root, new Vector3(0f, size.y * 0.5f, 0f), size);
                Outline(root, 0.25f);
                root.transform.localScale = Vector3.one * MessScale;
                var serialized = new SerializedObject(root.AddComponent<SeatMess>());
                serialized.FindProperty("kind").intValue = (int)kind;
                serialized.FindProperty("label").stringValue = label;
                serialized.FindProperty("visual").objectReferenceValue = visual.transform;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, $"{MessFolder}/{name}.prefab").GetComponent<SeatMess>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ─── 데이터와 공통 ───────────────────────────────────────────────────

        private static void MakeSettings(ItemData sheet, ItemData[] lost, SeatMess popcorn, SeatMess drink, SeatMess trash)
        {
            if (AssetDatabase.LoadAssetAtPath<CleaningSettings>(SettingsPath) != null) return;

            var settings = ScriptableObject.CreateInstance<CleaningSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            var serialized = new SerializedObject(settings);
            var messes = serialized.FindProperty("messes");
            messes.arraySize = 3;
            void Mess(int index, SeatMess prefab, float seconds, Vector3 offset)
            {
                var entry = messes.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("kind").intValue = (int)prefab.Kind;
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                entry.FindPropertyRelative("seconds").floatValue = seconds;
                entry.FindPropertyRelative("offset").vector3Value = offset;
            }
            Mess(0, popcorn, 1f, new Vector3(-0.22f, 0f, 0.66f));
            Mess(1, drink, 2f, new Vector3(0.22f, 0f, 0.7f));
            Mess(2, trash, 0.5f, new Vector3(0f, 0f, 0.86f));
            serialized.FindProperty("sheet").objectReferenceValue = sheet;
            serialized.FindProperty("sheetOffset").vector3Value = new Vector3(0f, 0.4f, 0.09f);
            serialized.FindProperty("lostItemOffset").vector3Value = new Vector3(0.3f, 0f, 0.95f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Fill(settings, "lostItems", lost);
        }

        private static ItemData Item(string file, string id, string displayName, GameObject prefab, ItemKind kind, Vector3 iconEuler)
        {
            MakeItem(file, id, displayName, prefab, kind);
            var item = AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/Data/Items/{file}.asset");
            string path = $"{IconFolder}/Icon_{file}.png";
            File.WriteAllBytes(path, RenderIcon(prefab, iconEuler));
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            Set(item, "icon", AssetDatabase.LoadAssetAtPath<Sprite>(path));
            return item;
        }

        // 물건 프리팹을 아이콘과 같은 조명으로 찍는다.
        private static byte[] RenderIcon(GameObject prefab, Vector3 euler)
        {
            const int size = 512;
            Scene scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            try
            {
                var copy = Object.Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(copy, scene);
                copy.transform.rotation = Quaternion.Euler(euler);
                Bounds bounds = BoundsOf(copy);

                Camera camera = ItemIconBaker.CreateCamera(scene);
                camera.targetTexture = target;
                camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.08f;
                camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 1f);
                ItemIconBaker.CreateLight(scene, new Vector3(42f, 38f, 0f), 1.5f, new Color(1f, 0.95f, 0.86f));
                ItemIconBaker.CreateLight(scene, new Vector3(5f, -65f, 0f), 0.6f, new Color(0.8f, 0.85f, 1f));
                return ItemIconBaker.Encode(ItemIconBaker.Capture(camera, Color.black), ItemIconBaker.Capture(camera, Color.white));
            }
            finally
            {
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(target);
            }
        }

        private static Bounds BoundsOf(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var part in renderers) bounds.Encapsulate(part.bounds);
            return bounds;
        }

        // only가 없으면 자식 메시 전체를 강조한다.
        private static void Outline(GameObject root, float widthScale, GameObject only = null)
        {
            var effect = root.AddComponent<HighlightEffect>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("widthScale").floatValue = widthScale;
            serialized.FindProperty("cornerSmoothing").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (only != null) Fill(effect, "renderers", only.GetComponent<MeshRenderer>());
        }

        private static void Fill(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Shine(string material, float smoothness)
        {
            var found = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{material}.mat");
            found.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(found);
        }
    }
}
