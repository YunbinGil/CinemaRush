using System.Collections;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using CinemaRush.Screening;
using CinemaRush.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Intro
{
    /// <summary>
    /// 첫 출근의 점장 연출. 인사에 대답하기 전에는 움직일 수 없고, 출근을 확정하면 명찰을 건넨 뒤 자리로 돌아간다.
    /// [Space]는 처음이라는 대답이고, [F]는 해 봤다는 대답이다. 해 봤으면 처음부터 정식 명찰을 건넨다.
    /// </summary>
    public class BossIntro : MonoBehaviour
    {
        // 말풍선을 직접 끌 때까지 띄워 둔다.
        private const float Stay = 3600f;

        [SerializeField] private IntroSettings settings;
        [SerializeField] private ManagerNPC boss;
        [Tooltip("점장이 서서 맞이하는 곳. +Z가 플레이어를 보는 방향")]
        [SerializeField] private Transform greetSpot;
        [SerializeField] private AttendanceMachine machine;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("내가 한 대답을 잠깐 띄운다")]
        [SerializeField] private HintPopup replyPopup;

        private InputAction replyAction;
        private InputAction experiencedAction;
        private bool running;
        private bool waitingStaffTag;

        public bool Replied { get; private set; }
        /// <summary>해 봤다고 대답했는지. 그러면 튜토리얼을 하지 않는다. 세이브에 담는다.</summary>
        public bool Experienced { get; private set; }
        public bool BadgeReceived { get; private set; }
        /// <summary>"교육생"을 뗀 새 명찰을 받았는지.</summary>
        public bool StaffTagReceived { get; private set; }

        private GameObject offered;

        /// <summary>불러오기: 정식 명찰을 이미 받았으면 다시 건네지 않는다.</summary>
        public void RestoreStaffTagReceived(bool received) => StaffTagReceived = received;

        /// <summary>불러오기와 디버그의 교육 다시 하기에서 부른다.</summary>
        public void RestoreExperienced(bool experienced) => Experienced = experienced;

        private void Awake()
        {
            replyAction = inputActions.FindAction("Player/Jump", true);
            experiencedAction = inputActions.FindAction("Player/SpecialAction", true);
        }

        /// <summary>점장을 맞이 자리에 세우고 인사부터 시작한다.</summary>
        public void Begin()
        {
            running = true;
            Replied = false;
            BadgeReceived = false;
            player.Frozen = true;
            machine.Clocked += OfferBadge;
            StartCoroutine(Greet());
        }

        // 점장의 Start가 자리에 앉힌 뒤에 세운다.
        private IEnumerator Greet()
        {
            yield return null;
            boss.StandAt(greetSpot);
            // 그 사이에 건너뛰었으면 말풍선을 띄우지 않는다.
            if (Replied) yield break;
            boss.Body.Say(settings.Greeting, Stay);

            replyAction.Enable();
            // [F]는 다른 조작에도 쓰므로 대답한 뒤에도 끄지 않는다.
            experiencedAction.Enable();
            while (!Replied)
            {
                if (!SettingsMenuUI.IsOpen)
                {
                    if (replyAction.WasPressedThisFrame()) Reply();
                    else if (experiencedAction.WasPressedThisFrame()) Reply(true);
                }
                yield return null;
            }
        }

        public void Reply(bool experienced = false)
        {
            if (!running || Replied) return;
            Replied = true;
            Experienced = experienced;
            replyAction.Disable();
            player.Frozen = false;
            boss.Body.Hush();
            replyPopup.Show($"나: {(experienced ? settings.ExperiencedReply : settings.Reply)}");
        }

        private void OfferBadge()
        {
            if (BadgeReceived) return;
            boss.Body.Say(Experienced ? settings.ExperiencedBadgeLine : settings.BadgeLine, Stay);
            boss.Body.Await(InteractKey.E, settings.ReceivePrompt, null, _ => HandOver());
            HoldOut(FirstNameTag);
        }

        private ItemData FirstNameTag => Experienced ? settings.StaffNameTag : settings.NameTag;

        // 건넬 명찰을 점장 손에 들려 내민다. 받기 전에는 조준에 걸리지 않게 한다.
        private void HoldOut(ItemData item)
        {
            DropOffer();
            offered = Instantiate(item.Prefab);
            SetColliders(offered, false);
            boss.Body.HoldOut(offered.transform);
        }

        private void DropOffer()
        {
            if (offered == null) return;
            boss.Body.Withdraw();
            Destroy(offered);
            offered = null;
        }

        private static void SetColliders(GameObject view, bool on)
        {
            foreach (var part in view.GetComponentsInChildren<Collider>(true)) part.enabled = on;
        }

        private void HandOver()
        {
            if (!hands.CanPickUp)
            {
                hands.NotifyBusy();
                return;
            }
            Give(FirstNameTag);
            if (Experienced) StaffTagReceived = true;
            PlayerProfile.Lock();
            MarkBadgeReceived();
        }

        // 점장 손에 있던 명찰을 그대로 넘겨, 플레이어의 손이 그 자리에서 끌어오게 한다.
        private void Give(ItemData item)
        {
            if (offered == null) HoldOut(item);
            GameObject view = offered;
            offered = null;
            boss.Body.Withdraw();
            SetColliders(view, true);
            hands.TryPickUp(new ItemInstance(item, view));
        }

        /// <summary>
        /// 튜토리얼을 다 마치면 점장이 첫 출근 때처럼 맞이 자리에 서 있다가, 출근을 찍으면 "교육생"을 뗀 새 명찰을 건넨다.
        /// 4일차 영업 준비 때 부른다.
        /// </summary>
        public void OfferStaffTag()
        {
            // 지난번에 안 받은 명찰이 남아 있을 수 있다.
            DropOffer();
            waitingStaffTag = true;
            boss.StandAt(greetSpot);
            boss.Body.Say(settings.Greeting, Stay);
            machine.Clocked -= HoldOutStaffTag;
            machine.Clocked += HoldOutStaffTag;
        }

        /// <summary>명찰을 건네던 중이면 접고 점장을 돌려보낸다.</summary>
        public void WithdrawStaffTag()
        {
            if (!waitingStaffTag) return;
            boss.Body.CancelAwait();
            DropOffer();
            EndStaffTag();
        }

        private void HoldOutStaffTag()
        {
            boss.Body.Say(settings.StaffTagLine, Stay);
            boss.Body.Await(InteractKey.E, settings.ReceivePrompt, null, _ => HandOverStaffTag());
            HoldOut(settings.StaffNameTag);
        }

        private void HandOverStaffTag()
        {
            if (!hands.CanPickUp)
            {
                hands.NotifyBusy();
                return;
            }
            Give(settings.StaffNameTag);
            StaffTagReceived = true;
            boss.Body.CancelAwait();
            EndStaffTag();
        }

        private void EndStaffTag()
        {
            waitingStaffTag = false;
            machine.Clocked -= HoldOutStaffTag;
            boss.Body.Hush();
            StartCoroutine(Leave());
        }

        /// <summary>명찰을 받은 것으로 치고 점장을 돌려보낸다.</summary>
        public void MarkBadgeReceived()
        {
            if (!running || BadgeReceived) return;
            BadgeReceived = true;
            boss.Body.CancelAwait();
            DropOffer();
            boss.Body.Hush();
            StartCoroutine(Leave());
        }

        private IEnumerator Leave()
        {
            yield return new WaitForSeconds(settings.LeaveDelay);
            boss.ReturnFromGreeting(player.transform.position);
        }

        /// <summary>도입부를 끝낸다. 점장이 아직 서 있으면 자리로 돌려보낸다.</summary>
        public void Finish()
        {
            if (!running) return;
            Reply();
            MarkBadgeReceived();
            running = false;
            machine.Clocked -= OfferBadge;
        }
    }
}
