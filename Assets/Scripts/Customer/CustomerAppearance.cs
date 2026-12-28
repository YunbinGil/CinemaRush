using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Customers
{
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

        /// <summary>지금 켠 몸이 여성인지. 애니메이션 클립을 고를 때 쓴다.</summary>
        public bool Female { get; private set; }

        public void Randomize(bool maleOnly = false)
        {
            if (meshes == null) Collect();
            foreach (var renderer in meshes.Values) renderer.gameObject.SetActive(false);
            foreach (var instance in attached.Values) instance.SetActive(false);

            var body = look.Bodies[Pick(look.Bodies.Length, i => maleOnly && look.Bodies[i].female ? 0f : look.Bodies[i].weight)];
            Female = body.female;
            Show(body.mesh, body.materials);

            bool covered = false;
            foreach (var slot in look.Slots)
            {
                if (slot.isHair && covered) continue;
                if (!body.Allows(slot.need) || slot.items.Length == 0) continue;
                if (Random.value >= (body.female ? slot.femaleChance : slot.maleChance)) continue;
                var item = slot.items[Pick(slot.items.Length, i => slot.items[i].weight)];
                if (item.prefab != null) Attach(item.prefab);
                else Show(item.mesh, body.materials);
                covered |= slot.coversHair;
            }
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
