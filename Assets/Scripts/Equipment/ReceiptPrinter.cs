using System.Collections;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Orders;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 주문을 접수하면 단말기의 용지 출구에서 영수증을 밀어내고, 주문이 빠지면 그 영수증을 치운다. 출구에 남은 영수증은 다음 출력 때 옆자리로 옮긴다.
    /// </summary>
    public class ReceiptPrinter : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Receipt receiptPrefab;
        [Tooltip("주문이 빠질 때 손에 든 영수증을 빼낸다")]
        [SerializeField] private PlayerHands hands;
        [Header("용지 출구")]
        [Tooltip("위치는 출구, 앞(Z) 방향은 용지가 나가는 쪽")]
        [SerializeField] private Transform slot;
        [Tooltip("영수증 길이(m)")]
        [SerializeField, Min(0.01f)] private float receiptLength = 0.15f;
        [SerializeField, Min(0.01f)] private float printSeconds = 1.2f;
        [Tooltip("감열 프린터처럼 끊어서 밀어내는 횟수")]
        [SerializeField, Min(1)] private int feedSteps = 12;

        [Header("치워 둘 자리")]
        [Tooltip("출구에 남은 영수증이 놓일 자리. 앞에서부터 비어 있는 곳을 쓴다")]
        [SerializeField] private Transform[] outputPoints;
        [Tooltip("이 거리 안에 영수증이 있으면 그 자리는 차 있다고 본다(m)")]
        [SerializeField, Min(0f)] private float occupiedRadius = 0.05f;
        [Tooltip("자리가 모두 차서 겹쳐 놓을 때 위로 쌓는 간격(m)")]
        [SerializeField, Min(0f)] private float stackStep = 0.006f;
        [Tooltip("치워 둘 때 영수증마다 좌우로 비트는 최대 각도(도)")]
        [SerializeField, Range(0f, 90f)] private float maxTwist = 18f;
        [Tooltip("치워 둘 때 영수증마다 자리에서 어긋나는 최대 거리(m). occupiedRadius보다 작게")]
        [SerializeField, Min(0f)] private float maxOffset = 0.015f;

        private readonly List<Receipt> printed = new List<Receipt>();
        private Receipt atSlot;
        private Coroutine feeding;

        private Vector3 SlotRestPosition => slot.position + slot.forward * (receiptLength * 0.5f);

        private void OnEnable()
        {
            orders.Accepted += Print;
            orders.ReprintRequested += Reprint;
            orders.Removed += Discard;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            orders.Accepted -= Print;
            orders.ReprintRequested -= Reprint;
            orders.Removed -= Discard;
            gameManager.OnStateChanged -= HandleState;
        }

        private void Print(Order order)
        {
            ClearSlot();

            var receipt = Instantiate(receiptPrefab, slot.position, slot.rotation);
            receipt.name = $"Receipt_{order.Number}";
            receipt.Print(order);
            printed.Add(receipt);
            atSlot = receipt;
            feeding = StartCoroutine(Feed(receipt));
        }

        /// <summary>출력 중인 영수증을 기다리지 않고 다 뽑아 낸다(디버그용).</summary>
        public void FinishPrinting()
        {
            if (feeding == null) return;
            StopCoroutine(feeding);
            feeding = null;
            if (atSlot == null) return;
            atSlot.transform.localScale = Vector3.one;
            atSlot.transform.position = SlotRestPosition;
            SetPickable(atSlot, true);
        }

        // 픽업존에 붙은 것은 트레이 표시이므로 두고, 붙지 않은 것만 치운 뒤 새로 뽑는다.
        private void Reprint(Order order)
        {
            foreach (var receipt in printed.FindAll(r => r != null && r.Order == order && !r.IsAssigned))
                Discard(receipt);
            Print(order);
        }

        private void Discard(Order order)
        {
            foreach (var receipt in printed.FindAll(r => r != null && r.Order == order))
                Discard(receipt);
        }

        private void Discard(Receipt receipt)
        {
            printed.Remove(receipt);
            if (receipt == atSlot)
            {
                if (feeding != null) StopCoroutine(feeding);
                feeding = null;
                atSlot = null;
            }
            hands.Remove(receipt.gameObject);
            // 떼어 내야 픽업존이 할당을 바로 푼다.
            receipt.gameObject.SetActive(false);
            receipt.transform.SetParent(null);
            Destroy(receipt.gameObject);
        }

        // 아직 출구에 걸려 있는 영수증만 옮긴다. 손에 들었거나 이미 다른 곳에 둔 것은 그대로 둔다.
        private void ClearSlot()
        {
            if (feeding != null) StopCoroutine(feeding);
            bool printing = feeding != null;
            feeding = null;

            Receipt left = atSlot;
            atSlot = null;
            if (left == null || left.transform.parent != null) return;
            if (!printing && Vector3.Distance(left.transform.position, SlotRestPosition) > occupiedRadius) return;

            var point = FindPoint(out int stacked);
            left.transform.localScale = Vector3.one;
            Quaternion twist = Quaternion.Euler(0f, Random.Range(-maxTwist, maxTwist), 0f);
            Vector2 shift = Random.insideUnitCircle * maxOffset;
            Vector3 rest = point.position + new Vector3(shift.x, stacked * stackStep, shift.y);
            left.transform.SetPositionAndRotation(rest, twist * point.rotation);
            SetPickable(left, true);
        }

        // 꼬리를 출구에 붙인 채 길이를 늘려 밀려 나오는 것처럼 보이게 한다. 다 나오기 전에는 집을 수 없다.
        private IEnumerator Feed(Receipt receipt)
        {
            SetPickable(receipt, false);
            Transform paper = receipt.transform;
            for (float t = 0f; t < printSeconds; t += Time.deltaTime)
            {
                float k = Mathf.Max(0.02f, Mathf.Floor(t / printSeconds * feedSteps + 1f) / feedSteps);
                paper.localScale = new Vector3(1f, 1f, k);
                paper.position = slot.position + slot.forward * (receiptLength * 0.5f * k);
                yield return null;
                if (receipt == null) yield break;
            }
            paper.localScale = Vector3.one;
            paper.position = SlotRestPosition;
            SetPickable(receipt, true);
            feeding = null;
        }

        private static void SetPickable(Receipt receipt, bool pickable)
        {
            foreach (var target in receipt.GetComponentsInChildren<Collider>()) target.enabled = pickable;
        }

        // 가장 적게 쌓인 자리를 고른다. 빈 자리부터 채우고, 다 차면 고르게 나눠 쌓는다.
        private Transform FindPoint(out int stacked)
        {
            Transform best = outputPoints[0];
            stacked = Count(best);
            foreach (var point in outputPoints)
            {
                int count = Count(point);
                if (count >= stacked) continue;
                best = point;
                stacked = count;
            }
            return best;
        }

        private int Count(Transform point)
        {
            int count = 0;
            foreach (var receipt in printed)
            {
                if (receipt == null) continue;
                Vector3 offset = receipt.transform.position - point.position;
                offset.y = 0f;
                if (offset.magnitude <= occupiedRadius) count++;
            }
            return count;
        }

        // 다음 날 준비 단계에서 남은 영수증을 치운다. 손에 든 것은 슬롯이 깨지지 않도록 남긴다.
        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            if (feeding != null) StopCoroutine(feeding);
            feeding = null;
            printed.RemoveAll(receipt =>
            {
                if (receipt == null) return true;
                if (receipt.GetComponentInParent<PlayerHands>() != null) return false;
                Destroy(receipt.gameObject);
                return true;
            });
        }
    }
}
