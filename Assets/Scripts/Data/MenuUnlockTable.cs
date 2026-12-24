using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 메뉴 해금 차수별 구성. 메뉴를 하나씩이 아니라 차수 단위로 해금한다.
    /// 지금은 관리 컴퓨터에 보여 주기만 하고, 구매(기기 확인·비용 차감·평판 증가)는 업그레이드 작업에서 붙인다.
    /// </summary>
    [CreateAssetMenu(fileName = "MenuUnlockTable", menuName = "CinemaRush/Menu Unlock Table")]
    public class MenuUnlockTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [SerializeField] private string title;
            [Tooltip("해금 비용(원). 처음부터 파는 차수는 0")]
            [SerializeField, Min(0)] private int price;
            [Tooltip("해금하면 오르는 평판(5점 만점)")]
            [SerializeField, Range(0f, 5f)] private float reputation;
            [Tooltip("이 차수에서 늘어나는 메뉴 이름")]
            [SerializeField] private string[] menus;
            [Tooltip("해금 조건. 이 기기를 모두 갖춰야 해금할 수 있다")]
            [SerializeField] private string[] equipment;

            public string Title => title;
            public int Price => price;
            public float Reputation => reputation;
            public string[] Menus => menus;
            public string[] Equipment => equipment;
        }

        [Tooltip("기본부터 해금 순서대로")]
        [SerializeField] private Entry[] entries;

        public Entry[] Entries => entries;
    }
}
