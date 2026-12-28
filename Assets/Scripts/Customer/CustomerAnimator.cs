using System;
using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Random = UnityEngine.Random;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 손님의 클립을 Playables로 직접 재생한다(Animator Controller 없음). 동작이 없을 때는 서기·걷기·제자리 회전을 오간다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CustomerAnimator : MonoBehaviour
    {
        private enum Phase { None, Intro, Main, Outro }

        [SerializeField] private SprawlPose pointing;

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] slots = new AnimationClipPlayable[2];
        private int current;
        private float fade = 1f;
        private float fadeSeconds;

        private CustomerAnimationSet set;
        private bool female;
        private AnimationClip idle;
        // 정해 주면 기본 걷기 대신 쓴다.
        private AnimationClip walk;
        private float walkPlaybackSpeed;

        private Phase phase;
        private CustomerAnimationSet.Action action;
        private float left;
        private Action done;

        // 한 번 만든 소품은 남겨 두고 켜고 끄기만 한다.
        private readonly Dictionary<GameObject, GameObject> props = new Dictionary<GameObject, GameObject>();
        private GameObject shownProp;

        /// <summary>걷는 중인지. 동작이 없을 때의 클립을 정한다.</summary>
        public bool Moving { get; set; }

        /// <summary>움직일 때 걷는 대신 뛰는지.</summary>
        public bool Running { get; set; }

        /// <summary>제자리에서 발을 옮기며 도는 방향. -1은 왼쪽, 1은 오른쪽, 0은 아님.</summary>
        public int TurnDirection { get; set; }

        /// <summary>서기·걷기가 아닌 동작을 재생하는 중인지.</summary>
        public bool Busy => phase != Phase.None;

        /// <summary>풀에서 꺼낸 직후 부른다. 켜진 상태여야 한다.</summary>
        public void ResetFor(CustomerAnimationSet animationSet, bool isFemale)
        {
            set = animationSet;
            female = isFemale;
            walk = null;
            Moving = false;
            Running = false;
            TurnDirection = 0;
            phase = Phase.None;
            done = null;
            fadeSeconds = set.FadeSeconds;
            pointing.Clear();
            HideProp();
            Build();
            PickIdle();
            Show(idle, 1f);
            // 손님마다 다른 박자로 숨 쉬게 한다.
            slots[current].SetTime(Random.value * idle.length);
        }

        /// <summary>다시 꺼낼 때까지 걷기 클립을 바꾼다.</summary>
        public void SetWalk(AnimationClip clip, float playbackSpeed)
        {
            walk = clip;
            walkPlaybackSpeed = playbackSpeed;
        }

        /// <summary>동작을 재생하고 끝나면 <paramref name="onDone"/>을 부른다. 동작이 없으면 바로 부른다.</summary>
        public void Play(CustomerAnimationSet.Action next, Action onDone)
        {
            HideProp();
            if (next == null || next.For(female).main == null)
            {
                phase = Phase.None;
                onDone?.Invoke();
                return;
            }
            action = next;
            done = onDone;
            TurnDirection = 0;
            ShowProp();
            var clips = action.For(female);
            if (clips.intro != null) Enter(Phase.Intro, clips.intro, clips.intro.length);
            else EnterMain(clips);
        }

        /// <summary>하던 동작을 그만둔다. 일어나는 클립이 있으면 그것까지 재생한 뒤 부른다.</summary>
        public void Interrupt(Action onDone)
        {
            done = onDone;
            TurnDirection = 0;
            if (phase == Phase.Outro) return;

            if (phase != Phase.None)
            {
                var outro = action.For(female).outro;
                if (outro != null)
                {
                    Enter(Phase.Outro, outro, outro.length);
                    return;
                }
            }
            Finish();
        }

        private void EnterMain(CustomerAnimationSet.Clips clips)
        {
            float length = Mathf.Max(clips.main.length, 0.1f);
            if (action.holdSeconds.y > 0f) length = Random.Range(action.holdSeconds.x, action.holdSeconds.y);
            if (action.maxSeconds > 0f) length = Mathf.Min(length, action.maxSeconds);
            Enter(Phase.Main, clips.main, length);
        }

        private void Enter(Phase next, AnimationClip clip, float seconds)
        {
            phase = next;
            left = seconds;
            fadeSeconds = next != Phase.Intro && action.blendSeconds > 0f ? action.blendSeconds : set.FadeSeconds;
            if (next == Phase.Main && action.pointsAtPlayer) pointing.Point();
            else pointing.Release();
            Show(clip, 1f);
        }

        private void Finish()
        {
            phase = Phase.None;
            fadeSeconds = set.FadeSeconds;
            pointing.Release();
            HideProp();
            var callback = done;
            done = null;
            callback?.Invoke();
        }

        private void ShowProp()
        {
            if (action.prop == null) return;
            var hand = GetComponent<Animator>().GetBoneTransform(action.propHand);
            if (!props.TryGetValue(action.prop, out var instance))
            {
                instance = Instantiate(action.prop, hand, false);
                foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                props[action.prop] = instance;
            }
            instance.transform.SetParent(hand, false);
            instance.transform.SetLocalPositionAndRotation(action.propPosition, Quaternion.Euler(action.propEuler));
            instance.transform.localScale = Vector3.one * action.propScale;
            instance.SetActive(true);
            shownProp = instance;
        }

        private void HideProp()
        {
            if (shownProp != null) shownProp.SetActive(false);
            shownProp = null;
        }

        private void Update()
        {
            if (!graph.IsValid()) return;

            fade = fadeSeconds > 0f ? Mathf.Min(1f, fade + Time.deltaTime / fadeSeconds) : 1f;
            mixer.SetInputWeight(current, fade);
            mixer.SetInputWeight(1 - current, slots[1 - current].IsValid() ? 1f - fade : 0f);

            if (phase == Phase.None)
            {
                UpdateBase();
                return;
            }

            left -= Time.deltaTime;
            if (left > 0f) return;

            var clips = action.For(female);
            if (phase == Phase.Intro) EnterMain(clips);
            else if (phase == Phase.Main && clips.outro != null) Enter(Phase.Outro, clips.outro, clips.outro.length);
            else Finish();
        }

        private void UpdateBase()
        {
            if (Moving)
            {
                if (Running) Show(set.Run(female), set.RunPlaybackSpeed);
                else if (walk != null) Show(walk, walkPlaybackSpeed);
                else Show(set.Walk(female), set.WalkPlaybackSpeed);
                return;
            }
            if (TurnDirection != 0)
            {
                Show(set.Turn(TurnDirection), 1f);
                return;
            }
            // 서기 클립이 한 바퀴 돌면 다른 것으로 바꿀 수 있다.
            if (slots[current].GetAnimationClip() == idle && slots[current].GetTime() >= idle.length) PickIdle();
            Show(idle, 1f);
        }

        private void PickIdle()
        {
            var idles = set.Idles(female);
            idle = idles[Random.Range(0, idles.Length)];
        }

        // 두 칸을 번갈아 쓰며 이전 클립에서 새 클립으로 섞는다.
        private void Show(AnimationClip clip, float speed)
        {
            if (slots[current].IsValid() && slots[current].GetAnimationClip() == clip)
            {
                // 같은 클립을 계속 유지하는데 반복 설정이 있으면 그대로 둔다.
                if (clip == idle && slots[current].GetTime() >= clip.length) slots[current].SetTime(0);
                return;
            }

            // 섞는 도중에 다시 바뀔 수 있다. 두 칸의 가중치 합이 1이 아니면 기본 자세가 섞여 몸이 깨져 보인다.
            int other = 1 - current;
            if (slots[other].IsValid() && slots[other].GetAnimationClip() == clip)
            {
                // 방금까지의 클립으로 돌아가면 섞던 것을 거꾸로 이어 간다.
                current = other;
                fade = 1f - fade;
            }
            else
            {
                // 더 많이 보이는 쪽을 남기고 나머지 칸에 새 클립을 넣는다.
                int keep = fade >= 0.5f || !slots[other].IsValid() ? current : other;
                int next = 1 - keep;
                if (slots[next].IsValid())
                {
                    graph.Disconnect(mixer, next);
                    slots[next].Destroy();
                }
                slots[next] = AnimationClipPlayable.Create(graph, clip);
                slots[next].SetSpeed(speed);
                graph.Connect(slots[next], 0, mixer, next);
                fade = slots[keep].IsValid() ? 0f : 1f;
                current = next;
            }
            mixer.SetInputWeight(current, fade);
            if (slots[1 - current].IsValid()) mixer.SetInputWeight(1 - current, 1f - fade);
        }

        private void Build()
        {
            if (graph.IsValid()) graph.Destroy();
            slots[0] = default;
            slots[1] = default;
            current = 0;

            graph = PlayableGraph.Create(name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            var output = AnimationPlayableOutput.Create(graph, "Animation", GetComponent<Animator>());
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
