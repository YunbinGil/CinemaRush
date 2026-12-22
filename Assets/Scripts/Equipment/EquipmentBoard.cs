using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// [F3] 통합 현황판. 씬에 있는 모든 설비(<see cref="Equipment"/>)의 이름·상태·남은 시간을 한곳에서 보여 준다.
    /// 설비를 직접 연결하지 않는다: 새 설비(팝퍼기, 튀김기, 전자레인지 등)를 씬에 놓으면 자동으로 빈 행에 붙는다.
    /// 행(<see cref="RadialTimer"/>)은 씬에 여유 있게 미리 두고(UI 오브젝트는 씬에 둔다), 설비가 없는 행은 숨긴다.
    /// 설비가 행 수보다 많아지면 행을 복제해 이 배열에 추가한다.
    /// </summary>
    public class EquipmentBoard : MonoBehaviour
    {
        [Tooltip("열고 닫을 패널 루트. 이 컴포넌트가 붙은 오브젝트의 자식이어야 닫혀도 단축키가 동작한다")]
        [SerializeField] private GameObject panel;
        [Tooltip("설비 한 개당 한 행. 설비가 활성화되는 순서대로 앞의 빈 행부터 채운다")]
        [SerializeField] private RadialTimer[] rows;

        private readonly Dictionary<Equipment, RadialTimer> assigned = new Dictionary<Equipment, RadialTimer>();

        private void Awake()
        {
            foreach (var row in rows)
            {
                if (row != null) row.gameObject.SetActive(false);
            }
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            Equipment.Registered += Assign;
            Equipment.Unregistered += Release;
            foreach (var equipment in Equipment.Instances) Assign(equipment);
        }

        private void OnDisable()
        {
            Equipment.Registered -= Assign;
            Equipment.Unregistered -= Release;
        }

        private void Assign(Equipment equipment)
        {
            if (!equipment.ShowOnBoard || assigned.ContainsKey(equipment)) return;
            foreach (var row in rows)
            {
                if (row == null || assigned.ContainsValue(row)) continue;
                assigned[equipment] = row;
                row.gameObject.SetActive(true);
                row.Bind(equipment);
                return;
            }
            Debug.LogWarning($"EquipmentBoard: 행이 부족해 '{equipment.DisplayName}'을(를) 표시하지 못합니다. 행을 복제해 rows에 추가하세요.", this);
        }

        private void Release(Equipment equipment)
        {
            if (!assigned.TryGetValue(equipment, out var row)) return;
            assigned.Remove(equipment);
            row.Bind(null);
            row.gameObject.SetActive(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame && panel != null)
                panel.SetActive(!panel.activeSelf);
        }
    }
}
