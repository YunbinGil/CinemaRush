using System.Collections;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 메인·서브 슬롯의 물건을 그림으로 보여주고, 손에 든 물건이 바뀌면 이름을 잠깐 알려준다. 레이아웃과 스타일은 씬에서 조정한다.
    /// </summary>
    public class HandsHUD : MonoBehaviour
    {
        [SerializeField] private Image mainIcon;
        [SerializeField] private Image subIcon;
        [SerializeField] private FreshnessPips mainFreshness;
        [SerializeField] private FreshnessPips subFreshness;
        [Tooltip("메인 물건이 바뀔 때 슬롯 위에 잠깐 뜨는 이름")]
        [SerializeField] private HintPopup itemName;
        [Tooltip("자세히 보기 중일 때만 켜지는 안내")]
        [SerializeField] private GameObject inspectLabel;

        [Header("양 손이 바쁠 때 안내")]
        [Tooltip("인벤토리 창 위에 뜨는 문구. CanvasGroup이 필요하다")]
        [SerializeField] private CanvasGroup busyMessage;
        [SerializeField, Min(0f)] private float busyRiseDistance = 30f;
        [SerializeField, Min(0.01f)] private float busyFadeIn = 0.25f;
        [SerializeField, Min(0f)] private float busyHold = 1f;
        [SerializeField, Min(0.01f)] private float busyFadeOut = 0.5f;

        private PlayerHands bound;
        private Coroutine busyRoutine;
        private Vector2 busyRestPosition;
        private ItemInstance shownMain;

        private void Awake()
        {
            if (busyMessage == null) return;
            busyRestPosition = ((RectTransform)busyMessage.transform).anchoredPosition;
            busyMessage.alpha = 0f;
        }

        public void Bind(PlayerHands hands)
        {
            Unbind();
            bound = hands;
            shownMain = bound.Inventory.MainSlot;   // 처음 연결할 때는 이름을 알리지 않는다.
            bound.Inventory.Changed += Refresh;
            bound.InspectChanged += SetInspecting;
            bound.HandsBusy += ShowBusyMessage;
            Refresh();
            SetInspecting(bound.IsInspecting);
        }

        private void OnEnable() => Perishable.Spoiled += AnnounceSpoiled;

        private void OnDisable() => Perishable.Spoiled -= AnnounceSpoiled;

        private void OnDestroy() => Unbind();

        // 손에 든 채로 그림이 바뀌는 물건(컵을 비우는 등)은 슬롯 알림이 없어 여기서 맞춘다.
        private void Update()
        {
            if (bound == null) return;
            SetIcon(mainIcon, bound.Inventory.MainSlot);
            SetIcon(subIcon, bound.Inventory.SubSlot);
        }

        // 손에 든 음식은 조준할 수 없으므로 상하는 순간 이름으로 알린다.
        private void AnnounceSpoiled(Perishable food)
        {
            ItemInstance main = bound?.Inventory.MainSlot;
            if (itemName == null || main == null || main.View != food.gameObject || bound.IsInspecting) return;
            itemName.Show($"상한 {main.Data.DisplayName}");
        }

        private void Unbind()
        {
            if (bound == null) return;
            bound.Inventory.Changed -= Refresh;
            bound.InspectChanged -= SetInspecting;
            bound.HandsBusy -= ShowBusyMessage;
            bound = null;
        }

        /// <summary>문구가 아래에서 위로 올라오며 서서히 나타났다가 서서히 사라진다.</summary>
        private void ShowBusyMessage()
        {
            if (busyMessage == null) return;
            if (busyRoutine != null) StopCoroutine(busyRoutine);
            busyRoutine = StartCoroutine(BusyRoutine());
        }

        private IEnumerator BusyRoutine()
        {
            var rect = (RectTransform)busyMessage.transform;
            Vector2 start = busyRestPosition + Vector2.down * busyRiseDistance;

            for (float t = 0f; t < busyFadeIn; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / busyFadeIn);
                busyMessage.alpha = k;
                rect.anchoredPosition = Vector2.Lerp(start, busyRestPosition, k);
                yield return null;
            }
            busyMessage.alpha = 1f;
            rect.anchoredPosition = busyRestPosition;

            yield return new WaitForSecondsRealtime(busyHold);

            for (float t = 0f; t < busyFadeOut; t += Time.unscaledDeltaTime)
            {
                busyMessage.alpha = 1f - t / busyFadeOut;
                yield return null;
            }
            busyMessage.alpha = 0f;
            busyRoutine = null;
        }

        private void SetInspecting(bool inspecting)
        {
            if (inspectLabel != null) inspectLabel.SetActive(inspecting);
            if (inspecting && itemName != null) itemName.Hide();   // 자세히 보기 안내와 겹치지 않게
        }

        private void Refresh()
        {
            ItemInstance main = bound.Inventory.MainSlot;
            SetIcon(mainIcon, main);
            SetIcon(subIcon, bound.Inventory.SubSlot);
            SetFreshness(mainFreshness, main);
            SetFreshness(subFreshness, bound.Inventory.SubSlot);
            Announce(main);
        }

        private static void SetFreshness(FreshnessPips pips, ItemInstance item)
        {
            if (pips != null) pips.SetFood(item != null ? item.View.GetComponent<Perishable>() : null);
        }

        private static void SetIcon(Image image, ItemInstance item)
        {
            Sprite sprite = item?.Data.Icon;
            if (item != null && item.View.TryGetComponent(out IOwnIcon own) && own.Icon != null) sprite = own.Icon;
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        /// <summary>메인 물건이 달라졌을 때만 이름을 띄운다. 빈 손이 되면 바로 지운다.</summary>
        private void Announce(ItemInstance main)
        {
            if (main == shownMain) return;
            shownMain = main;
            if (itemName == null) return;

            if (main == null) itemName.Hide();
            else if (main.View.TryGetComponent(out Packaged _))
                itemName.Show($"{main.Data.DisplayName}  <color=#FFD10D>[F]</color> 봉지 뜯기");
            else if (Perishable.IsSpoiledFood(main.View)) itemName.Show($"상한 {main.Data.DisplayName}");
            else itemName.Show(main.Data.DisplayName);
        }
    }
}
