using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// [C]로 물건을 내려놓을 수 없는 상자 영역(팝퍼기 안 등). 조준 레이를 가리지 않도록 콜라이더를 쓰지 않는다.
    /// </summary>
    public class NoPlacementZone : MonoBehaviour
    {
        [Tooltip("이 오브젝트를 중심으로 한 상자 크기(로컬 m)")]
        [SerializeField] private Vector3 size = Vector3.one;

        private static readonly List<NoPlacementZone> instances = new List<NoPlacementZone>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instances.Clear();

        private void OnEnable() => instances.Add(this);

        private void OnDisable() => instances.Remove(this);

        /// <summary><paramref name="point"/>(월드)가 어느 금지 영역 안인지.</summary>
        public static bool Blocks(Vector3 point)
        {
            foreach (var zone in instances)
                if (new Bounds(Vector3.zero, zone.size).Contains(zone.transform.InverseTransformPoint(point))) return true;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
