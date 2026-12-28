using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>출근 기계에서 고를 수 있는 캐릭터. 고른 캐릭터의 몸은 손님에게 쓰지 않는다.</summary>
    [CreateAssetMenu(fileName = "PlayerCharacterSet", menuName = "CinemaRush/Player Character Set")]
    public class PlayerCharacterSet : ScriptableObject
    {
        [Serializable]
        public struct Character
        {
            [Tooltip("출근 기계에 띄우는 얼굴. CinemaRush/튜토리얼 도입부 만들기가 굽는다")]
            public Sprite portrait;
            public CustomerLook look;
            [Tooltip("look의 몸 메시 이름")]
            public string mesh;
            [Tooltip("머리에 씌우는 부착물(머리카락 등). 머리카락이 몸 메시에 없는 팩만 채운다")]
            public GameObject[] hair;
            [Header("플레이어에게 입히는 값. CinemaRush/튜토리얼 도입부 만들기가 채운다")]
            public Mesh body;
            public Mesh firstPersonBody;
            public Mesh arms;
            public Material[] materials;
            [Tooltip("메시의 뼈 순서대로 적은 플레이어 뼈 이름")]
            public string[] bones;
        }

        [SerializeField] private Character[] characters = Array.Empty<Character>();
        [SerializeField] private string defaultNickname = "김수한무";
        [SerializeField, Min(1)] private int maxNicknameLength = 8;

        public Character[] Characters => characters;
        public string DefaultNickname => defaultNickname;
        public int MaxNicknameLength => maxNicknameLength;

        /// <summary>범위를 벗어난 순번은 안쪽으로 당겨 돌려준다.</summary>
        public Character At(int index) => characters[Mathf.Clamp(index, 0, characters.Length - 1)];
    }
}
