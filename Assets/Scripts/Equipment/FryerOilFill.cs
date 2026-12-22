using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 튀김기 전원에 맞춰 기름 수면을 올린다. 꺼져 있으면 기름이 없고, 예열하는 동안 바닥부터 차오른다.
    /// </summary>
    public class FryerOilFill : MonoBehaviour
    {
        [SerializeField] private MachineReadyState state;
        [SerializeField] private Renderer oil;
        [Tooltip("비었을 때 수면 높이(기름 오브젝트의 로컬 y). 가득 찬 높이는 프리팹에 놓인 위치다")]
        [SerializeField] private float emptyHeight;

        private float fullHeight;

        private void Awake() => fullHeight = oil.transform.localPosition.y;

        private void OnEnable()
        {
            state.Changed += Apply;
            Apply();
        }

        private void OnDisable() => state.Changed -= Apply;

        private void Update()
        {
            if (state.IsWarmingUp) Apply();
        }

        private void Apply()
        {
            float level = state.WarmupProgress;
            oil.enabled = level > 0f;
            Vector3 position = oil.transform.localPosition;
            position.y = Mathf.Lerp(emptyHeight, fullHeight, level);
            oil.transform.localPosition = position;
        }
    }
}
