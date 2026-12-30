using System;
using System.Linq;
using CinemaRush.Core;
using CinemaRush.Interaction;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using CinemaRush.Tutorial;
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
    /// 3일차 튜토리얼(#147)을 만든다: 조건과 단계 데이터, 영업 준비 목록, 정산 화면 설명, 디버그 버튼.
    /// 다시 실행하면 단계 연결과 만들었던 UI를 새로 만든다. 단계의 안내 문구는 그대로 둔다.
    /// </summary>
    public static class FullDayTutorialBuilder
    {
        private const string Folder = "Assets/Data/Tutorial";
        private const string SequencePath = Folder + "/FullDaySequence.asset";
        private const string PrepListName = "PrepList";
        private const string DebugButtonName = "FullDayTutorialButton";
        private const int Day = 3;

        private struct Step
        {
            public string Id;
            public string Text;
            public string[] Highlights;
            public StepCondition Condition;
            public bool PrepList;
        }

        [MenuItem("CinemaRush/Build Day 3 Tutorial")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

            var tutorial = Find<TutorialManager>();
            var hud = Find<TutorialHUD>();
            var font = ((TMP_Text)new SerializedObject(hud).FindProperty("label").objectReferenceValue).font;
            var sprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name == "Semi Rounded");

            var prepList = BuildPrepList(hud.transform.parent, font, sprite);
            Set(tutorial, "fullDaySequence", BuildSequence());
            Set(tutorial, "prepList", prepList);
            BuildDebugButton(Find<DebugPanel>());

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(tutorial.gameObject.scene);
        }

        private static TutorialSequence BuildSequence()
        {
            var clockedIn = Load("Intro_ClockedIn");
            var ready = Condition<AllCondition>("Ready_all", so =>
            {
                var list = so.FindProperty("conditions");
                string[] names = { "Ready_monitor", "Ready_soda", "Ready_popper_power", "Ready_fryer_power", "Ready_computer" };
                list.arraySize = names.Length;
                for (int i = 0; i < names.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Load(names[i]);
            });
            var open = Load("DayOpen");
            var wait = Load("Wait_12s");
            var notice = Load("Wait_7s");
            var closing = Condition<DayStateCondition>("Day_Closing", so => so.FindProperty("state").enumValueIndex = (int)DayState.Closing);
            var settled = Condition<DayStateCondition>("Day_Settlement", so => so.FindProperty("state").enumValueIndex = (int)DayState.Settlement);

            var steps = new[]
            {
                new Step { Id = "D1", Condition = clockedIn,
                    Text = "3일차는 하루를 통째로 해 봐요. 출근 기계에서 [F]로 출근해요.",
                    Highlights = new[] { "attendance" } },
                new Step { Id = "D2", Condition = notice,
                    Text = "재고 구매, 상영관리, 매점 장비, 인력 고용은 관리 컴퓨터에서 알아서 해요.",
                    Highlights = new[] { "computer" } },
                new Step { Id = "D4", Condition = ready, PrepList = true,
                    Text = "영업 준비를 해요. 목록의 머신을 모두 켜요.",
                    Highlights = new[] { "monitor", "soda", "popper_power", "fryer_power" } },
                new Step { Id = "D5", Condition = open, PrepList = true,
                    Text = "준비 끝! 주문 모니터에서 [F]로 영업을 시작해요. 평소에는 모니터와 컴퓨터만 켜면 돼요.",
                    Highlights = new[] { "monitor" } },
                new Step { Id = "D6", Condition = wait,
                    Text = "이제 매점 주문과 상영관 업무를 함께 해요. 마감까지 힘내요!" },
                new Step { Id = "D7", Condition = closing, Text = "" },
                new Step { Id = "D8", Condition = settled,
                    Text = "영업이 끝났어요. 출근 기계에서 [F]로 퇴근해요.",
                    Highlights = new[] { "attendance" } },
            };

            var sequence = LoadOrCreate<TutorialSequence>(SequencePath);
            var target = new SerializedObject(sequence);
            var array = target.FindProperty("steps");
            array.arraySize = steps.Length;
            for (int i = 0; i < steps.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = BuildStep(steps[i]);
            // 하루 내내 겪는 날이라 위의 진행 바는 띄우지 않는다.
            target.FindProperty("stageNames").arraySize = 0;
            target.FindProperty("day").intValue = Day;
            target.FindProperty("runsClock").boolValue = true;
            target.ApplyModifiedPropertiesWithoutUndo();
            return sequence;
        }

        private static TutorialStep BuildStep(Step step)
        {
            var asset = LoadOrCreate<TutorialStep>($"{Folder}/Steps/Step_{step.Id}.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("id").stringValue = step.Id;
            var instruction = so.FindProperty("instruction");
            if (string.IsNullOrEmpty(instruction.stringValue)) instruction.stringValue = step.Text;
            var highlights = so.FindProperty("highlights");
            highlights.arraySize = step.Highlights?.Length ?? 0;
            for (int i = 0; i < highlights.arraySize; i++) highlights.GetArrayElementAtIndex(i).stringValue = step.Highlights[i];
            so.FindProperty("condition").objectReferenceValue = step.Condition;
            so.FindProperty("showPrepList").boolValue = step.PrepList;
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        // 화면 오른쪽 가운데. 가장자리의 방향 화살표를 가리지 않게 안쪽에 둔다. 영업에 필요한 줄을 위에, 선택인 머신을 아래에 둔다.
        private static PrepListUI BuildPrepList(Transform canvas, TMP_FontAsset font, Sprite sprite)
        {
            Remove(canvas, PrepListName);
            var root = Box(PrepListName, canvas, sprite, new Color(0.08f, 0.1f, 0.13f, 0.92f));
            Place(root.rectTransform, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(300f, 392f));
            var tutorialHud = canvas.Find("TutorialHUD");
            if (tutorialHud != null) root.transform.SetSiblingIndex(tutorialHud.GetSiblingIndex());

            var title = Label("Title", root.transform, font, "영업 준비", 28f, TextAlignmentOptions.Left);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(252f, 40f));
            title.color = new Color(1f, 0.82f, 0.25f);

            var all = Object.FindObjectsByType<MachineReadyState>(FindObjectsInactive.Exclude);
            // id가 없는 줄은 출근이다.
            (string name, string id, float y)[] items =
            {
                ("출근", null, -68f), ("주문 모니터", "monitor", -114f), ("관리 컴퓨터", "computer", -160f),
                ("소다타워", "soda", -244f), ("팝퍼기", "popper_power", -290f), ("튀김기", "fryer_power", -336f),
            };
            var header = Label("OptionalHeader", root.transform, font, "선택", 22f, TextAlignmentOptions.Left);
            Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -208f), new Vector2(252f, 30f));
            header.color = new Color(0.66f, 0.69f, 0.76f);

            var list = root.gameObject.AddComponent<PrepListUI>();
            var so = new SerializedObject(list);
            var rows = so.FindProperty("rows");
            rows.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var row = SettlementUIBuilder.Node($"Row{i}", root.transform);
                Place(row, new Vector2(0f, 1f), new Vector2(24f, items[i].y), new Vector2(252f, 40f));
                var box = Box("Box", row, sprite, Color.gray);
                Place(box.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
                var mark = Box("Mark", box.transform, sprite, Color.white);
                Place(mark.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
                var label = Label("Label", row, font, items[i].name, 26f, TextAlignmentOptions.Left);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(206f, 40f));

                var machines = items[i].id == null ? Array.Empty<MachineReadyState>() : all.Where(machine => machine.GetComponentsInChildren<TutorialTarget>(true)
                    .Any(target => target.Id == items[i].id)).ToArray();
                if (items[i].id != null && machines.Length == 0) throw new InvalidOperationException($"머신을 찾지 못했습니다: {items[i].id}");

                var entry = rows.GetArrayElementAtIndex(i);
                var array = entry.FindPropertyRelative("machines");
                array.arraySize = machines.Length;
                for (int m = 0; m < machines.Length; m++) array.GetArrayElementAtIndex(m).objectReferenceValue = machines[m];
                entry.FindPropertyRelative("box").objectReferenceValue = box;
                entry.FindPropertyRelative("mark").objectReferenceValue = mark.gameObject;
                entry.FindPropertyRelative("label").objectReferenceValue = label;
            }
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("optionalHeader").objectReferenceValue = header.gameObject;
            so.FindProperty("gameManager").objectReferenceValue = Find<GameManager>();
            so.FindProperty("attendance").objectReferenceValue = Find<AttendanceMachine>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return list;
        }

        private static void BuildDebugButton(DebugPanel debug)
        {
            var so = new SerializedObject(debug);
            var usher = (Button)so.FindProperty("usherTutorialButton").objectReferenceValue;
            Remove(usher.transform.parent, DebugButtonName);

            var button = Object.Instantiate(usher, usher.transform.parent);
            button.name = DebugButtonName;
            button.transform.SetSiblingIndex(usher.transform.GetSiblingIndex() + 1);
            button.GetComponentInChildren<TMP_Text>(true).text = "3일차 튜토리얼";
            so.FindProperty("fullDayTutorialButton").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Image Box(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = SettlementUIBuilder.Node(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string value, float size,
            TextAlignmentOptions alignment)
        {
            var text = SettlementUIBuilder.Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static StepCondition Load(string name) =>
            AssetDatabase.LoadAssetAtPath<StepCondition>($"{Folder}/Conditions/{name}.asset")
            ?? throw new InvalidOperationException($"조건 에셋이 없습니다: {name}");

        private static T Condition<T>(string name, Action<SerializedObject> setup) where T : StepCondition
        {
            var condition = LoadOrCreate<T>($"{Folder}/Conditions/{name}.asset");
            if (setup == null) return condition;
            var so = new SerializedObject(condition);
            setup(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return condition;
        }

        private static void Remove(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        private static T Find<T>() where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include).First();

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
