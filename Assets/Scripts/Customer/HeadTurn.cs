using UnityEngine;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 클립이 잡은 자세에서 얼굴이 한 점을 향하도록 목과 머리를 돌린다. 뼈가 T자세일 때 만들어야 얼굴 방향을 알 수 있다.
    /// </summary>
    public class HeadTurn
    {
        // 돌리는 각도 중 목이 나눠 갖는 몫.
        private const float NeckShare = 0.4f;

        private readonly Transform neck;
        private readonly Quaternion rest;

        public Transform Head { get; }

        public HeadTurn(Animator animator)
        {
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            Head = animator.GetBoneTransform(HumanBodyBones.Head);
            rest = Quaternion.Inverse(animator.transform.rotation) * Head.rotation;
        }

        /// <param name="limit">지금 고개에서 돌릴 수 있는 최대 각도(도).</param>
        /// <param name="amount">0이면 클립 그대로, 1이면 끝까지 돌린다.</param>
        public void Apply(Vector3 point, float limit, float amount)
        {
            // 지금 고개의 방향에서 얼굴이 상대를 향하게, 정수리는 그대로 두고 돌린다.
            Quaternion now = Head.rotation * Quaternion.Inverse(rest);
            Quaternion look = Quaternion.LookRotation(point - Head.position, now * Vector3.up);
            look = Quaternion.RotateTowards(now, look, limit);
            Quaternion turn = Quaternion.Slerp(Quaternion.identity, look * Quaternion.Inverse(now), amount);

            Quaternion goal = turn * Head.rotation;
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, NeckShare) * neck.rotation;
            Head.rotation = goal;
        }
    }
}
