using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 팝퍼기 조리 스위치의 겉모습. 조리 중·전원 끄기 대기에는 위쪽(I)이, 그 밖에는 아래쪽(O)이 눌려 있다.
    /// </summary>
    public class PopperRockerSwitch : MonoBehaviour
    {
        [SerializeField] private Popper popper;
        [Tooltip("가운데 X축으로 기우는 로커. +각도면 아래쪽(O)이 눌린다")]
        [SerializeField] private Transform rocker;
        [Tooltip("눌린 쪽으로 기우는 각도(도)")]
        [SerializeField, Range(1f, 20f)] private float tiltDegrees = 9f;

        private void OnEnable()
        {
            if (popper == null || rocker == null) return;
            popper.PhaseChanged += Apply;
            Apply(popper.Phase);
        }

        private void OnDisable()
        {
            if (popper != null) popper.PhaseChanged -= Apply;
        }

        private void Apply(PopperPhase phase)
        {
            bool on = phase == PopperPhase.Cooking || phase == PopperPhase.Ready;
            rocker.localRotation = Quaternion.Euler(on ? -tiltDegrees : tiltDegrees, 0f, 0f);
        }
    }
}
