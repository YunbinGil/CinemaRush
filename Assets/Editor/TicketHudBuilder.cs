using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;
using Ui = CinemaRush.EditorTools.SettlementUIBuilder;
using Art = CinemaRush.EditorTools.SettlementUIArt;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 오른쪽 위 잔고·평점 HUD. 발권기에서 내려온 표 한 장에 평판 별과 잔고를 적는다.
    /// 다시 실행하면 지우고 새로 만든다.
    /// </summary>
    public static class TicketHudBuilder
    {
        private const string Folder = "Assets/Sprites/UI/Hud";
        private const string PackFolder = "Assets/Imported/Low Poly Icon Pack/Images/Icons/Coins/";
        private const float TicketWidth = 300f, TicketHeight = 130f, HeaderHeight = 56f;
        private const float SlotWidth = 340f, SlotHeight = 40f, SlipHeight = 58f;
        private const float Depth = 6f;
        private const float StarSize = 42f, StarStep = 33f;   // 팩 그림은 둘레에 여백이 있어 조금 겹쳐 놓는다.
        private const int Pieces = 5;

        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 Left = new Vector2(0f, 0.5f);
        private static readonly Vector2 Right = new Vector2(1f, 0.5f);

        [MenuItem("CinemaRush/잔고·평점 HUD 만들기")]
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

            var balanceSource = (TMP_Text)new SerializedObject(hud).FindProperty("balanceText").objectReferenceValue;
            var font = balanceSource.font;
            Ui.font = font;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Sprites/UI", "Hud");
            var paper = Bake("Ticket", TicketWidth, TicketHeight, Depth, Ui.Hex("f7e9c4"), 21, HeaderHeight + 2f);
            var header = Bake("Header", TicketWidth - Depth, HeaderHeight, 0f, Ui.Hex("1f5c5a"), 22, -1f);
            var slip = Bake("Slip", TicketWidth, SlipHeight, Depth, Ui.Hex("fff4d8"), 23, 4f);
            var slot = Art.Save(Folder + "/Slot.png",
                Art.Shoot(SlotModel(), new Rect(0f, 0f, SlotWidth, SlotHeight), Ui.Hex("3a3644")));
            var popupLook = PopupMaterial(font);

            for (int i = hud.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(hud.transform.GetChild(i).gameObject);
            var rect = (RectTransform)hud.transform;
            Ui.At(rect, Vector2.one, Vector2.one, -24f, -14f, SlotWidth, 180f);

            // 평점이 바뀌면 통째로 흔들리고, 돈을 벌면 표만 커진다.
            var body = Ui.Node("Body", hud.transform);
            Ui.At(body, TopCenter, TopCenter, 0f, 0f, SlotWidth, 180f);

            var ticket = Ui.Node("Ticket", body);
            Ui.At(ticket, TopCenter, TopCenter, 0f, -36f, TicketWidth, TicketHeight);
            var sheet = Ui.Box("Paper", ticket, Color.white, paper);
            Ui.Stretch(sheet.rectTransform);
            var band = Ui.Box("Header", ticket, Color.white, header);
            Ui.At(band.rectTransform, TopCenter, TopCenter, -Depth * 0.5f, 0f, TicketWidth - Depth, HeaderHeight);

            var fills = new Object[5];
            for (int i = 0; i < fills.Length; i++)
            {
                float x = 10f + StarSize * 0.5f + StarStep * i;
                var back = Ui.Box($"Back{i}", band.transform, Ui.Hex("2f6e6b"), silver);
                Ui.At(back.rectTransform, Left, Middle, x, -5f, StarSize, StarSize);
                var fill = Ui.Box($"Fill{i}", band.transform, Color.white, gold);
                Ui.At(fill.rectTransform, Left, Middle, x, -5f, StarSize, StarSize);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fills[i] = fill;
            }
            var value = Ui.Label("Value", band.transform, "3.00", 32f, Color.white, TextAlignmentOptions.MidlineRight);
            Ui.At(value.rectTransform, Right, Right, -14f, -3f, 90f, 44f);

            var ink = Ui.Hex("3a2418");
            var caption = Ui.Label("Caption", ticket, "잔고", 24f, Ui.Hex("6e3f17"), TextAlignmentOptions.MidlineLeft);
            Ui.At(caption.rectTransform, new Vector2(0f, 1f), Left, 18f, -(HeaderHeight + 36f), 60f, 30f);
            var balance = Ui.Label("Balance", ticket, "0원", 42f, ink, TextAlignmentOptions.MidlineRight);
            Ui.At(balance.rectTransform, Vector2.one, Right, -18f - Depth, -(HeaderHeight + 34f), 210f, 56f);
            balance.fontStyle = FontStyles.Bold;
            // 큰 금액은 캡션을 덮지 않게 글자를 줄인다.
            balance.enableAutoSizing = true;
            balance.fontSizeMin = 24f;
            balance.fontSizeMax = 42f;
            balance.textWrappingMode = TextWrappingModes.NoWrap;

            // 뽑히는 표는 잔고 칸 아래에서 나온다. 별과 잔고를 가리지 않는다.
            var mouth = Ui.Node("Mouth", body);
            Ui.At(mouth, TopCenter, TopCenter, 0f, -160f, 460f, 420f);
            mouth.gameObject.AddComponent<RectMask2D>();
            var stub = Ui.Box("Slip", mouth, Color.white, slip);
            Ui.At(stub.rectTransform, TopCenter, TopCenter, 0f, 0f, TicketWidth, SlipHeight);
            var stubAlpha = stub.gameObject.AddComponent<CanvasGroup>();
            stubAlpha.blocksRaycasts = false;
            var amount = Ui.Label("Amount", stub.transform, "+0원", 34f, Ui.Hex("2e7d32"), TextAlignmentOptions.Center);
            Ui.Stretch(amount.rectTransform);
            amount.fontStyle = FontStyles.Bold;
            stub.gameObject.SetActive(false);

            var machine = Ui.Box("Slot", body, Color.white, slot);
            Ui.At(machine.rectTransform, TopCenter, TopCenter, 0f, 0f, SlotWidth, SlotHeight);

            var popup = Ui.Label("Popup", body, "▲ 0.00", 34f, Color.white, TextAlignmentOptions.Center);
            Ui.At(popup.rectTransform, TopCenter, TopCenter, 0f, -224f, 240f, 44f);
            popup.fontStyle = FontStyles.Bold;
            popup.fontSharedMaterial = popupLook;
            popup.gameObject.SetActive(false);

            var pieces = new Object[Pieces];
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = Ui.Box($"Piece{i}", body, Color.white, gold);
                Ui.At(piece.rectTransform, Left, Middle, 0f, 0f, 30f, 30f);
                piece.gameObject.SetActive(false);
                pieces[i] = piece.rectTransform;
            }

            var money = new SerializedObject(hud);
            Ui.Set(money, "balanceText", balance);
            Ui.Set(money, "ticket", ticket);
            Ui.Set(money, "slip", stub.rectTransform);
            Ui.Set(money, "slipAlpha", stubAlpha);
            Ui.Set(money, "slipText", amount);
            money.ApplyModifiedPropertiesWithoutUndo();

            var view = hud.TryGetComponent(out ReputationStarsUI found) ? found : hud.gameObject.AddComponent<ReputationStarsUI>();
            var so = new SerializedObject(view);
            Ui.Set(so, "reputation", Ui.Find<ReputationManager>());
            Ui.Set(so, "row", body);
            Ui.Set(so, "value", value);
            Ui.Set(so, "popup", popup);
            Ui.SetArray(so, "fills", fills);
            Ui.SetArray(so, "pieces", pieces);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        // 밝은 벽 앞에서도 읽히게 증감 글자에는 어두운 테두리를 두른다.
        private static Material PopupMaterial(TMP_FontAsset font)
        {
            const string path = Folder + "/HudPopup.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, path);
            }
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor(ShaderUtilities.ID_OutlineColor, Ui.Hex("1d1a2e"));
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static Sprite Bake(string name, float width, float height, float depth, Color color, int seed, float dash) =>
            Art.Save($"{Folder}/{name}.png",
                Art.Shoot(PaperModel(width, height, depth, seed, dash), new Rect(0f, 0f, width, height), color));

        // 살짝 각진 두꺼운 종이. dash가 0 이상이면 위에서 그만큼 내려온 곳에 절취선을 긋는다.
        private static LowPolyModel PaperModel(float width, float height, float depth, int seed, float dash)
        {
            var model = new LowPolyModel();
            var random = new Random(seed);
            var paper = new Color(0.8f, 0.8f, 0.8f);
            float right = width - depth, bottom = depth;
            const int columns = 4;
            var grid = new Vector3[columns + 1, 3];
            for (int i = 0; i <= columns; i++)
                for (int j = 0; j < 3; j++)
                {
                    bool edge = i == 0 || i == columns || j != 1;
                    grid[i, j] = new Vector3(right * i / columns + (edge ? 0f : Art.Wobble(random, 16f)),
                        Mathf.Lerp(bottom, height, j / 2f), edge ? 0f : Art.Wobble(random, 3f));
                }
            for (int i = 0; i < columns; i++)
                for (int j = 0; j < 2; j++)
                    Art.Facets(model, paper, random, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);
            if (depth > 0f)
                Art.Sides(model, new Color(0.55f, 0.55f, 0.55f), new List<Vector3>
                    { new(0f, bottom, 0f), new(right, bottom, 0f), new(right, height, 0f), new(0f, height, 0f) },
                    new Vector3(depth, -depth, depth));
            if (dash < 0f) return model;
            var line = new Color(0.45f, 0.4f, 0.32f);
            for (float x = 12f; x < right - 16f; x += 18f)
                Art.Box(model, line, new Vector3(x + 5f, height - dash, -7f), new Vector3(5f, 1.5f, 1f));
            return model;
        }

        // 표가 나오는 입이 뚫린 발권기.
        private static LowPolyModel SlotModel()
        {
            var model = new LowPolyModel();
            var random = new Random(24);
            var metal = new Color(0.8f, 0.8f, 0.8f);
            const float right = SlotWidth - 8f, bottom = 8f;
            Art.Facets(model, metal, random, new Vector3(0f, bottom, 0f), new Vector3(right * 0.45f, bottom, -4f),
                new Vector3(right * 0.45f, SlotHeight, 0f), new Vector3(0f, SlotHeight, 0f));
            Art.Facets(model, metal, random, new Vector3(right * 0.45f, bottom, -4f), new Vector3(right, bottom, 0f),
                new Vector3(right, SlotHeight, 0f), new Vector3(right * 0.45f, SlotHeight, 0f));
            Art.Sides(model, new Color(0.5f, 0.5f, 0.5f), new List<Vector3>
                { new(0f, bottom, 0f), new(right, bottom, 0f), new(right, SlotHeight, 0f), new(0f, SlotHeight, 0f) },
                new Vector3(8f, -8f, 8f));
            Art.Box(model, new Color(0.08f, 0.08f, 0.08f), new Vector3(right * 0.5f, 17f, -8f), new Vector3(150f, 4f, 2f));
            return model;
        }
    }
}
