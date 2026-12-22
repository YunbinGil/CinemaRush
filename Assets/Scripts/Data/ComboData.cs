using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 콤보 한 종류. 구성 품목은 주문 화면에서 콤보 이름 아래에 'ㄴ'으로 들여써 보여 준다.
    /// </summary>
    [CreateAssetMenu(fileName = "Combo_", menuName = "CinemaRush/Combo Data")]
    public class ComboData : ScriptableObject
    {
        [Serializable]
        public struct Part
        {
            public MenuItemData item;
            [Min(1)] public int count;
        }

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField, Min(0)] private int price;
        [SerializeField] private Part[] parts;

        public string Id => id;
        public string DisplayName => displayName;
        public int Price => price;
        public Part[] Parts => parts;
    }
}
