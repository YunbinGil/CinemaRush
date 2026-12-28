using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 출근 기계에서 고른 캐릭터로 플레이어의 몸(그림자)과 1인칭 몸·팔을 갈아 끼운다.
    /// 고르기 전에는 씬에 둔 몸을 그대로 쓴다.
    /// </summary>
    public class PlayerBody : MonoBehaviour
    {
        [SerializeField] private PlayerCharacterSet characters;
        [Tooltip("그림자만 그리는 온몸")]
        [SerializeField] private SkinnedMeshRenderer fullBody;
        [SerializeField] private SkinnedMeshRenderer firstPersonBody;
        [SerializeField] private SkinnedMeshRenderer firstPersonArms;
        [Tooltip("처음 몸에만 맞는 머리 부착물. 몸을 바꾸면 끈다")]
        [SerializeField] private GameObject[] originalAttachments;

        private Dictionary<string, Transform> skeleton;

        private void OnEnable()
        {
            PlayerProfile.Changed += Apply;
            Apply();
        }

        private void OnDisable() => PlayerProfile.Changed -= Apply;

        private void Apply()
        {
            if (!PlayerProfile.Exists) return;

            var character = characters.At(PlayerProfile.Character);
            if (skeleton == null)
            {
                skeleton = new Dictionary<string, Transform>();
                foreach (var bone in GetComponentsInChildren<Transform>(true)) skeleton.TryAdd(bone.name, bone);
            }
            var bones = new Transform[character.bones.Length];
            for (int i = 0; i < bones.Length; i++) skeleton.TryGetValue(character.bones[i], out bones[i]);

            Wear(fullBody, character.body, character.materials, bones);
            Wear(firstPersonBody, character.firstPersonBody, character.materials, bones);
            Wear(firstPersonArms, character.arms, character.materials, bones);
            foreach (var attachment in originalAttachments) attachment.SetActive(false);
        }

        private static void Wear(SkinnedMeshRenderer target, Mesh mesh, Material[] materials, Transform[] bones)
        {
            target.sharedMesh = mesh;
            target.sharedMaterials = materials;
            target.bones = bones;
        }
    }
}
