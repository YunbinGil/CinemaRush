using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 손에 붙어 있는 오브젝트를 손 전용 레이어로 옮긴다. 이 레이어는 손 전용 카메라가 월드 위에 덧그리므로
    /// 벽·카운터에 겹쳐도 가려지지 않는다. 손에서 벗어나면 원래 레이어로 되돌린다.
    /// </summary>
    [RequireComponent(typeof(PlayerHands))]
    public class HeldItemLayer : MonoBehaviour
    {
        public const string LayerName = "HeldItem";

        private Transform handAnchor;

        private readonly Dictionary<Transform, int> originalLayers = new Dictionary<Transform, int>();
        private readonly List<Transform> children = new List<Transform>();
        private readonly List<Transform> released = new List<Transform>();
        private int heldLayer;

        // 손 위치는 PlayerHands.Awake에서 만들어질 수 있어 Start에서 가져온다.
        private void Start()
        {
            handAnchor = GetComponent<PlayerHands>().HandAnchor;
            heldLayer = LayerMask.NameToLayer(LayerName);
            if (handAnchor != null && heldLayer >= 0) return;
            Debug.LogWarning($"HeldItemLayer: handAnchor나 '{LayerName}' 레이어가 없어 동작하지 않습니다.", this);
            enabled = false;
        }

        // 줍기·조합으로 부품이 붙는 경로가 여러 곳이라, 그리기 직전에 손 아래를 한 번에 맞춘다.
        private void LateUpdate()
        {
            foreach (var pair in originalLayers)
            {
                if (pair.Key == null || !pair.Key.IsChildOf(handAnchor)) released.Add(pair.Key);
            }
            foreach (var t in released)
            {
                if (t != null) t.gameObject.layer = originalLayers[t];
                originalLayers.Remove(t);
            }
            released.Clear();

            handAnchor.GetComponentsInChildren(true, children);
            foreach (var t in children)
            {
                if (t == handAnchor || t.gameObject.layer == heldLayer) continue;
                originalLayers[t] = t.gameObject.layer;
                t.gameObject.layer = heldLayer;
            }
        }
    }
}
