using System;
using System.Collections.Generic;
using System.Linq;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 타이틀 장면(매표소, #34)을 만든다. 설정 창과 출근 카드는 게임 장면의 것을 복사한다.
    /// 다시 실행하면 장면을 새로 만든다. 게임 장면은 저장하지 않는다.
    /// </summary>
    public static class TitleSceneBuilder
    {
        private const string TitlePath = "Assets/Scenes/Title.unity";
        private const string GamePath = "Assets/Scenes/Cinema_Main.unity";
        private const string Folder = "Assets/Sprites/UI/Title";
        private const string Settlement = "Assets/Sprites/UI/Settlement/";

        private static readonly Color Night = new Color32(0x1d, 0x1a, 0x2e, 0xff);
        private static readonly Color Booth = new Color32(0x33, 0x44, 0x5c, 0xff);
        private static readonly Color Cream = new Color32(0xf4, 0xe7, 0xc5, 0xff);
        private static readonly Color Red = new Color32(0xa8, 0x32, 0x3a, 0xff);
        private static readonly Color Wood = new Color32(0x8a, 0x5a, 0x3b, 0xff);
        private static readonly Color Ink = new Color32(0x3a, 0x24, 0x18, 0xff);
        private static readonly Color Faint = new Color32(0x7a, 0x5a, 0x3a, 0xff);
        private static readonly Color Green = new Color32(0x2f, 0x5d, 0x50, 0xff);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private const float TicketWidth = 290f, TicketHeight = 300f, StubHeight = 84f;
        private const float SignWidth = 1040f, SignHeight = 290f;
        private const float CounterWidth = 1680f, CounterHeight = 230f;

        private static TMP_Text textSource;
        private static GameObject buttonSource;

        [MenuItem("CinemaRush/Build Title Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

            Scene game = SceneManager.GetSceneByPath(GamePath);
            bool opened = !game.isLoaded;
            if (opened) game = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Additive);
            Scene old = SceneManager.GetSceneByPath(TitlePath);
            if (old.isLoaded) throw new InvalidOperationException("Title 장면을 닫고 실행하세요.");

            var source = game.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SettingsMenuUI>(true)).First();
            var events = game.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).First();

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Sprites/UI", "Title");
            var ticket = SettlementUIArt.Save(Folder + "/Ticket.png",
                SettlementUIArt.Shoot(TicketModel(), new Rect(0f, 0f, TicketWidth, TicketHeight), Cream));
            var sign = SettlementUIArt.Save(Folder + "/Sign.png",
                SettlementUIArt.Shoot(SignModel(), new Rect(0f, 0f, SignWidth, SignHeight), Cream));
            var counter = SettlementUIArt.Save(Folder + "/Counter.png",
                SettlementUIArt.Shoot(CounterModel(), new Rect(0f, 0f, CounterWidth, CounterHeight), Wood));
            var bulb = SettlementUIArt.Save(Folder + "/Bulb.png", ItemIconBaker.Render(BulbModel()));

            Scene previous = SceneManager.GetActiveScene();
            Scene title = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(title);
                Fill(source, events, ticket, sign, counter, bulb);
                EditorSceneManager.SaveScene(title, TitlePath);
            }
            finally
            {
                SceneManager.SetActiveScene(previous == title || !previous.IsValid() ? game : previous);
                EditorSceneManager.CloseScene(title, true);
                if (opened) EditorSceneManager.CloseScene(game, true);
            }

            var scenes = EditorBuildSettings.scenes.Where(scene => scene.path != TitlePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(TitlePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static void Fill(SettingsMenuUI source, EventSystem events, Sprite ticket, Sprite sign, Sprite counter,
            Sprite bulb)
        {
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }
                .GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Night;
            camera.cullingMask = 0;
            Object.Instantiate(events.gameObject).name = events.name;

            // 설정 창은 게임 장면의 캔버스를 복사하고 게임에서만 쓰는 것을 뺀다.
            var sourceCanvas = source.GetComponentInParent<Canvas>(true);
            var settingsCanvas = Object.Instantiate(sourceCanvas.gameObject);
            settingsCanvas.name = sourceCanvas.name;
            settingsCanvas.SetActive(true);
            var menu = settingsCanvas.GetComponentInChildren<SettingsMenuUI>(true);
            var panel = menu.transform.Find("Panel");
            var window = panel.Find("Window");
            textSource = window.Find("TopBar/Title").GetComponent<TMP_Text>();
            buttonSource = window.Find("ResetButton").gameObject;

            var canvas = Canvas("Title Canvas", 0);
            var root = (RectTransform)canvas.transform;
            var back = Stretch(Rect(root, "Back", Vector2.zero, Vector2.zero));
            Image(back, null, Night, false);
            var stage = Rect(root, "Stage", Vector2.zero, new Vector2(1920f, 1080f));

            Image(Rect(stage, "Booth", new Vector2(0f, -130f), new Vector2(1560f, 540f)), null, Booth, false);
            Image(Rect(stage, "Sign", new Vector2(0f, 340f), new Vector2(SignWidth, SignHeight)), sign, Color.white, false);
            Label(stage, "Title", new Vector2(-4f, 344f), new Vector2(880f, 170f), "CinemaRush", 130f, Red);
            Lights(stage, new Vector2(0f, 340f), bulb);

            var tickets = Rect(stage, "Tickets", new Vector2(0f, -150f), new Vector2(1500f, TicketHeight));
            var row = tickets.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 50f;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var resume = Ticket(tickets, "Continue", ticket, "이어하기", "1일차", 0.15f, out TMP_Text info);
            var fresh = Ticket(tickets, "NewGame", ticket, "새로 시작", "ADMIT ONE", 0.23f, out _);
            var settings = Ticket(tickets, "Settings", ticket, "설정", "ADMIT ONE", 0.31f, out _);
            var quit = Ticket(tickets, "Quit", ticket, "종료", "EXIT", 0.39f, out _);

            // 티켓 아랫부분은 창구 선반 뒤로 들어간다.
            Image(Rect(stage, "Counter", new Vector2(0f, -425f), new Vector2(CounterWidth, CounterHeight)),
                counter, Color.white, false);

            var rack = Rack(root, source, out TMP_Text rackTitle, out Button rackClose, out SaveCardUI[] cards,
                out var characters);
            var notice = Notice(root, out Button confirm);

            // 게임 전용 항목을 뺀다.
            var so = new SerializedObject(menu);
            foreach (string field in new[] { "gameManager", "saveSystem", "restartButton", "restartText", "slotsButton",
                "slotsScreen", "quitNotice", "quitConfirmButton", "quitCancelButton", "playerController", "playerInteractor" })
                so.FindProperty(field).objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var extra in new[] { window.Find("RestartButton"), window.Find("SlotsButton"),
                panel.Find("SaveSlots"), panel.Find("QuitNotice") })
                if (extra != null) Object.DestroyImmediate(extra.gameObject);

            var ui = canvas.gameObject.AddComponent<TitleUI>();
            var target = new SerializedObject(ui);
            Set(target, "settingsMenu", menu);
            Set(target, "continueButton", resume);
            Set(target, "continueInfo", info);
            Set(target, "newGameButton", fresh);
            Set(target, "settingsButton", settings);
            Set(target, "quitButton", quit);
            Set(target, "rack", rack);
            Set(target, "rackTitle", rackTitle);
            Set(target, "rackCloseButton", rackClose);
            Set(target, "characters", characters);
            Set(target, "notice", notice);
            Set(target, "noticeButton", confirm);
            var list = target.FindProperty("cards");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            target.ApplyModifiedPropertiesWithoutUndo();

            // 레이아웃이 자리를 잡은 값이 장면에 남게 한다.
            UnityEngine.Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(tickets);
            rack.SetActive(false);
            notice.SetActive(false);
        }

        private static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            { layer = LayerMask.NameToLayer("UI") };
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas;
        }

        private static Button Ticket(Transform parent, string name, Sprite sprite, string text, string stub, float delay,
            out TMP_Text stubText)
        {
            var size = new Vector2(TicketWidth, TicketHeight);
            var root = Rect(parent, name, Vector2.zero, size);
            var hit = Image(root, null, Color.clear, true);
            var body = Rect(root, "Body", Vector2.zero, size);
            var image = Image(body, sprite, Color.white, false);
            Label(body, "Text", new Vector2(-3f, 40f), new Vector2(260f, 70f), text, 52f, Ink);
            stubText = Label(body, "Stub", new Vector2(-3f, -TicketHeight * 0.5f + StubHeight + 34f),
                new Vector2(250f, 36f), stub, 26f, Faint);

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            hit.raycastTarget = true;
            var ticket = root.gameObject.AddComponent<TitleTicketUI>();
            var so = new SerializedObject(ticket);
            Set(so, "body", body);
            so.FindProperty("delay").floatValue = delay;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        private static void Lights(Transform stage, Vector2 center, Sprite sprite)
        {
            const int across = 13, down = 2;
            const float width = SignWidth - 50f, height = SignHeight - 50f;
            var positions = new List<Vector2>();
            for (int i = 0; i < across; i++) positions.Add(new Vector2(-width / 2f + width * i / across, height / 2f));
            for (int i = 0; i < down + 1; i++) positions.Add(new Vector2(width / 2f, height / 2f - height * i / (down + 1)));
            for (int i = 0; i < across; i++) positions.Add(new Vector2(width / 2f - width * i / across, -height / 2f));
            for (int i = 0; i < down + 1; i++) positions.Add(new Vector2(-width / 2f, -height / 2f + height * i / (down + 1)));

            var root = Rect(stage, "Lights", center + new Vector2(-4f, 4f), new Vector2(SignWidth, SignHeight));
            var images = positions.Select((position, i) =>
                Image(Rect(root, $"Bulb{i}", position, new Vector2(34f, 34f)), sprite, Color.white, false)).ToArray();
            var lights = root.gameObject.AddComponent<MarqueeLightsUI>();
            var so = new SerializedObject(lights);
            var list = so.FindProperty("bulbs");
            list.arraySize = images.Length;
            for (int i = 0; i < images.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 게임 장면의 저장 슬롯 화면에서 카드와 글씨를 복사한다.
        private static GameObject Rack(RectTransform parent, SettingsMenuUI source, out TMP_Text title, out Button close,
            out SaveCardUI[] cards, out Object characters)
        {
            var slots = source.GetComponentInChildren<SaveSlotsUI>(true);
            var so = new SerializedObject(slots);
            characters = so.FindProperty("characters").objectReferenceValue;

            var copy = Object.Instantiate(slots.gameObject, parent, false);
            copy.name = "Rack";
            copy.SetActive(true);
            Object.DestroyImmediate(copy.GetComponent<SaveSlotsUI>());
            Object.DestroyImmediate(copy.transform.Find("CannotSaveHint").gameObject);
            title = copy.transform.Find("Title").GetComponent<TMP_Text>();
            close = copy.transform.Find("CloseButton").GetComponent<Button>();
            cards = copy.GetComponentsInChildren<SaveCardUI>(true);
            foreach (var card in cards)
            {
                card.SaveButton.GetComponentInChildren<TMP_Text>(true).text = "시작";
                // 타이틀에서는 둘 중 하나만 보이므로 카드 가운데에 겹쳐 둔다.
                foreach (var button in new[] { card.SaveButton, card.LoadButton })
                {
                    var rect = (RectTransform)button.transform;
                    rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y);
                }
            }
            return copy;
        }

        private static GameObject Notice(RectTransform parent, out Button confirm)
        {
            var memo = AssetDatabase.LoadAssetAtPath<Sprite>(Settlement + "Memo_0.png");
            var pin = AssetDatabase.LoadAssetAtPath<Sprite>(Settlement + "Pushpin.png");
            var root = Stretch(Rect(parent, "Notice", Vector2.zero, Vector2.zero));
            Image(root, null, new Color(0.05f, 0.04f, 0.09f, 0.82f), true);
            var paper = Rect(root, "Paper", Vector2.zero, new Vector2(820f, 630f));
            Image(paper, memo, new Color32(0xfb, 0xe9, 0xa6, 0xff), false);
            Image(Rect(paper, "Pin", new Vector2(0f, 300f), new Vector2(90f, 90f)), pin, Color.white, false);
            Label(paper, "Title", new Vector2(0f, 180f), new Vector2(700f, 70f), "저장 안내", 52f, Ink);
            Label(paper, "Auto", new Vector2(0f, 112f), new Vector2(740f, 40f), "자동 저장: 영업 시작할 때, 정산할 때", 30f, Ink);
            Label(paper, "Manual", new Vector2(0f, 72f), new Vector2(740f, 40f), "직접 저장: 마감 화면에서만 가능", 30f, Ink);
            Label(paper, "Lost", new Vector2(0f, 14f), new Vector2(740f, 40f), "영업 중에 끄면 그날 장사는 사라집니다.", 30f, Ink);
            Label(paper, "Resume", new Vector2(0f, -26f), new Vector2(740f, 40f), "불러오면 영업 준비부터 시작합니다.", 30f, Ink);
            Label(paper, "Keep", new Vector2(0f, -66f), new Vector2(740f, 40f), "산 재고와 시간표는 그대로 남습니다.", 30f, Ink);
            Label(paper, "Again", new Vector2(0f, -106f), new Vector2(740f, 40f), "출근과 기계 전원 켜기는 다시 해야 합니다.", 30f, Ink);

            var rect = (RectTransform)Object.Instantiate(buttonSource, paper, false).transform;
            rect.name = "ConfirmButton";
            rect.anchorMin = rect.anchorMax = rect.pivot = Middle;
            rect.anchoredPosition = new Vector2(0f, -185f);
            rect.sizeDelta = new Vector2(260f, 76f);
            rect.GetComponent<Image>().color = Green;
            var label = rect.GetComponentInChildren<TMP_Text>();
            label.text = "확인";
            label.color = Color.white;
            confirm = rect.GetComponent<Button>();
            return root.gameObject;
        }

        // ── 모델 ─────────────────────────────────────────────────

        // 양옆이 파인 두꺼운 표. 아래쪽에 절취선이 있다.
        private static LowPolyModel TicketModel()
        {
            var model = new LowPolyModel();
            var paper = new Color(0.8f, 0.8f, 0.8f);
            const float right = TicketWidth - 7f, bottom = 7f, notch = 18f;
            float cut = bottom + StubHeight;

            var outline = new List<Vector3> { new(0f, bottom, 0f), new(right, bottom, 0f) };
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.Lerp(-90f, -270f, i / 6f) * Mathf.Deg2Rad;
                outline.Add(new Vector3(right + notch * Mathf.Cos(a), cut + notch * Mathf.Sin(a), 0f));
            }
            outline.Add(new Vector3(right, TicketHeight, 0f));
            outline.Add(new Vector3(0f, TicketHeight, 0f));
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.Lerp(90f, -90f, i / 6f) * Mathf.Deg2Rad;
                outline.Add(new Vector3(notch * Mathf.Cos(a), cut + notch * Mathf.Sin(a), 0f));
            }

            var hub = new Vector3(right * 0.46f, TicketHeight * 0.55f, -5f);
            for (int i = 0; i < outline.Count; i++)
                SettlementUIArt.Front(model, paper, hub, outline[i], outline[(i + 1) % outline.Count]);
            SettlementUIArt.Sides(model, new Color(0.55f, 0.55f, 0.55f), outline, new Vector3(7f, -7f, 7f));
            var dash = new Color(0.45f, 0.4f, 0.32f);
            for (float x = notch + 10f; x < right - notch - 16f; x += 24f)
                SettlementUIArt.Box(model, dash, new Vector3(x + 7f, cut, -9f), new Vector3(7f, 2f, 1f));
            return model;
        }

        // 빨간 테를 두른 간판.
        private static LowPolyModel SignModel()
        {
            var model = new LowPolyModel();
            var random = new Random(9);
            var red = new Color(0.55f, 0.13f, 0.16f);
            var cream = new Color(0.8f, 0.75f, 0.62f);
            Slab(model, random, red, 0f, 8f, SignWidth - 8f, SignHeight - 8f, 0f, 10f);
            Slab(model, random, cream, 52f, 56f, SignWidth - 112f, SignHeight - 104f, -14f, 4f);
            return model;
        }

        // 나무 선반과 그 아래 판.
        private static LowPolyModel CounterModel()
        {
            var model = new LowPolyModel();
            var random = new Random(13);
            var top = new Color(0.55f, 0.36f, 0.23f);
            var front = new Color(0.37f, 0.24f, 0.16f);
            Slab(model, random, front, 40f, 0f, CounterWidth - 88f, CounterHeight - 50f, 10f, 3f);
            Slab(model, random, top, 0f, CounterHeight - 60f, CounterWidth - 8f, 60f, -10f, 3f);
            return model;
        }

        // (x, y)에서 시작하는 두꺼운 판. 정면을 몇 면으로 나눠 살짝 울퉁불퉁하게 한다.
        private static void Slab(LowPolyModel model, Random random, Color color, float x, float y, float width,
            float height, float depth, float wobble)
        {
            const int columns = 6;
            var grid = new Vector3[columns + 1, 3];
            for (int i = 0; i <= columns; i++)
                for (int j = 0; j < 3; j++)
                {
                    bool edge = i == 0 || i == columns || j != 1;
                    grid[i, j] = new Vector3(x + width * i / columns + (edge ? 0f : SettlementUIArt.Wobble(random, 30f)),
                        y + height * j / 2f, depth + (edge ? 0f : SettlementUIArt.Wobble(random, wobble)));
                }
            for (int i = 0; i < columns; i++)
                for (int j = 0; j < 2; j++)
                    SettlementUIArt.Facets(model, color, random, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);
            var outline = new List<Vector3> { new(x, y, depth), new(x + width, y, depth),
                new(x + width, y + height, depth), new(x, y + height, depth) };
            SettlementUIArt.Sides(model, color * 0.65f + new Color(0f, 0f, 0f, 0.35f), outline, new Vector3(8f, -8f, 8f));
        }

        // 각진 전구. 색은 Image에서 곱한다.
        private static LowPolyModel BulbModel()
        {
            var model = new LowPolyModel();
            var profile = new List<Vector2>();
            for (int i = 0; i <= 5; i++) profile.Add(new Vector2(Mathf.Sin(Mathf.PI * i / 5f), -Mathf.Cos(Mathf.PI * i / 5f)));
            var white = new Color(0.95f, 0.95f, 0.95f);
            model.Lathe(profile, 9, (_, _) => white, Matrix4x4.Rotate(Quaternion.Euler(70f, 0f, 0f)), Vector3.one, 0.02f);
            return model;
        }

        // ── UI 조각 ───────────────────────────────────────────────

        private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Image(RectTransform rect, Sprite sprite, Color color, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, Vector2 position, Vector2 size, string text,
            float fontSize, Color color)
        {
            var label = Object.Instantiate(textSource.gameObject, parent, false).GetComponent<TMP_Text>();
            label.name = name;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Middle;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            label.text = text;
            label.fontSize = fontSize;
            label.enableAutoSizing = false;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static void Set(SerializedObject target, string field, Object value)
        {
            if (value == null) throw new InvalidOperationException("연결할 것이 없습니다: " + field);
            target.FindProperty(field).objectReferenceValue = value;
        }
    }
}
