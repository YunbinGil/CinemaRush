using CinemaRush.Core;
using CinemaRush.Tutorial;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>영업이 끝나면 퇴근하라는 안내를 화면 위에 띄운다. 튜토리얼 중에는 튜토리얼 안내와 겹치므로 띄우지 않는다.</summary>
    public class ClosingGuideUI : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject root;
        [SerializeField] private TutorialManager tutorial;

        // 튜토리얼은 상태 알림 없이 끝날 수 있어 여기서 확인한다.
        private void LateUpdate()
        {
            bool visible = game.State == DayState.Closing && !tutorial.IsRunning;
            if (root.activeSelf != visible) root.SetActive(visible);
        }
    }
}
