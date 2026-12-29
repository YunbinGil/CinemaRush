using System;
using System.Collections.Generic;
using System.Linq;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Intro;
using CinemaRush.Player;
using CinemaRush.Screening;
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
    /// 2일차 어셔 튜토리얼(#141)을 만든다: 설정과 단계 데이터, 진행 컴포넌트, 강조 대상,
    /// 검표 창의 점장 말, 디버그 버튼.
    /// 다시 실행하면 단계 데이터와 만들었던 UI를 새로 만든다. 단계의 안내 문구와 설정 에셋의 값은 그대로 둔다.
    /// </summary>
    public static class UsherTutorialBuilder
    {
        private const string Folder = "Assets/Data/Tutorial";
        private const string SettingsPath = "Assets/Data/UsherTrainingSettings.asset";
        private const string MoviePath = "Assets/Data/Movies/Movie_red_alley.asset";
        private const string SequencePath = Folder + "/UsherSequence.asset";
        private const string FeedbackName = "Feedback";
        private const string DebugButtonName = "UsherTutorialButton";


        private struct Step
        {
            public string Id;
            public string Text;
            public string[] Highlights;
            public StepCondition Condition;
            public StepAction Action;
            public int Stage;
            /// <summary>문구의 {0}에 평소 온도 범위를 넣는다.</summary>
            public ScreeningCheckSettings Values;
        }

        [MenuItem("CinemaRush/Build Usher Tutorial")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

            var settings = LoadOrCreate<UsherTrainingSettings>(SettingsPath, asset =>
                Set(asset, "movie", AssetDatabase.LoadAssetAtPath<MovieData>(MoviePath)));
            var sequence = BuildSequence();

            var tutorial = Find<TutorialManager>();
            var training = BuildTraining(tutorial, settings);
            Set(tutorial, "usherSequence", sequence);
            Set(tutorial, "usher", training);
            BuildTargets(training);
            BuildFeedback(Find<AgeCheckMinigame>());
            BuildDebugButton(Find<DebugPanel>());

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(tutorial.gameObject.scene);
        }

        private static TutorialSequence BuildSequence()
        {
            var clockedIn = AssetDatabase.LoadAssetAtPath<StepCondition>(Folder + "/Conditions/Intro_ClockedIn.asset");
            StepCondition When(UsherCondition.Milestone milestone)
            {
                var condition = LoadOrCreate<UsherCondition>($"{Folder}/Conditions/Usher_{milestone}.asset", null);
                var so = new SerializedObject(condition);
                so.FindProperty("milestone").enumValueIndex = (int)milestone;
                so.ApplyModifiedPropertiesWithoutUndo();
                return condition;
            }

            var normal = AssetDatabase.LoadAssetAtPath<ScreeningCheckSettings>("Assets/Data/ScreeningCheckSettings.asset");
            var steps = new[]
            {
                new Step { Id = "U1", Stage = 1, Condition = clockedIn,
                    Text = "2일차는 상영관 업무를 배워요. 출근 기계에서 [F]로 출근해요.",
                    Highlights = new[] { "attendance" } },
                new Step { Id = "U2", Stage = 2, Action = StepAction.OpenShow,
                    Condition = When(UsherCondition.Milestone.AtCheckpoint),
                    Text = "1관에 청불 영화가 있어요. 입구의 검표 자리에 서요.",
                    Highlights = new[] { "checkpoint" } },
                new Step { Id = "U3", Stage = 2,
                    Condition = When(UsherCondition.Milestone.AllSeated),
                    Text = "손님을 보고 [E]로 표와 신분증을 확인해요. 만 19세 이상이고 본인일 때만 들여보내요." },
                new Step { Id = "U4", Stage = 3, Condition = When(UsherCondition.Milestone.HasTools),
                    Text = "손님이 모두 들어갔어요. 무전기와 온도계를 [E]로 챙겨요.",
                    Highlights = new[] { "radio", "thermometer" } },
                new Step { Id = "U5", Stage = 3, Action = StepAction.StartScreening,
                    Condition = When(UsherCondition.Milestone.Measured),
                    Text = "상영이 시작됐어요. 1관에서 [R]로 온도계를 들고 [좌클릭]으로 온도를 재요. 평소는 {0}예요.",
                    Values = normal },
                new Step { Id = "U6", Stage = 3, Condition = When(UsherCondition.Milestone.Reported),
                    Text = "온도가 높아요. 무전기를 들고 [F]로 점검표를 연 뒤 숫자키 [2]로 '온도'를 골라 [F]로 보내요." },
                new Step { Id = "U6_1", Stage = 3, Condition = When(UsherCondition.Milestone.TemperatureFixed),
                    Text = "직원 통로 문([F])으로 가면 콘솔실이 가까워요. 1관 온도조절기를 ▲▼ [좌클릭]해 {0}로 맞춰요.",
                    Values = normal, Highlights = new[] { "staff_door", "thermostat" } },
                new Step { Id = "U6_2", Stage = 3, Action = StepAction.AwaitRecheck,
                    Condition = When(UsherCondition.Milestone.Rechecked),
                    Text = "1관에 돌아가 온도가 내려갔는지 다시 재요." },
                new Step { Id = "U7", Stage = 4, Action = StepAction.RaiseFault,
                    Condition = When(UsherCondition.Milestone.FaultFixed),
                    Text = "화면이 녹색이 됐어요, 영사기 고장이에요! 콘솔실의 1관 스위치를 [좌클릭]으로 올려요.",
                    Highlights = new[] { "projector_switch" } },
                new Step { Id = "U8", Stage = 5, Action = StepAction.EndShow,
                    Condition = When(UsherCondition.Milestone.HasBroom),
                    Text = "상영이 끝났어요. 무전기와 온도계를 거치대에 [C]로 꽂고 빗자루를 챙겨요.",
                    Highlights = new[] { "tool_dock", "broom" } },
                new Step { Id = "U9", Stage = 5, Condition = When(UsherCondition.Milestone.SeatsClean),
                    Text = "1관 좌석을 치워요. 바닥은 [E]로 쓸고, 어린이 시트는 주워서 시트 보관함에 [C]로 꽂아요.",
                    Highlights = new[] { "leftovers", "sheet_rack" } },
                new Step { Id = "U10", Stage = 5, Condition = When(UsherCondition.Milestone.LostStored),
                    Text = "분실물은 주워서 매점 분실물 보관함에 [F]로 넣어요.",
                    Highlights = new[] { "lost_item", "lost_box" } },
                new Step { Id = "U11", Stage = 6, Action = StepAction.AllowClockOut, Condition = When(UsherCondition.Milestone.DayEnded),
                    Text = "오늘 교육은 끝이에요. 출근 기계에서 [F]로 퇴근해요.",
                    Highlights = new[] { "attendance" } },
            };

            var assets = steps.Select(BuildStep).ToArray();
            var sequence = LoadOrCreate<TutorialSequence>(SequencePath, null);
            var list = new SerializedObject(sequence);
            SetArray(list.FindProperty("steps"), assets);
            list.ApplyModifiedPropertiesWithoutUndo();
            return sequence;
        }

        private static TutorialStep BuildStep(Step step)
        {
            var asset = LoadOrCreate<TutorialStep>($"{Folder}/Steps/Step_{step.Id}.asset", null);
            var so = new SerializedObject(asset);
            so.FindProperty("id").stringValue = step.Id;
            // 에셋에서 손본 문구(줄 바꿈 포함)는 다시 만들어도 남긴다.
            var instruction = so.FindProperty("instruction");
            if (string.IsNullOrEmpty(instruction.stringValue)) instruction.stringValue = step.Text;
            var highlights = so.FindProperty("highlights");
            highlights.arraySize = step.Highlights?.Length ?? 0;
            for (int i = 0; i < highlights.arraySize; i++) highlights.GetArrayElementAtIndex(i).stringValue = step.Highlights[i];
            var values = so.FindProperty("values");
            values.arraySize = step.Values == null ? 0 : 1;
            if (step.Values != null)
            {
                var value = values.GetArrayElementAtIndex(0);
                value.FindPropertyRelative("kind").enumValueIndex = (int)TutorialStep.ValueKind.NormalTemperature;
                value.FindPropertyRelative("source").objectReferenceValue = step.Values;
            }
            so.FindProperty("condition").objectReferenceValue = step.Condition;
            so.FindProperty("action").enumValueIndex = (int)step.Action;
            so.FindProperty("stage").intValue = step.Stage;
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static UsherTraining BuildTraining(TutorialManager tutorial, UsherTrainingSettings settings)
        {
            var training = tutorial.GetComponent<UsherTraining>();
            if (training == null) training = tutorial.gameObject.AddComponent<UsherTraining>();
            Set(training, "settings", settings);
            Set(training, "gameManager", Find<GameManager>());
            Set(training, "screening", Find<ScreeningManager>());
            Set(training, "entryQueue", Find<EntryQueue>());
            Set(training, "checkpoint", Find<TicketCheckpoint>());
            Set(training, "checks", Find<ScreeningCheckManager>());
            Set(training, "incidents", Find<IncidentManager>());
            Set(training, "cleaning", Find<CleaningManager>());
            Set(training, "lostItems", Find<LostItemManager>());
            Set(training, "machine", Find<AttendanceMachine>());
            Set(training, "hands", Find<PlayerHands>());
            return training;
        }

        private static void BuildTargets(UsherTraining training)
        {
            var room = new SerializedObject(Find<ScreeningManager>()).FindProperty("rooms")
                .GetArrayElementAtIndex(training.Settings.Room).objectReferenceValue;
            var projectorSwitch = Object.FindObjectsByType<ControlPanelSwitch>(FindObjectsInactive.Include)
                .First(item => new SerializedObject(item).FindProperty("room").objectReferenceValue == room);
            var docks = Object.FindObjectsByType<ToolDock>(FindObjectsInactive.Include);

            Target(Find<TicketCheckpoint>(), "checkpoint");
            Target(Find<Radio>(), "radio");
            Target(Find<Thermometer>(), "thermometer");
            Target(projectorSwitch, "projector_switch");
            Target(Object.FindObjectsByType<Thermostat>(FindObjectsInactive.Include)
                .First(item => item.Room == (ScreenRoom)room), "thermostat");
            // 상영관 복도에서 콘솔실 뒷문으로 이어지는 지름길의 입구
            var staffDoor = GameObject.Find("Hallway and Screens/StaffCorridor/Door_StaffOnly");
            Target(staffDoor.transform, "staff_door");
            Target(Find<Broom>(), "broom");
            Target(docks.First(dock => dock.name == "ToolDock"), "tool_dock");
            Target(Find<SheetRack>(), "sheet_rack");
            // 보관함 안쪽에는 그릴 메시가 없으므로 상자 전체를 가리킨다.
            Target(Find<LostAndFoundBox>().transform.parent, "lost_box");
        }

        private static void Target(Component owner, string id)
        {
            var target = owner.GetComponent<TutorialTarget>();
            if (target == null) target = owner.gameObject.AddComponent<TutorialTarget>();
            Set(target, "id", id);
            if (owner.GetComponent<HighlightEffect>() == null) owner.gameObject.AddComponent<HighlightEffect>();
        }

        // 표와 신분증을 가리지 않게 책상 바로 위에 점장의 말을 띄운다.
        private static void BuildFeedback(AgeCheckMinigame minigame)
        {
            var so = new SerializedObject(minigame);
            var panel = ((GameObject)so.FindProperty("panel").objectReferenceValue).transform;
            var rule = (TMP_Text)so.FindProperty("ruleText").objectReferenceValue;
            Remove(panel, FeedbackName);

            var box = SettlementUIBuilder.Node(FeedbackName, panel);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            var ruleArea = (RectTransform)rule.transform;
            var ruleTop = panel.InverseTransformPoint(ruleArea.TransformPoint(new Vector3(0f, ruleArea.rect.yMax))).y;
            box.anchoredPosition = new Vector2(0f, ruleTop - ((RectTransform)panel).rect.yMin + 40f);
            box.sizeDelta = new Vector2(900f, 64f);
            var background = box.gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.1f, 0.13f, 0.95f);
            background.raycastTarget = false;

            var text = Text("Text", box, rule.font, string.Empty, 28f);
            var area = (RectTransform)text.transform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(16f, 4f);
            area.offsetMax = new Vector2(-16f, -4f);
            text.color = new Color(1f, 0.82f, 0.05f);

            so.FindProperty("feedbackBox").objectReferenceValue = box.gameObject;
            so.FindProperty("feedbackText").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
            box.gameObject.SetActive(false);
        }

        private static void BuildDebugButton(DebugPanel debug)
        {
            var so = new SerializedObject(debug);
            var skip = (Button)so.FindProperty("tutorialSkipButton").objectReferenceValue;
            Remove(skip.transform.parent, DebugButtonName);

            var button = Object.Instantiate(skip, skip.transform.parent);
            button.name = DebugButtonName;
            button.transform.SetSiblingIndex(skip.transform.GetSiblingIndex() + 1);
            button.GetComponentInChildren<TMP_Text>(true).text = "2일차 튜토리얼";
            so.FindProperty("usherTutorialButton").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, string value, float size)
        {
            var text = SettlementUIBuilder.Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static void Remove(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        private static T Find<T>() where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include).First();

        private static T LoadOrCreate<T>(string path, Action<T> initialize) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            initialize?.Invoke(asset);
            return asset;
        }

        private static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (value is string text) property.stringValue = text;
            else property.objectReferenceValue = (Object)value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty array, IReadOnlyList<Object> values)
        {
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
