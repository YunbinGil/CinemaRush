using System;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>손님이 일어난 좌석에 남는 것.</summary>
    public enum SeatEventKind
    {
        /// <summary>어린이용 시트. 복도 보관함에 꽂는다.</summary>
        Sheet,
        Popcorn,
        Drink,
        Trash,
        /// <summary>매점 보관함에 넣는다.</summary>
        LostItem,
    }

    /// <summary>퇴장 청소에서 나오는 물건과 치우는 시간. 확률과 평판 증감은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "CleaningSettings", menuName = "CinemaRush/Cleaning Settings")]
    public class CleaningSettings : ScriptableObject
    {
        [Serializable]
        public struct Mess
        {
            public SeatEventKind kind;
            public SeatMess prefab;
            [Tooltip("치우는 데 걸리는 시간(초)")]
            [Min(0.05f)] public float seconds;
            [Tooltip("좌석 기준 위치(m). +Z가 앞쪽")]
            public Vector3 offset;
        }

        [Tooltip("빗자루 세트로 치우는 것")]
        [SerializeField] private Mess[] messes;

        [Header("줍는 것 (위치는 좌석 기준, m)")]
        [SerializeField] private ItemData sheet;
        [SerializeField] private Vector3 sheetOffset;
        [Tooltip("이 가운데 하나가 나온다")]
        [SerializeField] private ItemData[] lostItems;
        [SerializeField] private Vector3 lostItemOffset;

        public ItemData Sheet => sheet;
        public Vector3 SheetOffset => sheetOffset;
        public ItemData[] LostItems => lostItems;
        public Vector3 LostItemOffset => lostItemOffset;

        public Mess MessFor(SeatEventKind kind) => Array.Find(messes, mess => mess.kind == kind);
    }
}
