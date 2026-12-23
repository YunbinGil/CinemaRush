using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// [F3] 통합 현황판. 씬에 있는 모든 설비(<see cref="Equipment"/>)의 이름·상태·남은 시간을 좌우 두 열로 보여 준다.
    /// 설비를 직접 연결하지 않는다: 새 설비를 씬에 놓으면 설비가 정한 열(<see cref="Equipment.Column"/>)에
    /// 순서(<see cref="Equipment.BoardOrder"/>)대로 붙는다. 비활성 설비(해금 전)는 등록되지 않아 보이지 않는다.
    /// 행(<see cref="RadialTimer"/>)은 씬에 여유 있게 미리 두고(UI 오브젝트는 씬에 둔다), 설비가 없는 행은 숨긴다.
    /// 한 열의 설비가 행 수보다 많아지면 행을 복제해 그 열의 배열에 추가한다.
    /// </summary>
    public class EquipmentBoard : MonoBehaviour
    {
        [Tooltip("열고 닫을 패널 루트. 이 컴포넌트가 붙은 오브젝트의 자식이어야 닫혀도 단축키가 동작한다")]
        [SerializeField] private GameObject panel;
        [Tooltip("왼쪽 열의 행(팝퍼기). 위에서부터")]
        [SerializeField] private RadialTimer[] leftRows;
        [Tooltip("오른쪽 열의 행(그 밖의 설비). 위에서부터")]
        [SerializeField] private RadialTimer[] rightRows;

        private readonly List<Equipment> listed = new List<Equipment>();

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            Equipment.Registered += Add;
            Equipment.Unregistered += Remove;
            listed.Clear();
            foreach (var equipment in Equipment.Instances)
            {
                if (equipment.ShowOnBoard) listed.Add(equipment);
            }
            Refresh();
        }

        private void OnDisable()
        {
            Equipment.Registered -= Add;
            Equipment.Unregistered -= Remove;
        }

        private void Add(Equipment equipment)
        {
            if (!equipment.ShowOnBoard || listed.Contains(equipment)) return;
            listed.Add(equipment);
            Refresh();
        }

        private void Remove(Equipment equipment)
        {
            if (listed.Remove(equipment)) Refresh();
        }

        // 설비가 늘거나 줄 때만 다시 배치한다.
        private void Refresh()
        {
            listed.Sort(Compare);
            Fill(leftRows, BoardColumn.Left);
            Fill(rightRows, BoardColumn.Right);
        }

        private static int Compare(Equipment a, Equipment b)
        {
            int result = a.BoardOrder.CompareTo(b.BoardOrder);
            if (result == 0) result = a.transform.position.x.CompareTo(b.transform.position.x);
            if (result == 0) result = a.transform.position.z.CompareTo(b.transform.position.z);
            return result;
        }

        private void Fill(RadialTimer[] rows, BoardColumn column)
        {
            int next = 0;
            foreach (var equipment in listed)
            {
                if (equipment.Column != column) continue;
                if (next >= rows.Length)
                {
                    Debug.LogWarning($"EquipmentBoard: 행이 부족해 '{equipment.DisplayName}'을(를) 표시하지 못합니다. 행을 복제해 {column} 열에 추가하세요.", this);
                    break;
                }
                Show(rows[next++], equipment);
            }
            for (; next < rows.Length; next++) Show(rows[next], null);
        }

        private static void Show(RadialTimer row, Equipment equipment)
        {
            if (row == null) return;   // 씬을 내리는 중에는 행이 먼저 없어질 수 있다
            row.gameObject.SetActive(equipment != null);
            row.Bind(equipment);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame && panel != null)
                panel.SetActive(!panel.activeSelf);
        }
    }
}
