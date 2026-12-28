using CinemaRush.Core;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Ui = CinemaRush.EditorTools.SettlementUIBuilder;

namespace CinemaRush.EditorTools
{
    /// <summary>오른쪽 위 잔고 아래에 평판 별을 만든다. 다시 실행하면 지우고 새로 만든다.</summary>
    public static class ReputationStarsBuilder
    {
        private const string Name = "ReputationStars";
        private const string PackFolder = "Assets/Imported/Low Poly Icon Pack/Images/Icons/Coins/";
        private const float StarSize = 46f, StarStep = 38f;   // 팩 그림은 둘레에 여백이 있어 조금 겹쳐 놓는다.
        private const int Pieces = 5;

        [MenuItem("CinemaRush/평판 별 만들기")]
        public static void Build()
        {
            var hud = Ui.Find<EconomyHUD>();
            var gold = AssetDatabase.LoadAssetAtPath<Sprite>(PackFolder + "Icon_Star_Gold_LP.png");
            var silver = AssetDatabase.LoadAssetAtPath<Sprite>(PackFolder + "Icon_Star_Silver_LP.png");
            if (EditorApplication.isPlayingOrWillChangePlaymode || hud == null || gold == null || silver == null)
            {
                Debug.LogError("플레이 모드가 아닐 때 Cinema_Main 씬에서 실행하세요.");
                return;
            }

            // 숫자는 잔고 글자와 같은 모양으로 쓴다.
            var balance = (TMP_Text)new SerializedObject(hud).FindProperty("balanceText").objectReferenceValue;
            Ui.font = balance.font;

            // 예전의 숫자 글자는 지운다.
            foreach (var old in new[] { "Stars", Name })
            {
                var found = hud.transform.Find(old);
                if (found != null) Object.DestroyImmediate(found.gameObject);
            }

            var root = Ui.Node(Name, hud.transform);
            var corner = Vector2.one;
            Ui.At(root, corner, corner, 0f, -38f, StarStep * 4f + StarSize, StarSize);
            var view = root.gameObject.AddComponent<ReputationStarsUI>();

            var row = Ui.Node("Row", root);
            Ui.Stretch(row);
            var fills = new Object[5];
            var left = new Vector2(0f, 0.5f);
            var middle = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < fills.Length; i++)
            {
                float x = StarSize * 0.5f + StarStep * i;
                var back = Ui.Box($"Back{i}", row, Ui.Hex("6b7a99"), silver);
                Ui.At(back.rectTransform, left, middle, x, 0f, StarSize, StarSize);
                var fill = Ui.Box($"Fill{i}", row, Color.white, gold);
                Ui.At(fill.rectTransform, left, middle, x, 0f, StarSize, StarSize);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fills[i] = fill;
            }

            var value = Ui.Label("Value", root, "3.00", balance.fontSize, balance.color, TextAlignmentOptions.MidlineRight);
            Ui.At(value.rectTransform, left, new Vector2(1f, 0.5f), -4f, 0f, 90f, StarSize);

            var pieces = new Object[Pieces];
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = Ui.Box($"Piece{i}", root, Color.white, gold);
                Ui.At(piece.rectTransform, left, middle, 0f, 0f, 30f, 30f);
                piece.gameObject.SetActive(false);
                pieces[i] = piece.rectTransform;
            }

            var so = new SerializedObject(view);
            Ui.Set(so, "reputation", Ui.Find<ReputationManager>());
            Ui.Set(so, "row", row);
            Ui.Set(so, "value", value);
            Ui.SetArray(so, "fills", fills);
            Ui.SetArray(so, "pieces", pieces);
            so.ApplyModifiedPropertiesWithoutUndo();

            BuildDebugButtons();
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        // 패널 높이가 화면에 꽉 차서 줄을 늘리지 않고 분실물 줄에 함께 넣는다.
        private static void BuildDebugButtons()
        {
            var so = new SerializedObject(Ui.Find<DebugPanel>());
            var panel = ((GameObject)so.FindProperty("panel").objectReferenceValue).transform;
            panel.Find("LostItemHeader").GetComponent<TMP_Text>().text = "분실물 · 평판";
            var row = panel.Find("LostItemRow");
            var source = row.Find("CallOwnerButton").gameObject;
            for (int i = row.childCount - 1; i >= 0; i--)
                if (row.GetChild(i).gameObject != source) Object.DestroyImmediate(row.GetChild(i).gameObject);

            var steps = so.FindProperty("starSteps");
            var buttons = new Object[steps.arraySize];
            for (int i = 0; i < buttons.Length; i++)
            {
                var item = Object.Instantiate(source, row);
                item.name = $"Star{i}Button";
                item.GetComponentInChildren<TMP_Text>(true).text = "평판\n" + steps.GetArrayElementAtIndex(i).floatValue.ToString("+0.#;-0.#");
                buttons[i] = item.GetComponent<Button>();
            }
            Ui.Set(so, "reputation", Ui.Find<ReputationManager>());
            Ui.SetArray(so, "starButtons", buttons);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
