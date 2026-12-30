using System.Collections.Generic;
using CinemaRush.Core;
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
    /// 정산 화면(Settlement Canvas)에 폐점 경고문과 폐점 화면을 더한다.
    /// 다시 실행하면 그 둘만 지우고 새로 만든다. 정산 화면을 다시 만들었으면 이것도 다시 실행한다.
    /// </summary>
    public static class ClosureUIBuilder
    {
        private const string Folder = "Assets/Sprites/UI/Closure";
        private const string FontPath = "Assets/Imported/Fonts/NanumGothicBold SDF.asset";
        private const string RoundedPath = "Assets/Imported/GUIPack-Clean&Minimalist/Demo/Sprites/Shapes/Semi Rounded/Semi Rounded.png";

        private const float DoorWidth = 1000f, DoorHeight = 830f, DoorTop = 430f;
        private const float CasingWidth = 1100f, CasingHeight = 110f, RailWidth = 46f;
        private const float NoticeWidth = 540f, NoticeHeight = 610f;
        private const float WarningWidth = 600f, WarningHeight = 420f;

        [MenuItem("CinemaRush/폐점 화면 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("플레이 모드가 아닐 때 실행하세요.");
                return;
            }

            var view = Find<SettlementUI>();
            var saveSystem = Find<SaveSystem>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
            if (view == null || saveSystem == null || font == null || rounded == null)
            {
                Debug.LogError("정산 화면, SaveSystem, 글꼴이나 그림을 찾지 못했습니다. Cinema_Main 씬에서 실행하세요.");
                return;
            }
            SettlementUIBuilder.font = font;

            var canvas = (RectTransform)view.transform;
            var content = (RectTransform)canvas.Find("Panel/Content");
            Remove(content, "ClosureWarning");
            Remove(canvas.Find("Panel"), "ClosureWarning");
            Remove(canvas, "Closure");

            var so = new SerializedObject(view);
            var ink = Hex("2b2a27");

            var warningArt = Bake("Warning", WarningWidth, WarningHeight, 47);
            BuildWarning((RectTransform)canvas.Find("Panel"), so, warningArt);

            var next = (Button)so.FindProperty("nextButton").objectReferenceValue;
            Set(so, "nextText", next.GetComponentInChildren<TMP_Text>(true));
            Set(so, "closure", BuildScreen(canvas, saveSystem, rounded));
            so.ApplyModifiedProperties();

            // 커튼은 폐점 화면도 가려야 한다.
            canvas.Find("Curtain").SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        private static ClosureView BuildScreen(RectTransform canvas, SaveSystem saveSystem, Sprite rounded)
        {
            var shutterArt = Save($"{Folder}/Shutter.png", Shoot(ShutterModel(), new Rect(0f, 0f, DoorWidth, DoorHeight),
                new Color32(0x7d, 0x81, 0x8c, 0xff)), default, TextureImporterCompression.CompressedHQ);
            var casingArt = Save($"{Folder}/Casing.png", Shoot(CasingModel(), new Rect(0f, 0f, CasingWidth, CasingHeight),
                new Color32(0x50, 0x53, 0x5e, 0xff)));
            var noticeArt = Bake("Notice", NoticeWidth, NoticeHeight, 31);

            var root = Box("Closure", canvas, Hex("15151c"));
            root.raycastTarget = true;
            Stretch(root.rectTransform);
            var view = root.gameObject.AddComponent<ClosureView>();
            var so = new SerializedObject(view);
            Set(so, "saveSystem", saveSystem);
            Set(so, "root", root.gameObject);

            var stage = Node("Stage", root.transform);
            Stretch(stage);
            Set(so, "stage", stage);

            float doorCenter = DoorTop - DoorHeight * 0.5f;
            var inside = Box("Inside", stage, Hex("23222b"));
            Place(inside.rectTransform, 0f, doorCenter, DoorWidth, DoorHeight);
            var mask = Place(Node("ShutterMask", stage), 0f, doorCenter, DoorWidth, DoorHeight);
            mask.gameObject.AddComponent<RectMask2D>();
            var shutter = Box("Shutter", mask, Color.white, shutterArt);
            Place(shutter.rectTransform, 0f, 0f, DoorWidth, DoorHeight);
            Set(so, "shutter", shutter.rectTransform);

            foreach (float side in new[] { -1f, 1f })
            {
                var rail = Box(side < 0f ? "RailLeft" : "RailRight", stage, Hex("3a3b44"));
                Place(rail.rectTransform, side * (DoorWidth + RailWidth) * 0.5f, doorCenter, RailWidth, DoorHeight);
            }
            var casing = Box("Casing", stage, Color.white, casingArt);
            Place(casing.rectTransform, 0f, DoorTop + CasingHeight * 0.5f, CasingWidth, CasingHeight);
            var floor = Box("Floor", stage, Hex("2b2a33"));
            Place(floor.rectTransform, 0f, DoorTop - DoorHeight - 120f, 3000f, 240f);

            var ink = Hex("2b251c");
            var sheet = Box("Notice", stage, Color.white, noticeArt);
            Place(sheet.rectTransform, 0f, 40f, NoticeWidth, NoticeHeight);
            sheet.rectTransform.localEulerAngles = new Vector3(0f, 0f, -2f);
            Set(so, "notice", sheet.rectTransform);
            Set(so, "noticeGroup", sheet.gameObject.AddComponent<CanvasGroup>());
            Tape(sheet.transform);

            var title = Line("Title", sheet.transform, "폐점", 92f, Hex("a8362e"), 34f, 112f);
            title.characterSpacing = 30f;
            Rule("RuleTop", sheet.transform, 160f);

            var lines = new Object[3];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = Line($"Rating{i}", sheet.transform, $"{4 + i}일차 평점 0.00", 34f, ink, 176f + i * 52f, 48f);
            SetArray(so, "ratingLines", lines);

            var reason = Node("Reason", sheet.transform);
            Stretch(reason);
            Set(so, "reasonGroup", reason.gameObject.AddComponent<CanvasGroup>());
            Rule("RuleMiddle", reason, 342f);
            var reasonText = Line("Text", reason, "평점 1.00 미만이 3일 연속되어\n영업을 종료합니다.", 30f, ink, 366f, 110f);
            reasonText.lineSpacing = 20f;
            Set(so, "reasonText", reasonText);
            Rule("RuleBottom", reason, 496f);
            Set(so, "summaryText", Line("Summary", reason, "운영 6일 · 최종 잔고 0원", 28f, ink, 512f, 48f));

            Set(so, "retryButton", MakeButton("Retry", stage, "마지막 날 다시", -190f, Hex("f2c14e"), Hex("2a1c05"), rounded));
            Set(so, "titleButton", MakeButton("Title", stage, "타이틀로", 190f, Hex("3a3a44"), Hex("eeeeee"), rounded));

            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "폐점 화면 만들기");
            return view;
        }

        // 정산 화면을 어둡게 덮고 그 가운데에 안내문과 같은 종이를 띄운다. 어디를 눌러도 닫힌다.
        private static void BuildWarning(RectTransform panel, SerializedObject so, Sprite art)
        {
            var dim = Box("ClosureWarning", panel, new Color(0f, 0f, 0f, 0.65f));
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            var button = dim.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            var sheet = Box("Sheet", dim.transform, Color.white, art);
            Place(sheet.rectTransform, 0f, 0f, WarningWidth, WarningHeight);
            sheet.rectTransform.localEulerAngles = new Vector3(0f, 0f, 2.5f);
            Tape(sheet.transform);
            var title = Line("Title", sheet.transform, "폐점 경고 1/3", 66f, Hex("a8362e"), 66f, 84f, WarningWidth);
            Rule("Rule", sheet.transform, 180f, WarningWidth);
            var detail = Line("Detail", sheet.transform, "평점 1.00 미만\n2일 더 지속 시 폐점", 40f, Hex("2b251c"),
                216f, 130f, WarningWidth);
            detail.lineSpacing = 20f;

            Set(so, "warning", dim.gameObject);
            Set(so, "warningDim", dim);
            Set(so, "warningButton", button);
            Set(so, "warningSheet", sheet.rectTransform);
            Set(so, "warningTitle", title);
            Set(so, "warningDetail", detail);
            dim.gameObject.SetActive(false);
        }

        private static void Tape(Transform sheet)
        {
            var tape = Box("Tape", sheet, Hex("d8c79a"));
            At(tape.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), 0f, -4f, 150f, 38f);
        }

        private static Sprite Bake(string name, float width, float height, int seed)
        {
            System.IO.Directory.CreateDirectory(Folder);
            return Save($"{Folder}/{name}.png", Shoot(PaperModel(width, height, seed), new Rect(0f, 0f, width, height),
                new Color32(0xf2, 0xea, 0xd6, 0xff)), default, TextureImporterCompression.CompressedHQ);
        }

        private static void Remove(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        // 안내문 위에서 top만큼 내려온 가운데 정렬 글자.
        private static TMP_Text Line(string name, Transform parent, string content, float size, Color color, float top, float height,
            float paperWidth = NoticeWidth)
        {
            var text = Label(name, parent, content, size, color, TextAlignmentOptions.Center);
            var anchor = new Vector2(0.5f, 1f);
            At(text.rectTransform, anchor, anchor, 0f, -top, paperWidth - 60f, height);
            return text;
        }

        private static void Rule(string name, Transform parent, float top, float paperWidth = NoticeWidth)
        {
            var rule = Box(name, parent, Hex("b8ab8c"));
            var anchor = new Vector2(0.5f, 1f);
            At(rule.rectTransform, anchor, anchor, 0f, -top, paperWidth - 100f, 3f);
        }

        private static Button MakeButton(string name, Transform parent, string content, float x, Color color, Color textColor,
            Sprite rounded)
        {
            var image = Box(name, parent, color, rounded, 1.5f);
            image.raycastTarget = true;
            Place(image.rectTransform, x, -470f, 340f, 76f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            Stretch(Label("Text", image.transform, content, 32f, textColor, TextAlignmentOptions.Center).rectTransform);
            return button;
        }

        // ── 모델 ─────────────────────────────────────────────────

        // 가운데가 볼록한 살을 층층이 쌓고, 맨 아래에 두꺼운 밑판과 손잡이를 단다.
        private static LowPolyModel ShutterModel()
        {
            var model = new LowPolyModel();
            var random = new Random(17);
            var metal = new Color(0.62f, 0.64f, 0.7f);
            const float slat = 46f, foot = 46f;
            var xs = new[] { 0f, DoorWidth * 0.27f, DoorWidth * 0.53f, DoorWidth * 0.76f, DoorWidth };
            for (float low = foot; low < DoorHeight; low += slat)
            {
                var rows = new Vector3[3, 5];
                for (int i = 0; i < xs.Length; i++)
                {
                    float x = xs[i] + (i == 0 || i == xs.Length - 1 ? 0f : Wobble(random, 40f));
                    rows[0, i] = new Vector3(xs[i], low, 0f);
                    rows[1, i] = new Vector3(x, low + slat * 0.55f, -13f + Wobble(random, 2.5f));
                    rows[2, i] = new Vector3(xs[i], low + slat, 0f);
                }
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < xs.Length - 1; i++)
                        model.Quad(rows[r, i], rows[r, i + 1], rows[r + 1, i + 1], rows[r + 1, i], metal, Vector3.back);
            }
            var dark = new Color(0.3f, 0.31f, 0.36f);
            SettlementUIArt.Box(model, dark, new Vector3(DoorWidth * 0.5f, foot * 0.5f, -12f),
                new Vector3(DoorWidth * 0.5f, foot * 0.5f, 10f));
            SettlementUIArt.Box(model, new Color(0.72f, 0.74f, 0.8f), new Vector3(DoorWidth * 0.5f, foot * 0.5f, -30f),
                new Vector3(70f, 9f, 8f));
            return model;
        }

        // 셔터가 말려 들어가는 통.
        private static LowPolyModel CasingModel()
        {
            var model = new LowPolyModel();
            var random = new Random(23);
            var metal = new Color(0.55f, 0.57f, 0.64f);
            var xs = new[] { 0f, 260f, 540f, 830f, CasingWidth - 6f };
            var ys = new[] { 8f, 40f, 88f, CasingHeight };
            var zs = new[] { 0f, -30f, -26f, 0f };
            for (int j = 0; j < ys.Length - 1; j++)
                for (int i = 0; i < xs.Length - 1; i++)
                    Facets(model, metal, random, new Vector3(xs[i], ys[j], zs[j]), new Vector3(xs[i + 1], ys[j], zs[j]),
                        new Vector3(xs[i + 1], ys[j + 1], zs[j + 1]), new Vector3(xs[i], ys[j + 1], zs[j + 1]));
            var outline = new List<Vector3>
            {
                new(0f, ys[0], 0f), new(xs[4], ys[0], 0f), new(xs[4], CasingHeight, 0f), new(0f, CasingHeight, 0f),
            };
            Sides(model, new Color(0.38f, 0.4f, 0.46f), outline, new Vector3(6f, -8f, 8f));
            return model;
        }

        // 구겼다 편 큰 종이. 잘게 나눈 면을 앞뒤로 꺾고 밝기를 조금씩 달리해 접힌 자국이 보이게 한다.
        private static LowPolyModel PaperModel(float width, float height, int seed)
        {
            var model = new LowPolyModel();
            var random = new Random(seed);
            const int columns = 5;
            int rows = Mathf.RoundToInt(height / 95f);
            float right = width - 6f;
            const float bottom = 6f;
            var grid = new Vector3[columns + 1, rows + 1];
            for (int i = 0; i <= columns; i++)
                for (int j = 0; j <= rows; j++)
                {
                    bool side = i == 0 || i == columns, end = j == 0 || j == rows;
                    float x = right * i / columns + Wobble(random, side ? 4f : 34f);
                    float y = Mathf.Lerp(bottom, height, (float)j / rows) + Wobble(random, end ? 4f : 30f);
                    grid[i, j] = new Vector3(Mathf.Clamp(x, 0f, right), Mathf.Clamp(y, 0f, height),
                        side || end ? Wobble(random, 3f) : Wobble(random, 10f));
                }

            var shades = new[] { 0.78f, 0.795f, 0.805f, 0.82f };
            Color Shade()
            {
                float value = shades[random.Next(shades.Length)];
                return new Color(value, value, value);
            }
            for (int i = 0; i < columns; i++)
                for (int j = 0; j < rows; j++)
                {
                    Vector3 a = grid[i, j], b = grid[i + 1, j], c = grid[i + 1, j + 1], d = grid[i, j + 1];
                    if (random.Next(2) == 0) { Front(model, Shade(), a, b, c); Front(model, Shade(), a, c, d); }
                    else { Front(model, Shade(), a, b, d); Front(model, Shade(), b, c, d); }
                }

            var outline = new List<Vector3>();
            for (int i = 0; i <= columns; i++) outline.Add(grid[i, 0]);
            for (int j = 1; j <= rows; j++) outline.Add(grid[columns, j]);
            for (int i = columns - 1; i >= 0; i--) outline.Add(grid[i, rows]);
            for (int j = rows - 1; j >= 1; j--) outline.Add(grid[0, j]);
            Sides(model, new Color(0.62f, 0.58f, 0.48f), outline, new Vector3(6f, -6f, 6f));
            return model;
        }
    }
}
