using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>돌발 이벤트의 시각. 발생 확률과 평판 증감은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "IncidentSettings", menuName = "CinemaRush/Incident Settings")]
    public class IncidentSettings : ScriptableObject
    {
        [Header("영사 고장 (게임 분)")]
        [Tooltip("상영 시작 뒤 이 사이의 한 시점에 고장 난다. 상영 중 점검이 끝난 뒤로 두면 할 일이 겹치지 않는다")]
        [SerializeField] private Vector2 projectorFaultWindow = new Vector2(35f, 55f);
        [Tooltip("고장 난 뒤 이 시간 안에 고치지 않으면 방치로 남는다")]
        [SerializeField, Min(1f)] private float projectorFaultLimit = 30f;

        public float ProjectorFaultLimit => projectorFaultLimit;

        /// <summary>고장 날 시각 하나를 고른다. 상영 시작 기준 게임 분.</summary>
        public float PickProjectorFaultTime() => Random.Range(projectorFaultWindow.x, projectorFaultWindow.y);
    }
}
