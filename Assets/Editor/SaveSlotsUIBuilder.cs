using System;
using CinemaRush.Core;
using CinemaRush.Data;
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
    /// 설정 창의 저장 슬롯 화면(출근 카드 꽂이, #33)을 만든다. 다시 실행하면 화면을 새로 만든다.
    /// </summary>
    public static class SaveSlotsUIBuilder
    {
        private const string Folder = "Assets/Sprites/UI/Save";
        private const string StampPath = "Assets/Sprites/UI/Settlement/Stamp_Ring.png";
        private const string Icons = "Assets/Imported/Low Poly Icon Pack/Images/Icons/";
        private const string ScreenName = "SaveSlots";
        private const string ButtonName = "SlotsButton";

        private static readonly Color Ink = new Color32(0x2c, 0x36, 0x42, 0xff);
        private static readonly Color Paper = new Color32(0xf4, 0xea, 0xd2, 0xff);
        private static readonly Color EmptyPaper = new Color32(0xb9, 0xb6, 0xae, 0xff);
        private static readonly Color Red = new Color32(0xb8, 0x48, 0x3e, 0xff);

        private static TMP_Text textSource;
        private static GameObject buttonSource;

        [MenuItem("CinemaRush/Build Save Slots UI")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

            var menu = Object.FindAnyObjectByType<SettingsMenuUI>(FindObjectsInactive.Include);
            var menuObject = new SerializedObject(menu);
            var panel = ((GameObject)menuObject.FindProperty("panel").objectReferenceValue).transform;
            var window = panel.Find("Window");
            textSource = window.Find("TopBar/Title").GetComponent<TMP_Text>();
            buttonSource = window.Find("ResetButton").gameObject;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Sprites/UI", "Save");
            var card = SettlementUIArt.TimeCard(Folder + "/TimeCard.png");
            var pocket = SettlementUIArt.CardPocket(Folder + "/CardPocket.png");
            var stamp = AssetDatabase.LoadAssetAtPath<Sprite>(StampPath);
            var star = Load(Icons + "Coins/Icon_Star_Gold_LP.png");

            var old = panel.Find(ScreenName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var oldButton = window.Find(ButtonName);
            if (oldButton != null) Object.DestroyImmediate(oldButton.gameObject);

            // 설정 창의 "다시 하기" 줄을 둘로 나눈다.
            var restart = (RectTransform)window.Find("RestartButton");
            restart.anchoredPosition = new Vector2(175f, restart.anchoredPosition.y);
            restart.sizeDelta = new Vector2(330f, restart.sizeDelta.y);
            var open = Button(window, ButtonName, new Vector2(0.5f, 0f), new Vector2(-175f, restart.anchoredPosition.y),
                restart.sizeDelta, "저장·불러오기", 26f);

            var screen = Rect(panel, ScreenName, Vector2.zero, Vector2.zero);
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            Image(screen, null, new Color(0.11f, 0.137f, 0.165f, 1f), true);

            var middle = new Vector2(0.5f, 0.5f);
            Label(screen, "Title", middle, new Vector2(0f, 330f), new Vector2(600f, 60f), "출근 카드", 44f, Color.white);
            var hint = Label(screen, "CannotSaveHint", middle, new Vector2(0f, 276f), new Vector2(600f, 36f),
                "저장은 마감 화면에서만 가능", 24f, new Color(0.69f, 0.74f, 0.8f));
            var close = Button(screen, "CloseButton", middle, new Vector2(0f, -360f), new Vector2(300f, 62f), "돌아가기", 26f);

            var cards = new SaveCardUI[SaveSystem.SlotCount];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = Card(screen, i, new Vector2((i - (cards.Length - 1) * 0.5f) * 236f, -30f), card, pocket, stamp, star);

            var ui = screen.gameObject.AddComponent<SaveSlotsUI>();
            var so = new SerializedObject(ui);
            Set(so, "menu", menu);
            Set(so, "saveSystem", Object.FindAnyObjectByType<SaveSystem>());
            Set(so, "characters", AssetDatabase.LoadAssetAtPath<PlayerCharacterSet>("Assets/Data/PlayerCharacterSet.asset"));
            Set(so, "closeButton", close);
            Set(so, "cannotSaveHint", hint.gameObject);
            var list = so.FindProperty("cards");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Set(menuObject, "slotsButton", open);
            Set(menuObject, "slotsScreen", screen.gameObject);
            menuObject.ApplyModifiedPropertiesWithoutUndo();
            screen.gameObject.SetActive(false);
            BuildSettlementButton(menu);
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        }

        // 마감 화면의 "다음 날" 버튼 왼쪽에 둔다.
        private static void BuildSettlementButton(SettingsMenuUI menu)
        {
            var settlement = Object.FindAnyObjectByType<SettlementUI>(FindObjectsInactive.Include);
            var settlementObject = new SerializedObject(settlement);
            var next = (RectTransform)((Button)settlementObject.FindProperty("nextButton").objectReferenceValue).transform;
            var old = next.parent.Find("SaveButton");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var rect = (RectTransform)Object.Instantiate(next.gameObject, next.parent, false).transform;
            rect.name = "SaveButton";
            rect.sizeDelta = new Vector2(240f, next.sizeDelta.y);
            rect.anchoredPosition = next.anchoredPosition - new Vector2((next.sizeDelta.x + rect.sizeDelta.x) * 0.5f + 30f, 0f);
            var label = rect.GetComponentInChildren<TMP_Text>();
            label.text = "저장";
            label.color = Color.white;
            rect.GetComponent<Image>().color = new Color32(0x51, 0x62, 0x7d, 0xff);

            Set(settlementObject, "saveButton", rect.GetComponent<Button>());
            Set(settlementObject, "settingsMenu", menu);
            settlementObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SaveCardUI Card(RectTransform screen, int slot, Vector2 position, Sprite card, Sprite pocket,
            Sprite stamp, Sprite star)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var size = new Vector2(SettlementUIArt.CardWidth, SettlementUIArt.CardHeight);
            var root = Rect(screen, $"Card{slot + 1}", position, size);
            Image(root, null, Color.clear, true);
            var body = Rect(root, "Body", Vector2.zero, size);

            var empty = Rect(body, "Empty", Vector2.zero, size);
            Image(empty, card, EmptyPaper, false);
            Label(empty, "Text", middle, new Vector2(0f, 40f), new Vector2(180f, 40f), "빈 카드", 28f, Ink);

            var filled = Rect(body, "Filled", Vector2.zero, size);
            Image(filled, card, Paper, false);
            var portrait = Image(Rect(filled, "Portrait", new Vector2(-3f, 92f), new Vector2(112f, 112f)), null, Color.white, false);
            portrait.preserveAspect = true;
            var nickname = Label(filled, "Nickname", middle, new Vector2(-3f, 20f), new Vector2(180f, 30f), "닉네임", 22f, Ink);
            var day = Label(filled, "Day", middle, new Vector2(-3f, -18f), new Vector2(180f, 46f), "1일차", 38f, Ink);
            var balance = Label(filled, "Balance", middle, new Vector2(-3f, -56f), new Vector2(180f, 30f), "0원", 22f, Ink);
            Image(Rect(filled, "StarIcon", new Vector2(-28f, -87f), new Vector2(30f, 30f)), star, Color.white, false);
            var stars = Label(filled, "Stars", middle, new Vector2(14f, -87f), new Vector2(48f, 30f), "3.0", 22f, Ink);
            var date = Label(filled, "Date", middle, new Vector2(-3f, -118f), new Vector2(180f, 26f), "", 17f,
                new Color(Ink.r, Ink.g, Ink.b, 0.7f));

            Label(body, "Number", middle, new Vector2(-3f, 172f), new Vector2(100f, 30f), $"No.{slot + 1}", 22f, Ink);

            var current = Rect(body, "Current", new Vector2(52f, 138f), new Vector2(84f, 84f));
            current.localEulerAngles = new Vector3(0f, 0f, 14f);
            Image(current, stamp, Red, false);
            Label(current, "Text", middle, Vector2.zero, new Vector2(80f, 30f), "사용 중", 19f, Red);

            // 주머니는 움직이지 않고 카드 아랫부분을 가린다. 버튼은 주머니 위에 둔다.
            var holder = Rect(root, "Pocket", new Vector2(0f, -176f),
                new Vector2(SettlementUIArt.PocketWidth, SettlementUIArt.PocketHeight));
            Image(holder, pocket, Color.white, false);

            var save = Button(root, "SaveButton", middle, new Vector2(-50f, -240f), new Vector2(96f, 48f), "저장", 20f);
            var load = Button(root, "LoadButton", middle, new Vector2(50f, -240f), new Vector2(96f, 48f), "불러오기", 20f);
            load.GetComponent<Image>().color = Red;

            var ui = root.gameObject.AddComponent<SaveCardUI>();
            var so = new SerializedObject(ui);
            Set(so, "body", body);
            Set(so, "saveButton", save);
            Set(so, "saveText", save.GetComponentInChildren<TMP_Text>());
            Set(so, "loadButton", load);
            Set(so, "loadText", load.GetComponentInChildren<TMP_Text>());
            Set(so, "filled", filled.gameObject);
            Set(so, "empty", empty.gameObject);
            Set(so, "currentStamp", current);
            Set(so, "portrait", portrait);
            Set(so, "nicknameText", nickname);
            Set(so, "dayText", day);
            Set(so, "balanceText", balance);
            Set(so, "starsText", stars);
            Set(so, "dateText", date);
            so.ApplyModifiedPropertiesWithoutUndo();
            return ui;
        }

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path)
            ?? throw new InvalidOperationException("없는 그림: " + path);

        private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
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

        private static TMP_Text Label(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            string text, float fontSize, Color color)
        {
            var label = Object.Instantiate(textSource.gameObject, parent, false).GetComponent<TMP_Text>();
            label.name = name;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static Button Button(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            string text, float fontSize)
        {
            var rect = (RectTransform)Object.Instantiate(buttonSource, parent, false).transform;
            rect.name = name;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = rect.GetComponentInChildren<TMP_Text>();
            label.text = text;
            label.fontSize = fontSize;
            return rect.GetComponent<Button>();
        }

        private static void Set(SerializedObject target, string field, Object value)
        {
            if (value == null) throw new InvalidOperationException("연결할 것이 없습니다: " + field);
            target.FindProperty(field).objectReferenceValue = value;
        }
    }
}
