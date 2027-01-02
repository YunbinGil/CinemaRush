using System;
using System.IO;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 관리 컴퓨터 바탕화면에 앱 아이콘을 만들어 <see cref="DesktopScreen"/>에 연결한다. 다시 실행하면 새로 만든다.
    /// </summary>
    public static class DesktopShortcutBuilder
    {
        private const string Container = "Shortcuts";
        private const string Pack = "Assets/Imported/Low Poly Icon Pack/Images/Icons/";
        private const string ClapperPath = "Assets/Sprites/UI/Desktop/Icon_Clapperboard.png";
        private const float Spacing = 138f;
        // 상태 표시줄 버튼의 간격과 너비.
        private const float TaskbarStep = 64f, TaskbarWidth = 56f;

        // (창 오브젝트 이름, 아이콘 이름, 그림). 바탕화면은 위에서 아래로, 상태 표시줄은 왼쪽에서 오른쪽으로 같은 순서.
        private static readonly (string window, string label, string icon)[] Shortcuts =
        {
            ("OrderWindow", "주문관리", Pack + "Food/Icon_Popcorn_LP.png"),
            ("StockWindow", "재고관리", Pack + "Resources Items/Icon_Wheat_Flour_LP.png"),
            ("TheaterWindow", "상영관리", ClapperPath),
            ("EquipmentWindow", "매점장비", Pack + "Resources Items/Icon_Tools_Steel_LP.png"),
            ("StaffWindow", "인력고용", Pack + "Hands/Icon_Handshake_LP.png"),
        };

        [MenuItem("CinemaRush/바탕화면 아이콘 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

            DesktopScreen screen = null;
            foreach (var found in Resources.FindObjectsOfTypeAll<DesktopScreen>())
                if (found.gameObject.scene.IsValid()) screen = found;
            if (screen == null) throw new InvalidOperationException("씬에 DesktopScreen이 없습니다.");

            BakeClapper();

            var serialized = new SerializedObject(screen);
            var desktop = ((GameObject)serialized.FindProperty("desktop").objectReferenceValue).transform;
            var apps = serialized.FindProperty("apps");
            var old = desktop.Find(Container);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var container = Rect(desktop, Container);
            container.anchorMin = Vector2.zero;
            container.anchorMax = Vector2.one;
            container.offsetMin = container.offsetMax = Vector2.zero;
            // 창보다 뒤에 그려야 창이 아이콘을 덮는다.
            container.SetSiblingIndex(0);

            TMP_FontAsset font = null;
            for (int i = 0; i < Shortcuts.Length; i++)
            {
                var (windowName, label, icon) = Shortcuts[i];
                SerializedProperty app = null;
                for (int j = 0; j < apps.arraySize; j++)
                {
                    var element = apps.GetArrayElementAtIndex(j);
                    var window = (DesktopWindow)element.FindPropertyRelative("window").objectReferenceValue;
                    if (window.name != windowName) continue;
                    app = element;
                    if (font == null) font = window.transform.Find("TitleBar/Title").GetComponent<TMP_Text>().font;
                }
                if (app == null) throw new InvalidOperationException($"apps에 {windowName}이(가) 없습니다.");
                var sprite = Load<Sprite>(icon);
                app.FindPropertyRelative("shortcut").objectReferenceValue = Shortcut(container, windowName, label,
                    sprite, font, -16f - Spacing * i);
                TaskbarIcon((Button)app.FindPropertyRelative("icon").objectReferenceValue, sprite, i);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
            Debug.Log("DesktopShortcutBuilder: 바탕화면 아이콘을 만들었습니다. 씬을 저장하세요.");
        }

        private static Button Shortcut(RectTransform parent, string name, string label, Sprite sprite,
            TMP_FontAsset font, float y)
        {
            var root = Place(parent, name.Replace("Window", "Shortcut"), 12f, y, 140f, 128f);
            var background = root.gameObject.AddComponent<Image>();
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            // 평소에는 안 보이고, 올리거나 누를 때만 옅게 비친다.
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.18f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.32f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            var image = Place(root, "Icon", 26f, -4f, 88f, 88f).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            Label(root, "Shadow", label, font, 2f, -98f, new Color(0.04f, 0.08f, 0.16f, 0.75f));
            Label(root, "Label", label, font, 0f, -96f, Color.white);
            return button;
        }

        // 상태 표시줄도 바탕화면과 같은 그림을 쓴다. 색이 있는 그림이라 흰색으로 두고, 선 아이콘보다 조금 크게 그린다.
        private static void TaskbarIcon(Button button, Sprite sprite, int index)
        {
            // 버튼 묶음을 상태 표시줄 가운데에 놓는다.
            var slot = (RectTransform)button.transform;
            float width = TaskbarStep * (Shortcuts.Length - 1) + TaskbarWidth;
            slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 1f);
            slot.pivot = new Vector2(0f, 1f);
            slot.anchoredPosition = new Vector2(TaskbarStep * index - width * 0.5f, slot.anchoredPosition.y);
            slot.SetSiblingIndex(index);
            EditorUtility.SetDirty(slot);
            var image = button.transform.Find("Icon").GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            // 버튼 가운데에 둔다. 아래의 열림 표시와 겹치지 않게 조금 올린다.
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 2f);
            rect.sizeDelta = new Vector2(40f, 40f);
            EditorUtility.SetDirty(image);
            EditorUtility.SetDirty(image.rectTransform);
        }

        private static void Label(RectTransform parent, string name, string content, TMP_FontAsset font,
            float x, float y, Color color)
        {
            var text = Place(parent, name, x, y, 140f, 28f).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 19f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.text = content;
            text.raycastTarget = false;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            return rect;
        }

        // 왼쪽 위 기준으로 놓는다.
        private static RectTransform Place(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        // 아이콘 팩에 없는 슬레이트는 각진 모델로 만들어 찍는다.
        private static void BakeClapper()
        {
            var model = new LowPolyModel();
            Color dark = Hex("34313A"), white = Hex("EDE6DA");
            Prism(model, Box(-1f, -0.75f, 1f, 0.3f), 0.12f, dark, Quaternion.identity, Vector3.zero);
            for (int i = 0; i < 2; i++)
                Prism(model, Box(-0.85f, -0.15f - i * 0.3f, 0.85f, -0.08f - i * 0.3f), 0.02f, white,
                    Quaternion.identity, new Vector3(0f, 0f, -0.12f));
            Stick(model, Quaternion.identity, new Vector3(-1f, 0.31f, 0f), dark, white);
            Stick(model, Quaternion.Euler(0f, 0f, 20f), new Vector3(-1f, 0.66f, 0f), dark, white);
            model.Rotate(Quaternion.Euler(-14f, 24f, 0f));

            Directory.CreateDirectory(Path.GetDirectoryName(ClapperPath));
            File.WriteAllBytes(ClapperPath, ItemIconBaker.Render(model));
            AssetDatabase.ImportAsset(ClapperPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ClapperPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        // 여닫는 막대: 어두운 판에 흰 빗금 네 개.
        private static void Stick(LowPolyModel model, Quaternion rotation, Vector3 position, Color dark, Color white)
        {
            Prism(model, Box(0f, 0f, 2f, 0.3f), 0.14f, dark, rotation, position);
            for (int i = 0; i < 4; i++)
            {
                float x = 0.12f + i * 0.5f;
                Prism(model, new[]
                {
                    new Vector2(x, 0f), new Vector2(x + 0.22f, 0f), new Vector2(x + 0.4f, 0.3f), new Vector2(x + 0.18f, 0.3f),
                }, 0.16f, white, rotation, position);
            }
        }

        private static Vector2[] Box(float x0, float y0, float x1, float y1) =>
            new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };

        // 볼록 다각형을 앞뒤로 halfDepth만큼 두께를 준다.
        private static void Prism(LowPolyModel model, Vector2[] polygon, float halfDepth, Color color,
            Quaternion rotation, Vector3 position)
        {
            Vector3 At(Vector2 v, float z) => position + rotation * new Vector3(v.x, v.y, z);
            Vector2 middle = Vector2.zero;
            foreach (var v in polygon) middle += v / polygon.Length;
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 a = polygon[i], b = polygon[(i + 1) % polygon.Length];
                model.Quad(At(a, -halfDepth), At(b, -halfDepth), At(b, halfDepth), At(a, halfDepth), color,
                    rotation * (Vector3)((a + b) * 0.5f - middle));
                model.Triangle(At(middle, -halfDepth), At(a, -halfDepth), At(b, -halfDepth), color, rotation * Vector3.back);
                model.Triangle(At(middle, halfDepth), At(a, halfDepth), At(b, halfDepth), color, rotation * Vector3.forward);
            }
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException($"에셋이 없습니다: {path}");
            return asset;
        }
    }
}
