using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>안내만 하는 단계. 정한 시간이 지나면 넘어간다.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/WaitSecondsCondition")]
    public class WaitSecondsCondition : StepCondition
    {
        [SerializeField, Min(0f)] private float seconds = 5f;

        public override bool IsMet(TutorialContext context) => context.StepElapsed >= seconds;
    }
}
