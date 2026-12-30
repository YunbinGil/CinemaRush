using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Screening;
using CinemaRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 관리 컴퓨터의 상영관리·매점 장비·인력 고용 창과 그 데이터를 만든다(#29).
/// 창 틀은 재고관리 창을 복제해 쓰고, 다시 실행하면 새로 만든 창만 지우고 다시 만든다.
/// </summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class ComputerShopBuilder
{
    private const string Icons = "Assets/Imported/GUIPack-Clean&Minimalist/Demo/Sprites/Icons/Icons/";
    private const string Pictures = "Assets/Sprites/UI/Shop/";
    private const string CatalogPath = "Assets/Data/ShopCatalog.asset";

    private static readonly Color Ink = Hex("1F2733");
    private static readonly Color Muted = Hex("6B7482");
    private static readonly Color Blue = Hex("2F80ED");
    private static readonly Color Line = Hex("DFE4EA");
    private static readonly Color Panel = Hex("F2F4F8");

    private static TMP_FontAsset boldFont;
    private static TMP_FontAsset font;
    private static Sprite round;
    private static GameObject confirmTemplate;

    [MenuItem("CinemaRush/Build Computer Shop Windows")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("플레이 모드에서는 만들 수 없습니다.");

        var movies = BuildMovies();
        var catalog = BuildCatalog();
        var unlockTable = BuildUnlockTable();

        var screen = Find<DesktopScreen>();
        var stockPanel = Find<StockPanel>();
        var stockWindow = stockPanel.GetComponentInParent<DesktopWindow>(true);
        var store = Find<StockStore>();
        var game = (GameManager)Ref(store, "game");

        var shop = store.GetComponent<CinemaShop>();
        if (shop == null) shop = store.gameObject.AddComponent<CinemaShop>();
        Set(shop, ("catalog", catalog), ("unlockTable", unlockTable), ("game", game),
            ("economy", Ref(store, "economy")), ("reputation", Find<ReputationManager>()), ("menuUnlocks", Find<MenuUnlocks>()));
        SetArray(shop, "movies", movies);

        var confirm = stockPanel.transform.Find("ConfirmPopup").gameObject;
        confirmTemplate = confirm;
        boldFont = stockWindow.transform.Find("TitleBar/Title").GetComponent<TMP_Text>().font;
        font = confirm.transform.Find("Box/Message").GetComponent<TMP_Text>().font;
        round = confirm.transform.Find("Box/Confirm").GetComponent<Image>().sprite;

        var theater = Window(stockWindow, "TheaterWindow", "상영관리", "UI/Media/Video.png",
            new[] { "상영관", "영화 판권", "상영 시간표" }, new[] { "theater/rooms", "theater/movies", "theater/timetable" },
            out var theaterPages);
        ShopPage(theaterPages[0], shop, ShopPanel.Shelf.Theaters, 3, 3, 340f, 420f, false);
        ShopPage(theaterPages[1], shop, ShopPanel.Shelf.Movies, 5, 5, 200f, 420f, false);
        TimetablePage(theaterPages[2], shop, game);

        var equipment = Window(stockWindow, "EquipmentWindow", "매점 장비", "Game/Tools/Tools.png",
            new[] { "장비 현황", "장비 추가 구매" }, new[] { "equipment/status", "equipment/buy" }, out var equipmentPages);
        UpgradePage(equipmentPages[0], shop);
        ShopPage(equipmentPages[1], shop, ShopPanel.Shelf.NewEquipment, 6, 3, 346f, 206f, true);

        var staff = Window(stockWindow, "StaffWindow", "인력 고용", "UI/User/Multiuser.png",
            new[] { "알바 구하기" }, new[] { "staff/hire" }, out var staffPages);
        ShopPage(staffPages[0], shop, ShopPanel.Shelf.Staff, 2, 2, 520f, 320f, false);

        Taskbar(screen, stockWindow, new[] { theater, equipment, staff },
            new[] { "UI/Media/Video.png", "Game/Tools/Tools.png", "UI/User/Multiuser.png" },
            new[] { "TheaterApp", "EquipmentApp", "StaffApp" });
        UnlockButtons(shop);
        RenameSettlementRow();

        EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ComputerShopBuilder: 창을 만들었습니다. 씬을 저장하세요.");
    }

    // ── 데이터 ──

    private static List<UnityEngine.Object> BuildMovies()
    {
        return new List<UnityEngine.Object>
        {
            Movie("mind_crew", null, null, 0, 0, 0, 0, 0f, "4F8FC9"),
            Movie("red_alley", null, null, 0, 0, 0, 0, 0f, "8E3B46"),
            Movie("star_sea", null, null, 0, 0, 0, 30000, 0f, "2F6B7A"),
            Movie("moon_post", "달빛 우체국", "Moonlight Post", (int)MovieRating.All, 100, 15000, 80000, 0.2f, "7A6AA8"),
            Movie("cat_detective", "고양이 탐정단", "Cat Detectives", (int)MovieRating.All, 80, 13000, 40000, 0.1f, "B07A3C"),
        };
    }

    // title이 null이면 이미 있는 영화라 판매 값과 색만 정한다.
    private static MovieData Movie(string id, string title, string english, int rating, int minutes, int ticket,
        int cost, float reputation, string color)
    {
        string path = $"Assets/Data/Movies/Movie_{id}.asset";
        var movie = AssetDatabase.LoadAssetAtPath<MovieData>(path);
        bool created = movie == null;
        if (created)
        {
            movie = ScriptableObject.CreateInstance<MovieData>();
            AssetDatabase.CreateAsset(movie, path);
        }

        var so = new SerializedObject(movie);
        if (created)
        {
            so.FindProperty("id").stringValue = id;
            so.FindProperty("title").stringValue = title;
            so.FindProperty("englishTitle").stringValue = english;
            so.FindProperty("rating").enumValueIndex = rating;
            so.FindProperty("runMinutes").intValue = minutes;
            so.FindProperty("ticketPrice").intValue = ticket;
        }
        so.FindProperty("purchaseCost").intValue = cost;
        so.FindProperty("purchaseReputation").floatValue = reputation;
        so.FindProperty("posterColor").colorValue = Hex(color);
        so.ApplyModifiedPropertiesWithoutUndo();
        return movie;
    }

    private static ShopCatalog BuildCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
        // 이미 있으면 손으로 고친 값을 그대로 둔다.
        if (catalog != null) return catalog;

        var list = new List<ShopCatalog.Entry>
        {
            Entry("room1", ShopCategory.Theater, "1관 · 일반 40석", "티켓 기본가 (×1)", 0, "seat", true, true),
            Entry("room2", ShopCategory.Theater, "2관 · 일반 56석", "두 관에서 동시 상영\n티켓 매출 최대 2배", 200000, "seat", true, room: 1),
            Entry("room3", ShopCategory.Theater, "3관 · 특별관 18석", "티켓값 2배", 450000, "seat_special", room: 2),

            Entry("popper", ShopCategory.Equipment, "팝퍼기", "", 0, "popper", true, true),
            Entry("fryer", ShopCategory.Equipment, "튀김기", "", 0, "fryer", true, true),
            Entry("microwave", ShopCategory.Equipment, "전자레인지", "", 0, null, true, true),
            Entry("fridge", ShopCategory.Equipment, "냉장고", "", 0, null, true, true),
            Entry("popper2", ShopCategory.Equipment, "팝퍼기 2호", "1차 해금 조건\n두 대로 동시에 조리", 50000, "popper"),
            Entry("warmer", ShopCategory.Equipment, "팝콘 워머기", "2차 해금 조건\n갈릭 팝콘", 30000, "warmer"),
            Entry("coffee", ShopCategory.Equipment, "커피머신", "3차 해금 조건\n커피", 60000, "coffee"),
            Entry("ice", ShopCategory.Equipment, "제빙기", "4차 해금 조건\n에이드", 40000, "ice"),
            Entry("grill", ShopCategory.Equipment, "구이기", "5차 해금 조건\n구운 오징어", 70000, "grill"),
            Entry("tea", ShopCategory.Equipment, "온수기·티백", "6차 해금 조건\n차", 30000, "tea"),

            Entry("popper_size", ShopCategory.Upgrade, "용량 Lv2", "한 번에 8 → 10 라지분", 500000, available: true, machine: "popper"),
            Entry("popper_time", ShopCategory.Upgrade, "조리 시간", "튀기는 속도 증가", 30000, machine: "popper"),
            Entry("popper_grace", ShopCategory.Upgrade, "타기 전 유예", "타기까지 여유 시간 증가", 30000, machine: "popper"),
            Entry("popper_clean", ShopCategory.Upgrade, "청소 시간", "탄 솥 청소 시간 단축", 20000, machine: "popper"),
            Entry("fryer_grace", ShopCategory.Upgrade, "타기 전 유예", "타기까지 여유 시간 증가", 30000, machine: "fryer"),
            Entry("fryer_double", ShopCategory.Upgrade, "2개 동시 조리", "1개 → 2개", 60000, machine: "fryer"),

            Entry("staff_snack", ShopCategory.Staff, "매점 보조", "소다컵 만들기\n일급을 더 주면 팝콘 가름종이 끼우기", 0, "staff_snack", wage: 40000),
            Entry("staff_clean", ShopCategory.Staff, "상영관 청소", "퇴장 후 좌석 청소\n시트·팝콘·음료·쓰레기", 0, "staff_clean", wage: 50000),
        };

        catalog = ScriptableObject.CreateInstance<ShopCatalog>();
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        var so = new SerializedObject(catalog);
        var entries = so.FindProperty("entries");
        entries.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            var item = entries.GetArrayElementAtIndex(i);
            var entry = list[i];
            item.FindPropertyRelative("id").stringValue = entry.id;
            item.FindPropertyRelative("category").enumValueIndex = (int)entry.category;
            item.FindPropertyRelative("title").stringValue = entry.title;
            item.FindPropertyRelative("effect").stringValue = entry.effect;
            item.FindPropertyRelative("price").intValue = entry.price;
            item.FindPropertyRelative("dailyWage").intValue = entry.dailyWage;
            item.FindPropertyRelative("picture").objectReferenceValue = entry.picture;
            item.FindPropertyRelative("available").boolValue = entry.available;
            item.FindPropertyRelative("ownedAtStart").boolValue = entry.ownedAtStart;
            item.FindPropertyRelative("room").intValue = entry.room;
            item.FindPropertyRelative("machine").stringValue = entry.machine;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return catalog;
    }

    private static ShopCatalog.Entry Entry(string id, ShopCategory category, string title, string effect, int price,
        string picture = null, bool available = false, bool owned = false, int room = 0, int wage = 0, string machine = null) =>
        new ShopCatalog.Entry
        {
            id = id, category = category, title = title, effect = effect, price = price, dailyWage = wage,
            picture = picture != null ? Picture(picture) : null, available = available, ownedAtStart = owned, room = room, machine = machine,
        };

    private static Sprite Picture(string name)
    {
        // 알바 카드는 도입부의 캐릭터 초상화를 쓴다.
        string path = name == "staff_snack" ? "Assets/Sprites/UI/Intro/Portrait_SM_Gen_Chr_Street_Female_04.png"
            : name == "staff_clean" ? "Assets/Sprites/UI/Intro/Portrait_SM_Chr_Business_Male_02.png"
            : $"{Pictures}{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static MenuUnlockTable BuildUnlockTable()
    {
        var table = AssetDatabase.LoadAssetAtPath<MenuUnlockTable>("Assets/Data/MenuUnlockTable.asset");
        // 1차부터 새로 필요한 장비. 기존 조건에 없으면 더한다.
        string[] added = { "팝퍼기 2호", "팝콘 워머기", "커피머신", "제빙기", "구이기", "온수기·티백" };
        var so = new SerializedObject(table);
        var entries = so.FindProperty("entries");
        for (int tier = 1; tier < entries.arraySize && tier <= added.Length; tier++)
        {
            var equipment = entries.GetArrayElementAtIndex(tier).FindPropertyRelative("equipment");
            var names = new List<string>();
            for (int i = 0; i < equipment.arraySize; i++) names.Add(equipment.GetArrayElementAtIndex(i).stringValue);
            // 6차의 온수기는 티백과 한 항목이다.
            names.Remove("온수기");
            if (!names.Contains(added[tier - 1])) names.Add(added[tier - 1]);
            equipment.arraySize = names.Count;
            for (int i = 0; i < names.Count; i++) equipment.GetArrayElementAtIndex(i).stringValue = names[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return table;
    }

    // ── 창 ──

    private static DesktopWindow Window(DesktopWindow template, string name, string title, string icon,
        string[] tabs, string[] paths, out RectTransform[] pages)
    {
        var parent = template.transform.parent;
        var old = parent.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var copy = UnityEngine.Object.Instantiate(template.gameObject, parent);
        copy.name = name;
        UnityEngine.Object.DestroyImmediate(copy.transform.Find("StockPage").gameObject);
        copy.transform.Find("TitleBar/Title").GetComponent<TMP_Text>().text = title;
        copy.transform.Find("TitleBar/Icon").GetComponent<Image>().sprite = Load<Sprite>(Icons + icon);

        var header = copy.transform.Find("SiteHeader");
        var firstTab = header.Find("TabBuy");
        pages = new RectTransform[tabs.Length];
        var so = new SerializedObject(copy.GetComponent<BrowserTabs>());
        var list = so.FindProperty("pages");
        list.arraySize = tabs.Length;
        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = i == 0 ? firstTab : UnityEngine.Object.Instantiate(firstTab.gameObject, header).transform;
            tab.name = $"Tab{i}";
            ((RectTransform)tab).anchoredPosition = new Vector2(280f + 140f * i, 0f);
            // 가장 긴 이름("장비 추가 구매")이 들어가는 폭.
            ((RectTransform)tab).sizeDelta = new Vector2(136f, 52f);
            var tabText = tab.Find("Text");
            ((RectTransform)tabText).sizeDelta = new Vector2(136f, 52f);
            tabText.GetComponent<TMP_Text>().text = tabs[i];
            ((RectTransform)tab.Find("Selected")).sizeDelta = new Vector2(116f, 5f);
            var mark = tab.Find("Selected").gameObject;
            mark.SetActive(i == 0);

            pages[i] = Rect(copy.transform, $"Page{i}", 0f, 144f, 1100f, 496f);
            pages[i].gameObject.SetActive(i == 0);

            var page = list.GetArrayElementAtIndex(i);
            page.FindPropertyRelative("tab").objectReferenceValue = tab.GetComponent<Button>();
            page.FindPropertyRelative("selectedMark").objectReferenceValue = mark;
            page.FindPropertyRelative("content").objectReferenceValue = pages[i].gameObject;
            page.FindPropertyRelative("address").stringValue = "pos.cinemarush.co.kr/" + paths[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        // 구분선이 탭 위에 그려지게 둔다.
        header.Find("Divider").SetAsLastSibling();
        copy.transform.Find("BrowserBar/AddressField/Address").GetComponent<TMP_Text>().text = "pos.cinemarush.co.kr/" + paths[0];
        copy.SetActive(false);
        return copy.GetComponent<DesktopWindow>();
    }

    private static void ShopPage(RectTransform page, CinemaShop shop, ShopPanel.Shelf shelf, int count, int columns,
        float width, float height, bool sideways)
    {
        var banner = Box(page, "Banner", 16f, 10f, 1068f, 34f, Panel);
        var bannerText = Text(banner, "Text", 14f, 0f, 1040f, 34f, "잔고", 17f, Ink, false, TextAlignmentOptions.MidlineLeft);

        float gapX = (1068f - columns * width) / Mathf.Max(1, columns - 1);
        var cards = new List<UnityEngine.Object>();
        for (int i = 0; i < count; i++)
        {
            float x = 16f + (width + gapX) * (i % columns);
            float y = 54f + (height + 12f) * (i / columns);
            cards.Add(Card(page, $"Card{i}", x, y, width, height, sideways));
        }

        var popup = UnityEngine.Object.Instantiate(confirmTemplate, page);
        popup.name = "ConfirmPopup";
        popup.SetActive(false);

        var panel = page.gameObject.AddComponent<ShopPanel>();
        Set(panel, ("shop", shop), ("bannerText", bannerText), ("confirmPopup", popup),
            ("confirmText", popup.transform.Find("Box/Message").GetComponent<TMP_Text>()),
            ("confirmButton", popup.transform.Find("Box/Confirm").GetComponent<Button>()),
            ("cancelButton", popup.transform.Find("Box/Cancel").GetComponent<Button>()));
        SetArray(panel, "cards", cards);
        var so = new SerializedObject(panel);
        so.FindProperty("shelf").enumValueIndex = (int)shelf;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static ShopCard Card(RectTransform page, string name, float x, float y, float width, float height, bool sideways)
    {
        var border = Box(page, name, x, y, width, height, Line);
        var body = Box(border, "Body", 1.5f, 1.5f, width - 3f, height - 3f, Color.white);

        // 옆으로 긴 카드는 그림을 왼쪽에, 세로 카드는 위에 둔다.
        float side = sideways ? 120f : Mathf.Min(width - 24f, height * 0.4f);
        float pictureX = sideways ? 10f : (width - side) * 0.5f;
        var picture = Picture(body, "Picture", pictureX, 12f, side, side, null, Color.white);
        picture.preserveAspect = true;

        var poster = Box(body, "Poster", 10f, 12f, width - 23f, height * 0.4f, Blue);
        var posterTitle = Text(poster, "Title", 6f, 0f, width - 35f, height * 0.4f, "영화", 22f, Color.white, true,
            TextAlignmentOptions.Center);

        float textX = sideways ? 140f : 10f;
        float textWidth = width - textX - 12f;
        float textY = sideways ? 14f : 24f + height * 0.4f;
        var align = sideways ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;
        var title = Text(body, "Title", textX, textY, textWidth, 28f, "이름", 19f, Ink, true, align);
        var detail = Text(body, "Detail", textX, textY + 32f, textWidth, sideways ? 64f : height - textY - 120f,
            "설명", 15f, Muted, false, align);
        var price = Text(body, "Price", textX, height - 86f, textWidth, 24f, "0원", 17f, Ink, true, align);
        var button = ButtonAt(body, "Buy", textX, height - 54f, textWidth, 40f, "구매", out var label);

        var card = border.gameObject.AddComponent<ShopCard>();
        Set(card, ("picture", picture), ("poster", poster.GetComponent<Image>()), ("posterTitle", posterTitle),
            ("title", title), ("detail", detail), ("price", price), ("button", button), ("buttonLabel", label));
        poster.gameObject.SetActive(false);
        return card;
    }

    // 왼쪽은 기기 탭, 오른쪽은 고른 기기의 업그레이드 줄.
    private static void UpgradePage(RectTransform page, CinemaShop shop)
    {
        const int Machines = 4, Rows = 4;
        var banner = Box(page, "Banner", 16f, 10f, 1068f, 34f, Panel);
        var bannerText = Text(banner, "Text", 14f, 0f, 1040f, 34f, "잔고", 17f, Ink, false, TextAlignmentOptions.MidlineLeft);

        var tabs = new List<(Button button, GameObject selected, Image picture, TMP_Text title, TMP_Text progress)>();
        for (int i = 0; i < Machines; i++)
        {
            var tab = Box(page, $"Machine{i}", 16f, 54f + 90f * i, 220f, 82f, Line);
            var button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = tab.GetComponent<Image>();
            Box(tab, "Body", 2f, 2f, 216f, 78f, Color.white);
            var selected = Box(tab, "Selected", 0f, 0f, 220f, 82f, Blue);
            Box(selected, "Fill", 2f, 2f, 216f, 78f, Hex("EAF2FE"));
            var picture = Picture(tab, "Picture", 10f, 11f, 60f, 60f, null, Color.white);
            picture.preserveAspect = true;
            var title = Text(tab, "Title", 80f, 16f, 132f, 28f, "기기", 19f, Ink, true, TextAlignmentOptions.MidlineLeft);
            var progress = Text(tab, "Progress", 80f, 46f, 132f, 22f, "", 14f, Muted, false, TextAlignmentOptions.MidlineLeft);
            tabs.Add((button, selected.gameObject, picture, title, progress));
        }

        var frame = Box(page, "Machine", 252f, 54f, 832f, 420f, Line);
        var body = Box(frame, "Body", 2f, 2f, 828f, 416f, Color.white);
        var hero = Picture(body, "Picture", 14f, 14f, 200f, 200f, null, Color.white);
        hero.preserveAspect = true;
        var name = Text(body, "Name", 14f, 222f, 200f, 34f, "기기", 24f, Ink, true, TextAlignmentOptions.Center);
        var status = Text(body, "Status", 14f, 258f, 200f, 24f, "", 15f, Muted, false, TextAlignmentOptions.Center);

        var cards = new List<UnityEngine.Object>();
        for (int i = 0; i < Rows; i++)
        {
            var row = Box(body, $"Row{i}", 228f, 12f + 99f * i, 588f, 91f, Panel);
            var title = Text(row, "Title", 18f, 17f, 300f, 28f, "이름", 19f, Ink, true, TextAlignmentOptions.TopLeft);
            var detail = Text(row, "Detail", 18f, 50f, 300f, 24f, "설명", 15f, Muted, false, TextAlignmentOptions.TopLeft);
            var price = Text(row, "Price", 310f, 0f, 110f, 91f, "0원", 18f, Ink, true, TextAlignmentOptions.MidlineRight);
            var buy = ButtonAt(row, "Buy", 434f, 23f, 138f, 45f, "구매", out var label);
            var card = row.gameObject.AddComponent<ShopCard>();
            Set(card, ("title", title), ("detail", detail), ("price", price), ("button", buy), ("buttonLabel", label));
            cards.Add(card);
        }

        var popup = UnityEngine.Object.Instantiate(confirmTemplate, page);
        popup.name = "ConfirmPopup";
        popup.SetActive(false);

        var panel = page.gameObject.AddComponent<ShopPanel>();
        Set(panel, ("shop", shop), ("bannerText", bannerText), ("confirmPopup", popup),
            ("confirmText", popup.transform.Find("Box/Message").GetComponent<TMP_Text>()),
            ("confirmButton", popup.transform.Find("Box/Confirm").GetComponent<Button>()),
            ("cancelButton", popup.transform.Find("Box/Cancel").GetComponent<Button>()),
            ("machinePicture", hero), ("machineName", name), ("machineStatus", status));
        SetArray(panel, "cards", cards);
        var so = new SerializedObject(panel);
        so.FindProperty("shelf").enumValueIndex = (int)ShopPanel.Shelf.Upgrades;
        var array = so.FindProperty("machineTabs");
        array.arraySize = tabs.Count;
        for (int i = 0; i < tabs.Count; i++)
        {
            var item = array.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("button").objectReferenceValue = tabs[i].button;
            item.FindPropertyRelative("selected").objectReferenceValue = tabs[i].selected;
            item.FindPropertyRelative("picture").objectReferenceValue = tabs[i].picture;
            item.FindPropertyRelative("title").objectReferenceValue = tabs[i].title;
            item.FindPropertyRelative("progress").objectReferenceValue = tabs[i].progress;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void TimetablePage(RectTransform page, CinemaShop shop, GameManager game)
    {
        const float TrackX = 90f, TrackWidth = 990f, TrackHeight = 86f;
        var banner = Box(page, "Banner", 16f, 10f, 1068f, 34f, Panel);
        var bannerText = Text(banner, "Text", 14f, 0f, 1040f, 34f, "", 17f, Ink, false, TextAlignmentOptions.MidlineLeft);

        var chips = new List<UnityEngine.Object>();
        for (int i = 0; i < 5; i++) chips.Add(Block(page, $"Movie{i}", 16f + 214f * i, 54f, 204f, 46f, false));

        int open = game.Config.OpenHour, close = game.Config.CloseHour;
        for (int hour = open; hour <= close; hour++)
        {
            float x = TrackX + TrackWidth * (hour - open) / (close - open);
            Text(page, $"Hour{hour}", x - 20f, 112f, 40f, 20f, $"{hour:00}", 14f, Muted, false, TextAlignmentOptions.Center);
        }

        var tracks = new List<(RectTransform area, List<UnityEngine.Object> blocks, GameObject locked)>();
        for (int room = 0; room < 3; room++)
        {
            float y = 136f + (TrackHeight + 10f) * room;
            Text(page, $"Room{room}", 16f, y, 70f, TrackHeight, $"{room + 1}관", 19f, Ink, true, TextAlignmentOptions.MidlineLeft);
            var area = Box(page, $"Track{room}", TrackX, y, TrackWidth, TrackHeight, Panel);
            var blocks = new List<UnityEngine.Object>();
            for (int i = 0; i < 8; i++) blocks.Add(Block(area, $"Show{i}", 0f, 6f, 100f, TrackHeight - 12f, true));
            var locked = Box(area, "Locked", 0f, 0f, TrackWidth, TrackHeight, Hex("E3E7ED"));
            Text(locked, "Text", 0f, 0f, TrackWidth, TrackHeight, room == 2 ? "준비 중" : "상영관 탭에서 오픈 가능",
                17f, Muted, false, TextAlignmentOptions.Center);
            tracks.Add((area, blocks, locked.gameObject));
        }

        Text(page, "Note", 16f, 432f, 1068f, 26f, "블록 뒤 옅은 칸은 청소 간격 · 겹치면 빨간색 표시, 배치 불가",
            15f, Muted, false, TextAlignmentOptions.MidlineLeft);

        var ghost = Block(tracks[0].area, "Ghost", 0f, 6f, 100f, TrackHeight - 12f, false);
        var ghostGroup = ghost.GetComponent<CanvasGroup>();
        ghostGroup.blocksRaycasts = false;
        ghost.gameObject.SetActive(false);

        var panel = page.gameObject.AddComponent<TimetablePanel>();
        var screening = Find<ScreeningManager>();
        Set(panel, ("shop", shop), ("screening", screening), ("schedule", Ref(screening, "schedule")), ("game", game),
            ("ghost", ghost), ("bannerText", bannerText));
        SetArray(panel, "movieCards", chips);

        var so = new SerializedObject(panel);
        var property = so.FindProperty("tracks");
        property.arraySize = tracks.Count;
        for (int room = 0; room < tracks.Count; room++)
        {
            var item = property.GetArrayElementAtIndex(room);
            item.FindPropertyRelative("area").objectReferenceValue = tracks[room].area;
            item.FindPropertyRelative("locked").objectReferenceValue = tracks[room].locked;
            var blocks = item.FindPropertyRelative("blocks");
            blocks.arraySize = tracks[room].blocks.Count;
            for (int i = 0; i < blocks.arraySize; i++)
                blocks.GetArrayElementAtIndex(i).objectReferenceValue = tracks[room].blocks[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TimetableBlock Block(RectTransform parent, string name, float x, float y, float width, float height,
        bool withCleanup)
    {
        var rect = Box(parent, name, x, y, width, height, Blue);
        var group = rect.gameObject.AddComponent<CanvasGroup>();
        RectTransform cleanup = null;
        if (withCleanup)
        {
            // 블록의 오른쪽 끝에 붙어 폭만 바뀐다.
            cleanup = Box(rect, "Cleanup", 0f, 0f, 30f, height, Hex("C9D1DC"));
            cleanup.anchorMin = cleanup.anchorMax = new Vector2(1f, 1f);
            cleanup.anchoredPosition = Vector2.zero;
            cleanup.GetComponent<Image>().raycastTarget = false;
        }
        var label = Text(rect, "Label", 0f, 0f, width, height, "영화", 15f, Color.white, true, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);

        var block = rect.gameObject.AddComponent<TimetableBlock>();
        Set(block, ("background", rect.GetComponent<Image>()), ("label", label), ("cleanup", cleanup), ("group", group));
        return block;
    }

    private static void Taskbar(DesktopScreen screen, DesktopWindow template, DesktopWindow[] windows, string[] icons,
        string[] names)
    {
        var so = new SerializedObject(screen);
        var apps = so.FindProperty("apps");
        Button stockIcon = null;
        for (int i = 0; i < apps.arraySize; i++)
        {
            var app = apps.GetArrayElementAtIndex(i);
            if (app.FindPropertyRelative("window").objectReferenceValue == template)
                stockIcon = (Button)app.FindPropertyRelative("icon").objectReferenceValue;
        }
        var bar = stockIcon.transform.parent;
        // 앞서 만든 것과 사라진 항목을 빼고 다시 붙인다.
        for (int i = apps.arraySize - 1; i >= 0; i--)
        {
            var window = apps.GetArrayElementAtIndex(i).FindPropertyRelative("window").objectReferenceValue as DesktopWindow;
            if (window == null || Array.IndexOf(windows, window) >= 0) apps.DeleteArrayElementAtIndex(i);
        }

        var start = ((RectTransform)stockIcon.transform).anchoredPosition;
        for (int i = 0; i < windows.Length; i++)
        {
            var old = bar.Find(names[i]);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var icon = UnityEngine.Object.Instantiate(stockIcon.gameObject, bar);
            icon.name = names[i];
            ((RectTransform)icon.transform).anchoredPosition = start + new Vector2(64f * (i + 1), 0f);
            icon.transform.Find("Icon").GetComponent<Image>().sprite = Load<Sprite>(Icons + icons[i]);
            var mark = icon.transform.Find("OpenMark").gameObject;
            mark.SetActive(false);
            icon.GetComponent<Image>().color = stockIcon.image.color;

            apps.arraySize++;
            var app = apps.GetArrayElementAtIndex(apps.arraySize - 1);
            app.FindPropertyRelative("window").objectReferenceValue = windows[i];
            app.FindPropertyRelative("icon").objectReferenceValue = icon.GetComponent<Button>();
            app.FindPropertyRelative("openMark").objectReferenceValue = mark;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void UnlockButtons(CinemaShop shop)
    {
        var panel = Find<MenuUnlockPanel>();
        Set(panel, ("shop", shop));
        var so = new SerializedObject(panel);
        var cards = so.FindProperty("cards");
        for (int i = 0; i < cards.arraySize; i++)
        {
            var card = cards.GetArrayElementAtIndex(i);
            var locked = (GameObject)card.FindPropertyRelative("locked").objectReferenceValue;
            var image = locked.GetComponent<Image>();
            var button = locked.GetComponent<Button>();
            if (button == null) button = locked.AddComponent<Button>();
            image.color = Blue;
            image.raycastTarget = true;
            button.targetGraphic = image;
            var colors = button.colors;
            colors.disabledColor = new Color(0.8f, 0.75f, 0.7f, 0.6f);
            button.colors = colors;
            card.FindPropertyRelative("unlockButton").objectReferenceValue = button;
            card.FindPropertyRelative("unlockLabel").objectReferenceValue = locked.GetComponentInChildren<TMP_Text>(true);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 정산 영수증의 고정비 줄에 투자 지출도 함께 적는다.
    private static void RenameSettlementRow()
    {
        var settlement = Find<SettlementUI>();
        foreach (var text in settlement.transform.root.GetComponentsInChildren<TMP_Text>(true))
            if (text.text == "고정비")
            {
                text.text = "투자·고정비";
                EditorUtility.SetDirty(text);
            }
    }

    // ── 도우미 ──

    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var rect = Rect(parent, name, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = round;
        image.type = Image.Type.Sliced;
        image.color = color;
        return rect;
    }

    private static Image Picture(Transform parent, string name, float x, float y, float width, float height, Sprite sprite,
        Color color)
    {
        var image = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(Transform parent, string name, float x, float y, float width, float height, string value,
        float size, Color color, bool bold, TextAlignmentOptions align)
    {
        var text = Rect(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = bold ? boldFont : font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }

    private static Button ButtonAt(Transform parent, string name, float x, float y, float width, float height, string value,
        out TMP_Text label)
    {
        var rect = Box(parent, name, x, y, width, height, Blue);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var colors = button.colors;
        colors.disabledColor = new Color(0.8f, 0.75f, 0.7f, 0.6f);
        button.colors = colors;
        label = Text(rect, "Text", 0f, 0f, width, height, value, 17f, Color.white, true, TextAlignmentOptions.Center);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static T Find<T>() where T : UnityEngine.Object
    {
        var found = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        if (found == null) throw new InvalidOperationException($"씬에 {typeof(T).Name}이(가) 없습니다.");
        return found;
    }

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new InvalidOperationException($"에셋이 없습니다: {path}");
        return asset;
    }

    private static UnityEngine.Object Ref(UnityEngine.Object target, string field) =>
        new SerializedObject(target).FindProperty(field).objectReferenceValue;

    private static void Set(UnityEngine.Object target, params (string field, UnityEngine.Object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in values) so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(UnityEngine.Object target, string field, List<UnityEngine.Object> values)
    {
        var so = new SerializedObject(target);
        var array = so.FindProperty(field);
        array.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.magenta;
}
