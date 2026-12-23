using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 조합 재료 프리팹에 붙인다. 짝이 되는 재료를 든 채 바라보고 [F]를 누르면 <see cref="CombineRecipe"/>의 결과물이 된다.
    /// 어느 쪽을 들고 있든 결과물은 바탕(빵)이 있던 곳에 생긴다.
    /// </summary>
    [RequireComponent(typeof(ItemPickup))]
    public class ItemCombiner : MonoBehaviour, ICombinable
    {
        [SerializeField] private CombineRecipe recipe;

        private ItemPickup pickup;
        private ItemPickup Pickup => pickup != null ? pickup : (pickup = GetComponent<ItemPickup>());

        public string CombineDescription => recipe != null ? recipe.Description : string.Empty;

        public bool CanCombine(PlayerHands hands)
        {
            ItemInstance main = hands != null ? hands.Inventory.MainSlot : null;
            if (main == null || recipe == null || recipe.Result == null || recipe.Result.Prefab == null) return false;
            if (Perishable.IsSpoiledFood(gameObject) || Perishable.IsSpoiledFood(main.View)) return false;

            ItemData mine = Pickup.Item;
            return (mine == recipe.BaseItem && main.Data == recipe.Addition)
                || (mine == recipe.Addition && main.Data == recipe.BaseItem);
        }

        public void Combine(PlayerHands hands)
        {
            // 재료를 없애기 전에 제한 시간을 읽는다. 결과물은 짧은 쪽의 원래 시간을 새로 시작한다.
            float shelfLife = Shorter(ShelfLifeOf(gameObject), ShelfLifeOf(hands.Inventory.MainSlot.View));
            GameObject result = Instantiate(recipe.Result.Prefab);
            if (shelfLife > 0f) result.GetComponent<ItemPickup>().StartFreshness(shelfLife);

            if (Pickup.Item == recipe.BaseItem)
            {
                // 바닥의 빵 자리에 결과물을 놓는다.
                result.transform.rotation = transform.rotation;
                result.transform.position += BottomCenter(gameObject) - BottomCenter(result);
                result.transform.SetParent(transform.parent, true);   // 트레이 위였으면 결과물도 트레이에 남는다.
                hands.ConsumeMain();
            }
            else
            {
                // 손의 빵이 결과물로 바뀐다.
                hands.ConsumeMain();
                hands.TryPickUp(new ItemInstance(recipe.Result, result));
            }

            gameObject.SetActive(false);   // Destroy는 프레임 끝에 일어나므로 그전에 조준에 걸리지 않게 끈다.
            transform.SetParent(null, true);   // 트레이에서 바로 빠지게 한다.
            Destroy(gameObject);
        }

        private static float ShelfLifeOf(GameObject item) =>
            item.TryGetComponent(out Perishable food) ? food.ShelfLife : 0f;

        // 0은 제한이 없다는 뜻이므로 비교에서 뺀다.
        private static float Shorter(float a, float b) =>
            a <= 0f ? b : b <= 0f ? a : Mathf.Min(a, b);

        /// <summary>물건 렌더러 전체의 바닥 중앙(월드). 물건을 표면에 맞춰 놓을 때 쓴다.</summary>
        public static Vector3 BottomCenter(GameObject item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return item.transform.position;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }
    }
}
