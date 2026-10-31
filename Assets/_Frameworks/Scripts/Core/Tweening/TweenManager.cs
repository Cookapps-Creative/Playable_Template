using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Utils;

namespace Core.Tweening
{
    /// <summary>
    /// 모든 Tween/TweenSequence를 Update 루프에서 구동하는 싱글턴 매니저.
    /// 씬 전환 시에도 유지됨.
    /// <para>
    /// 씬에 배치된 UITweenMotion/UITweenSequencer 는 OnEnable 에서 곧바로 재생을 시도한다.
    /// Luna 빌드는 [DefaultExecutionOrder] 를 지원하지 않으므로, 이 매니저가 아직 Awake 전이면
    /// Instance(= Singletons.Get) 가 자동 생성해 받아 준다 (씬에 배치된 쪽은 중복으로 제거됨).
    /// </para>
    /// </summary>
    public class TweenManager : SingletonBehaviour<TweenManager>
    {
        private readonly List<ITweenable> _items = new List<ITweenable>();

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[TweenManager::Awake]");

            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[TweenManager::OnDestroy]");

            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        /// <summary>
        /// 이 매니저는 씬 전환 후에도 유지되므로, 씬과 함께 파괴된 대상을 참조하는 트윈이
        /// 남아 계속 Tick 되지 않도록 정리한다.
        /// </summary>
        private void OnSceneUnloaded(Scene scene)
        {
            KillAll();
            _items.Clear();
        }


    #if UNITY_EDITOR
        /// <summary>
        /// 플레이 모드 밖에서 트윈 구동을 가로채는 훅. TweenPreviewDriver 가 설치한다.
        /// (에디터에는 매니저 인스턴스도 Update 루프도 없기 때문)
        /// </summary>
        public static System.Action<ITweenable> EditorRunHook;
        public static System.Action<ITweenable> EditorDetachHook;
    #endif

        /// <summary>Tween 또는 TweenSequence를 등록하고 즉시 재생 시작.</summary>
        public static T Run<T>(T item) where T : ITweenable
        {
    #if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying)
            {
                EditorRunHook?.Invoke(item);
                return item;
            }
    #endif
            Instance._items.Add(item);
            return item;
        }

        /// <summary>
        /// 매니저의 구동 목록에서 제외한다.
        /// <para>
        /// 확장 메서드(DOScale 등)는 생성 즉시 Run 되므로, 그 트윈을 TweenSequence 에 넣으면
        /// 매니저와 시퀀스가 같은 트윈을 이중으로 구동해 연출이 어긋난다.
        /// TweenSequence.Append/Join 이 이 메서드로 소유권을 가져간다.
        /// </para>
        /// </summary>
        public static void Detach(ITweenable item)
        {
    #if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying)
            {
                EditorDetachHook?.Invoke(item);
                return;
            }
    #endif
            var items = Instance._items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(items[i], item)) continue;

                items[i] = items[items.Count - 1];
                items.RemoveAt(items.Count - 1);
                return;
            }
        }

        /// <summary>현재 재생 중인 모든 트윈을 즉시 종료.</summary>
        public static void KillAll()
        {
            if (!HasInstance) return;

            foreach (var item in Instance._items)
                item.Kill();
        }

        private void Update()
        {
            float deltaTime = UnityEngine.Time.deltaTime;

            // Time.deltaTime 은 엔진이 maximumDeltaTime 으로 잘라주지만 unscaledDeltaTime 은 잘라주지 않는다.
            // 씬 로드 직후처럼 한 프레임이 1초를 넘기면, 그 값을 그대로 넘길 경우 짧은 연출이
            // 단 한 틱에 끝나버려 트윈이 보이지 않는다.
            float unscaledDeltaTime = UnityEngine.Mathf.Min(
                UnityEngine.Time.unscaledDeltaTime, UnityEngine.Time.maximumDeltaTime);

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                float dt = _items[i].UseUnscaledTime ? unscaledDeltaTime : deltaTime;
                _items[i].Tick(dt);
                if (_items[i].IsComplete || _items[i].IsKilled)
                {
                    _items[i] = _items[_items.Count - 1];
                    _items.RemoveAt(_items.Count - 1);
                }
            }
        }
    }
}
