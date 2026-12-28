using System.Collections.Generic;
using System.IO;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Player;
using CinemaRush.Screening;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;
using static CinemaRush.EditorTools.SettlementUIArt;
using static CinemaRush.EditorTools.SettlementUIBuilder;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 청불 검표 화면(Age Check Canvas)과 신분증 사진 촬영대(AgeCheckBooth)를 만들고 EntryQueue에 연결한다.
    /// 다시 실행하면 지우고 새로 만들므로 씬에서 손본 배치는 사라진다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // 정적 값이 없다.
    public static class AgeCheckUIBuilder
    {
        private const string CanvasName = "Age Check Canvas";
        private const string BoothName = "AgeCheckBooth";
        private const string SpriteFolder = "Assets/Sprites/UI/AgeCheck";
        private const string SettingsPath = "Assets/Data/AgeCheckSettings.asset";
        private const string FontPath = "Assets/Imported/Fonts/NanumGothicBold SDF.asset";
        private const string RingPath = "Assets/Sprites/UI/Settlement/Stamp_Ring.png";
        private const float TableScale = 0.62f;
        private const int SortingOrder = 40;   // HUD 위, 정산(50)·설정(100) 아래
        private static readonly Vector3 BoothPosition = new(0f, -60f, 0f);

        [MenuItem("CinemaRush/청불 검표 화면 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("플레이 모드가 아닐 때 실행하세요.");
                return;
            }

            var uiRoot = GameObject.Find("UI");
            var queue = Find<EntryQueue>();
            var spawner = Find<CustomerSpawner>();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>(RingPath);
            if (uiRoot == null || queue == null || spawner == null || font == null || ring == null)
            {
                Debug.LogError("UI, EntryQueue, CustomerSpawner, 글꼴, 도장 그림을 찾지 못했습니다. Cinema_Main 씬에서 실행하세요.");
                return;
            }

            var settings = AssetDatabase.LoadAssetAtPath<AgeCheckSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<AgeCheckSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            var portrait = BuildBooth(spawner, out var photo);
            var minigame = BuildCanvas(uiRoot.transform, settings, portrait, photo, ring);

            var so = new SerializedObject(queue);
            Set(so, "ageSettings", settings);
            Set(so, "minigame", minigame);
            Set(so, "settlement", Find<SettlementManager>());
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(queue.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        // ── 촬영대 ───────────────────────────────────────────────

        private static AgeCheckPortrait BuildBooth(CustomerSpawner spawner, out RenderTexture photo)
        {
            var old = GameObject.Find(BoothName);
            if (old != null) Object.DestroyImmediate(old);
            var booth = new GameObject(BoothName);
            booth.transform.position = BoothPosition;

            Directory.CreateDirectory(SpriteFolder);
            string photoPath = $"{SpriteFolder}/IdPhoto.renderTexture";
            photo = AssetDatabase.LoadAssetAtPath<RenderTexture>(photoPath);
            if (photo == null)
            {
                photo = new RenderTexture(340, 420, 24) { antiAliasing = 4 };
                AssetDatabase.CreateAsset(photo, photoPath);
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(booth.transform, false);
            camera.enabled = false;
            camera.targetTexture = photo;
            camera.fieldOfView = 24f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("b5d4f4");

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(booth.transform, false);
            light.transform.localPosition = new Vector3(0.6f, 2.2f, 1.4f);
            light.type = LightType.Point;
            light.range = 5f;
            light.intensity = 2.5f;

            var prefabs = new SerializedObject(spawner).FindProperty("theaterPrefabs");
            var models = new List<Object>();
            var heads = new List<Object>();
            for (int i = 0; i < prefabs.arraySize; i++)
            {
                var customer = (Customer)prefabs.GetArrayElementAtIndex(i).objectReferenceValue;
                var appearance = new SerializedObject(customer.GetComponent<CustomerAppearance>());
                var look = appearance.FindProperty("look").objectReferenceValue;
                var visual = (Transform)appearance.FindProperty("visual").objectReferenceValue;
                var head = (Transform)appearance.FindProperty("head").objectReferenceValue;

                var holder = new GameObject($"Model_{look.name}");
                holder.transform.SetParent(booth.transform, false);
                var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(visual.gameObject);
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(source, holder.transform);
                copy.name = "Visual";
                // 손님 프리팹에서 바꾼 머티리얼을 그대로 쓴다.
                var materials = new Dictionary<string, Material[]>();
                foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    materials[renderer.name] = renderer.sharedMaterials;
                foreach (var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (materials.TryGetValue(renderer.name, out var shared)) renderer.sharedMaterials = shared;
                    renderer.gameObject.SetActive(false);
                }

                var copyHead = copy.transform.Find(AnimationUtility.CalculateTransformPath(head, visual));
                var model = holder.AddComponent<CustomerAppearance>();
                var modelSo = new SerializedObject(model);
                Set(modelSo, "look", look);
                Set(modelSo, "visual", copy.transform);
                Set(modelSo, "head", copyHead);
                modelSo.ApplyModifiedPropertiesWithoutUndo();
                models.Add(model);
                heads.Add(copyHead);
            }

            var portrait = booth.AddComponent<AgeCheckPortrait>();
            var so = new SerializedObject(portrait);
            Set(so, "shotCamera", camera);
            SetArray(so, "models", models.ToArray());
            SetArray(so, "heads", heads.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            return portrait;
        }

        // ── 화면 ─────────────────────────────────────────────────

        private static AgeCheckMinigame BuildCanvas(Transform uiRoot, AgeCheckSettings settings, AgeCheckPortrait portrait,
            RenderTexture photo, Sprite ring)
        {
            var old = uiRoot.Find(CanvasName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var ink = Hex("2b2a27");
            var faded = Hex("6b665c");
            var red = Hex("a32d2d");
            var center = new Vector2(0.5f, 0.5f);

            var canvasRect = Node(CanvasName, uiRoot);
            var root = canvasRect.gameObject;
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var panel = Box("Panel", canvasRect, new Color(0f, 0f, 0f, 0.15f));
            panel.raycastTarget = true;
            Stretch(panel.rectTransform);

            Image Art(string name, Transform parent, LowPolyModel model, float width, float height, Color front)
            {
                var png = Shoot(model, new Rect(0f, 0f, width, height), front);
                var image = Box(name, parent, Color.white, Save($"{SpriteFolder}/{name}.png", png));
                image.rectTransform.sizeDelta = new Vector2(width, height);
                return image;
            }
            TMP_Text Text(string name, Transform parent, string content, float size, Color color, float x, float y,
                float width, float height, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
            {
                var label = Label(name, parent, content, size, color, alignment);
                At(label.rectTransform, center, center, x, y, width, height);
                return label;
            }

            // 책상은 화면 아래 절반에 두고, 위에는 신분증과 견줄 손님의 얼굴이 보이게 비운다.
            var table = At(Node("Table", panel.transform), new Vector2(0.5f, 0f), center, 0f, 324f, 1200f, 640f);
            table.localScale = Vector3.one * TableScale;

            var desk = Art("Desk", table, DeskModel(1200f, 860f), 1200f, 860f, Hex("5a3a2a"));
            // 도장과 그 이름까지 판 안에 들어오는 크기.
            Place(desk.rectTransform, 0f, -76f, 1200f, 860f);
            var rule = Text("Rule", table, "올해 2027년 · 만 19세 이상 (2008년생까지 입장)", 34f, Hex("faeeda"), 0f, 290f, 900f, 50f,
                TextAlignmentOptions.Center);

            // 감열지로 뽑은 영화 입장권.
            var ticket = Art("Ticket", table, TicketModel(360f, 500f), 360f, 500f, Hex("efedea"));
            Place(ticket.rectTransform, -230f, -20f, 360f, 500f);
            ticket.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3f);
            const string dash = "- - - - - - - - - - - - - - - - - - - - - - - - - -";
            TMP_Text Printed(string name, string content, float size, float y, float height,
                TextAlignmentOptions alignment = TextAlignmentOptions.Left) =>
                Text(name, ticket.transform, content, size, ink, -3f, y, 310f, height, alignment);
            Printed("Header", "영화입장권", 40f, 205f, 52f, TextAlignmentOptions.Center);
            var issued = Printed("Issued", "1일차 18:30 (BOX_1)", 19f, 162f, 28f);
            Printed("Single", "[개별발권]", 19f, 162f, 28f, TextAlignmentOptions.Right);
            Printed("Dash0", dash, 16f, 138f, 20f, TextAlignmentOptions.Center);
            var rating = Printed("Rating", "2D, 청소년 관람불가", 21f, 112f, 30f);
            rating.color = red;
            var movie = Printed("Movie", "영화 제목", 42f, 70f, 56f);
            movie.enableAutoSizing = true;
            movie.fontSizeMin = 26f;
            movie.fontSizeMax = 42f;
            var english = Printed("English", "Movie Title", 18f, 32f, 24f);
            // 상영 시각은 검은 띠에 흰 글씨로 반전해 찍힌다.
            var strip = Box("TimeStrip", ticket.transform, ink);
            At(strip.rectTransform, center, center, -3f, -1f, 310f, 36f);
            var time = Printed("Time", "19:00 ~ 20:30", 28f, -1f, 36f, TextAlignmentOptions.Center);
            time.color = Hex("efedea");
            var seatLine = Printed("Seat", "1관  A열1번", 30f, -38f, 40f);
            Printed("Dash1", dash, 16f, -66f, 20f, TextAlignmentOptions.Center);
            Printed("People", "총인원 1명 (일반1명)", 24f, -92f, 32f);
            Printed("Notice", "CinemaRush  입장 지연 시 관람이 제한됩니다", 15f, -126f, 24f, TextAlignmentOptions.Center);
            var serial = Printed("Serial", "2027-0001-5219", 19f, -228f, 24f, TextAlignmentOptions.Center);
            serial.characterSpacing = 12f;

            var card = Art("IdCard", table, PaperModel(580f, 370f, 26, 3), 580f, 370f, Hex("dcebf7"));
            Place(card.rectTransform, 220f, -30f, 580f, 370f);
            // 신분증은 카드 크기라 입장권보다 작게 보인다. 안의 사진·글씨도 함께 줄인다.
            card.rectTransform.localScale = Vector3.one * 0.68f;
            card.rectTransform.localEulerAngles = new Vector3(0f, 0f, -2f);
            var idInk = Hex("042c53");
            Text("Header", card.transform, "주민등록증", 34f, idInk, 0f, 140f, 500f, 46f);
            var picture = Node("Photo", card.transform).gameObject.AddComponent<RawImage>();
            picture.texture = photo;
            picture.raycastTarget = false;
            At(picture.rectTransform, center, center, -140f, -35f, 210f, 260f);
            var personName = Text("Name", card.transform, "이름", 40f, idInk, 105f, 50f, 250f, 54f);
            var birth = Text("Birth", card.transform, "2000년생", 58f, idInk, 105f, -20f, 260f, 76f);
            var hologram = Art("Hologram", card.transform, HologramModel(), 96f, 96f, Hex("9fe1cb"));
            At(hologram.rectTransform, center, center, 205f, -115f, 96f, 96f);

            var mark = At(Node("StampMark", card.transform), center, center, 60f, -20f, 230f, 230f);
            mark.localEulerAngles = new Vector3(0f, 0f, 14f);
            var markRing = Box("Ring", mark, Hex("2f7d4f"), ring);
            Stretch(markRing.rectTransform);
            var markText = Label("Text", mark, "입장", 66f, Hex("2f7d4f"), TextAlignmentOptions.Center);
            Stretch(markText.rectTransform);

            Button Stamp(string name, string label, string ink_, float x)
            {
                // 손잡이의 나무색이 남아야 해서 밝기 맞춤 없이 아이콘처럼 찍는다.
                var sprite = Save($"{SpriteFolder}/{name}.png", ItemIconBaker.Render(StampModel(Hex(ink_))));
                var image = Box(name, table, Color.white, sprite);
                image.preserveAspect = true;
                Place(image.rectTransform, x, -300f, 180f, 200f);
                image.raycastTarget = true;
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                var colors = button.colors;
                colors.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
                colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
                colors.selectedColor = colors.disabledColor = Color.white;
                button.colors = colors;
                var navigation = button.navigation;
                navigation.mode = Navigation.Mode.None;
                button.navigation = navigation;
                Text("Label", image.transform, label, 32f, Color.white, 0f, -112f, 180f, 44f, TextAlignmentOptions.Center);
                return button;
            }
            var pass = Stamp("PassStamp", "입장", "2f7d4f", 90f);
            var refuse = Stamp("RefuseStamp", "거절", "a32d2d", 350f);

            var minigame = root.AddComponent<AgeCheckMinigame>();
            var so = new SerializedObject(minigame);
            Set(so, "settings", settings);
            Set(so, "portrait", portrait);
            Set(so, "playerController", Find<PlayerController>());
            Set(so, "playerInteractor", Find<PlayerInteractor>());
            Set(so, "panel", panel.gameObject);
            SetArray(so, "papers", new Object[] { ticket.rectTransform, card.rectTransform });
            Set(so, "stampMark", mark);
            Set(so, "stampRing", markRing);
            Set(so, "stampText", markText);
            Set(so, "gameManager", Find<GameManager>());
            Set(so, "timeManager", Find<TimeManager>());
            Set(so, "screenings", Find<ScreeningManager>());
            Set(so, "issuedText", issued);
            Set(so, "movieText", movie);
            Set(so, "englishTitleText", english);
            Set(so, "timeText", time);
            Set(so, "seatText", seatLine);
            Set(so, "serialText", serial);
            Set(so, "nameText", personName);
            Set(so, "birthText", birth);
            Set(so, "hologram", hologram.gameObject);
            Set(so, "ruleText", rule);
            Set(so, "passButton", pass);
            Set(so, "refuseButton", refuse);
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return minigame;
        }

        // ── 모델 ─────────────────────────────────────────────────

        // 나무판 여러 장을 가로로 이은 카운터 상판.
        private static LowPolyModel DeskModel(float width, float height)
        {
            var model = new LowPolyModel();
            var random = new Random(4);
            const int planks = 7;
            const float depth = 14f;
            float step = (height - depth) / planks;
            for (int i = 0; i < planks; i++)
            {
                float bottom = depth + i * step;
                float shade = 0.8f + Wobble(random, 0.05f);
                var color = new Color(shade, shade, shade);
                Vector3 a = new(Wobble(random, 4f) + 6f, bottom + 2f, 0f), b = new(width * 0.5f, bottom + 2f, Wobble(random, 8f));
                Vector3 c = new(width - depth + Wobble(random, 4f), bottom + 2f, 0f), d = new(c.x, bottom + step - 2f, 0f);
                Vector3 e = new(b.x + Wobble(random, 90f), bottom + step - 2f, b.z), f = new(a.x, d.y, 0f);
                Facets(model, color, random, a, b, e, f);
                Facets(model, color, random, b, c, d, e);
                Sides(model, new Color(0.45f, 0.45f, 0.45f), new[] { a, b, c, d, e, f }, new Vector3(depth, -depth, depth));
            }
            return model;
        }

        // 모서리를 깎은 종이·카드. 살짝 접힌 면과 두께.
        private static LowPolyModel PaperModel(float width, float height, int corner, int seed)
        {
            var model = new LowPolyModel();
            var random = new Random(seed);
            var paper = new Color(0.8f, 0.8f, 0.8f);
            const float depth = 8f;
            float right = width - depth, bottom = depth;
            var outline = new[]
            {
                new Vector3(corner, bottom, 0f), new Vector3(right - corner, bottom, 0f), new Vector3(right, bottom + corner, 0f),
                new Vector3(right, height - corner, 0f), new Vector3(right - corner, height, 0f), new Vector3(corner, height, 0f),
                new Vector3(0f, height - corner, 0f), new Vector3(0f, bottom + corner, 0f),
            };
            var middle = new Vector3(width * 0.5f + Wobble(random, 40f), height * 0.5f + Wobble(random, 30f), -9f);
            for (int i = 0; i < outline.Length; i++) Front(model, paper, outline[i], outline[(i + 1) % outline.Length], middle);
            Sides(model, new Color(0.56f, 0.56f, 0.56f), outline, new Vector3(depth, -depth, depth));
            return model;
        }

        // 구김이 있는 긴 종이와 아래쪽 바코드. 윗변과 아랫변은 손으로 뜯은 듯 살짝 어긋난다.
        private static LowPolyModel TicketModel(float width, float height)
        {
            var model = new LowPolyModel();
            var random = new Random(9);
            var paper = new Color(0.8f, 0.8f, 0.8f);
            const float depth = 6f;
            float right = width - depth, bottom = depth;
            const int teeth = 9;
            var outline = new List<Vector3>();
            for (int i = 0; i <= teeth; i++)
                outline.Add(new Vector3(right * i / teeth, bottom + (i % 2) * 3f, 0f));
            for (int i = teeth; i >= 0; i--)
                outline.Add(new Vector3(right * i / teeth, height - (i % 2) * 3f, 0f));
            var middle = new Vector3(width * 0.62f, height * 0.42f, -9f);
            for (int i = 0; i < outline.Count; i++) Front(model, paper, outline[i], outline[(i + 1) % outline.Count], middle);
            Sides(model, new Color(0.56f, 0.56f, 0.56f), outline, new Vector3(depth, -depth, depth));

            var black = new Color(0.08f, 0.08f, 0.08f);
            for (float x = 32f; x < width - 40f;)
            {
                float bar = 2f * (1 + random.Next(3));
                model.Quad(new Vector3(x, 40f, -14f), new Vector3(x + bar, 40f, -14f), new Vector3(x + bar, 106f, -14f),
                    new Vector3(x, 106f, -14f), black, Vector3.back);
                x += bar + 2f * (1 + random.Next(2));
            }
            return model;
        }

        // 각진 메달 모양의 홀로그램.
        private static LowPolyModel HologramModel()
        {
            var model = new LowPolyModel();
            var color = new Color(0.62f, 0.88f, 0.8f);
            var middle = new Vector3(48f, 48f, -22f);
            var points = new Vector3[16];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / points.Length;
                float radius = i % 2 == 0 ? 44f : 30f;
                points[i] = new Vector3(48f + Mathf.Cos(angle) * radius, 48f + Mathf.Sin(angle) * radius, 0f);
            }
            for (int i = 0; i < points.Length; i++) Front(model, color, points[i], points[(i + 1) % points.Length], middle);
            Sides(model, new Color(0.4f, 0.62f, 0.56f), points, new Vector3(4f, -4f, 4f));
            return model;
        }

        // 나무 손잡이 도장.
        private static LowPolyModel StampModel(Color ink)
        {
            var model = new LowPolyModel();
            Matrix4x4 matrix = Matrix4x4.Rotate(Quaternion.Euler(-24f, 0f, 0f));
            void Turn(Color color, params Vector2[] profile) =>
                model.Lathe(profile, 9, (_, _) => color, matrix, Vector3.one / 90f, 0f);
            Color wood = new Color32(0x9c, 0x62, 0x34, 0xff);
            Turn(ink, new(0f, 0f), new(72f, 0f), new(72f, 36f), new(0f, 36f));
            Turn(wood, new(0f, 34f), new(62f, 36f), new(56f, 54f), new(22f, 64f), new(20f, 100f), new(40f, 122f),
                new(42f, 144f), new(28f, 162f), new(0f, 166f));
            return model;
        }
    }
}
