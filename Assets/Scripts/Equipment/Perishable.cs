using System;
using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 조리 음식의 신선도. 제한 시간이 있는 품목에 실행 중에 붙는다(프리팹에 미리 넣지 않는다).
    /// 손의 서브칸처럼 꺼져 있는 물건도 흘러야 하므로 시간은 <see cref="FreshnessManager"/>가 줄인다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Perishable : MonoBehaviour
    {
        private static List<Perishable> all = new List<Perishable>();

        public static IReadOnlyList<Perishable> All => all;

        /// <summary>어떤 음식이 상했을 때.</summary>
        public static event Action<Perishable> Spoiled;

        /// <summary>이 음식에 주어진 제한 시간(초). 조합하면 결과물이 이 값을 물려받는다.</summary>
        public float ShelfLife { get; private set; }
        public float Remaining { get; private set; }
        public bool IsSpoiled { get; private set; }

        /// <summary>호출해 잠근 트레이 위에서는 호출 시점의 신선도가 그대로 유지된다.</summary>
        public bool IsFrozen =>
            transform.parent != null && transform.parent.TryGetComponent(out Tray tray) && tray.Locked;

        public static bool IsSpoiledFood(GameObject item) =>
            item != null && item.TryGetComponent(out Perishable food) && food.IsSpoiled;

        private void Awake() => all.Add(this);

        private void OnDestroy() => all.Remove(this);

        /// <summary>제한 시간을 새로 시작한다.</summary>
        public void Begin(float shelfLife)
        {
            ShelfLife = shelfLife;
            Remaining = shelfLife;
            IsSpoiled = false;
        }

        public void Tick(float delta, Color spoiledTint)
        {
            if (IsSpoiled || ShelfLife <= 0f || IsFrozen) return;

            Remaining = Mathf.Max(0f, Remaining - delta);
            if (Remaining > 0f) return;

            IsSpoiled = true;
            Tint(spoiledTint);
            // 트레이 위였으면 수량에서 빠져야 한다.
            if (transform.parent != null && transform.parent.TryGetComponent(out Tray tray)) tray.Refresh();
            Spoiled?.Invoke(this);
        }

        // 원본 재질은 두고 속성 블록으로 색만 탁하게 덮는다.
        private void Tint(Color tint)
        {
            var block = new MaterialPropertyBlock();
            foreach (var target in GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = target.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || !materials[i].HasProperty("_BaseColor")) continue;
                    block.Clear();
                    block.SetColor("_BaseColor", materials[i].GetColor("_BaseColor") * tint);
                    target.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
