using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 상영관·영화 판권·장비·업그레이드·알바를 카드로 파는 페이지. 무엇을 팔지는 category로 정한다.
    /// 업그레이드는 왼쪽에서 기기를 고르면 그 기기의 것만 줄로 보여 준다.
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        public enum Shelf
        {
            Theaters,
            Movies,
            NewEquipment,
            Upgrades,
            Staff,
        }

        [System.Serializable]
        private struct MachineTab
        {
            public Button button;
            public GameObject selected;
            public Image picture;
            public TMP_Text title;
            public TMP_Text progress;
        }

        [SerializeField] private CinemaShop shop;
        [SerializeField] private Shelf shelf;
        [SerializeField] private ShopCard[] cards;
        [SerializeField] private TMP_Text bannerText;

        [Header("확인 창")]
        [SerializeField] private GameObject confirmPopup;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        [Header("업그레이드의 기기 탭")]
        [SerializeField] private MachineTab[] machineTabs;
        [SerializeField] private Image machinePicture;
        [SerializeField] private TMP_Text machineName;
        [SerializeField] private TMP_Text machineStatus;

        // 업그레이드가 있는 장비.
        private readonly List<ShopCatalog.Entry> machines = new List<ShopCatalog.Entry>();
        private int machine;
        private readonly List<ShopCatalog.Entry> entries = new List<ShopCatalog.Entry>();
        private int pending = -1;

        private void Awake()
        {
            for (int i = 0; i < cards.Length; i++) cards[i].Clicked += Ask;
            confirmButton.onClick.AddListener(Buy);
            cancelButton.onClick.AddListener(() => confirmPopup.SetActive(false));

            if (shelf == Shelf.Movies) return;
            if (shelf == Shelf.Upgrades)
            {
                SetUpMachines();
                return;
            }
            var category = shelf == Shelf.Theaters ? ShopCategory.Theater
                : shelf == Shelf.NewEquipment ? ShopCategory.Equipment
                                : ShopCategory.Staff;
            foreach (var entry in shop.Catalog.Entries)
            {
                // 처음부터 있는 장비는 살 것이 아니므로 구매 목록에서 뺀다.
                if (entry.category == category && !(category == ShopCategory.Equipment && entry.ownedAtStart))
                    entries.Add(entry);
            }
        }

        private void SetUpMachines()
        {
            foreach (var entry in shop.Catalog.Entries)
                if (entry.category == ShopCategory.Equipment && HasUpgrade(entry.id)) machines.Add(entry);
            for (int i = 0; i < machineTabs.Length; i++)
            {
                int index = i;
                machineTabs[i].button.gameObject.SetActive(i < machines.Count);
                machineTabs[i].button.onClick.AddListener(() =>
                {
                    Select(index);
                    Refresh();
                });
            }
            Select(0);
        }

        private bool HasUpgrade(string id)
        {
            foreach (var entry in shop.Catalog.Entries)
                if (entry.category == ShopCategory.Upgrade && entry.machine == id) return true;
            return false;
        }

        private void Select(int index)
        {
            machine = index;
            pending = -1;
            confirmPopup.SetActive(false);
            entries.Clear();
            if (index >= machines.Count) return;
            foreach (var entry in shop.Catalog.Entries)
                if (entry.category == ShopCategory.Upgrade && entry.machine == machines[index].id) entries.Add(entry);
        }

        private void OnEnable()
        {
            confirmPopup.SetActive(false);
            shop.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => shop.Changed -= Refresh;

        private int Count => shelf == Shelf.Movies ? shop.Movies.Count : entries.Count;

        private void Ask(ShopCard card)
        {
            pending = System.Array.IndexOf(cards, card);
            bool movie = shelf == Shelf.Movies;
            string name = movie ? shop.Movies[pending].Title : entries[pending].title;
            if (shelf == Shelf.Upgrades) name = $"{machines[machine].title} {name}";
            int price = movie ? shop.Movies[pending].PurchaseCost : entries[pending].price;
            confirmText.text = $"{name}\n{price:N0}원에 구매";
            confirmPopup.SetActive(true);
        }

        private void Buy()
        {
            confirmPopup.SetActive(false);
            if (pending < 0) return;
            if (shelf == Shelf.Movies) shop.TryBuy(shop.Movies[pending]);
            else shop.TryBuy(entries[pending]);
            pending = -1;
            Refresh();
        }

        private void Refresh()
        {
            bool open = shop.IsShoppingTime;
            if (!open) confirmPopup.SetActive(false);
            bannerText.text = open ? $"잔고 {shop.Balance:N0}원" : $"영업 준비 때만 구매 가능 · 잔고 {shop.Balance:N0}원";

            for (int i = 0; i < cards.Length; i++)
            {
                if (i >= Count) cards[i].Hide();
                else if (shelf == Shelf.Movies) ShowMovie(cards[i], shop.Movies[i]);
                else ShowEntry(cards[i], entries[i]);
            }
            if (shelf == Shelf.Upgrades) ShowMachines();
        }

        private void ShowMachines()
        {
            for (int i = 0; i < machineTabs.Length && i < machines.Count; i++)
            {
                var tab = machineTabs[i];
                int owned = 0, total = 0;
                foreach (var entry in shop.Catalog.Entries)
                {
                    if (entry.category != ShopCategory.Upgrade || entry.machine != machines[i].id) continue;
                    total++;
                    if (shop.Owns(entry)) owned++;
                }
                tab.selected.SetActive(i == machine);
                tab.picture.sprite = machines[i].picture;
                tab.title.text = machines[i].title;
                tab.progress.text = $"업그레이드 {owned} / {total}";
            }

            if (machine >= machines.Count) return;
            machinePicture.sprite = machines[machine].picture;
            machineName.text = machines[machine].title;
            machineStatus.text = shop.Owns(machines[machine]) ? "보유 중" : "미보유";
        }

        private void ShowMovie(ShopCard card, MovieData movie)
        {
            bool owned = shop.Owns(movie);
            string detail = $"{Rating(movie.Rating)} · {movie.RunMinutes}분\n티켓 {movie.TicketPrice:N0}원";
            if (!owned && movie.PurchaseReputation > 0f) detail += $"\n구매 시 평점 +{movie.PurchaseReputation:0.##}";
            string cost = owned ? "" : $"{movie.PurchaseCost:N0}원";
            card.Show(movie.Title, detail, cost, Label(owned, "보유", true, movie.PurchaseCost, "판권 구매"),
                !owned && CanPay(movie.PurchaseCost), null, movie.PosterColor);
        }

        private void ShowEntry(ShopCard card, ShopCatalog.Entry entry)
        {
            bool owned = shop.Owns(entry);
            string cost = entry.dailyWage > 0 ? $"일급 {entry.dailyWage:N0}원"
                : entry.price > 0 ? $"{entry.price:N0}원" : "";
            string verb = shelf == Shelf.Theaters ? "오픈하기" : shelf == Shelf.Staff ? "고용하기" : "구매";
            string done = shelf == Shelf.Theaters ? "운영 중" : "보유";
            card.Show(entry.title, entry.effect, cost, Label(owned, done, entry.available, entry.price, verb),
                !owned && entry.available && CanPay(entry.price), entry.picture, null);
        }

        private bool CanPay(int price) => shop.IsShoppingTime && price <= shop.Balance;

        private string Label(bool owned, string done, bool available, int price, string verb) =>
            owned ? done
            : !available ? "준비 중"
            : !shop.IsShoppingTime ? "영업 준비 때 구매"
            : price > shop.Balance ? $"{price - shop.Balance:N0}원 부족"
            : verb;

        private static string Rating(MovieRating rating) => rating switch
        {
            MovieRating.All => "전체",
            MovieRating.Age12 => "12세",
            MovieRating.Age15 => "15세",
            _ => "청불",
        };
    }
}
