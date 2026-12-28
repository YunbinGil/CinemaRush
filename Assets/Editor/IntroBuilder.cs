using System.Collections.Generic;
using System.IO;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using CinemaRush.Screening;
using CinemaRush.Tutorial;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static CinemaRush.EditorTools.SettlementUIBuilder;
using Object = UnityEngine.Object;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 첫 출근 도입부(#1~#6)를 만든다: 초상화, 명찰 아이템, 튜토리얼 단계, 출근 기계, 점장 연출, 명찰 화면.
    /// 다시 실행하면 씬 오브젝트를 지우고 새로 만들므로 씬에서 손본 배치는 사라진다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // 정적 값이 없다.
    public static class IntroBuilder
    {
        private const string MachineName = "AttendanceMachine";
        private const string CardName = "NameTagCard";
        private const string ChestName = "ChestNameTag";
        private const string ReplyName = "ReplyPopup";
        private const string IntroName = "Intro";
        private const string FontPath = "Assets/Imported/Fonts/NanumGothicBold SDF.asset";
        private const string PortraitFolder = "Assets/Sprites/UI/Intro";
        private const string CharacterPath = "Assets/Data/PlayerCharacterSet.asset";
        private const string SettingsPath = "Assets/Data/IntroSettings.asset";
        private const string SequencePath = "Assets/Data/Tutorial/TutorialSequence.asset";
        private const int PortraitSize = 512;

        // 손님 외형 가운데 플레이어로 고를 수 있는 몸.
        private static readonly (string look, string mesh, string[] hair)[] Characters =
        {
            ("Assets/Data/CustomerLook_Generic.asset", "SM_Gen_Chr_Street_Female_04", new[] { "SM_Gen_Chr_Attach_Hair_06", "SM_Gen_Chr_Attach_Ponytail_01" }),
            ("Assets/Data/CustomerLook_Office.asset", "SM_Chr_Business_Male_02", new string[0]),
            ("Assets/Data/CustomerLook_Generic.asset", "SM_Gen_Chr_Business_Female_01", new[] { "SM_Gen_Chr_Attach_Hair_04" }),
            ("Assets/Data/CustomerLook_Office.asset", "SM_Chr_Business_Male_04", new string[0]),
        };

        private static readonly (string id, IntroCondition.Milestone milestone, string text, string highlight)[] Steps =
        {
            ("T1", IntroCondition.Milestone.Replied, "[Space] 점장님께 \"네~\" 하고 대답해요.", null),
            ("T2", IntroCondition.Milestone.MachineViewed, "출근 기계를 [E]로 들여다봐요.", "attendance"),
            ("T3", IntroCondition.Milestone.ProfileSet, "출근 기계에서 캐릭터와 닉네임을 정해요.", "attendance"),
            ("T4", IntroCondition.Milestone.ClockedIn, "출근 기계에서 [F]로 출근을 확정해요. [E]로 다시 바꿀 수 있어요.", "attendance"),
            ("T5", IntroCondition.Milestone.BadgeReceived, "점장님께 [E]로 명찰을 받아요.", null),
            ("T6", IntroCondition.Milestone.BadgeWorn, "[F]로 명찰을 달아요. [V]로 자세히 볼 수 있어요.", null),
        };

        [MenuItem("CinemaRush/튜토리얼 도입부 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("플레이 모드가 아닐 때 실행하세요.");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var tutorial = Find<TutorialManager>();
            var boss = Find<ManagerNPC>();
            var player = Find<PlayerController>();
            var computer = Find<ComputerStation>();
            var uiCanvas = GameObject.Find("UI/UI Canvas");
            if (font == null || tutorial == null || boss == null || player == null || computer == null || uiCanvas == null)
            {
                Debug.LogError("글꼴, TutorialManager, ManagerNPC, 플레이어, 관리 컴퓨터, UI Canvas를 찾지 못했습니다. Cinema_Main 씬에서 실행하세요.");
                return;
            }
            SettlementUIBuilder.font = font;

            var characters = BuildCharacters();
            BuildPlayerBody(characters);
            var nameTag = BuildNameTag(true, characters);
            var staffTag = BuildNameTag(false, characters);
            BuildChestBadge(characters);
            var settings = Asset<IntroSettings>(SettingsPath);
            Wire(settings, ("nameTag", nameTag), ("staffNameTag", staffTag));
            BuildSteps();

            var zoomSource = new SerializedObject(computer.GetComponent<MonitorZoomView>());
            var machine = BuildMachine(boss.transform.parent, characters, zoomSource, out var attendance);
            var replyPopup = BuildReplyPopup(uiCanvas.transform);
            var intro = BuildBoss(tutorial.transform, settings, boss, machine, player, zoomSource, replyPopup);
            BuildInspect(uiCanvas.transform, player, zoomSource);

            var so = new SerializedObject(tutorial);
            Set(so, "boss", intro);
            Set(so, "machine", machine);
            Set(so, "attendance", attendance);
            Set(so, "intro", settings);
            so.ApplyModifiedProperties();

            // 튜토리얼은 이제 게임 시작과 함께 시작하므로 문의 "튜토리얼 시작" 안내를 없앤다.
            var door = (CabinetDoors)so.FindProperty("startDoor").objectReferenceValue;
            var doorSo = new SerializedObject(door);
            doorSo.FindProperty("firstOpenDescription").stringValue = string.Empty;
            doorSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(tutorial.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("IntroBuilder: 도입부를 만들었습니다. 씬을 저장하세요.");
        }

        [MenuItem("CinemaRush/캐릭터 설정 지우기")]
        private static void ClearProfile() => PlayerProfile.Clear();

        // ── 데이터 ───────────────────────────────────────────────

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Wire(Object target, params (string name, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields) Set(so, name, value);
            so.ApplyModifiedProperties();
        }

        private static PlayerCharacterSet BuildCharacters()
        {
            var set = Asset<PlayerCharacterSet>(CharacterPath);
            var so = new SerializedObject(set);
            var list = so.FindProperty("characters");
            list.arraySize = Characters.Length;
            Directory.CreateDirectory(PortraitFolder);
            for (int i = 0; i < Characters.Length; i++)
            {
                var look = AssetDatabase.LoadAssetAtPath<CustomerLook>(Characters[i].look);
                string path = $"{PortraitFolder}/Portrait_{Characters[i].mesh}.png";
                File.WriteAllBytes(path, RenderPortrait(look, Characters[i].mesh, Characters[i].hair));
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();

                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("portrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                entry.FindPropertyRelative("look").objectReferenceValue = look;
                entry.FindPropertyRelative("mesh").stringValue = Characters[i].mesh;
                Fill(entry.FindPropertyRelative("hair"), System.Array.ConvertAll(Characters[i].hair, x => HairPrefab(look, x)));
            }
            so.ApplyModifiedProperties();
            return set;
        }

        // 고를 수 있는 몸마다 1인칭 조각을 굽고, 선택에 따라 갈아 끼우는 컴포넌트를 플레이어에 붙인다.
        private static void BuildPlayerBody(PlayerCharacterSet set)
        {
            var player = Find<CinemaRush.Player.PlayerController>().gameObject;
            var animator = player.GetComponent<Animator>();
            var skeleton = new System.Collections.Generic.Dictionary<string, Transform>();
            foreach (var bone in player.GetComponentsInChildren<Transform>(true)) skeleton.TryAdd(bone.name, bone);

            var so = new SerializedObject(set);
            var list = so.FindProperty("characters");
            for (int i = 0; i < Characters.Length; i++)
            {
                var (lookPath, mesh, _) = Characters[i];
                var look = AssetDatabase.LoadAssetAtPath<CustomerLook>(lookPath);
                var prefab = CustomerPrefab(look);
                var renderer = System.Array.Find(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true), r => r.name == mesh);
                var names = new string[renderer.bones.Length];
                var bones = new Transform[names.Length];
                for (int b = 0; b < names.Length; b++)
                {
                    // 손가락 뼈 이름만 다르다. 손님 쪽은 왼손 "Thumb_01", 오른손 "Thumb_01 1"이다.
                    string name = renderer.bones[b].name;
                    if (!skeleton.ContainsKey(name))
                        name = name.EndsWith(" 1") ? name.Substring(0, name.Length - 2) + "_R" : name + "_L";
                    if (!skeleton.TryGetValue(name, out bones[b]))
                        throw new System.InvalidOperationException($"{mesh}: 플레이어에 {name} 뼈가 없습니다.");
                    names[b] = name;
                }
                var (body, arms) = FirstPersonMeshBuilder.Split(animator, bones, renderer.sharedMesh, mesh);
                var materials = look.Bodies[System.Array.FindIndex(look.Bodies, x => x.mesh == mesh)].materials;
                if (materials == null || materials.Length == 0) materials = renderer.sharedMaterials;

                var entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("body").objectReferenceValue = renderer.sharedMesh;
                entry.FindPropertyRelative("firstPersonBody").objectReferenceValue = body;
                entry.FindPropertyRelative("arms").objectReferenceValue = arms;
                Fill(entry.FindPropertyRelative("materials"), materials);
                var namesProperty = entry.FindPropertyRelative("bones");
                namesProperty.arraySize = names.Length;
                for (int b = 0; b < names.Length; b++) namesProperty.GetArrayElementAtIndex(b).stringValue = names[b];
            }
            so.ApplyModifiedProperties();

            var renderers = player.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (!player.TryGetComponent(out CinemaRush.Player.PlayerBody component))
                component = player.AddComponent<CinemaRush.Player.PlayerBody>();
            var wiring = new SerializedObject(component);
            Set(wiring, "characters", set);
            Set(wiring, "head", animator.GetBoneTransform(HumanBodyBones.Head));
            Set(wiring, "fullBody", System.Array.Find(renderers, r => !r.name.StartsWith("FP_")));
            Set(wiring, "firstPersonBody", System.Array.Find(renderers, r => r.name == "FP_Body"));
            Set(wiring, "firstPersonArms", System.Array.Find(renderers, r => r.name == "FP_Arms"));
            var attachments = System.Array.ConvertAll(
                animator.GetBoneTransform(HumanBodyBones.Head).GetComponentsInChildren<MeshRenderer>(true), r => r.gameObject);
            Fill(wiring.FindProperty("originalAttachments"), attachments);
            wiring.ApplyModifiedProperties();
        }

        private static void Fill(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // 외형 데이터마다 그 몸들이 든 손님 프리팹이 따로 있다(CustomerLook_Office → Customer_Office).
        private static GameObject CustomerPrefab(CustomerLook look) => AssetDatabase.LoadAssetAtPath<GameObject>(
            $"Assets/Prefabs/Characters/{look.name.Replace("CustomerLook_", "Customer_")}.prefab");

        private static bool FindItem(CustomerLook look, string prefab, out int slot, out int item)
        {
            item = -1;
            for (slot = 0; slot < look.Slots.Length && prefab != null; slot++)
            {
                item = System.Array.FindIndex(look.Slots[slot].items, x => x.prefab != null && x.prefab.name == prefab);
                if (item >= 0) return true;
            }
            return false;
        }

        private static GameObject HairPrefab(CustomerLook look, string prefab) =>
            FindItem(look, prefab, out int slot, out int item) ? look.Slots[slot].items[item].prefab : null;

        // 손님 프리팹에 그 몸을 입혀 가슴 위를 조금 비스듬히 찍는다.
        private static byte[] RenderPortrait(CustomerLook look, string mesh, string[] hair)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(PortraitSize, PortraitSize, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            try
            {
                var customer = (GameObject)PrefabUtility.InstantiatePrefab(CustomerPrefab(look), scene);
                customer.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var canvas in customer.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);

                var appearance = customer.GetComponent<CustomerAppearance>();
                int body = System.Array.FindIndex(look.Bodies, b => b.mesh == mesh);
                var outfit = new Outfit(body);
                foreach (var name in hair)
                    if (FindItem(look, name, out int slot, out int item)) outfit.Items.Add((slot, item));
                appearance.Apply(outfit);

                var animations = AssetDatabase.LoadAssetAtPath<CustomerAnimationSet>("Assets/Data/CustomerAnimationSet.asset");
                var animator = customer.GetComponentInChildren<Animator>();
                animations.Idles(look.Bodies[body].female)[0].SampleAnimation(animator.gameObject, 0f);

                var camera = ItemIconBaker.CreateCamera(scene);
                camera.targetTexture = target;
                camera.orthographicSize = 0.27f;
                Vector3 aim = appearance.Head.position + Vector3.up * 0.02f;
                Quaternion view = Quaternion.Euler(4f, 180f + 14f, 0f);
                camera.transform.SetPositionAndRotation(aim - view * Vector3.forward * 2f, view);
                ItemIconBaker.CreateLight(scene, new Vector3(35f, 200f, 0f), 1.15f, new Color(1f, 0.95f, 0.86f));
                ItemIconBaker.CreateLight(scene, new Vector3(10f, 120f, 0f), 0.45f, new Color(0.8f, 0.85f, 1f));

                Color[] onBlack = ItemIconBaker.Capture(camera, Color.black);
                Color[] onWhite = ItemIconBaker.Capture(camera, Color.white);
                return ItemIconBaker.Encode(onBlack, onWhite, PortraitSize, PortraitSize);
            }
            finally
            {
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(target);
            }
        }

        // [V]로 보는 카드와 같은 양식의 명찰: 머리띠, 왼쪽에 얼굴, 오른쪽에 이름. 앞면은 -Z다.
        private static ItemData BuildNameTag(bool trainee, PlayerCharacterSet characters)
        {
            string name = trainee ? "Item_name_tag" : "Item_name_tag_staff";
            string prefabPath = $"Assets/Prefabs/Items/{(trainee ? "Item_NameTag" : "Item_NameTag_Staff")}.prefab";
            var item = Asset<ItemData>($"Assets/Data/Items/{name}.asset");
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                var face = Material("NameTag_Plate", "f6f1e4");
                var band = Material("NameTag_Band", "b3322c");
                var metal = Metal(trainee ? "NameTag_Silver" : "NameTag_Gold", trainee ? "c9ced6" : "e0b64a");
                var dark = Material("Attendance_Trim", "151a22");
                // 뒤판 → 종이 → 띠 → 테두리 순으로 앞으로 나온다.
                Solid(root.transform, "Case", metal, TagMesh("NameTag_Case", 0.136f, 0.078f, 0.010f, 0f, -0.007f, 0.007f, 0.003f), Vector3.zero);
                Solid(root.transform, "Paper", face, TagMesh("NameTag_Paper", 0.124f, 0.066f, 0.005f, 0f, -0.009f, -0.006f, 0.001f), Vector3.zero);
                Solid(root.transform, "Band", band, TagMesh("NameTag_Stripe", 0.124f, 0.016f, 0.004f, 0f, -0.0105f, -0.008f, 0.001f),
                    new Vector3(0f, 0.025f, 0f));
                Solid(root.transform, "Rim", metal, TagMesh("NameTag_Rim", 0.136f, 0.078f, 0.010f, 0.007f, -0.014f, -0.006f, 0.0025f), Vector3.zero);
                // 위쪽 집게: 고리 판, 리벳, 뒤로 겹친 집게날.
                Solid(root.transform, "ClipLoop", metal, TagMesh("NameTag_ClipLoop", 0.036f, 0.028f, 0.008f, 0.008f, -0.008f, 0.001f, 0.0015f),
                    new Vector3(0f, 0.047f, 0f));
                Solid(root.transform, "ClipJaw", dark, TagMesh("NameTag_ClipJaw", 0.026f, 0.042f, 0.005f, 0f, 0.008f, 0.018f, 0.002f),
                    new Vector3(0f, 0.031f, 0f));
                Solid(root.transform, "Rivet", metal, TagMesh("NameTag_Rivet", 0.012f, 0.012f, 0.006f, 0f, -0.017f, -0.012f, 0.002f),
                    new Vector3(0f, 0.037f, 0f));
                TagText(root.transform, "Brand", "CINEMA RUSH", new Vector2(0f, 0.025f), new Vector2(0.1f, 0.012f), Hex("f6f1e4"), -0.0108f);
                if (trainee) TagText(root.transform, "Trainee", "교육생", new Vector2(0.027f, 0.006f), new Vector2(0.06f, 0.015f), Hex("b3322c"), -0.0093f);
                var nameText = TagText(root.transform, "Name", "○○○", new Vector2(0.027f, -0.013f), new Vector2(0.062f, 0.022f), Hex("2b2a27"), -0.0093f);

                // 얼굴을 정하기 전(아이콘, 디버그 스폰)에는 머리와 어깨 모양만 보인다.
                var shade = Material("NameTag_Shade", "b9b2a3");
                var silhouette = new GameObject("Silhouette");
                silhouette.transform.SetParent(root.transform, false);
                silhouette.transform.localPosition = new Vector3(-0.034f, -0.008f, 0f);
                Solid(silhouette.transform, "Head", shade, TagMesh("NameTag_Head", 0.022f, 0.024f, 0.011f, 0f, -0.0094f, -0.009f, 0.0001f),
                    new Vector3(0f, 0.008f, 0f));
                Solid(silhouette.transform, "Shoulders", shade, TagMesh("NameTag_Shoulders", 0.040f, 0.022f, 0.009f, 0f, -0.0094f, -0.009f, 0.0001f),
                    new Vector3(0f, -0.014f, 0f));

                var photo = new GameObject("Portrait").AddComponent<SpriteRenderer>();
                photo.transform.SetParent(root.transform, false);
                photo.transform.localPosition = new Vector3(-0.034f, -0.008f, -0.0096f);
                photo.transform.localScale = Vector3.one * (0.050f / characters.Characters[0].portrait.bounds.size.y);

                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.011f, 0f);
                box.size = new Vector3(0.136f, 0.1f, 0.034f);

                root.AddComponent<HighlightEffect>();
                var pickup = root.AddComponent<ItemPickup>();
                var tag = root.AddComponent<NameTag>();
                var tagSo = new SerializedObject(tag);
                tagSo.FindProperty("trainee").boolValue = trainee;
                Set(tagSo, "nameText", nameText);
                Set(tagSo, "characters", characters);
                Set(tagSo, "portrait", photo);
                Set(tagSo, "silhouette", silhouette);
                tagSo.ApplyModifiedPropertiesWithoutUndo();
                // 손에 들면 화면 아래로 잘리지 않게 조금 올려 앞면을 보인다.
                var pose = new SerializedObject(root.AddComponent<HeldPose>());
                pose.FindProperty("position").vector3Value = new Vector3(-0.05f, 0.07f, 0f);
                pose.ApplyModifiedPropertiesWithoutUndo();
                Wire(pickup, ("item", item));
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = name.Substring("Item_".Length);
            so.FindProperty("displayName").stringValue = trainee ? "교육생 명찰" : "명찰";
            so.FindProperty("kind").enumValueIndex = (int)ItemKind.Tool;
            so.FindProperty("canInspect").boolValue = true;
            so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            so.ApplyModifiedProperties();
            ItemIconBaker.BakeItem(item);
            BakeTagIcons(item, characters);
            return item;
        }

        private static Material Metal(string name, string color)
        {
            var material = Material(name, color);
            material.SetColor("_BaseColor", Hex(color));
            material.SetFloat("_Metallic", 0.55f);
            material.SetFloat("_Smoothness", 0.55f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Solid(Transform parent, string name, Material material, Mesh mesh, Vector3 position)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // 모서리가 둥글고 가장자리를 깎은 판. hole이 0보다 크면 그만큼의 테만 남긴 틀이 된다. 앞은 -Z.
        private static Mesh TagMesh(string name, float width, float height, float radius, float hole,
            float front, float back, float bevel)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();

            // 모서리마다 네 점씩 도는 둥근 사각형. inset만큼 안으로 들어간다.
            Vector3[] Outline(float inset, float z)
            {
                const int Steps = 4;
                float r = Mathf.Max(0.0005f, radius - inset);
                float x = width / 2f - inset - r, y = height / 2f - inset - r;
                var points = new Vector3[(Steps + 1) * 4];
                for (int corner = 0; corner < 4; corner++)
                {
                    var center = new Vector2(corner == 0 || corner == 3 ? x : -x, corner < 2 ? y : -y);
                    for (int s = 0; s <= Steps; s++)
                    {
                        float angle = (corner + s / (float)Steps) * Mathf.PI / 2f;
                        points[corner * (Steps + 1) + s] = new Vector3(center.x + Mathf.Cos(angle) * r, center.y + Mathf.Sin(angle) * r, z);
                    }
                }
                return points;
            }

            // 면을 따로 만들어 각진 음영을 낸다. a→b는 앞에서 본 반시계 방향의 두 테두리다.
            void Band(Vector3[] a, Vector3[] b)
            {
                for (int i = 0; i < a.Length; i++)
                {
                    int j = (i + 1) % a.Length, at = vertices.Count;
                    vertices.AddRange(new[] { a[i], a[j], b[j], b[i] });
                    triangles.AddRange(new[] { at, at + 2, at + 1, at, at + 3, at + 2 });
                }
            }

            void Cap(Vector3[] ring, bool facingFront)
            {
                int at = vertices.Count;
                vertices.AddRange(ring);
                for (int i = 1; i < ring.Length - 1; i++)
                    triangles.AddRange(facingFront ? new[] { at, at + i + 1, at + i } : new[] { at, at + i, at + i + 1 });
            }

            var face = Outline(bevel, front);
            var edge = Outline(0f, front + bevel);
            var rear = Outline(0f, back);
            // 바깥 옆면: 뒤 → 모서리 → 앞면
            Band(rear, edge);
            Band(edge, face);
            if (hole <= 0f)
            {
                Cap(face, true);
                Cap(rear, false);
            }
            else
            {
                var innerFace = Outline(hole - bevel, front);
                var innerEdge = Outline(hole, front + bevel);
                var innerRear = Outline(hole, back);
                Band(face, innerFace);
                Band(innerFace, innerEdge);
                Band(innerEdge, innerRear);
                Band(innerRear, rear);
            }

            Directory.CreateDirectory("Assets/Meshes");
            string path = $"Assets/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // 슬롯 그림에도 고른 얼굴이 나오도록 캐릭터마다 한 장씩 굽는다.
        private static void BakeTagIcons(ItemData item, PlayerCharacterSet characters)
        {
            var sprites = new Sprite[characters.Characters.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite face = characters.Characters[i].portrait;
                sprites[i] = ItemIconBaker.BakeVariant(item.Prefab, $"Icon_{item.name}_{i}", go =>
                {
                    go.GetComponentInChildren<SpriteRenderer>(true).sprite = face;
                    go.transform.Find("Silhouette").gameObject.SetActive(false);
                });
            }
            var so = new SerializedObject(item.Prefab.GetComponent<NameTag>());
            Fill(so.FindProperty("icons"), sprites);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(item.Prefab);
        }

        // 캐릭터 왼쪽 가슴에 붙어 외형의 일부가 되는 작은 명찰. 얼굴 없이 머리띠와 이름만 단다.
        private static void BuildChestBadge(PlayerCharacterSet characters)
        {
            var player = Find<CinemaRush.Player.PlayerController>().transform;
            var animator = player.GetComponent<Animator>();
            Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest == null) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            var old = chest.Find(ChestName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/NameTag_Silver.mat");
            var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/NameTag_Gold.mat");
            var root = new GameObject(ChestName).transform;
            Solid(root, "Case", silver, TagMesh("NameTag_BadgeCase", 0.090f, 0.052f, 0.007f, 0f, -0.004f, 0.004f, 0.002f), Vector3.zero);
            Solid(root, "Paper", Material("NameTag_Plate", "f6f1e4"),
                TagMesh("NameTag_BadgePaper", 0.082f, 0.044f, 0.004f, 0f, -0.0055f, -0.003f, 0.0008f), Vector3.zero);
            Solid(root, "Band", Material("NameTag_Band", "b3322c"),
                TagMesh("NameTag_BadgeStripe", 0.082f, 0.013f, 0.003f, 0f, -0.0065f, -0.005f, 0.0008f), new Vector3(0f, 0.0155f, 0f));
            var trainee = TagText(root, "Trainee", "교육생", new Vector2(0f, 0.0155f), new Vector2(0.07f, 0.011f), Hex("f6f1e4"), -0.0068f);
            var nameText = TagText(root, "Name", "○○○", new Vector2(0f, -0.007f), new Vector2(0.074f, 0.022f), Hex("2b2a27"), -0.0058f);

            // 앞면(-Z)이 플레이어가 보는 쪽을 향하게 세워 가슴 표면에 붙인다.
            var spots = new Vector3[characters.Characters.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var character = characters.Characters[i];
                bool female = System.Array.Find(character.look.Bodies, x => x.mesh == character.mesh).female;
                spots[i] = chest.InverseTransformPoint(player.TransformPoint(ChestSpot(character.body, female)));
            }
            root.SetPositionAndRotation(chest.TransformPoint(spots[0]), player.rotation * Quaternion.Euler(0f, 180f, 0f));
            root.localScale = Vector3.one * 0.75f;
            root.SetParent(chest, true);
            root.gameObject.SetActive(false);

            if (!player.TryGetComponent(out ChestBadge component)) component = player.gameObject.AddComponent<ChestBadge>();
            Wire(component, ("badge", root.gameObject), ("nameText", nameText), ("traineeLine", trainee.gameObject),
                ("rim", root.Find("Case").GetComponent<Renderer>()), ("traineeMetal", silver), ("staffMetal", gold));
            var so = new SerializedObject(component);
            var property = so.FindProperty("spots");
            property.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++) property.GetArrayElementAtIndex(i).vector3Value = spots[i];
            so.ApplyModifiedProperties();
        }

        // 왼쪽 가슴에서 명찰이 덮는 범위의 가장 튀어나온 곳에 붙여야 옷에 파묻히지 않는다(플레이어 기준, m).
        private static Vector3 ChestSpot(Mesh body, bool female)
        {
            // 여자 몸은 같은 높이에 달면 낮아 보여 쇄골 쪽으로 올린다.
            float Y = female ? 1.32f : 1.27f;
            const float X = -0.085f, HalfWidth = 0.035f, HalfHeight = 0.03f;
            float front = 0f;
            foreach (Vector3 v in body.vertices)
                if (Mathf.Abs(v.x - X) < HalfWidth + 0.02f && Mathf.Abs(v.y - Y) < HalfHeight + 0.02f)
                    front = Mathf.Max(front, v.z);
            return new Vector3(X, Y, front + 0.004f);
        }

        private static TMP_Text TagText(Transform parent, string name, string content, Vector2 at, Vector2 size, Color color, float z)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = SettlementUIBuilder.font;
            text.text = content;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.02f;
            text.fontSizeMax = 1f;
            var rect = text.rectTransform;
            rect.sizeDelta = size;
            rect.localPosition = new Vector3(at.x, at.y, z);
            return text;
        }

        [MenuItem("CinemaRush/정식 명찰 주기 시험 (플레이 중)")]
        private static void OfferStaffTag()
        {
            if (!EditorApplication.isPlaying) Debug.LogError("플레이 모드에서 실행하세요.");
            else Find<BossIntro>().OfferStaffTag();
        }

        // 도입부 단계를 목록 맨 앞에 둔다.
        private static void BuildSteps()
        {
            var steps = new List<Object>();
            foreach (var (id, milestone, text, highlight) in Steps)
            {
                var condition = Asset<IntroCondition>($"Assets/Data/Tutorial/Conditions/Intro_{milestone}.asset");
                var conditionSo = new SerializedObject(condition);
                conditionSo.FindProperty("milestone").enumValueIndex = (int)milestone;
                conditionSo.ApplyModifiedProperties();

                var step = Asset<TutorialStep>($"Assets/Data/Tutorial/Steps/Step_{id}.asset");
                var so = new SerializedObject(step);
                so.FindProperty("id").stringValue = id;
                so.FindProperty("instruction").stringValue = text;
                so.FindProperty("condition").objectReferenceValue = condition;
                var highlights = so.FindProperty("highlights");
                highlights.arraySize = highlight == null ? 0 : 1;
                if (highlight != null) highlights.GetArrayElementAtIndex(0).stringValue = highlight;
                so.ApplyModifiedProperties();
                steps.Add(step);
            }

            var sequence = AssetDatabase.LoadAssetAtPath<TutorialSequence>(SequencePath);
            foreach (var step in sequence.Steps)
                if (!(step.Condition is IntroCondition)) steps.Add(step);
            var sequenceSo = new SerializedObject(sequence);
            SetArray(sequenceSo, "steps", steps.ToArray());
            sequenceSo.ApplyModifiedProperties();
        }

        // ── 출근 기계 ────────────────────────────────────────────

        private static AttendanceMachine BuildMachine(Transform parent, PlayerCharacterSet characters,
            SerializedObject zoomSource, out AttendanceUI ui)
        {
            var old = parent.Find(MachineName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // 복도 서쪽 벽에 붙인다. 로컬 -Z가 화면이 보는 쪽(+X)이다.
            var root = new GameObject(MachineName);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(new Vector3(17.915f, 1.38f, -2.416f), Quaternion.Euler(0f, 270f, 0f));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.02f, -0.04f);
            box.size = new Vector3(0.6f, 0.52f, 0.08f);
            root.AddComponent<HighlightEffect>();

            var shell = Material("Attendance_Shell", "3d4a5a");
            var trim = Material("Attendance_Trim", "151a22");
            var light = Material("Attendance_Light", "5ee08a");
            Part(root.transform, "Body", shell, new Vector3(0f, -0.02f, -0.035f), new Vector3(0.6f, 0.52f, 0.07f));
            Part(root.transform, "Bezel", trim, new Vector3(0f, 0.01f, -0.072f), new Vector3(0.55f, 0.43f, 0.006f));
            Part(root.transform, "Lens", trim, new Vector3(0f, 0.27f, -0.05f), new Vector3(0.09f, 0.07f, 0.06f));
            Part(root.transform, "Lamp", light, new Vector3(0.23f, -0.245f, -0.072f), new Vector3(0.025f, 0.025f, 0.008f));
            Part(root.transform, "Slot", trim, new Vector3(-0.1f, -0.245f, -0.072f), new Vector3(0.22f, 0.018f, 0.008f));

            var canvas = new GameObject("Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.layer = LayerMask.NameToLayer("UI");
            canvas.transform.SetParent(root.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(1000f, 760f);
            rect.localScale = Vector3.one * 0.00052f;
            rect.localPosition = new Vector3(0f, 0.01f, -0.076f);

            var zoom = root.AddComponent<MonitorZoomView>();
            var zoomSo = new SerializedObject(zoom);
            foreach (string name in new[] { "viewCamera", "playerController", "playerInteractor", "hands", "hudCanvas", "inputActions", "exitHint" })
                Set(zoomSo, name, zoomSource.FindProperty(name).objectReferenceValue);
            Set(zoomSo, "screenCanvas", canvas.GetComponent<Canvas>());
            zoomSo.ApplyModifiedProperties();

            ui = BuildScreen(rect, characters, zoom);

            var machine = root.AddComponent<AttendanceMachine>();
            Wire(machine, ("zoomView", zoom), ("ui", ui), ("gameManager", Find<GameManager>()));
            var target = root.AddComponent<TutorialTarget>();
            var targetSo = new SerializedObject(target);
            targetSo.FindProperty("id").stringValue = "attendance";
            targetSo.ApplyModifiedProperties();
            return machine;
        }

        private static AttendanceUI BuildScreen(RectTransform canvas, PlayerCharacterSet characters, MonitorZoomView zoom)
        {
            Stretch(Box("Background", canvas, Hex("151a22")).rectTransform);
            var title = Label("Title", canvas, "출근 기록기", 58f, Hex("eef2f7"), TextAlignmentOptions.Center);
            Place(title.rectTransform, 0f, 310f, 940f, 90f);

            var frame = Box("Face", canvas, Hex("2c3642"));
            Place(frame.rectTransform, -245f, -50f, 440f, 540f);
            var portrait = Box("Portrait", frame.transform, Color.white);
            portrait.preserveAspect = true;
            Place(portrait.rectTransform, 0f, 0f, 430f, 430f);
            foreach (var (x, y) in new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) })
            {
                Place(Box("Corner", frame.transform, Hex("5ee08a")).rectTransform, x * 175f, y * 235f, 60f, 10f);
                Place(Box("Corner", frame.transform, Hex("5ee08a")).rectTransform, x * 200f, y * 210f, 10f, 60f);
            }

            var select = Group("Select", canvas);
            Button previous = null, next = null;
            string[] keys = { "1", "2", "3", "◀", "5", "▶", "7", "8", "9" };
            for (int i = 0; i < keys.Length; i++)
            {
                float x = 245f + (i % 3 - 1) * 140f;
                float y = 160f - i / 3 * 120f;
                if (keys[i] == "◀") previous = Key(select, "Previous", keys[i], x, y, 126f, 106f, "4a5a70", true);
                else if (keys[i] == "▶") next = Key(select, "Next", keys[i], x, y, 126f, 106f, "4a5a70", true);
                else Key(select, "Key" + keys[i], keys[i], x, y, 126f, 106f, "26303b", false);
            }
            var choose = Key(select, "Choose", "결정", 245f, -230f, 406f, 120f, "2f9e5b", true);

            var naming = Group("Name", canvas);
            var nameButton = Key(naming, "NameButton", string.Empty, 245f, 80f, 470f, 120f, "26303b", true);
            var nameText = nameButton.GetComponentInChildren<TMP_Text>();
            nameText.fontSize = 44f;
            nameText.richText = true;
            var hint = Label("Hint", naming, "이름을 누르면 바꿀 수 있어요 (1~8자)", 26f, Hex("8ea0ba"), TextAlignmentOptions.Center);
            Place(hint.rectTransform, 245f, -10f, 470f, 40f);

            var input = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            input.name = "NameInput";
            foreach (var t in input.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = canvas.gameObject.layer;
            input.transform.SetParent(naming, false);
            Place((RectTransform)input.transform, 245f, -100f, 420f, 90f);
            var field = input.GetComponent<TMP_InputField>();
            foreach (var text in input.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = SettlementUIBuilder.font;
                text.alignment = TextAlignmentOptions.Center;
            }
            field.pointSize = 44f;
            field.fontAsset = SettlementUIBuilder.font;
            ((TMP_Text)field.placeholder).text = "닉네임";
            var confirm = Key(naming, "Confirm", "확인", 245f, -230f, 406f, 120f, "2f9e5b", true);

            var idle = Group("Idle", canvas);
            var idleText = Label("Text", idle, "얼굴을 인식해 주세요", 50f, Hex("eef2f7"), TextAlignmentOptions.Center);
            Place(idleText.rectTransform, 245f, -40f, 470f, 220f);

            select.gameObject.SetActive(false);
            naming.gameObject.SetActive(false);

            var ui = canvas.gameObject.AddComponent<AttendanceUI>();
            Wire(ui, ("characters", characters), ("zoomView", zoom), ("portrait", portrait), ("title", title),
                ("selectPanel", select.gameObject), ("previousButton", previous), ("nextButton", next), ("chooseButton", choose),
                ("namePanel", naming.gameObject), ("nameButton", nameButton), ("nameText", nameText), ("nameInput", field),
                ("confirmButton", confirm), ("idlePanel", idle.gameObject), ("idleText", idleText));
            return ui;
        }

        private static RectTransform Group(string name, Transform parent)
        {
            var rect = Node(name, parent);
            Stretch(rect);
            return rect;
        }

        private static Button Key(Transform parent, string name, string caption, float x, float y, float width, float height,
            string color, bool usable)
        {
            var image = Box(name, parent, Hex(color));
            Place(image.rectTransform, x, y, width, height);
            var label = Label("Text", image.transform, caption, 48f, Hex(usable ? "eef2f7" : "5b6a7d"), TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            if (!usable) return null;
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static Material Material(string name, string color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", Hex(color));
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Part(Transform parent, string name, Material material, Vector3 position, Vector3 size)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // ── 점장, 대답, 명찰 화면 ─────────────────────────────────

        private static HintPopup BuildReplyPopup(Transform canvas)
        {
            var old = canvas.Find(ReplyName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/HintPopup.prefab");
            var popup = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
            popup.name = ReplyName;
            var rect = (RectTransform)popup.transform;
            At(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -170f, rect.sizeDelta.x, rect.sizeDelta.y);
            return popup.GetComponent<HintPopup>();
        }

        private static BossIntro BuildBoss(Transform tutorial, IntroSettings settings, ManagerNPC boss, AttendanceMachine machine,
            PlayerController player, SerializedObject zoomSource, HintPopup replyPopup)
        {
            var old = tutorial.Find(IntroName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(IntroName);
            root.transform.SetParent(tutorial, false);

            // 시작하는 플레이어의 정면, 문 안쪽.
            var spot = new GameObject("GreetSpot");
            spot.transform.SetParent(root.transform, false);
            Vector3 position = player.transform.position + player.transform.forward * 1.45f;
            spot.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-player.transform.forward));

            var intro = root.AddComponent<BossIntro>();
            Wire(intro, ("settings", settings), ("boss", boss), ("greetSpot", spot.transform), ("machine", machine),
                ("player", player), ("hands", zoomSource.FindProperty("hands").objectReferenceValue),
                ("inputActions", zoomSource.FindProperty("inputActions").objectReferenceValue), ("replyPopup", replyPopup));
            return intro;
        }

        // 예전의 평면 설명 화면은 지우고, [V]에서 3D 명찰을 눈앞에 드는 컴포넌트를 플레이어에 붙인다.
        private static void BuildInspect(Transform canvas, Component player, SerializedObject zoomSource)
        {
            var old = canvas.Find(CardName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var hands = (Component)zoomSource.FindProperty("hands").objectReferenceValue;
            if (!hands.TryGetComponent(out NameTagInspect inspect)) inspect = hands.gameObject.AddComponent<NameTagInspect>();
            Wire(inspect, ("hands", hands), ("inputActions", zoomSource.FindProperty("inputActions").objectReferenceValue),
                ("viewCamera", player.GetComponentInChildren<Camera>()));
        }
    }
}
