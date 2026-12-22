using System;
using TMPro;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 전원 상태에 따라 머티리얼·오브젝트·글자 밝기를 바꾼다. 예열 중에는 켜짐과 꺼짐을 번갈아 보여 준다.
    /// </summary>
    public class PowerVisual : MonoBehaviour
    {
        [Serializable]
        private struct MaterialSwap
        {
            public Renderer renderer;
            public Material on;
            public Material off;
        }

        [SerializeField] private MachineReadyState state;
        [SerializeField] private MaterialSwap[] swaps = Array.Empty<MaterialSwap>();
        [SerializeField] private GameObject[] onlyWhenOff = Array.Empty<GameObject>();
        [Tooltip("조명을 받지 않는 글자. 꺼지면 어둡게 한다")]
        [SerializeField] private TMP_Text[] texts = Array.Empty<TMP_Text>();
        [SerializeField, Range(0f, 1f)] private float offTextBrightness = 0.25f;

        private Color[] textColors;
        private float blinkTimer;
        private bool lit;

        private void Awake()
        {
            textColors = new Color[texts.Length];
            for (int i = 0; i < texts.Length; i++) textColors[i] = texts[i].color;
        }

        private void OnEnable()
        {
            state.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => state.Changed -= Refresh;

        private void Update()
        {
            if (!state.IsWarmingUp) return;
            blinkTimer += Time.deltaTime;
            if (blinkTimer < state.Settings.BlinkSeconds) return;
            blinkTimer = 0f;
            Apply(!lit);
        }

        private void Refresh()
        {
            blinkTimer = 0f;
            Apply(state.IsPoweredOn);
        }

        private void Apply(bool on)
        {
            lit = on;
            foreach (var swap in swaps) swap.renderer.sharedMaterial = on ? swap.on : swap.off;
            foreach (var target in onlyWhenOff) target.SetActive(!on);
            for (int i = 0; i < texts.Length; i++)
            {
                Color c = textColors[i];
                float k = on ? 1f : offTextBrightness;
                texts[i].color = new Color(c.r * k, c.g * k, c.b * k, c.a);
            }
        }
    }
}
