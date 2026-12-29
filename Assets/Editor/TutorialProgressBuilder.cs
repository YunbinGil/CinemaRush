using System;
using System.IO;
using System.Linq;
using CinemaRush.Tutorial;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 튜토리얼 진행 바를 만든다: low poly 원판 그림, 안내판 위의 칸과 선, 1·2일차의 칸 이름,
    /// 1일차 단계의 칸 번호(2일차 번호는 <see cref="UsherTutorialBuilder"/>가 넣는다). 다시 실행하면 새로 만든다.
    /// </summary>
    public static class TutorialProgressBuilder
    {
        private const string Folder = "Assets/Data/Tutorial";
        private const string SpriteFolder = "Assets/Sprites/UI/Progress";
        private const string BarName = "Progress";
        private const float NodeSize = 56f;
        private const float DiscSize = 38f;
        private const float LabelHeight = 20f;
        private const float Gap = 18f;
        private const float BarHeight = 64f;
        private const float PanelGap = 14f;

        // 1일차의 칸 이름과 그 칸이 시작되는 단계
        private static readonly (string name, string first)[] FirstDay =
        {
            ("출근", "Step_T1"), ("영업 준비", "Step_00_P0"), ("주문 접수", "Step_13_10-1"), ("음료", "Step_18_12-1"),
            ("팝콘", "Step_22_15-0"), ("핫도그", "Step_30_17"), ("주문 호출", "Step_44_21-1"),
        };

        private static readonly string[] SecondDay = { "출근", "검표", "점검", "돌발", "청소" };

        [MenuItem("CinemaRush/Build Tutorial Progress")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

            var done = Bake("Progress_done", "FFD95A", true);
            var current = Bake("Progress_current", "F0611F", false);
            var waiting = Bake("Progress_waiting", "B4ADA7", false);

            AssignFirstDay();
            SetNames("UsherSequence", SecondDay);

            var hud = Object.FindObjectsByType<TutorialHUD>(FindObjectsInactive.Include).First();
            BuildBar(hud, Mathf.Max(FirstDay.Length, SecondDay.Length), done, current, waiting);
            BuildTransition(hud);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        /// <summary>안내판의 완료 표시와 전환에 쓰는 컴포넌트를 만든다.</summary>
        [MenuItem("CinemaRush/Build Tutorial Transition")]
        public static void BuildTransition()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");
            var hud = Object.FindObjectsByType<TutorialHUD>(FindObjectsInactive.Include).First();
            BuildTransition(hud);
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        private static void BuildTransition(TutorialHUD hud)
        {
            const string name = "Done";
            var so = new SerializedObject(hud);
            var panel = (GameObject)so.FindProperty("panel").objectReferenceValue;
            var font = ((TMP_Text)so.FindProperty("label").objectReferenceValue).font;
            var green = new Color(0.56f, 0.88f, 0.48f);

            var group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            // Outline 효과는 반투명한 상자 전체를 색으로 덮으므로, 테두리는 네 변을 따로 둔다.
            var outline = panel.GetComponent<Outline>();
            if (outline != null) Object.DestroyImmediate(outline);
            var border = Border(panel.transform, green, 3f);

            var old = panel.transform.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var mark = SettlementUIBuilder.Node(name, panel.transform);
            mark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            mark.anchorMin = Vector2.zero;
            mark.anchorMax = Vector2.one;
            mark.offsetMin = mark.offsetMax = Vector2.zero;
            var icon = Picture("Check", mark, AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Imported/Low Poly Icon Pack/Images/Icons/UI/Icon_Ui_Checkmark_LP.png"));
            icon.color = green;
            Place((RectTransform)icon.transform, new Vector2(-46f, 0f), new Vector2(46f, 46f));
            var text = SettlementUIBuilder.Node("Text", mark).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 30f;
            text.fontStyle = FontStyles.Bold;
            text.color = green;
            text.text = "완료!";
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            Place((RectTransform)text.transform, new Vector2(22f, 0f), new Vector2(100f, 40f));
            var markGroup = mark.gameObject.AddComponent<CanvasGroup>();
            mark.gameObject.SetActive(false);

            var notice = Object.FindObjectsByType<CinemaRush.UI.ScreeningCheckNotice>(FindObjectsInactive.Include).First();
            so.FindProperty("radio").objectReferenceValue = new SerializedObject(notice).FindProperty("popup").objectReferenceValue;
            so.FindProperty("panelGroup").objectReferenceValue = group;
            so.FindProperty("doneMark").objectReferenceValue = markGroup;
            so.FindProperty("doneBorder").objectReferenceValue = border;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 상자 바깥쪽에 붙는 네 변
        private static GameObject Border(Transform panel, Color color, float width)
        {
            const string name = "DoneBorder";
            var old = panel.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var border = SettlementUIBuilder.Node(name, panel);
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            border.anchorMin = Vector2.zero;
            border.anchorMax = Vector2.one;
            border.offsetMin = Vector2.one * -width;
            border.offsetMax = Vector2.one * width;
            foreach (var (side, min, max, size) in new[]
                     {
                         ("Top", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, width)),
                         ("Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, width)),
                         ("Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(width, 0f)),
                         ("Right", new Vector2(1f, 0f), Vector2.one, new Vector2(width, 0f)),
                     })
            {
                var edge = Picture(side, border, null);
                edge.color = color;
                var rect = (RectTransform)edge.transform;
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.pivot = (min + max) * 0.5f;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size;
            }
            border.gameObject.SetActive(false);
            return border.gameObject;
        }

        private static void AssignFirstDay()
        {
            var sequence = SetNames("TutorialSequence", FirstDay.Select(stage => stage.name).ToArray());
            int current = 0;
            foreach (var step in sequence.Steps)
            {
                if (current < FirstDay.Length && step.name == FirstDay[current].first) current++;
                var so = new SerializedObject(step);
                so.FindProperty("stage").intValue = current;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(step);
            }
            if (current != FirstDay.Length)
                throw new InvalidOperationException($"{FirstDay[current].first} 단계를 찾지 못했습니다.");
        }

        private static TutorialSequence SetNames(string asset, string[] names)
        {
            var sequence = AssetDatabase.LoadAssetAtPath<TutorialSequence>($"{Folder}/{asset}.asset");
            var so = new SerializedObject(sequence);
            var array = so.FindProperty("stageNames");
            array.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) array.GetArrayElementAtIndex(i).stringValue = names[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        // 각진 원판. 살짝 내려다보이게 기울여 아래쪽 두께가 보인다.
        private static Sprite Bake(string name, string hex, bool check)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var face);
            var rim = Color.Lerp(face, Color.black, 0.35f);
            var model = new LowPolyModel();
            model.Lathe(new Vector2[] { new(0f, 0f), new(1f, 0f), new(1f, 0.3f), new(0.86f, 0.4f), new(0f, 0.4f) }, 9,
                (ring, _) => ring >= 2 ? face : rim, Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f)), Vector3.one, 0f);
            if (check)
            {
                var ink = new Color(0.36f, 0.26f, 0.02f);
                void Stroke(Vector2 from, Vector2 to)
                {
                    Vector2 side = Vector2.Perpendicular((to - from).normalized) * 0.11f;
                    Vector3 At(Vector2 point) => new(point.x, point.y, -0.43f);
                    model.Quad(At(from + side), At(to + side), At(to - side), At(from - side), ink, Vector3.back);
                }
                Stroke(new Vector2(-0.45f, 0.04f), new Vector2(-0.1f, -0.3f));
                Stroke(new Vector2(-0.18f, -0.3f), new Vector2(0.45f, 0.32f));
            }
            model.Rotate(Quaternion.Euler(-20f, 0f, 0f));

            string path = $"{SpriteFolder}/{name}.png";
            Directory.CreateDirectory(SpriteFolder);
            File.WriteAllBytes(path, ItemIconBaker.Render(model));
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // 진행 바는 안내 상자 밖, 그 위에 둔다.
        private static void BuildBar(TutorialHUD hud, int count, Sprite done, Sprite current, Sprite waiting)
        {
            var so = new SerializedObject(hud);
            var panel = (RectTransform)((GameObject)so.FindProperty("panel").objectReferenceValue).transform;
            var font = ((TMP_Text)so.FindProperty("label").objectReferenceValue).font;
            foreach (var parent in new[] { hud.transform, panel })
            {
                var old = parent.Find(BarName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, -(BarHeight + PanelGap));
            PrefabUtility.RecordPrefabInstancePropertyModifications(panel);

            var bar = SettlementUIBuilder.Node(BarName, hud.transform);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(count * NodeSize + (count - 1) * Gap, BarHeight);
            var outlined = OutlineMaterial(font);
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = Gap;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var nodes = so.FindProperty("nodes");
            nodes.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var root = SettlementUIBuilder.Node($"Stage{i + 1}", bar);
                root.sizeDelta = new Vector2(NodeSize, BarHeight);
                // 원판은 아래쪽, 칸 이름은 그 위
                var discAt = new Vector2(0f, -LabelHeight * 0.5f);

                Image link = null;
                if (i > 0)
                {
                    link = Picture("Link", root, null);
                    Place((RectTransform)link.transform, discAt + new Vector2(-(NodeSize + Gap) * 0.5f, 0f),
                        new Vector2(NodeSize + Gap - DiscSize + 4f, 6f));
                }
                var disc = Picture("Disc", root, waiting);
                Place((RectTransform)disc.transform, discAt, new Vector2(DiscSize, DiscSize));

                var text = SettlementUIBuilder.Node("Label", root).gameObject.AddComponent<TextMeshProUGUI>();
                text.font = font;
                text.fontSize = 15f;
                text.fontStyle = FontStyles.Bold;
                text.fontSharedMaterial = outlined;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.raycastTarget = false;
                Place((RectTransform)text.transform, new Vector2(0f, (BarHeight - LabelHeight) * 0.5f), new Vector2(NodeSize + Gap, LabelHeight));

                var node = nodes.GetArrayElementAtIndex(i);
                node.FindPropertyRelative("root").objectReferenceValue = root.gameObject;
                node.FindPropertyRelative("disc").objectReferenceValue = disc;
                node.FindPropertyRelative("label").objectReferenceValue = text;
                node.FindPropertyRelative("link").objectReferenceValue = link;
            }

            so.FindProperty("progress").objectReferenceValue = bar.gameObject;
            so.FindProperty("doneSprite").objectReferenceValue = done;
            so.FindProperty("currentSprite").objectReferenceValue = current;
            so.FindProperty("waitingSprite").objectReferenceValue = waiting;
            so.ApplyModifiedPropertiesWithoutUndo();
            bar.gameObject.SetActive(false);
        }

        // 밝은 벽 앞에서도 칸 이름이 읽히게 테두리를 두른 글자 재질.
        private static Material OutlineMaterial(TMP_FontAsset font)
        {
            const string path = SpriteFolder + "/ProgressLabel.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, path);
            }
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.1f, 0.08f, 0.07f));
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite)
        {
            var image = SettlementUIBuilder.Node(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
