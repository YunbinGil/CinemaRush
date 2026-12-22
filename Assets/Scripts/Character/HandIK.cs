using UnityEngine;

namespace CinemaRush.Character
{
    /// <summary>
    /// Humanoid의 두 손을 지정한 위치로 보낸다. 어디로 보낼지는 다른 스크립트가 정한다.
    /// 손가락은 컨트롤러의 쥐기 레이어 가중치로 함께 오므린다. Base 레이어에 IK Pass가 켜져 있어야 한다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HandIK : MonoBehaviour
    {
        public const string RightGripLayer = "RightGrip";
        public const string LeftGripLayer = "LeftGrip";

        public struct Target
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 ElbowHint;
            public float Weight;
            /// <summary>손가락을 오므리는 정도(0~1).</summary>
            public float Grip;
        }

        public Target Right;
        public Target Left;

        private Animator animator;
        private int rightLayer;
        private int leftLayer;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            rightLayer = animator.GetLayerIndex(RightGripLayer);
            leftLayer = animator.GetLayerIndex(LeftGripLayer);
        }

        private void Update()
        {
            if (rightLayer >= 0) animator.SetLayerWeight(rightLayer, Right.Grip);
            if (leftLayer >= 0) animator.SetLayerWeight(leftLayer, Left.Grip);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;
            Apply(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, Right);
            Apply(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, Left);
        }

        private void Apply(AvatarIKGoal goal, AvatarIKHint hint, in Target target)
        {
            animator.SetIKPositionWeight(goal, target.Weight);
            animator.SetIKRotationWeight(goal, target.Weight);
            animator.SetIKHintPositionWeight(hint, target.Weight);
            if (target.Weight <= 0f) return;

            animator.SetIKPosition(goal, target.Position);
            animator.SetIKRotation(goal, target.Rotation);
            animator.SetIKHintPosition(hint, target.ElbowHint);
        }
    }
}
