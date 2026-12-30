using System;
using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 해금한 메뉴 차수. 잠긴 차수의 메뉴는 주문에 나오지 않고, 꺼내거나 재고로 살 수 없다.
    /// 기본 차수는 항상 열려 있다. 해금 구매(기기 확인·비용·평판)는 업그레이드 작업에서 <see cref="Unlock"/>을 불러 붙인다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class MenuUnlocks : MonoBehaviour
    {
        public static MenuUnlocks Instance { get; private set; }

        private readonly HashSet<UnlockTier> unlocked = new HashSet<UnlockTier>();

        /// <summary>새 차수를 해금했을 때.</summary>
        public event Action Changed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Unlock(UnlockTier tier)
        {
            if (tier != UnlockTier.Basic && unlocked.Add(tier)) Changed?.Invoke();
        }

        public void Capture(List<int> tiers)
        {
            tiers.Clear();
            foreach (var tier in unlocked) tiers.Add((int)tier);
        }

        public static bool IsUnlocked(UnlockTier tier) =>
            tier == UnlockTier.Basic || (Instance != null && Instance.unlocked.Contains(tier));

        /// <summary>메뉴가 아닌 품목(재료·용기 등)은 차수가 없어 항상 쓸 수 있다.</summary>
        public static bool IsUnlocked(ItemData item) => item is not MenuItemData menu || IsUnlocked(menu.Tier);

        /// <summary>구성품이 모두 해금돼야 콤보를 팔 수 있다.</summary>
        public static bool IsUnlocked(ComboData combo)
        {
            foreach (var part in combo.Parts)
                if (!IsUnlocked(part.item)) return false;
            return true;
        }
    }
}
