using System.Collections.Generic;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 튜토리얼 데이터(SO)는 씬 오브젝트를 참조할 수 없으므로 id로 가리킨다.
    /// 강조할 오브젝트에는 <see cref="HighlightEffect"/>도 함께 붙인다. 같은 id를 여러 곳에 써도 된다(튀김 바구니 2개).
    /// </summary>
    public class TutorialTarget : MonoBehaviour
    {
        [SerializeField] private string id;

        private static readonly List<TutorialTarget> instances = new List<TutorialTarget>();

        public static IReadOnlyList<TutorialTarget> Instances => instances;

        public string Id => id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instances.Clear();

        private void OnEnable() => instances.Add(this);

        private void OnDisable() => instances.Remove(this);
    }
}
