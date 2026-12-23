using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>에셋 팩 하나의 손님 외형 후보: 몸 메시와 머리에 붙이는 부착물.</summary>
    [CreateAssetMenu(fileName = "CustomerLook", menuName = "CinemaRush/Customer Look")]
    public class CustomerLook : ScriptableObject
    {
        /// <summary>부착물 칸을 쓸 수 있는 몸의 조건.</summary>
        public enum Need
        {
            None,
            /// <summary>머리카락이 없는 몸.</summary>
            BareHead,
            /// <summary>모자를 쓰고 있지 않은 몸.</summary>
            HatFree,
            /// <summary>수염이 없는 몸.</summary>
            CleanFace,
        }

        [Serializable]
        public struct Body
        {
            [Tooltip("모델 안의 SkinnedMeshRenderer 이름")]
            public string mesh;
            public Material[] materials;
            [Min(0f)] public float weight;
            public bool female;
            public bool bareHead;
            public bool hatFree;
            public bool cleanFace;

            public bool Allows(Need need) => need switch
            {
                Need.BareHead => bareHead,
                Need.HatFree => hatFree,
                Need.CleanFace => cleanFace,
                _ => true,
            };
        }

        /// <summary>부착물 하나. 따로 있는 프리팹이나 모델 안의 메시 중 하나만 채운다.</summary>
        [Serializable]
        public struct Item
        {
            public GameObject prefab;
            public string mesh;
            [Min(0f)] public float weight;
        }

        [Serializable]
        public struct Slot
        {
            public string label;
            public Need need;
            [Tooltip("머리카락 칸. 앞에서 모자를 골랐으면 건너뛴다")]
            public bool isHair;
            [Tooltip("이 칸에서 고르면 머리카락을 씌우지 않는다")]
            public bool coversHair;
            [Range(0f, 1f)] public float maleChance;
            [Range(0f, 1f)] public float femaleChance;
            public Item[] items;
        }

        [SerializeField] private Body[] bodies;
        [SerializeField] private Slot[] slots;

        public Body[] Bodies => bodies;
        public Slot[] Slots => slots;
    }
}
