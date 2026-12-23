using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 튜토리얼 단계의 완료 조건. 이벤트를 기다리지 않고 지금 상태를 확인하므로, 먼저 해 둔 단계는 바로 넘어간다.
    /// 에셋은 여러 단계가 함께 쓰므로 실행 중 상태를 저장하지 않는다.
    /// </summary>
    public abstract class StepCondition : ScriptableObject
    {
        public abstract bool IsMet(TutorialContext context);

        /// <summary>디버그용: 플레이어가 할 일을 대신 해서 조건이 맞는 상태로 만든다. 기다리기만 하는 조건은 아무것도 하지 않는다.</summary>
        public virtual void Complete(TutorialContext context) { }
    }
}
