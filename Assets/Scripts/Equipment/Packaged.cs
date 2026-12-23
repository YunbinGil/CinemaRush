using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 비닐 포장된 물건. [F]로 뜯으면 내용물과 포장 쓰레기로 나뉜다.
    /// 손에 들고 뜯으려면 서브칸이 비어 있어야 하고(메인=내용물, 서브=쓰레기), 놓인 것은 그 자리에서 나뉜다.
    /// </summary>
    [RequireComponent(typeof(ItemPickup))]
    public class Packaged : MonoBehaviour
    {
        [SerializeField] private ItemData contents;
        [SerializeField] private ItemData wrapper;
        [Tooltip("놓인 채 뜯었을 때 포장 쓰레기를 옆에 떨어뜨리는 거리(m)")]
        [SerializeField, Min(0f)] private float wrapperOffset = 0.18f;

        public ItemData Contents => contents;

        /// <summary>손의 메인에 든 이 물건을 뜯는다. 서브칸이 차 있으면 안내만 하고 키를 소비한다.</summary>
        public bool UnwrapInHands(PlayerHands hands)
        {
            if (hands.Inventory.MainSlot?.View != gameObject) return false;
            if (hands.Inventory.SubSlot != null)
            {
                hands.NotifyBusy();
                return true;
            }

            hands.ConsumeMain();
            hands.TryPickUp(new ItemInstance(contents, Instantiate(contents.Prefab)));   // 빈 메인으로
            hands.TryPickUp(new ItemInstance(wrapper, Instantiate(wrapper.Prefab)));     // 그다음 서브로
            return true;
        }

        /// <summary>월드에 놓인 이 물건을 그 자리에서 뜯는다.</summary>
        public void UnwrapPlaced()
        {
            Transform parent = transform.parent;
            Vector3 position = transform.position;
            Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Bounds before = BoundsOf(gameObject);
            float bottom = before.min.y;

            // 먼저 치워야 아래 표면을 찾는 레이와 트레이 집계에 걸리지 않는다.
            gameObject.SetActive(false);
            transform.SetParent(null, true);

            Spawn(contents, position, rotation, bottom, parent);
            bool beside = TryFindBeside(position, rotation, bottom, out Vector3 wrapperAt);
            Spawn(wrapper, wrapperAt, rotation, beside ? bottom : before.max.y, parent);
            Destroy(gameObject);
        }

        // 옆에 받칠 면이 있는 쪽을 고른다. 양쪽 다 허공이면 false(내용물 위에 얹는다).
        private bool TryFindBeside(Vector3 position, Quaternion rotation, float bottom, out Vector3 result)
        {
            Vector3 right = rotation * Vector3.right * wrapperOffset;
            foreach (Vector3 candidate in new[] { position + right, position - right })
            {
                var from = new Vector3(candidate.x, bottom + 0.05f, candidate.z);
                if (!Physics.Raycast(from, Vector3.down, 0.1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                result = candidate;
                return true;
            }
            result = position;
            return false;
        }

        private static void Spawn(ItemData item, Vector3 position, Quaternion rotation, float bottom, Transform parent)
        {
            GameObject spawned = Instantiate(item.Prefab, position, rotation);
            spawned.transform.position += Vector3.up * (bottom - BoundsOf(spawned).min.y);
            spawned.transform.SetParent(parent, true);
        }

        private static Bounds BoundsOf(GameObject target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(target.transform.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }
    }
}
