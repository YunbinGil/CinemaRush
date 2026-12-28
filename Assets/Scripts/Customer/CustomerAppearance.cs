using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Customers
{
    /// <summary>몸 하나와 부착물 고른 것. 신분증 사진처럼 같은 모습을 다시 만들 때 쓴다.</summary>
    public class Outfit
    {
        public Outfit(int body) => Body = body;

        public int Body { get; }
        public List<(int slot, int item)> Items { get; } = new List<(int, int)>();
    }

    /// <summary>모델의 몸 메시 하나를 켜고 부착물을 골라 붙인다. 풀에서 꺼낼 때마다 다시 고른다.</summary>
    public class CustomerAppearance : MonoBehaviour
    {
        [SerializeField] private CustomerLook look;
        [Tooltip("모델 루트. 아래의 SkinnedMeshRenderer를 이름으로 켜고 끈다")]
        [SerializeField] private Transform visual;
        [Tooltip("부착물 프리팹을 붙일 머리 뼈")]
        [SerializeField] private Transform head;

        private Dictionary<string, SkinnedMeshRenderer> meshes;
        // 한 번 만든 부착물은 남겨 두고 켜고 끄기만 한다.
        private readonly Dictionary<GameObject, GameObject> attached = new Dictionary<GameObject, GameObject>();

        // 플레이어가 고른 캐릭터의 몸. 손님에게는 쓰지 않는다.
        private static CustomerLook excludedLook;
        private static string excludedMesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Exclude(null, null);

        public static void Exclude(CustomerLook look, string mesh)
        {
            excludedLook = look;
            excludedMesh = mesh;
        }

        private bool IsExcluded(int body) => look == excludedLook && look.Bodies[body].mesh == excludedMesh;

        /// <summary>지금 켠 몸이 여성인지. 애니메이션 클립을 고를 때 쓴다.</summary>
        public bool Female { get; private set; }

        /// <summary>어느 외형 후보에서 고르는지.</summary>
        public CustomerLook Look => look;

        public Transform Head => head;

        /// <summary>지금 입은 조합.</summary>
        public Outfit Current { get; private set; }

        public void Randomize(bool maleOnly = false) =>
            Apply(Roll(i => IsExcluded(i) || maleOnly && look.Bodies[i].female ? 0f : look.Bodies[i].weight));

        /// <summary><paramref name="other"/>와 몸이 다른 조합(성별은 가리지 않는다). 남의 신분증 사진에 쓴다. 그런 몸이 없으면 false.</summary>
        public bool TryRollLookalike(Outfit other, out Outfit outfit)
        {
            float Weight(int i) => i != other.Body && !IsExcluded(i) ? look.Bodies[i].weight : 0f;

            float total = 0f;
            for (int i = 0; i < look.Bodies.Length; i++) total += Weight(i);
            outfit = total > 0f ? Roll(Weight) : null;
            return outfit != null;
        }

        /// <summary>조합대로 입는다. 조합은 같은 <see cref="Look"/>에서 고른 것이어야 한다.</summary>
        public void Apply(Outfit outfit)
        {
            if (meshes == null) Collect();
            foreach (var renderer in meshes.Values) renderer.gameObject.SetActive(false);
            foreach (var instance in attached.Values) instance.SetActive(false);

            Current = outfit;
            var body = look.Bodies[outfit.Body];
            Female = body.female;
            Show(body.mesh, body.materials);

            foreach (var (slot, index) in outfit.Items)
            {
                var item = look.Slots[slot].items[index];
                if (item.prefab != null) Attach(item.prefab);
                else Show(item.mesh, body.materials);
            }
        }

        private Outfit Roll(System.Func<int, float> bodyWeight)
        {
            var outfit = new Outfit(Pick(look.Bodies.Length, bodyWeight));
            var body = look.Bodies[outfit.Body];

            bool covered = false;
            for (int i = 0; i < look.Slots.Length; i++)
            {
                var slot = look.Slots[i];
                if (slot.isHair && covered) continue;
                if (!body.Allows(slot.need) || slot.items.Length == 0) continue;
                if (Random.value >= (body.female ? slot.femaleChance : slot.maleChance)) continue;
                outfit.Items.Add((i, Pick(slot.items.Length, j => slot.items[j].weight)));
                covered |= slot.coversHair;
            }
            return outfit;
        }

        private void Collect()
        {
            meshes = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                meshes[renderer.name] = renderer;
        }

        private void Show(string mesh, Material[] materials)
        {
            if (string.IsNullOrEmpty(mesh) || !meshes.TryGetValue(mesh, out var renderer)) return;
            if (materials != null && materials.Length > 0) renderer.sharedMaterials = materials;
            renderer.gameObject.SetActive(true);
        }

        // 부착물 프리팹은 머리 뼈의 원점에 맞춰 만들어져 있다.
        private void Attach(GameObject prefab)
        {
            if (!attached.TryGetValue(prefab, out var instance))
            {
                instance = Instantiate(prefab, head, false);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                attached[prefab] = instance;
            }
            instance.SetActive(true);
        }

        private static int Pick(int count, System.Func<int, float> weight)
        {
            float total = 0f;
            for (int i = 0; i < count; i++) total += weight(i);

            float roll = Random.value * total;
            for (int i = 0; i < count - 1; i++)
            {
                if (roll < weight(i)) return i;
                roll -= weight(i);
            }
            return count - 1;
        }
    }
}
