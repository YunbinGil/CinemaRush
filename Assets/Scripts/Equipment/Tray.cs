using System;
using System.Collections.Generic;
using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 트레이에 올린 물건의 목록. 올린 물건은 이 오브젝트의 자식이 되고, 다시 주우면 자식에서 빠진다.
    /// 영수증은 내용물로 세지 않는다.
    /// </summary>
    public class Tray : MonoBehaviour
    {
        private readonly Dictionary<ItemData, int> contents = new Dictionary<ItemData, int>();

        public IReadOnlyDictionary<ItemData, int> Contents => contents;

        /// <summary>잠긴 트레이의 물건은 줍거나 합칠 수 없고, 부딪혀도 밀리지 않는다.</summary>
        public bool Locked { get; private set; }

        /// <summary>물건이 오르내리거나 올려 둔 물건의 품목이 바뀌었을 때.</summary>
        public event Action Changed;

        private void OnTransformChildrenChanged() => Refresh();

        public void SetLocked(bool locked)
        {
            if (Locked == locked) return;
            Locked = locked;
            foreach (var body in GetComponentsInChildren<Rigidbody>()) body.isKinematic = locked;
        }

        /// <summary>손님이 받아 갈 때 올려 둔 물건을 모두 없앤다.</summary>
        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.TryGetComponent(out ItemPickup _)) continue;
                // 파괴는 프레임 끝에 일어나므로 먼저 떼어 내야 수량에서 바로 빠진다.
                child.gameObject.SetActive(false);
                child.SetParent(null);
                Destroy(child.gameObject);
            }
        }

        /// <summary>자식 구성은 그대로인데 품목이 바뀐 경우(뚜껑 덮기 등)에 부른다.</summary>
        public void Refresh()
        {
            contents.Clear();
            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf || !child.TryGetComponent(out ItemPickup pickup)) continue;
                // 잠근 뒤에 올린 물건도 고정한다.
                if (Locked && child.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
                ItemData item = pickup.Item;
                // 상한 음식은 올려 둬도 판매할 수 없으므로 세지 않는다.
                if (item == null || item.Kind == ItemKind.Receipt || Perishable.IsSpoiledFood(child.gameObject)) continue;
                contents.TryGetValue(item, out int count);
                contents[item] = count + 1;
            }
            Changed?.Invoke();
        }
    }
}
