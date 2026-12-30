using System;
using System.Collections;
using System.Globalization;
using CinemaRush.Core;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 일일 정산 화면. 영업이 끝나면 커튼이 닫혔다 열리며 나타나고,
    /// 마감 영수증 → 도장 → 잔고 → 손님 → 특이사항 → 평판 순으로 움직인다. 누르면 그 장면의 끝으로 넘어간다.
    /// 떠 있는 동안 게임 시간을 멈추고 플레이어 조작을 끈다.
    /// 오브젝트·레이아웃·스타일은 씬에 두고 여기서는 값과 표시, 움직임만 바꾼다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class SettlementUI : MonoBehaviour
    {
        [Serializable]
        private struct IncidentStyle
        {
            public IncidentType type;
            public string title;
            public Sprite icon;
        }

        [Serializable]
        private struct Note
        {
            public RectTransform root;
            public Image paper;
            public Image icon;
            public TMP_Text title;
            public TMP_Text detail;
        }

        private enum Phase { Closed, Entering, Revealing, Ready, Leaving, Closing }

        // 장면이 시작되자마자 누른 것은 게임을 하던 클릭일 수 있어 넘기기로 치지 않는다.
        private const float SkipGuardSeconds = 0.3f;
        private const int PaperSteps = 18;
        private const float FaceSeconds = 0.25f;
        private const float NoteSeconds = 0.35f;
        private const float NoteGap = 0.4f;
        private const float WarningInSeconds = 0.45f, WarningOutSeconds = 0.5f;

        [Header("연결")]
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;

        [Header("열릴 때 닫거나 끌 것")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private BillUI billUI;
        [SerializeField] private DebugPanel debugPanel;
        [SerializeField] private ScoopTimingGame scoopGame;
        [SerializeField] private PopcornScoopGame popcornGame;

        [Header("커튼")]
        [SerializeField] private GameObject curtain;
        [SerializeField] private RectTransform curtainLeft;
        [SerializeField] private RectTransform curtainRight;
        [SerializeField] private TMP_Text caption;
        [SerializeField, Min(0.05f)] private float curtainSeconds = 0.65f;
        [SerializeField, Min(0f)] private float captionSeconds = 0.9f;

        [Header("정산 화면")]
        [SerializeField] private GameObject panel;

        [Header("영수증")]
        [Tooltip("위를 가리는 마스크 안에서 내려온다")]
        [SerializeField] private RectTransform paper;
        [SerializeField, Min(0.05f)] private float paperSeconds = 1.2f;
        [SerializeField] private TMP_Text receiptTitle;
        [SerializeField] private TMP_Text concessionText;
        [SerializeField] private TMP_Text ticketText;
        [Tooltip("사례금이 있는 날만 보이는 줄")]
        [SerializeField] private GameObject rewardRow;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text suppliesText;
        [SerializeField] private TMP_Text wagesText;
        [SerializeField] private TMP_Text fixedCostText;
        [SerializeField] private TMP_Text netText;
        [SerializeField] private RectTransform stamp;
        [SerializeField] private CanvasGroup stampGroup;
        [SerializeField] private Image stampRing;
        [SerializeField] private TMP_Text stampText;

        [Header("제목과 잔고")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text closeTimeText;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField, Min(0.05f)] private float countSeconds = 0.8f;
        [SerializeField] private RectTransform deltaChip;
        [SerializeField] private Image deltaChipImage;
        [SerializeField] private TMP_Text deltaText;

        [Header("평판")]
        [Tooltip("별 다섯 개 위에 겹친 마스크. 폭으로 별점을 나타낸다")]
        [SerializeField] private RectTransform starsFill;
        [SerializeField] private TMP_Text repText;
        [SerializeField] private RectTransform repChip;
        [SerializeField] private Image repChipImage;
        [SerializeField] private TMP_Text repChipText;
        [SerializeField] private CanvasGroup breakdownGroup;
        [SerializeField] private TMP_Text breakdownText;

        [Header("손님")]
        [Tooltip("주문 하나에 얼굴 하나. 모자라면 남은 수를 글자로 적는다")]
        [SerializeField] private Image[] faces;
        [SerializeField] private CanvasGroup tallyGroup;
        [SerializeField] private TMP_Text tallyText;
        [SerializeField] private TMP_Text moreFacesText;
        [SerializeField] private Sprite happyFace;
        [SerializeField] private Sprite sadFace;
        [SerializeField] private Sprite leftIcon;

        [Header("특이사항")]
        [SerializeField] private Note[] notes;
        [Tooltip("적힌 순서대로 메모가 붙는다")]
        [SerializeField] private IncidentStyle[] incidentStyles;
        [Tooltip("사건이 없는 날에 찍힌다")]
        [SerializeField] private TMP_Text noIncidentText;

        [Header("폐점")]
        [Tooltip("폐점 전날까지 화면 가운데에 뜨는 경고문. 누르면 날아간다")]
        [SerializeField] private GameObject warning;
        [SerializeField] private Image warningDim;
        [SerializeField] private Button warningButton;
        [SerializeField] private RectTransform warningSheet;
        [SerializeField] private TMP_Text warningTitle;
        [SerializeField] private TMP_Text warningDetail;
        [SerializeField] private ClosureView closure;

        [Header("버튼")]
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextText;
        [Tooltip("폐점한 날의 버튼 글자")]
        [SerializeField] private string closedNextLabel = "확인 →";
        [Tooltip("저장 슬롯 화면을 여는 버튼. 다음 날 버튼과 함께 나타난다")]
        [SerializeField] private Button saveButton;
        [SerializeField] private SettingsMenuUI settingsMenu;

        [Header("색")]
        [SerializeField] private Color good = new Color32(0x8f, 0xd1, 0x9e, 0xff);
        [SerializeField] private Color amber = new Color32(0xf2, 0xc1, 0x4e, 0xff);
        [SerializeField] private Color bad = new Color32(0xf2, 0xa0, 0x93, 0xff);
        [SerializeField] private Color balanceColor = new Color32(0xf2, 0xc1, 0x4e, 0xff);
        [SerializeField] private Color stampGood = new Color32(0x2f, 0x7d, 0x4f, 0xff);
        [SerializeField] private Color stampBad = new Color32(0xb8, 0x48, 0x3e, 0xff);
        [SerializeField] private Color stampEven = new Color32(0x6b, 0x66, 0x5c, 0xff);
        [SerializeField] private Color chipGood = new Color32(0x23, 0x46, 0x2f, 0xff);
        [SerializeField] private Color chipGoodText = new Color32(0xa9, 0xe6, 0xba, 0xff);
        [SerializeField] private Color chipBad = new Color32(0x5a, 0x2b, 0x27, 0xff);
        [SerializeField] private Color chipBadText = new Color32(0xf6, 0xb8, 0xae, 0xff);
        [SerializeField] private Color noteResolved = new Color32(0xf7, 0xe3, 0xa1, 0xff);
        [SerializeField] private Color noteFailed = new Color32(0xf6, 0xc1, 0xb5, 0xff);
        [SerializeField] private Color noteReward = new Color32(0xcf, 0xe8, 0xb4, 0xff);

        private readonly char[] balanceChars = new char[32];
        private DayReport report;
        private Phase phase;
        private float phaseStart;
        private bool skip;
        private float previousTimeScale = 1f;
        private int shownBalance;
        private int faceCount;
        private int noteCount;
        private float[] noteTilts;
        private float warningTilt;
        private float warningDimAlpha;
        private Vector2 warningHome;
        private string nextLabel;
        private bool warned;
        private bool dismissed;

        /// <summary>정산 화면이나 그 커튼이 떠 있는지. 플레이어 조작을 켜고 끄는 다른 화면은 이 동안 열지 않는다.</summary>
        public static bool IsOpen { get; private set; }

        private void Awake()
        {
            nextButton.onClick.AddListener(HandleNextClicked);
            saveButton.onClick.AddListener(settingsMenu.OpenSlots);
            // 기울기는 씬에 놓은 값을 기억해 두고 붙는 연출이 끝나면 되돌린다.
            noteTilts = new float[notes.Length];
            for (int i = 0; i < notes.Length; i++) noteTilts[i] = Mathf.DeltaAngle(0f, notes[i].root.localEulerAngles.z);
            warningTilt = Mathf.DeltaAngle(0f, warningSheet.localEulerAngles.z);
            warningDimAlpha = warningDim.color.a;
            warningHome = warningSheet.anchoredPosition;
            warningButton.onClick.AddListener(() => dismissed = true);
            nextLabel = nextText.text;
            panel.SetActive(false);
            curtain.SetActive(false);
            closure.Hide();
        }

        private void OnEnable()
        {
            settlement.DayClosed += HandleDayClosed;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            settlement.DayClosed -= HandleDayClosed;
            gameManager.OnStateChanged -= HandleState;
            if (phase != Phase.Closed) Time.timeScale = previousTimeScale;
            phase = Phase.Closed;
            IsOpen = false;
        }

        private void Update()
        {
            if (phase == Phase.Closed || phase == Phase.Ready || SettingsMenuUI.IsOpen) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Time.unscaledTime - phaseStart > SkipGuardSeconds)
                skip = true;
        }

        private void HandleDayClosed(DayReport closed)
        {
            StopAllCoroutines();
            report = closed;
            StartCoroutine(Enter());
        }

        // 디버그 키(F6)처럼 버튼이 아닌 곳에서 다음 날로 넘어가면 바로 닫는다.
        private void HandleState(DayState next)
        {
            if (next != DayState.Prep || phase == Phase.Closed || phase == Phase.Leaving) return;
            StopAllCoroutines();
            panel.SetActive(false);
            curtain.SetActive(false);
            closure.Hide();
            Time.timeScale = previousTimeScale;
            Release();
        }

        private void HandleNextClicked()
        {
            if (phase == Phase.Ready) StartCoroutine(report.Closed ? Close() : Leave());
        }

        private IEnumerator Enter()
        {
            Begin(Phase.Entering);
            Freeze();
            curtain.SetActive(true);
            caption.alpha = 0f;
            yield return Tween(curtainSeconds, CurtainAt);

            // 커튼에 가려진 동안 열려 있던 화면을 닫고 정산 화면을 채운다.
            CloseOverlays();
            panel.SetActive(true);
            Fill();
            Pose(0f);
            yield return ShowCaption($"{report.Day}일차 상영 종료");
            yield return Tween(curtainSeconds, k => CurtainAt(1f - k));
            curtain.SetActive(false);

            yield return Reveal();
        }

        private IEnumerator Reveal()
        {
            Begin(Phase.Revealing);
            yield return Tween(paperSeconds, PaperAt);
            yield return Wait(0.15f);
            yield return Tween(0.35f, StampAt);
            yield return Wait(0.2f);
            yield return Tween(countSeconds, k =>
            {
                BalanceAt(k);
                StarsAt(report.StarsBefore * Mathf.Clamp01(k * 1.6f));
            });
            yield return Tween(0.3f, k => Pop(deltaChip, k));

            float gap = faceCount > 0 ? Mathf.Min(0.07f, 0.8f / faceCount) : 0f;
            float facesSeconds = gap * faceCount + FaceSeconds;
            yield return Tween(facesSeconds, k => FacesAt(k * facesSeconds, gap));
            yield return Tween(0.25f, k => tallyGroup.alpha = k);

            float notesSeconds = NoteGap * Mathf.Max(0, noteCount - 1) + NoteSeconds;
            yield return Tween(notesSeconds, k => NotesAt(k * notesSeconds));
            yield return Tween(0.6f, ReputationAt);
            yield return Tween(0.3f, k =>
            {
                Pop(repChip, k);
                breakdownGroup.alpha = k;
            });
            if (warned) yield return ShowWarning();
            yield return Tween(0.35f, PopButtons);
            nextButton.interactable = saveButton.interactable = true;
            phase = Phase.Ready;
        }

        // 폐점한 날은 다음 날로 가지 않고 커튼 뒤에서 폐점 화면으로 바꾼다. 남는 선택은 그 화면의 버튼이다.
        private IEnumerator Close()
        {
            Begin(Phase.Leaving);
            nextButton.interactable = false;
            curtain.SetActive(true);
            caption.alpha = 0f;
            yield return Tween(curtainSeconds, CurtainAt);

            panel.SetActive(false);
            closure.Show(report, gameManager.Config);
            yield return Tween(curtainSeconds, k => CurtainAt(1f - k));
            curtain.SetActive(false);

            Begin(Phase.Closing);
            yield return Tween(ClosureView.Duration, k => closure.At(k * ClosureView.Duration));
            phase = Phase.Ready;
        }

        private IEnumerator Leave()
        {
            Begin(Phase.Leaving);
            nextButton.interactable = saveButton.interactable = false;
            curtain.SetActive(true);
            caption.alpha = 0f;
            yield return Tween(curtainSeconds, CurtainAt);

            panel.SetActive(false);
            Time.timeScale = previousTimeScale;
            gameManager.StartNextDay();
            yield return ShowCaption($"{gameManager.CurrentDay}일차 영업 준비");
            yield return Tween(curtainSeconds, k => CurtainAt(1f - k));
            curtain.SetActive(false);
            Release();
        }

        private void Begin(Phase next)
        {
            phase = next;
            phaseStart = Time.unscaledTime;
            skip = false;
        }

        private void Freeze()
        {
            IsOpen = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            SetPlayer(false);
        }

        private void Release()
        {
            SetPlayer(true);
            phase = Phase.Closed;
            IsOpen = false;
        }

        // 미니게임과 확대 화면은 닫으면서 조작을 다시 켜므로 마지막에 한 번 더 끈다.
        private void CloseOverlays()
        {
            if (scoopGame != null) scoopGame.Cancel();
            if (popcornGame != null) popcornGame.Cancel();
            MonitorZoomView.CloseImmediately();
            if (billUI != null) billUI.ForceClose();
            if (debugPanel != null) debugPanel.Close();
            SetPlayer(false);
        }

        private void SetPlayer(bool on)
        {
            if (playerController != null) playerController.enabled = on;
            if (playerInteractor != null) playerInteractor.enabled = on;
        }

        private void Fill()
        {
            var ledger = report.Ledger;
            int net = ledger.NetProfit;

            receiptTitle.text = $"{report.Day}일차 마감 영수증";
            concessionText.text = Signed(ledger.Total(MoneySource.ConcessionSales));
            ticketText.text = Signed(ledger.Total(MoneySource.TicketSales));
            int reward = ledger.Total(MoneySource.Reward);
            rewardRow.SetActive(reward != 0);
            rewardText.text = Signed(reward);
            suppliesText.text = Signed(ledger.Total(MoneySource.Supplies));
            wagesText.text = Signed(ledger.Total(MoneySource.Wages));
            fixedCostText.text = Signed(ledger.Total(MoneySource.FixedCost) + ledger.Total(MoneySource.Investment));
            netText.text = Signed(net);

            var stampColor = net > 0 ? stampGood : net < 0 ? stampBad : stampEven;
            stampText.text = net > 0 ? "흑자" : net < 0 ? "적자" : "본전";
            stampText.color = stampColor;
            stampRing.color = stampColor;

            titleText.text = $"{report.Day}일차 마감!";
            // 일찍 퇴근한 날이 있으므로 마감 시각이 아니라 멈춘 시계를 적는다.
            var time = TimeManager.Instance;
            // 어셔 교육처럼 시계가 흐르지 않은 날은 시각을 적지 않는다.
            closeTimeText.text = time.GameMinutes > time.OpenMinutes ? $"{time.Hour:00}:{time.Minute:00} 영업 종료" : "영업 종료";
            shownBalance = int.MinValue;
            balanceText.color = ledger.ClosingBalance < 0 ? bad : balanceColor;
            deltaText.text = $"{Signed(net)}원";
            Tint(deltaChipImage, deltaText, net >= 0);

            float change = report.StarsAfter - report.StarsBefore;
            repChipText.text = Mathf.Abs(change) < 0.005f ? "변화 없음"
                : $"{(change > 0f ? "▲" : "▼")} {Stars(Mathf.Abs(change))}";
            Tint(repChipImage, repChipText, change > -0.005f);
            string incidentPart = report.Incidents.Count > 0 ? SignedStars(report.IncidentStars) : "없음";
            breakdownText.text = $"주문 {SignedStars(report.OrderStars)} · 사건 {incidentPart}";

            nextText.text = report.Closed ? closedNextLabel : nextLabel;
            saveButton.gameObject.SetActive(!report.Closed);
            FillWarning();
            FillFaces();
            FillNotes();
            // 사례금 줄이 있고 없고에 따라 영수증 높이가 달라지므로 바로 다시 잰다.
            LayoutRebuilder.ForceRebuildLayoutImmediate(paper);
        }

        private void FillWarning()
        {
            var config = gameManager.Config;
            int count = report.LowStars.Count;
            warned = count > 0 && !report.Closed;
            warning.SetActive(false);
            if (!warned) return;

            int remain = config.ClosureDays - count;
            warningTitle.text = $"폐점 경고 {count}/{config.ClosureDays}";
            warningDetail.text = $"평점 {Stars(config.ClosureStars)} 미만\n" +
                (remain == 1 ? "내일도 지속 시 폐점" : $"{remain}일 더 지속 시 폐점");
        }

        // 연출을 넘기고 있어도 경고문은 눌러야 사라진다.
        private IEnumerator ShowWarning()
        {
            warning.SetActive(true);
            warningButton.interactable = false;
            warningSheet.anchoredPosition = warningHome;
            yield return Tween(WarningInSeconds, WarningIn);
            dismissed = false;
            warningButton.interactable = true;
            while (!dismissed) yield return null;
            warningButton.interactable = false;
            // 닫으려고 누른 것이 날아가는 장면까지 넘기지 않게 한다.
            skip = false;
            yield return Tween(WarningOutSeconds, WarningOut);
            warning.SetActive(false);
        }

        private void WarningIn(float k)
        {
            Stick(warningSheet, warningTilt, k);
            Fade(warningDim, warningDimAlpha * k);
        }

        // 살짝 눌렸다가 돌면서 오른쪽 위로 날아간다.
        private void WarningOut(float k)
        {
            float fly = k * k * (2.7f * k - 1.7f);
            warningSheet.anchoredPosition = warningHome + new Vector2(1500f, 900f) * fly;
            warningSheet.localRotation = Quaternion.Euler(0f, 0f, warningTilt - 200f * fly);
            Fade(warningDim, warningDimAlpha * (1f - k));
        }

        private static void Fade(Image image, float alpha)
        {
            var color = image.color;
            color.a = alpha;
            image.color = color;
        }

        // 칸이 모자라면 놓친 주문과 누락 주문을 먼저 보여 주고 남은 칸을 성공으로 채운다.
        private void FillFaces()
        {
            int total = report.Succeeded + report.Missed + report.Left;
            int leftShown = Mathf.Min(report.Left, faces.Length);
            int missedShown = Mathf.Min(report.Missed, faces.Length - leftShown);
            int happyShown = Mathf.Min(report.Succeeded, faces.Length - leftShown - missedShown);
            faceCount = happyShown + missedShown + leftShown;

            for (int i = 0; i < faces.Length; i++)
            {
                var face = faces[i];
                face.gameObject.SetActive(i < faceCount);
                if (i >= faceCount) continue;
                bool happy = i < happyShown;
                bool sad = !happy && i < happyShown + missedShown;
                face.sprite = happy ? happyFace : sad ? sadFace : leftIcon;
            }

            tallyText.text = $"주문 <color=#{Hex(good)}>성공 {report.Succeeded}</color> · " +
                             $"<color=#{Hex(amber)}>누락 {report.Missed}</color> · " +
                             $"<color=#{Hex(bad)}>놓침 {report.Left}</color>";
            moreFacesText.text = total == 0 ? "오늘은 주문이 없었어요"
                : total > faceCount ? $"외 {total - faceCount}건" : string.Empty;
        }

        // 같은 종류의 사건은 메모 한 장에 건수로 묶는다.
        private void FillNotes()
        {
            noteCount = 0;
            foreach (var style in incidentStyles)
            {
                if (noteCount >= notes.Length) break;
                int count = 0, resolved = 0, reward = 0;
                float stars = 0f;
                foreach (var incident in report.Incidents)
                {
                    if (incident.Type != style.type) continue;
                    if (incident.Counted) count++;
                    if (incident.Resolved) resolved++;
                    stars += incident.Stars;
                    reward += incident.Reward;
                }
                if (count == 0) continue;

                var note = notes[noteCount++];
                note.title.text = style.title;
                string detail = count > 1 ? $"처리 {resolved} · 방치 {count - resolved}" : resolved > 0 ? "처리 완료" : "방치";
                if (Mathf.Abs(stars) >= 0.005f) detail += $"\n평판 {SignedStars(stars)}";
                if (reward > 0) detail += $"\n{Signed(reward)}원";
                note.detail.text = detail;
                note.paper.color = resolved < count ? noteFailed : reward > 0 ? noteReward : noteResolved;
                note.icon.sprite = style.icon;
                note.icon.enabled = style.icon != null;
            }

            for (int i = 0; i < notes.Length; i++) notes[i].root.gameObject.SetActive(i < noteCount);
            noIncidentText.gameObject.SetActive(noteCount == 0);
        }

        // 연출 요소를 전부 시작(0)이나 끝(1) 상태로 둔다.
        private void Pose(float k)
        {
            PaperAt(k);
            StampAt(k);
            BalanceAt(k);
            Pop(deltaChip, k);
            FacesAt(k * 10f, 0f);
            tallyGroup.alpha = k;
            NotesAt(k * 10f);
            StarsAt(report.StarsAfter * k);
            repText.text = Stars(k < 1f ? report.StarsBefore : report.StarsAfter);
            Pop(repChip, k);
            breakdownGroup.alpha = k;
            PopButtons(k);
            nextButton.interactable = saveButton.interactable = k >= 1f;
        }

        private void PopButtons(float k)
        {
            Pop((RectTransform)nextButton.transform, k);
            Pop((RectTransform)saveButton.transform, k);
        }

        // 0은 열림, 1은 닫힘. 앵커를 옮기므로 해상도와 상관없이 화면 밖까지 나간다.
        private void CurtainAt(float k)
        {
            float left = (k * k * (3f - 2f * k) - 1f) * 0.5f;
            curtainLeft.anchorMin = new Vector2(left, 0f);
            curtainLeft.anchorMax = new Vector2(left + 0.5f, 1f);
            curtainRight.anchorMin = new Vector2(0.5f - left, 0f);
            curtainRight.anchorMax = new Vector2(1f - left, 1f);
        }

        // 프린터가 한 칸씩 밀어내는 것처럼 끊어서 내린다.
        private void PaperAt(float k)
        {
            float shown = Mathf.Floor(k * PaperSteps) / PaperSteps;
            paper.anchoredPosition = new Vector2(paper.anchoredPosition.x, paper.rect.height * (1f - shown));
        }

        private void StampAt(float k)
        {
            float scale = k < 0.65f ? Mathf.Lerp(2.6f, 0.86f, k / 0.65f) : Mathf.Lerp(0.86f, 1f, (k - 0.65f) / 0.35f);
            stamp.localScale = new Vector3(scale, scale, 1f);
            stampGroup.alpha = Mathf.Clamp01(k / 0.65f);
        }

        private void BalanceAt(float k)
        {
            var ledger = report.Ledger;
            if (k >= 1f)
            {
                ShowBalance(ledger.ClosingBalance);
                return;
            }
            float eased = 1f - Mathf.Pow(1f - k, 3f);
            int value = Mathf.RoundToInt(Mathf.Lerp(ledger.OpeningBalance, ledger.ClosingBalance, eased));
            // 올라가는 동안은 100원 단위로만 바꿔 갱신을 줄인다.
            ShowBalance(value / 100 * 100);
        }

        // 연출 중에 문자열을 새로 만들지 않게 버퍼에 써서 넘긴다.
        private void ShowBalance(int value)
        {
            if (value == shownBalance) return;
            shownBalance = value;
            value.TryFormat(balanceChars, out int length, "N0", CultureInfo.InvariantCulture);
            balanceChars[length++] = '원';
            balanceText.SetCharArray(balanceChars, 0, length);
        }

        private void StarsAt(float stars)
        {
            float full = ((RectTransform)starsFill.parent).rect.width;
            starsFill.sizeDelta = new Vector2(full * stars / ReputationManager.MaxStars, starsFill.sizeDelta.y);
        }

        private void ReputationAt(float k)
        {
            StarsAt(Mathf.Lerp(report.StarsBefore, report.StarsAfter, k));
            if (k >= 1f) repText.text = Stars(report.StarsAfter);
        }

        private void FacesAt(float time, float gap)
        {
            for (int i = 0; i < faceCount; i++)
                Pop((RectTransform)faces[i].transform, Mathf.Clamp01((time - i * gap) / FaceSeconds));
        }

        // 메모는 하나씩 붙는다. 사건이 없으면 "없음"만 나타난다.
        private void NotesAt(float time)
        {
            if (noteCount == 0)
            {
                noIncidentText.alpha = Mathf.Clamp01(time / NoteSeconds);
                return;
            }
            for (int i = 0; i < noteCount; i++)
                Stick(notes[i].root, noteTilts[i], Mathf.Clamp01((time - i * NoteGap) / NoteSeconds));
        }

        private static void Stick(RectTransform rect, float tilt, float k)
        {
            float scale = k <= 0f ? 0f
                : k < 0.7f ? Mathf.Lerp(1.7f, 0.94f, k / 0.7f)
                : Mathf.Lerp(0.94f, 1f, (k - 0.7f) / 0.3f);
            rect.localScale = new Vector3(scale, scale, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(tilt - 10f, tilt, Mathf.Clamp01(k / 0.7f)));
        }

        private static void Pop(RectTransform rect, float k)
        {
            float scale = k >= 1f ? 1f
                : k < 0.7f ? Mathf.Lerp(0f, 1.15f, k / 0.7f)
                : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f);
            rect.localScale = new Vector3(scale, scale, 1f);
        }

        private IEnumerator ShowCaption(string text)
        {
            caption.text = text;
            yield return Tween(0.25f, k => caption.alpha = k);
            yield return Wait(captionSeconds);
            caption.alpha = 0f;
        }

        // 게임 시간을 멈춘 채 움직이므로 unscaled 시간을 쓰고, 설정 창이 열려 있으면 기다린다.
        private static float Step() => SettingsMenuUI.IsOpen ? 0f : Time.unscaledDeltaTime;

        private IEnumerator Tween(float seconds, Action<float> apply)
        {
            for (float t = 0f; t < seconds && !skip; t += Step())
            {
                apply(t / seconds);
                yield return null;
            }
            apply(1f);
        }

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !skip; t += Step()) yield return null;
        }

        private void Tint(Image chip, TMP_Text label, bool positive)
        {
            chip.color = positive ? chipGood : chipBad;
            label.color = positive ? chipGoodText : chipBadText;
        }

        private static string Signed(int value) => value.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture);

        private static string Stars(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);

        private static string SignedStars(float value) => value.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
