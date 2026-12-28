using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 캐릭터 스킨 메시를 1인칭용 두 조각(머리·팔을 뺀 몸, 팔)으로 나눠 에셋으로 저장하고 씬에 붙인다.
    /// 원본 렌더러는 그림자만 그리게 둔다. 팔은 손 전용 카메라가 그리므로 벽·카운터에 파묻히지 않는다.
    /// 플레이어 캐릭터를 바꾸면 메뉴를 다시 실행한다.
    /// </summary>
    public static class FirstPersonMeshBuilder
    {
        private const string OutputFolder = "Assets/Imported/Generated";
        private const string BodyName = "FP_Body";
        private const string ArmsName = "FP_Arms";

        private enum Part { Body, Head, Arm }

        [MenuItem("CinemaRush/1인칭 메시 만들기 (Player)")]
        public static void BuildForPlayer()
        {
            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("씬에 Player가 없습니다."); return; }

            var source = player.GetComponentsInChildren<SkinnedMeshRenderer>()
                .FirstOrDefault(r => r.name != BodyName && r.name != ArmsName);
            if (source == null) { Debug.LogError("Player에 켜진 스킨 메시가 없습니다."); return; }

            var arms = player.GetComponent<Animator>();
            Part[] boneParts = source.bones.Select(b => Classify(arms, b)).ToArray();

            // 묶은 머리처럼 가슴 뼈에 물린 정점도 있어, 머리 관절보다 높은 정점은 머리로 본다.
            int headBone = System.Array.IndexOf(source.bones, arms.GetBoneTransform(HumanBodyBones.Head));
            float headHeight = source.sharedMesh.bindposes[headBone].inverse.MultiplyPoint(Vector3.zero).y;

            var body = Create(player, source, BodyName, Extract(source.sharedMesh, boneParts, headHeight, Part.Body), 0);
            var arm = Create(player, source, ArmsName, Extract(source.sharedMesh, boneParts, headHeight, Part.Arm),
                LayerMask.NameToLayer("HeldItem"));
            source.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            PrefabUtility.RecordPrefabInstancePropertyModifications(source);

            // 머리 뼈에 붙인 머리카락·모자 같은 Attachment도 그림자만 남긴다.
            foreach (var attachment in arms.GetBoneTransform(HumanBodyBones.Head).GetComponentsInChildren<Renderer>(true))
            {
                attachment.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                PrefabUtility.RecordPrefabInstancePropertyModifications(attachment);
            }

            var playerArms = player.GetComponent<Player.PlayerArms>();
            if (playerArms != null)
            {
                var serialized = new SerializedObject(playerArms);
                var list = serialized.FindProperty("firstPersonRenderers");
                list.arraySize = 2;
                list.GetArrayElementAtIndex(0).objectReferenceValue = body;
                list.GetArrayElementAtIndex(1).objectReferenceValue = arm;
                serialized.ApplyModifiedProperties();
            }
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.scene);
        }

        /// <summary>플레이어 뼈대 <paramref name="bones"/>에 입힐 몸·팔 조각을 <paramref name="suffix"/> 이름으로 저장한다.</summary>
        public static (Mesh body, Mesh arms) Split(Animator player, Transform[] bones, Mesh source, string suffix)
        {
            Part[] boneParts = bones.Select(b => Classify(player, b)).ToArray();
            int headBone = System.Array.IndexOf(bones, player.GetBoneTransform(HumanBodyBones.Head));
            float headHeight = source.bindposes[headBone].inverse.MultiplyPoint(Vector3.zero).y;
            return (Save(Extract(source, boneParts, headHeight, Part.Body), $"{BodyName}_{suffix}"),
                Save(Extract(source, boneParts, headHeight, Part.Arm), $"{ArmsName}_{suffix}"));
        }

        private static Mesh Save(Mesh mesh, string name)
        {
            if (!AssetDatabase.IsValidFolder(OutputFolder)) AssetDatabase.CreateFolder("Assets/Imported", "Generated");
            string path = $"{OutputFolder}/{name}.asset";
            mesh.name = name;
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
            return saved;
        }

        private static Part Classify(Animator animator, Transform bone)
        {
            if (bone.IsChildOf(animator.GetBoneTransform(HumanBodyBones.Head))) return Part.Head;
            if (bone.IsChildOf(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm))) return Part.Arm;
            if (bone.IsChildOf(animator.GetBoneTransform(HumanBodyBones.RightUpperArm))) return Part.Arm;
            return Part.Body;
        }

        /// <summary>정점마다 가장 크게 영향을 주는 뼈로 부위를 정하고, 그 부위 삼각형만 남긴다.</summary>
        private static Mesh Extract(Mesh source, Part[] boneParts, float headHeight, Part wanted)
        {
            BoneWeight[] weights = source.boneWeights;
            Vector3[] vertices = source.vertices;
            var mesh = Object.Instantiate(source);
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] triangles = source.GetTriangles(sub);
                var kept = new List<int>();
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int inPart = 0;
                    for (int v = 0; v < 3; v++)
                    {
                        int index = triangles[i + v];
                        Part part = boneParts[weights[index].boneIndex0];
                        if (part == Part.Body && vertices[index].y > headHeight) part = Part.Head;
                        if (part == wanted) inPart++;
                    }
                    if (inPart >= 2) kept.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
                }
                mesh.SetTriangles(kept, sub);
            }
            return mesh;
        }

        private static SkinnedMeshRenderer Create(GameObject player, SkinnedMeshRenderer source,
            string name, Mesh mesh, int layer)
        {
            mesh = Save(mesh, name);

            Transform existing = player.transform.Find(name);
            var target = existing != null ? existing.gameObject : new GameObject(name);
            target.transform.SetParent(player.transform, false);
            target.layer = layer;
            if (!target.TryGetComponent(out SkinnedMeshRenderer renderer))
                renderer = target.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.bones = source.bones;
            renderer.rootBone = source.rootBone;
            renderer.localBounds = source.localBounds;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.updateWhenOffscreen = true;
            return renderer;
        }
    }
}
