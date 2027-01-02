using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Kitchen;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 관리 컴퓨터의 바탕화면. 전원이 켜져 있을 때만 보이고, 상태 표시줄과 바탕화면의 아이콘으로 창을 다룬다.
    /// 창과 아이콘은 씬에 두고 여기서는 표시 여부와 시각만 갱신한다. 창을 늘리면 apps에 더한다.
    /// </summary>
    public class DesktopScreen : MonoBehaviour
    {
        [Serializable]
        private struct App
        {
            public DesktopWindow window;
            public Button icon;
            [Tooltip("바탕화면의 바로가기 아이콘. 누르면 창을 열거나 앞으로 가져온다.")]
            public Button shortcut;
            [Tooltip("창이 열려 있으면 아이콘 아래에 켜는 표시")]
            public GameObject openMark;
        }

        [SerializeField] private MachineReadyState power;
        [SerializeField] private GameObject desktop;
        [SerializeField] private App[] apps;
        [SerializeField] private GraphicRaycaster raycaster;
        [SerializeField] private TimeManager time;
        [SerializeField] private TMP_Text clock;

        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private PointerEventData pointer;
        // 아이콘 배경색은 씬에서 정한 것을 기억해 두었다가 창이 보일 때만 칠한다.
        private Color[] highlights;

        private void Awake()
        {
            highlights = new Color[apps.Length];
            for (int i = 0; i < apps.Length; i++)
            {
                var app = apps[i];
                highlights[i] = app.icon.image.color;
                DesktopWindow window = app.window;
                app.icon.onClick.AddListener(() => Toggle(window));
                if (app.shortcut != null) app.shortcut.onClick.AddListener(window.Show);
            }
        }

        private void OnEnable()
        {
            power.Changed += RefreshPower;
            time.OnMinuteTick += ShowTime;
            foreach (var app in apps) app.window.Changed += RefreshMarks;
            RefreshPower();
            RefreshMarks();
        }

        private void OnDisable()
        {
            power.Changed -= RefreshPower;
            time.OnMinuteTick -= ShowTime;
            foreach (var app in apps) app.window.Changed -= RefreshMarks;
        }

        // 버튼 위를 눌러도 그 창이 앞으로 와야 하므로, 창에서 받지 않고 여기서 누른 곳을 확인한다.
        private void Update()
        {
            var mouse = Mouse.current;
            if (!MonitorZoomView.IsOpen || !desktop.activeSelf || mouse == null || !mouse.leftButton.wasPressedThisFrame
                || EventSystem.current == null) return;

            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = mouse.position.ReadValue();
            hits.Clear();
            raycaster.Raycast(pointer, hits);
            if (hits.Count == 0) return;

            var window = hits[0].gameObject.GetComponentInParent<DesktopWindow>();
            if (window != null && !window.IsFront) window.Show();
        }

        // 작업 표시줄처럼: 맨 앞 창의 아이콘을 다시 누르면 최소화하고, 아니면 열어서 앞으로 가져온다.
        private static void Toggle(DesktopWindow window)
        {
            if (window.IsFront) window.Minimize();
            else window.Show();
        }

        private void RefreshPower()
        {
            desktop.SetActive(power.IsPoweredOn);
            if (power.IsPoweredOn) ShowTime(Mathf.FloorToInt(time.GameMinutes));
        }

        private void RefreshMarks()
        {
            for (int i = 0; i < apps.Length; i++)
            {
                var app = apps[i];
                app.openMark.SetActive(app.window.IsOpen);
                // 최소화하거나 닫은 창은 배경을 지운다. 투명해도 아이콘은 눌린다.
                app.icon.image.color = app.window.gameObject.activeSelf ? highlights[i] : Color.clear;
            }
        }

        private void ShowTime(int minutes) => clock.text = $"{minutes / 60:00}:{minutes % 60:00}";
    }
}
