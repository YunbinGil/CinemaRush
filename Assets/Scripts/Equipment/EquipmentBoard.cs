using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// [F3] 통합 현황판. 작동 중인 설비의 이름·상태·남은 시간을 한곳에서 보여 준다.
    /// 행(<see cref="RadialTimer"/>)은 씬에 설비 수만큼 두고, 여기서는 각 행에 설비를 연결하고 열고 닫기만 한다.
    /// 설비가 늘면 행을 복제해 이 배열에 추가한다.
    /// </summary>
    public class EquipmentBoard : MonoBehaviour
    {
        [Tooltip("열고 닫을 패널 루트. 이 컴포넌트가 붙은 오브젝트의 자식이어야 닫혀도 단축키가 동작한다")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Row[] rows;

        [System.Serializable]
        private class Row
        {
            public Equipment equipment;
            public RadialTimer timer;
        }

        private void Awake()
        {
            foreach (var row in rows)
            {
                if (row.timer != null && row.equipment != null) row.timer.Bind(row.equipment);
            }
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame && panel != null)
                panel.SetActive(!panel.activeSelf);
        }
    }
}
