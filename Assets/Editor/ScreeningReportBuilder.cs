using System;
using System.Collections.Generic;
using System.IO;
using CinemaRush.Data;
using CinemaRush.Screening;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;
using Art = CinemaRush.EditorTools.SettlementUIArt;
using Ui = CinemaRush.EditorTools.SettlementUIBuilder;
using ToolBuilder = CinemaRush.EditorTools.ScreeningToolBuilder;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 상영 점검 보고에 쓰는 것을 씬에 만든다(클립보드 점검표, 에어컨 조작판, 이상한 소리 음원, 디버그 버튼).
    /// 다시 실행하면 지우고 새로 만든다. 소리 파일(<see cref="NoisePath"/>)은 없을 때만 만들므로 바꿔 둔 것이 남는다.
    /// </summary>
    public static class ScreeningReportBuilder
    {
        private const string NoisePath = "Assets/Audio/ScreeningNoise.wav";
        private const string SpriteFolder = "Assets/Sprites/UI/Report";
        private const string FontPath = "Assets/Imported/Fonts/NanumGothicBold SDF.asset";
        private const string BoardName = "ReportBoard";
        private const string PanelName = "AirConditionerPanel";
        private const string AnomalyButtonName = "Anomaly";
        private const string TemperatureButtonName = "TemperatureAnomaly";
        private const float Width = 340f, Height = 430f;
        private const float BoxX = 272f;
        private static readonly float[] RowY = { 268f, 212f, 156f, 100f };

        private static readonly Color Paper = Ui.Hex("f7edd0");
        private static readonly Color Wood = Ui.Hex("b98b52");
        private static readonly Color Metal = Ui.Hex("9aa0a8");
        private static readonly Color Brown = Ui.Hex("7a6a48");
        private static readonly Color Ink = Ui.Hex("33291a");
        private static readonly Color Red = Ui.Hex("c5352c");
        private const string CheckIcon = "Assets/Imported/Low Poly Icon Pack/Images/Icons/UI/Icon_Ui_Checkmark_LP.png";
        private static readonly Color CaseWhite = Ui.Hex("eef0f2");
        private static readonly Color CaseRim = Ui.Hex("c3c8ce");
        private static readonly Color ButtonGray = Ui.Hex("9aa0a8");
        private static readonly Color ArrowGray = Ui.Hex("33363c");
        private static readonly Color LcdInk = Ui.Hex("0b1a2b");

        [MenuItem("CinemaRush/점검 보고 만들기 (점검표, 에어컨, 소리)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("플레이 모드가 아닐 때 실행하세요.");
                return;
            }

            var checks = Ui.Find<ScreeningCheckManager>();
            var canvas = GameObject.Find("UI/UI Canvas");
            var panel = GameObject.Find("Lobby/Office/ConsoleRoom/ControlPanel");
            Ui.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (checks == null || canvas == null || panel == null || Ui.font == null)
            {
                Debug.LogError("Cinema_Main 씬에서 실행하세요.");
                return;
            }

            SetData(checks.Settings, MakeNoise());
            SetScene(checks);
            BuildAirConditioner(panel, checks);
            BuildBoard((RectTransform)canvas.transform, checks);
            BuildDebugButtons();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(checks.gameObject.scene);
        }

        // ── 데이터 ───────────────────────────────────────────────

        private static void SetData(ScreeningCheckSettings settings, AudioClip noise)
        {
            var so = new SerializedObject(settings);
            var items = so.FindProperty("items");
            var kinds = new[] { (CheckKind.Temperature, "온도"), (CheckKind.Screen, "화면"), (CheckKind.Sound, "소리") };
            items.arraySize = kinds.Length;
            for (int i = 0; i < kinds.Length; i++)
            {
                var item = items.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("kind").intValue = (int)kinds[i].Item1;
                item.FindPropertyRelative("label").stringValue = kinds[i].Item2;
            }
            so.FindProperty("deadlineAfter").floatValue = 50f;
            var clip = so.FindProperty("noiseClip");
            if (clip.objectReferenceValue == null) clip.objectReferenceValue = noise;
            so.ApplyModifiedProperties();

            var lines = AssetDatabase.LoadAssetAtPath<RadioLines>("Assets/Data/RadioLines.asset");
            var text = new SerializedObject(lines);
            text.FindProperty("checkRequested").stringValue = "{관}관 확인 보고 해주세요";
            text.FindProperty("checkClear").stringValue = "{관}관 이상 없습니다";
            text.FindProperty("checkFound").stringValue = "{관}관 {점검} 이상 있습니다";
            text.ApplyModifiedProperties();
        }

        // 지지직거림, 낮게 웅웅거림, 끊기는 삑 소리를 섞은 4초 반복음. 원하는 소리로 파일을 덮어쓰면 된다.
        private static AudioClip MakeNoise()
        {
            if (!File.Exists(NoisePath))
            {
                const int rate = 22050, seconds = 4;
                var random = new Random(7);
                Directory.CreateDirectory(Path.GetDirectoryName(NoisePath));
                using (var writer = new BinaryWriter(File.Create(NoisePath)))
                {
                    int length = rate * seconds * 2;
                    writer.Write("RIFF".ToCharArray());
                    writer.Write(36 + length);
                    writer.Write("WAVEfmt ".ToCharArray());
                    writer.Write(16);
                    writer.Write((short)1);
                    writer.Write((short)1);
                    writer.Write(rate);
                    writer.Write(rate * 2);
                    writer.Write((short)2);
                    writer.Write((short)16);
                    writer.Write("data".ToCharArray());
                    writer.Write(length);
                    float gate = 0f;
                    for (int i = 0; i < rate * seconds; i++)
                    {
                        float t = (float)i / rate;
                        if (i % (rate / 20) == 0) gate = random.NextDouble() < 0.35 ? 1f : 0.12f;
                        float crackle = ((float)random.NextDouble() * 2f - 1f) * gate * 0.45f;
                        float hum = Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 100f)) * 0.12f;
                        float beep = t % 1f < 0.18f ? Mathf.Sin(t * 2f * Mathf.PI * 1800f) * 0.25f : 0f;
                        writer.Write((short)(Mathf.Clamp(crackle + hum + beep, -1f, 1f) * 30000f));
                    }
                }
                AssetDatabase.ImportAsset(NoisePath);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(NoisePath);
        }

        // ── 상영관과 제어판 ───────────────────────────────────────

        private static void SetScene(ScreeningCheckManager checks)
        {
            var lighting = new SerializedObject(Ui.Find<ScreeningLighting>());
            Set(checks, "viewer", lighting.FindProperty("viewer").objectReferenceValue);

            foreach (var room in Object.FindObjectsByType<ScreenRoom>(FindObjectsInactive.Include))
            {
                var screen = (Renderer)new SerializedObject(room).FindProperty("screen").objectReferenceValue;
                // 정적 배칭에 묶이면 흔들 수 없다.
                GameObjectUtility.SetStaticEditorFlags(screen.gameObject, 0);

                var old = room.transform.Find("Noise");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject("Noise");
                go.transform.SetParent(room.transform, false);
                go.transform.position = screen.bounds.center;
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0.5f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 8f;
                source.maxDistance = 40f;
                Set(room, "noise", source);
            }

            foreach (var lever in Object.FindObjectsByType<ControlPanelSwitch>(FindObjectsInactive.Include))
                Set(lever, "checks", checks);
        }

        // 관마다 LCD와 ▲▼ 버튼이 있는 흰 온도조절기. 영사기 제어판 왼쪽의 같은 벽에 둔다.
        private static void BuildAirConditioner(GameObject source, ScreeningCheckManager checks)
        {
            var old = source.transform.parent.Find(PanelName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            ToolBuilder.MaterialNames[CaseWhite] = "Tool_White";
            ToolBuilder.MaterialNames[CaseRim] = "Tool_Rim";
            ToolBuilder.MaterialNames[ButtonGray] = "Tool_ButtonGray";
            ToolBuilder.MaterialNames[ArrowGray] = "Tool_ArrowGray";

            var panel = new GameObject(PanelName);
            panel.transform.SetParent(source.transform.parent, true);
            // 제어판 판 뒷면이 벽면이다.
            var plate = source.transform.Find("Plate");
            var center = source.transform.position + Vector3.left * 1.17f;
            center.z = plate.position.z + plate.lossyScale.z * 0.5f;
            panel.transform.position = center;

            var rooms = new List<ControlPanelSwitch>(source.GetComponentsInChildren<ControlPanelSwitch>());
            rooms.Sort((a, b) => a.name.CompareTo(b.name));
            for (int i = 0; i < rooms.Count; i++)
            {
                var room = (ScreenRoom)new SerializedObject(rooms[i]).FindProperty("room").objectReferenceValue;
                BuildThermostat(panel.transform, i + 1, (i - (rooms.Count - 1) * 0.5f) * 0.49f, room, checks);
            }
            BuildRecommendedSign(panel.transform, checks);
        }

        // 조절기 두 대 위에 걸친 권장 온도 표지.
        private static void BuildRecommendedSign(Transform parent, ScreeningCheckManager checks)
        {
            const string name = "RecommendedSign";
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            ToolBuilder.MaterialNames[CaseWhite] = "Tool_White";
            ToolBuilder.MaterialNames[CaseRim] = "Tool_Rim";

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 0.32f, 0f);

            var model = new LowPolyModel();
            ToolBuilder.Loft(model, CaseRim, true, true, Face(0f, 0f, 0.95f, 0.13f, 0.025f, 0f), Face(0f, 0f, 0.95f, 0.13f, 0.025f, -0.02f));
            ToolBuilder.Loft(model, CaseWhite, false, true, Face(0f, 0f, 0.94f, 0.12f, 0.022f, -0.02f), Face(0f, 0f, 0.92f, 0.1f, 0.016f, -0.03f));
            ToolBuilder.Visual(root.transform, name, model);

            var label = Reading(root.transform, "Label", "권장 온도 22~25℃", Vector3.zero, 0.65f, 0.9f);
            label.transform.localPosition = new Vector3(0f, 0f, -0.032f);

            var so = new SerializedObject(root.AddComponent<RecommendedTemperatureSign>());
            Ui.Set(so, "checks", checks);
            Ui.Set(so, "label", label);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildThermostat(Transform parent, int number, float x, ScreenRoom room,
            ScreeningCheckManager checks)
        {
            var root = new GameObject($"Thermostat_{number}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, 0f);

            var model = new LowPolyModel();
            ToolBuilder.Loft(model, CaseRim, true, true, Face(0f, 0f, 0.46f, 0.46f, 0.04f, 0f), Face(0f, 0f, 0.46f, 0.46f, 0.04f, -0.02f));
            ToolBuilder.Loft(model, CaseWhite, false, true, Face(0f, 0f, 0.45f, 0.45f, 0.038f, -0.02f), Face(0f, 0f, 0.42f, 0.42f, 0.032f, -0.042f));
            ToolBuilder.Loft(model, CaseRim, false, true, Face(0f, 0.058f, 0.374f, 0.264f, 0.012f, -0.042f), Face(0f, 0.058f, 0.366f, 0.256f, 0.01f, -0.045f));
            ToolBuilder.Visual(root.transform, $"Thermostat_{number}", model);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, -0.02f);
            box.size = new Vector3(0.46f, 0.46f, 0.04f);

            var lcd = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lcd.name = "Lcd";
            Object.DestroyImmediate(lcd.GetComponent<Collider>());
            lcd.transform.SetParent(root.transform, false);
            lcd.transform.localPosition = new Vector3(0f, 0.058f, -0.0465f);
            lcd.transform.localScale = new Vector3(0.35f, 0.24f, 1f);
            lcd.GetComponent<MeshRenderer>().sharedMaterial = Unlit("Tool_AirconLcd", Ui.Hex("2f9be8"));

            Reading(root.transform, "Room", $"{number}관", new Vector3(-0.1f, 0.143f), 0.48f, 0.12f);
            var set = Reading(root.transform, "Set", "설정 23°C", new Vector3(0.062f, 0.143f), 0.4f, 0.2f);
            var current = Reading(root.transform, "Current", "--.-", new Vector3(-0.022f, 0.038f), 1.15f, 0.27f);
            Reading(root.transform, "Unit", "°C", new Vector3(0.135f, 0.028f), 0.36f, 0.06f);
            Reading(root.transform, "Caption", "실내 온도", new Vector3(0f, -0.035f), 0.32f, 0.2f);

            var thermostat = root.AddComponent<Thermostat>();
            var so = new SerializedObject(thermostat);
            Ui.Set(so, "checks", checks);
            Ui.Set(so, "room", room);
            Ui.Set(so, "roomReading", current);
            Ui.Set(so, "setReading", set);
            so.ApplyModifiedPropertiesWithoutUndo();

            Arrow(root.transform, thermostat, "Down", -0.085f, -1, $"{number}관 온도 내리기");
            Arrow(root.transform, thermostat, "Up", 0.085f, 1, $"{number}관 온도 올리기");
        }

        // 둥근 회색 버튼에 도드라진 세모.
        private static void Arrow(Transform parent, Thermostat thermostat, string name, float x, int step, string description)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, -0.142f, -0.042f);

            var model = new LowPolyModel();
            ToolBuilder.Loft(model, CaseRim, true, true, Disc(0.056f, 0f), Disc(0.056f, -0.007f));
            ToolBuilder.Loft(model, ButtonGray, false, true, Disc(0.049f, -0.007f), Disc(0.043f, -0.02f));
            ToolBuilder.Loft(model, ArrowGray, true, true, Triangle(step, -0.02f), Triangle(step, -0.025f));
            var visual = ToolBuilder.Visual(root.transform, $"Thermostat_{name}", model);

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, -0.012f);
            box.size = new Vector3(0.12f, 0.12f, 0.03f);
            ToolBuilder.Highlight(root, visual);
            var button = root.AddComponent<ThermostatButton>();
            var so = new SerializedObject(button);
            Ui.Set(so, "thermostat", thermostat);
            so.FindProperty("step").intValue = step;
            so.FindProperty("description").stringValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 벽을 따라 선 팔각형 단면
        private static Vector3[] Face(float x, float y, float width, float height, float cut, float z)
        {
            float w = width * 0.5f, h = height * 0.5f;
            return new Vector3[]
            {
                new(x - w + cut, y - h, z), new(x + w - cut, y - h, z), new(x + w, y - h + cut, z), new(x + w, y + h - cut, z),
                new(x + w - cut, y + h, z), new(x - w + cut, y + h, z), new(x - w, y + h - cut, z), new(x - w, y - h + cut, z),
            };
        }

        private static Vector3[] Disc(float radius, float z)
        {
            var points = new Vector3[12];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / points.Length;
                points[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
            }
            return points;
        }

        private static Vector3[] Triangle(int up, float z) => new Vector3[]
        {
            new(0f, 0.022f * up, z), new(-0.022f, -0.014f * up, z), new(0.022f, -0.014f * up, z),
        };

        private static TMP_Text Reading(Transform parent, string name, string content, Vector3 position, float size, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = new Vector2(width, size * 0.13f);
            go.transform.localPosition = new Vector3(position.x, position.y, -0.048f);
            text.font = Ui.font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = LcdInk;
            text.text = content;
            text.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return text;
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

        // ── 점검표 ───────────────────────────────────────────────

        private static void BuildBoard(RectTransform canvas, ScreeningCheckManager checks)
        {
            Directory.CreateDirectory(SpriteFolder);
            var clipboard = Art.Save($"{SpriteFolder}/Clipboard.png",
                Art.Shoot(ClipboardModel(), new Rect(-8f, -8f, Width + 16f, Height + 16f), Paper));
            var check = AssetDatabase.LoadAssetAtPath<Sprite>(CheckIcon);
            var key = Art.Save($"{SpriteFolder}/KeyCap.png",
                Art.Shoot(KeyModel(), new Rect(0f, 0f, 36f, 36f), Ui.Hex("5c4d33")));

            var old = canvas.Find(BoardName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = Ui.Node(BoardName, canvas);
            Ui.Stretch(root);
            var view = root.gameObject.AddComponent<ReportBoardUI>();

            var board = Ui.Box("Board", root, Color.white, clipboard).rectTransform;
            Ui.At(board, new Vector2(1f, 0f), new Vector2(1f, 0f), -28f, 24f, Width + 16f, Height + 16f);
            var paper = Ui.At(Ui.Node("Paper", board), Vector2.zero, Vector2.zero, 8f, 8f, Width, Height);

            var title = Text("Title", paper, "1관 점검표", 30f, Ink, 170f, 332f, 260f);
            var guide = Text("Guide", paper, "[F] 무전 보내기", 20f, Brown, 170f, 46f, 280f);

            var labels = new List<TMP_Text>();
            var marks = new List<RectTransform>();
            string[] names = { "이상 없음", "온도", "화면", "소리" };
            RectTransform clearMark = null;
            for (int i = 0; i < RowY.Length; i++)
            {
                var row = Ui.At(Ui.Node($"Row{i + 1}", paper), Vector2.zero, Vector2.zero, 0f, 0f, Width, Height);
                var cap = Ui.Box("Key", row, Color.white, key);
                Ui.At(cap.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), 56f, RowY[i], 36f, 36f);
                Text("Number", row, (i + 1).ToString(), 22f, Paper, 56f, RowY[i] + 1f, 36f);
                var label = Text("Label", row, names[i], 28f, Ink, 164f, RowY[i], 150f);
                label.alignment = TextAlignmentOptions.MidlineLeft;

                var icon = Ui.Box("Mark", row, Red, check);
                icon.preserveAspect = true;
                var mark = icon.rectTransform;
                Ui.At(mark, Vector2.zero, new Vector2(0.5f, 0.5f), BoxX + 6f, RowY[i] + 6f, 60f, 56f);
                mark.gameObject.SetActive(false);
                if (i == 0) clearMark = mark;
                else
                {
                    labels.Add(label);
                    marks.Add(mark);
                }
            }
            board.gameObject.SetActive(false);

            var so = new SerializedObject(view);
            Ui.Set(so, "checks", checks);
            Ui.Set(so, "board", board);
            Ui.Set(so, "title", title);
            Ui.Set(so, "guide", guide);
            Ui.Set(so, "clearMark", clearMark);
            Ui.SetArray(so, "itemLabels", labels.ToArray());
            Ui.SetArray(so, "itemMarks", marks.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_Text Text(string name, Transform parent, string content, float size, Color color,
            float x, float y, float width)
        {
            var text = Ui.Label(name, parent, content, size, color, TextAlignmentOptions.Center);
            Ui.At(text.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), x, y, width, 40f);
            return text;
        }

        // 종이 색을 기준으로 전체 밝기를 맞추므로, 다른 색은 종이(0.8)에 대한 비율로 칠한다.
        private static Color Tint(Color wanted) =>
            new(0.8f * wanted.r / Paper.r, 0.8f * wanted.g / Paper.g, 0.8f * wanted.b / Paper.b);

        // 두께 있는 나무판, 살짝 각진 종이, 금속 집게, 네 줄의 네모 칸.
        private static LowPolyModel ClipboardModel()
        {
            var model = new LowPolyModel();
            var random = new Random(23);

            Slab(model, Tint(Wood), 0f, 0f, Width, Height - 22f, 18f, 0f, 12f);
            var xs = new[] { 20f, 112f, 226f, Width - 20f };
            var ys = new[] { 18f, 140f, 260f, Height - 50f };
            var grid = new Vector3[xs.Length, ys.Length];
            for (int i = 0; i < xs.Length; i++)
                for (int j = 0; j < ys.Length; j++)
                {
                    bool edge = i == 0 || j == 0 || i == xs.Length - 1 || j == ys.Length - 1;
                    grid[i, j] = new Vector3(xs[i] + (edge ? 0f : Art.Wobble(random, 14f)),
                        ys[j] + (edge ? 0f : Art.Wobble(random, 14f)), -4f + (edge ? 0f : Art.Wobble(random, 2f)));
                }
            var paper = Tint(Paper);
            for (int i = 0; i < xs.Length - 1; i++)
                for (int j = 0; j < ys.Length - 1; j++)
                    Art.Facets(model, paper, random, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);
            var outline = new List<Vector3> { grid[0, 0], grid[3, 0], grid[3, 3], grid[0, 3] };
            Art.Sides(model, Tint(Brown), outline, new Vector3(3f, -3f, 4f));

            Slab(model, Tint(Metal), 104f, Height - 58f, 132f, 46f, 10f, -18f, 14f);
            Slab(model, Tint(Metal), 140f, Height - 20f, 60f, 20f, 8f, -12f, 10f);

            foreach (float y in RowY)
            {
                var ink = Tint(Brown);
                Art.Box(model, ink, new Vector3(BoxX, y + 15f, -7f), new Vector3(17f, 2f, 3f));
                Art.Box(model, ink, new Vector3(BoxX, y - 15f, -7f), new Vector3(17f, 2f, 3f));
                Art.Box(model, ink, new Vector3(BoxX - 15f, y, -7f), new Vector3(2f, 13f, 3f));
                Art.Box(model, ink, new Vector3(BoxX + 15f, y, -7f), new Vector3(2f, 13f, 3f));
            }
            return model;
        }

        private static LowPolyModel KeyModel()
        {
            var model = new LowPolyModel();
            Slab(model, new Color(0.8f, 0.8f, 0.8f), 2f, 2f, 32f, 32f, 6f, 0f, 8f);
            return model;
        }

        // 귀퉁이를 깎은 두께 있는 판. 앞면이 z, 옆면은 뒤로 depth만큼.
        private static void Slab(LowPolyModel model, Color color, float x, float y, float width, float height,
            float cut, float z, float depth)
        {
            var outline = new List<Vector3>
            {
                new(x + cut, y, z), new(x + width - cut, y, z), new(x + width, y + cut, z), new(x + width, y + height - cut, z),
                new(x + width - cut, y + height, z), new(x + cut, y + height, z), new(x, y + height - cut, z), new(x, y + cut, z),
            };
            for (int i = 1; i < outline.Count - 1; i++) Art.Front(model, color, outline[0], outline[i], outline[i + 1]);
            Art.Sides(model, color, outline, new Vector3(3f, -3f, depth));
        }

        // ── 디버그 ───────────────────────────────────────────────

        private static void BuildDebugButtons()
        {
            var so = new SerializedObject(Ui.Find<DebugPanel>());
            var rooms = so.FindProperty("roomButtons");
            for (int i = 0; i < rooms.arraySize; i++)
            {
                var room = rooms.GetArrayElementAtIndex(i);
                var source = (Button)room.FindPropertyRelative("missCheck").objectReferenceValue;
                if (source == null) continue;
                var old = source.transform.parent.Find(AnomalyButtonName + (i + 1));
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var button = Object.Instantiate(source, source.transform.parent);
                button.name = AnomalyButtonName + (i + 1);
                button.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.text = "이상 넣기";
                room.FindPropertyRelative("anomaly").objectReferenceValue = button;
            }
            so.ApplyModifiedProperties();
            BuildTemperatureButtons();
        }

        private static void BuildTemperatureButtons()
        {
            var so = new SerializedObject(Ui.Find<DebugPanel>());
            var rooms = so.FindProperty("roomButtons");
            for (int i = 0; i < rooms.arraySize; i++)
            {
                var room = rooms.GetArrayElementAtIndex(i);
                var source = (Button)room.FindPropertyRelative("anomaly").objectReferenceValue;
                if (source == null) continue;
                var old = source.transform.parent.Find(TemperatureButtonName + (i + 1));
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var button = Object.Instantiate(source, source.transform.parent);
                button.name = TemperatureButtonName + (i + 1);
                button.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
                button.GetComponentInChildren<TMP_Text>(true).text = "온도 이상";
                room.FindPropertyRelative("temperature").objectReferenceValue = button;
            }
            so.ApplyModifiedProperties();
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
    }
}
