using System;
using System.Collections.Generic;
using System.IO;
using CinemaRush.Core;
using CinemaRush.Orders;
using CinemaRush.Player;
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
    /// 일일 정산 화면(Settlement Canvas)과 거기 쓰는 그림을 만들고 Systems에 SettlementManager를 붙인다.
    /// 다시 실행하면 캔버스를 지우고 새로 만들므로 씬에서 손본 배치는 사라진다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // 정적 값은 실행할 때마다 다시 읽는다.
    public static class SettlementUIBuilder
    {
        private const string CanvasName = "Settlement Canvas";
        private const string SpriteFolder = "Assets/Sprites/UI/Settlement";
        private const string FontPath = "Assets/Imported/Fonts/NanumGothicBold SDF.asset";
        private const string RoundedPath = "Assets/Imported/GUIPack-Clean&Minimalist/Demo/Sprites/Shapes/Semi Rounded/Semi Rounded.png";
        private const string PackFolder = "Assets/Imported/Low Poly Icon Pack/Images/Icons/";
        private const int SortingOrder = 50;   // HUD 위, 설정 창(100) 아래
        private const int FacePool = 24;
        private const float PaperWidth = 480f;
        private const int MemoKinds = 3;       // 모양이 다른 메모지 수
        private const float StarSize = 62f;
        private const float StarStep = 53f;    // 팩의 별 그림은 둘레에 여백이 있어 조금 겹쳐 놓는다.

        private static readonly Color Background = Hex("151a22");
        private static readonly Color Card = Hex("2c3642");
        private static readonly Color Line_ = Hex("3d4a5a");
        private static readonly Color Muted = Hex("8ea0ba");
        private static readonly Color Bright = Hex("eef2f7");
        private static readonly Color Gold = Hex("f2c14e");
        private static readonly Color Paper = Hex("f6f1e4");
        private static readonly Color Ink = Hex("2b2a27");
        private static readonly Color FadedInk = Hex("6b665c");
        private static readonly Color DashInk = Hex("b8b2a4");

        // 문구와 그림(아이콘 팩 경로, 팩에 없으면 구운 그림 이름). 위에서부터 메모가 붙는 순서다.
        private static readonly (IncidentType type, string title, string icon)[] Incidents =
        {
            (IncidentType.ProjectorFault, "영사 고장", "Electronics/Icon_Camera_Tv_LP"),
            (IncidentType.ScreeningCheck, "상영관 점검", "Tools/Icon_Magnifying_Glass_LP"),
            (IncidentType.RudeCustomer, "진상 손님", "Tools/Icon_Megaphone_LP"),
            (IncidentType.AgeCheck, "청불 검표", "Tools/Icon_Magnifying_Glass_LP"),
            (IncidentType.LostCustomer, "길 잃은 손님", "Tools/Icon_Map_LP"),
            (IncidentType.RefillComplaint, "컴플레인 리필", "Food/Icon_Cup_Drink_LP"),
            (IncidentType.SeatCleaning, "좌석 청소", "Broom"),
            (IncidentType.LostItem, "분실물", "Survival/Icon_Backbag_LP"),
        };

        internal static TMP_FontAsset font;
        private static Sprite rounded;

        [MenuItem("CinemaRush/정산 화면 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("플레이 모드가 아닐 때 실행하세요.");
                return;
            }

            var systems = GameObject.Find("Systems");
            var uiRoot = GameObject.Find("UI");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
            var orderManager = Find<OrderManager>();
            if (systems == null || uiRoot == null || font == null || rounded == null || orderManager == null)
            {
                Debug.LogError("Systems/UI 오브젝트나 글꼴, 그림, OrderManager를 찾지 못했습니다. Cinema_Main 씬에서 실행하세요.");
                return;
            }

            var sprites = MakeSprites();
            foreach (var pair in sprites)
                if (pair.Value == null)
                {
                    Debug.LogError($"정산 화면 그림 {pair.Key}을(를) 만들거나 읽지 못했습니다.");
                    return;
                }

            var settlement = Component<SettlementManager>(systems);
            Wire(settlement,
                ("gameManager", Find<GameManager>()),
                ("economy", Find<EconomyManager>()),
                ("reputation", Find<ReputationManager>()),
                ("orderManager", orderManager));

            var old = uiRoot.transform.Find(CanvasName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var canvasRect = Node(CanvasName, uiRoot.transform);
            var root = canvasRect.gameObject;
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            var view = root.AddComponent<SettlementUI>();
            var so = new SerializedObject(view);

            Set(so, "settlement", settlement);
            Set(so, "gameManager", Find<GameManager>());
            Set(so, "playerController", Find<PlayerController>());
            Set(so, "playerInteractor", Find<PlayerInteractor>());
            Set(so, "billUI", Find<BillUI>());
            Set(so, "debugPanel", Find<DebugPanel>());
            Set(so, "scoopGame", Find<ScoopTimingGame>());
            Set(so, "popcornGame", Find<PopcornScoopGame>());

            var panel = Box("Panel", canvasRect, Background);
            panel.raycastTarget = true;
            Stretch(panel.rectTransform);
            Set(so, "panel", panel.gameObject);

            var content = Place(Node("Content", panel.transform), 0f, 0f, 1440f, 1000f);
            BuildHeader(content, so);
            BuildReputation(content, so, sprites);
            BuildNotes(content, so, sprites);
            BuildButton(content, so);
            // 도장이 크게 찍히는 동안 다른 칸에 가리지 않게 영수증을 마지막에 그린다.
            BuildReceipt(content, so, sprites);
            BuildCurtain(canvasRect, so, sprites);

            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root, "정산 화면 만들기");
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        private static void BuildHeader(RectTransform content, SerializedObject so)
        {
            var title = Label("Title", content, "1일차 마감!", 64f, Bright, TextAlignmentOptions.Left);
            Place(title.rectTransform, 280f, 455f, 860f, 80f);
            Set(so, "titleText", title);
            var closeTime = Label("CloseTime", content, "22:00 영업 종료", 24f, Muted, TextAlignmentOptions.Left);
            Place(closeTime.rectTransform, 280f, 402f, 860f, 32f);
            Set(so, "closeTimeText", closeTime);

            var card = Box("BalanceCard", content, Card, rounded, 2f);
            Place(card.rectTransform, 280f, 295f, 860f, 150f);
            var label = Label("Label", card.transform, "잔고", 24f, Muted, TextAlignmentOptions.Left);
            At(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 32f, -18f, 200f, 30f);
            var balance = Label("Balance", card.transform, "0원", 80f, Gold, TextAlignmentOptions.Left);
            At(balance.rectTransform, Vector2.zero, Vector2.zero, 32f, 10f, 560f, 96f);
            Set(so, "balanceText", balance);

            var chip = Chip("DeltaChip", card.transform, "+0원", 30f, out var chipText);
            At(chip.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), -150f, -8f, 240f, 58f);
            Set(so, "deltaChip", chip.rectTransform);
            Set(so, "deltaChipImage", chip);
            Set(so, "deltaText", chipText);
        }

        private static void BuildReputation(RectTransform content, SerializedObject so, Dictionary<string, Sprite> sprites)
        {
            var card = Box("ReputationCard", content, Card, rounded, 2f);
            Place(card.rectTransform, 280f, 40f, 860f, 330f);
            var topLeft = new Vector2(0f, 1f);

            var label = Label("Label", card.transform, "평판", 24f, Muted, TextAlignmentOptions.Left);
            At(label.rectTransform, topLeft, topLeft, 32f, -16f, 200f, 30f);

            var stars = Node("Stars", card.transform);
            float width = StarStep * 5f;
            At(stars, topLeft, topLeft, 32f, -52f, width, StarSize);
            StarRow(stars, sprites["Star_Silver"], Hex("6b7a99"));
            var fill = LeftColumn(Node("Fill", stars), width);
            fill.gameObject.AddComponent<RectMask2D>();
            StarRow(fill, sprites["Star_Gold"], Color.white);
            Set(so, "starsFill", fill);

            var value = Label("Value", card.transform, "0.00", 46f, Bright, TextAlignmentOptions.Left);
            At(value.rectTransform, topLeft, topLeft, 32f + width + 24f, -52f, 160f, 62f);
            Set(so, "repText", value);

            var chip = Chip("Chip", card.transform, "▲ 0.00", 26f, out var chipText);
            At(chip.rectTransform, Vector2.one, new Vector2(0.5f, 0.5f), -132f, -83f, 200f, 48f);
            Set(so, "repChip", chip.rectTransform);
            Set(so, "repChipImage", chip);
            Set(so, "repChipText", chipText);

            var breakdown = Label("Breakdown", card.transform, "주문 0.00 · 사건 없음", 22f, Muted, TextAlignmentOptions.Left);
            At(breakdown.rectTransform, topLeft, topLeft, 32f, -122f, 700f, 30f);
            Set(so, "breakdownGroup", breakdown.gameObject.AddComponent<CanvasGroup>());
            Set(so, "breakdownText", breakdown);

            var divider = Box("Divider", card.transform, Line_);
            At(divider.rectTransform, topLeft, topLeft, 32f, -162f, 796f, 2f);

            // 집계 줄은 얼굴 줄 수에 맞춰 바로 아래에 붙는다.
            var customers = Node("Customers", card.transform);
            At(customers, topLeft, topLeft, 32f, -180f, 796f, 140f);
            Column(customers.gameObject, new RectOffset(), 10f);
            var faces = Node("Faces", customers);
            var grid = faces.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(40f, 40f);
            grid.spacing = new Vector2(8f, 8f);
            var pool = new Object[FacePool];
            for (int i = 0; i < FacePool; i++)
            {
                var face = Box($"Face{i:00}", faces, Color.white, sprites["Face_Happy"]);
                face.preserveAspect = true;
                pool[i] = face;
            }
            SetArray(so, "faces", pool);
            Set(so, "happyFace", sprites["Face_Happy"]);
            Set(so, "sadFace", sprites["Face_Sad"]);
            Set(so, "leftIcon", sprites["Exit"]);

            var line = Node("TallyLine", customers);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var tally = Label("Tally", line, "주문 성공 0 · 누락 0 · 놓침 0", 28f, Bright, TextAlignmentOptions.Left);
            Stretch(tally.rectTransform);
            Set(so, "tallyGroup", tally.gameObject.AddComponent<CanvasGroup>());
            Set(so, "tallyText", tally);
            var more = Label("More", line, "", 20f, Muted, TextAlignmentOptions.Right);
            Stretch(more.rectTransform);
            Set(so, "moreFacesText", more);
        }

        private static void BuildNotes(RectTransform content, SerializedObject so, Dictionary<string, Sprite> sprites)
        {
            var label = Label("NotesLabel", content, "오늘의 특이사항", 26f, Muted, TextAlignmentOptions.Left);
            Place(label.rectTransform, 280f, -152f, 860f, 34f);

            var area = Place(Node("Notes", content), 280f, -306f, 860f, 262f);
            var grid = area.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(SettlementUIArt.MemoWidth, SettlementUIArt.MemoHeight);
            grid.spacing = new Vector2(10f, 10f);

            var topLeft = new Vector2(0f, 1f);
            float[] tilts = { -4f, 3f, -2f, 5f, -3f, 2f, -5f };
            so.FindProperty("notes").arraySize = Incidents.Length;
            for (int i = 0; i < Incidents.Length; i++)
            {
                var paper = Box($"Note{i}", area, Hex("f7e3a1"), sprites[$"Memo_{i % MemoKinds}"]);
                var shadow = paper.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
                shadow.effectDistance = new Vector2(4f, -5f);
                paper.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilts[i % tilts.Length]);

                var pin = Box("Pin", paper.transform, Color.white, sprites["Pushpin"]);
                pin.preserveAspect = true;
                At(pin.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), 0f, 0f, 34f, 34f);
                var icon = Box("Icon", paper.transform, Color.white, sprites[Incidents[i].icon]);
                icon.preserveAspect = true;
                At(icon.rectTransform, topLeft, topLeft, 2f, -7f, 52f, 52f);
                var title = Label("Title", paper.transform, Incidents[i].title, 20f, Ink, TextAlignmentOptions.Left);
                At(title.rectTransform, topLeft, topLeft, 56f, -16f, 100f, 34f);
                title.enableAutoSizing = true;
                title.fontSizeMin = 13f;
                title.fontSizeMax = 20f;
                var detail = Label("Detail", paper.transform, "처리 완료", 18f, Ink, TextAlignmentOptions.TopLeft);
                At(detail.rectTransform, topLeft, topLeft, 12f, -54f, 144f, 70f);

                var note = so.FindProperty("notes").GetArrayElementAtIndex(i);
                note.FindPropertyRelative("root").objectReferenceValue = paper.rectTransform;
                note.FindPropertyRelative("paper").objectReferenceValue = paper;
                note.FindPropertyRelative("icon").objectReferenceValue = icon;
                note.FindPropertyRelative("title").objectReferenceValue = title;
                note.FindPropertyRelative("detail").objectReferenceValue = detail;
            }

            so.FindProperty("incidentStyles").arraySize = Incidents.Length;
            for (int i = 0; i < Incidents.Length; i++)
            {
                var style = so.FindProperty("incidentStyles").GetArrayElementAtIndex(i);
                style.FindPropertyRelative("type").enumValueIndex = (int)Incidents[i].type;
                style.FindPropertyRelative("title").stringValue = Incidents[i].title;
                style.FindPropertyRelative("icon").objectReferenceValue = sprites[Incidents[i].icon];
            }

            var none = Label("NoIncident", content, "없음", 28f, Bright, TextAlignmentOptions.Left);
            Place(none.rectTransform, 280f, -192f, 860f, 34f);   // 첫 메모 자리의 윗줄
            Set(so, "noIncidentText", none);
        }

        private static void BuildButton(RectTransform content, SerializedObject so)
        {
            var image = Box("NextButton", content, Gold, rounded, 1.5f);
            image.raycastTarget = true;
            Place(image.rectTransform, 530f, -478f, 360f, 76f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            // 연출 중에는 눌리지 않을 뿐 색은 그대로 둔다.
            colors.disabledColor = Color.white;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            var label = Label("Text", image.transform, "다음 날 준비 →", 32f, Ink, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            Set(so, "nextButton", button);
        }

        private static void BuildReceipt(RectTransform content, SerializedObject so, Dictionary<string, Sprite> sprites)
        {
            // 위쪽 끝(프린터 구멍)만 가리면 되므로 아래와 옆은 넉넉하게 둔다.
            var mask = Place(Node("PaperMask", content), -460f, -210f, 1000f, 1200f);
            mask.gameObject.AddComponent<RectMask2D>();

            var paper = Node("Paper", mask);
            At(paper, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, 0f, PaperWidth, 0f);
            Column(paper.gameObject, new RectOffset(0, 0, 0, (int)SettlementUIArt.TeethHeight), 0f);
            paper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Set(so, "paper", paper);

            var body = Node("Body", paper);
            Column(body.gameObject, new RectOffset(36, 36, 34, 24), 6f);

            Line("Brand", body, "CinemaRush", 46f, Ink, 56f);
            Set(so, "receiptTitle", Line("ReceiptTitle", body, "1일차 마감 영수증", 26f, FadedInk, 36f));
            Dash(body);
            Set(so, "concessionText", Row(body, "Concession", "매점 매출", 30f, 50f));
            Set(so, "ticketText", Row(body, "Ticket", "티켓 매출", 30f, 50f));
            var reward = Row(body, "Reward", "사례금", 30f, 50f);
            Set(so, "rewardText", reward);
            Set(so, "rewardRow", reward.transform.parent.gameObject);
            Dash(body);
            Set(so, "suppliesText", Row(body, "Supplies", "재료비", 30f, 50f));
            Set(so, "wagesText", Row(body, "Wages", "인건비", 30f, 50f));
            Set(so, "fixedCostText", Row(body, "FixedCost", "고정비", 30f, 50f));
            Dash(body);
            Set(so, "netText", Row(body, "Net", "순이익", 42f, 70f));
            Line("Thanks", body, "수고하셨습니다!", 24f, FadedInk, 60f);

            // 종이 그림은 다 채운 높이를 잰 뒤에 굽는다. 칸보다 넓게 깔아 두께와 톱니가 밖으로 나가게 한다.
            LayoutRebuilder.ForceRebuildLayoutImmediate(paper);
            var paperArt = SettlementUIArt.Receipt($"{SpriteFolder}/Receipt.png", PaperWidth, paper.rect.height);
            var sheet = Box("Sheet", paper, Color.white, paperArt);
            sheet.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var sheetRect = sheet.rectTransform;
            sheetRect.SetAsFirstSibling();
            sheetRect.anchorMin = Vector2.zero;
            sheetRect.anchorMax = Vector2.one;
            sheetRect.offsetMin = new Vector2(-SettlementUIArt.SheetPad, -SettlementUIArt.SheetPad);
            sheetRect.offsetMax = new Vector2(SettlementUIArt.SheetPad, 0f);

            // 영수증 오른쪽 아래에 겹쳐 찍는다. 높이가 날마다 달라도 따라가게 영수증의 자식으로 둔다.
            var stamp = Node("Stamp", paper);
            stamp.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            At(stamp, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), -56f, 46f, 160f, 160f);
            stamp.localEulerAngles = new Vector3(0f, 0f, -14f);
            var ring = Box("Ring", stamp, Hex("2f7d4f"), sprites["Stamp_Ring"]);
            Stretch(ring.rectTransform);
            var stampText = Label("Text", stamp, "흑자", 52f, Hex("2f7d4f"), TextAlignmentOptions.Center);
            Stretch(stampText.rectTransform);
            Set(so, "stamp", stamp);
            Set(so, "stampGroup", stamp.gameObject.AddComponent<CanvasGroup>());
            Set(so, "stampRing", ring);
            Set(so, "stampText", stampText);

            var slot = Box("Slot", content, Color.white, sprites["Slot"]);
            Place(slot.rectTransform, -460f, 398f, SettlementUIArt.MouthWidth, SettlementUIArt.MouthHeight);
        }

        private static void BuildCurtain(RectTransform canvas, SerializedObject so, Dictionary<string, Sprite> sprites)
        {
            var curtain = Node("Curtain", canvas);
            Stretch(curtain);
            Set(so, "curtain", curtain.gameObject);
            Set(so, "curtainLeft", CurtainHalf("Left", curtain, sprites["Curtain"], 0f, 1f));
            // 오른쪽은 좌우를 뒤집어 안쪽 가장자리 장식이 가운데에서 만나게 한다.
            Set(so, "curtainRight", CurtainHalf("Right", curtain, sprites["Curtain"], 0.5f, -1f));

            var caption = Label("Caption", curtain, "1일차 상영 종료", 60f, Hex("ffe3a3"), TextAlignmentOptions.Center);
            Stretch(caption.rectTransform);
            Set(so, "caption", caption);
            curtain.gameObject.SetActive(false);
        }

        private static RectTransform CurtainHalf(string name, RectTransform parent, Sprite sprite, float anchorX, float scaleX)
        {
            var half = Box(name, parent, Color.white, sprite);
            half.raycastTarget = true;
            var rect = half.rectTransform;
            rect.anchorMin = new Vector2(anchorX, 0f);
            rect.anchorMax = new Vector2(anchorX + 0.5f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = new Vector3(scaleX, 1f, 1f);

            var trim = Box("Trim", rect, Hex("4f1214"));
            trim.rectTransform.anchorMin = new Vector2(1f, 0f);
            trim.rectTransform.anchorMax = Vector2.one;
            trim.rectTransform.pivot = new Vector2(1f, 0.5f);
            trim.rectTransform.sizeDelta = new Vector2(14f, 0f);
            trim.rectTransform.anchoredPosition = Vector2.zero;
            return rect;
        }

        // ── 화면 조각 ─────────────────────────────────────────────

        internal static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        internal static RectTransform Place(RectTransform rect, float x, float y, float width, float height)
        {
            var center = new Vector2(0.5f, 0.5f);
            return At(rect, center, center, x, y, width, height);
        }

        internal static RectTransform At(RectTransform rect, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // 왼쪽에 붙어 위아래로 늘어나는 고정 폭 칸. 별점 마스크에 쓴다.
        private static RectTransform LeftColumn(RectTransform rect, float width)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, 0f);
            return rect;
        }

        internal static Image Box(string name, Transform parent, Color color, Sprite sprite = null, float pixelsPerUnit = 1f)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = pixelsPerUnit;
            }
            return image;
        }

        internal static TMP_Text Label(string name, Transform parent, string content, float size, Color color, TextAlignmentOptions alignment)
        {
            var text = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        // 별 다섯 개를 왼쪽부터 놓는다. 채운 별은 마스크 칸의 폭만큼만 보인다.
        private static void StarRow(RectTransform parent, Sprite sprite, Color color)
        {
            var left = new Vector2(0f, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                var star = Box($"Star{i}", parent, color, sprite);
                star.preserveAspect = true;
                At(star.rectTransform, left, new Vector2(0.5f, 0.5f), StarStep * (i + 0.5f), 0f, StarSize, StarSize);
            }
        }

        private static Image Chip(string name, Transform parent, string content, float size, out TMP_Text label)
        {
            var chip = Box(name, parent, Hex("23462f"), rounded);
            label = Label("Text", chip.transform, content, size, Hex("a9e6ba"), TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return chip;
        }

        private static void Column(GameObject target, RectOffset padding, float spacing)
        {
            var layout = target.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static TMP_Text Line(string name, Transform body, string content, float size, Color color, float height)
        {
            var text = Label(name, body, content, size, color, TextAlignmentOptions.Center);
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return text;
        }

        private static void Dash(Transform body) =>
            Line("Dash", body, "- - - - - - - - - - - - - - - - - - - - - - - -", 24f, DashInk, 26f);

        private static TMP_Text Row(Transform body, string name, string label, float size, float height)
        {
            var row = Node(name, body);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            Stretch(Label("Label", row, label, size, Ink, TextAlignmentOptions.Left).rectTransform);
            var value = Label("Value", row, "0", size, Ink, TextAlignmentOptions.Right);
            Stretch(value.rectTransform);
            return value;
        }

        // ── 연결 ─────────────────────────────────────────────────

        internal static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        private static T Component<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T found) ? found : Undo.AddComponent<T>(target);

        private static void Wire(Object target, params (string name, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields) Set(so, name, value);
            so.ApplyModifiedProperties();
        }

        internal static void Set(SerializedObject so, string name, Object value)
        {
            var property = so.FindProperty(name);
            if (property == null || value == null)
                Debug.LogError($"{so.targetObject.GetType().Name}.{name}에 연결할 대상이 없습니다.");
            else property.objectReferenceValue = value;
        }

        internal static void SetArray(SerializedObject so, string name, Object[] values)
        {
            var property = so.FindProperty(name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        internal static Color Hex(string rgb) =>
            ColorUtility.TryParseHtmlString("#" + rgb, out var color) ? color : Color.magenta;

        // ── 그림 ─────────────────────────────────────────────────

        // 도장 테두리와 커튼은 여기서 픽셀로 그리고, 나머지는 로우폴리 모델을 굽거나 아이콘 팩에서 읽는다.
        private static Dictionary<string, Sprite> MakeSprites()
        {
            Directory.CreateDirectory(SpriteFolder);
            string Baked(string name) => $"{SpriteFolder}/{name}.png";

            var dark = Hex("6e1d20");
            var light = Hex("93302f");
            var sprites = new Dictionary<string, Sprite>
            {
                // 도장은 잉크라서 평평하게 둔다. 흰 그림이고 색은 Image에서 입힌다.
                ["Stamp_Ring"] = Draw("Stamp_Ring", 256, 256, p =>
                {
                    var center = p - Vector2.one * 128f;
                    float distance = Mathf.Min(Ring(center, 120f, 12f), Ring(center, 103f, 5f));
                    return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
                }),
                // 커튼 반쪽. 세로 주름을 색으로 넣는다.
                ["Curtain"] = Draw("Curtain", 1024, 4, p =>
                {
                    float fold = 0.5f + 0.5f * Mathf.Cos(p.x / 1024f * Mathf.PI * 2f * 7f);
                    return Color.Lerp(dark, light, fold * fold * (3f - 2f * fold));
                }),
                ["Face_Happy"] = SettlementUIArt.Face(Baked("Face_Happy"), Hex("8fd19e"), true),
                ["Face_Sad"] = SettlementUIArt.Face(Baked("Face_Sad"), Hex("f2c14e"), false),
                ["Exit"] = SettlementUIArt.ExitDoor(Baked("Exit")),
                ["Broom"] = SettlementUIArt.Broom(Baked("Broom")),
                ["Pushpin"] = SettlementUIArt.Pushpin(Baked("Pushpin")),
                ["Slot"] = SettlementUIArt.PrinterMouth(Baked("PrinterMouth")),
                ["Star_Gold"] = Pack("Coins/Icon_Star_Gold_LP"),
                ["Star_Silver"] = Pack("Coins/Icon_Star_Silver_LP"),
            };
            for (int i = 0; i < MemoKinds; i++)
                sprites[$"Memo_{i}"] = SettlementUIArt.Memo(Baked($"Memo_{i}"), 21 + i * 8);
            foreach (var (_, _, icon) in Incidents)
                if (!sprites.ContainsKey(icon)) sprites[icon] = Pack(icon);
            return sprites;
        }

        private static Sprite Pack(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{PackFolder}{name}.png");

        private static Sprite Draw(string name, int width, int height, Func<Vector2, Color> shade)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = shade(new Vector2(x + 0.5f, y + 0.5f));
            texture.SetPixels(pixels);

            string path = $"{SpriteFolder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float Ring(Vector2 p, float radius, float width) => Mathf.Abs(p.magnitude - radius) - width * 0.5f;
    }
}
