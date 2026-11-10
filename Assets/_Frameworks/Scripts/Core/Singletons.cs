using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace Core
{
    /// <summary>
    /// 싱글턴 인스턴스를 등록/조회하는 전역 레지스트리 (Service Locator).
    /// - <see cref="Get{T}"/> 는 등록된 인스턴스가 없으면 자동 생성한다 (자동 생성분은 항상 DontDestroyOnLoad).
    ///   단 <see cref="SingletonBehaviour{T}"/> 가 아니거나 [PlacedInScene] 이 붙은 타입은 생성하지 않고 null 을 반환한다.
    /// - OnDestroy/OnDisable 등 정리 코드에서는 생성을 피하기 위해 <see cref="TryGet{T}"/> 를 쓴다.
    /// </summary>
    public static class Singletons
    {
        private static readonly Dictionary<Type, MonoBehaviour> _registry = new Dictionary<Type, MonoBehaviour>();

        // 타입별 자동 생성 가능 여부 캐시 (리플렉션은 타입당 한 번만)
        private static readonly Dictionary<Type, bool> _canAutoCreate = new Dictionary<Type, bool>();

#if UNITY_EDITOR
        // 플레이 모드 종료 중 접근해 오브젝트가 새로 생기는 것을 막는다 (광고 빌드는 앱 종료가 없어 에디터만 추적)
        private static bool _isQuitting;
#endif

        /// <summary>자동 생성 중 여부. SingletonBehaviour.Awake 가 DontDestroyOnLoad 판단에 쓴다.</summary>
        internal static bool IsAutoCreating { get; private set; }

#if UNITY_EDITOR
        // 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 플레이마다 초기화한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            _registry.Clear();
            _isQuitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting()
        {
            _isQuitting = true;
        }
#endif

        /// <summary>
        /// 매니저를 등록합니다. SingletonBehaviour.Awake 에서 호출합니다.
        /// </summary>
        public static void Register<T>(T manager) where T : MonoBehaviour
        {
            _registry[typeof(T)] = manager;
        }

        /// <summary>
        /// 매니저 등록을 해제합니다. SingletonBehaviour.OnDestroy 에서 호출합니다.
        /// </summary>
        public static void Unregister<T>() where T : MonoBehaviour
        {
            _registry.Remove(typeof(T));
        }

        /// <summary>
        /// 등록된 매니저를 반환합니다. 없으면 자동 생성하며, 생성할 수 없는 타입이면 null 을 반환합니다.
        /// </summary>
        public static T Get<T>() where T : MonoBehaviour
        {
            T instance;
            if (TryGet(out instance))
                return instance;

            return TryAutoCreate<T>();
        }

        /// <summary>
        /// 생성하지 않고 등록 여부만 확인합니다. 정리 코드(OnDestroy/OnDisable)에서 사용합니다.
        /// </summary>
        public static bool TryGet<T>(out T instance) where T : MonoBehaviour
        {
            MonoBehaviour manager;
            if (!_registry.TryGetValue(typeof(T), out manager))
            {
                instance = null;
                return false;
            }

            // 씬 전환으로 오브젝트가 파괴된 경우 자동 정리
            if (manager == null)
            {
                _registry.Remove(typeof(T));
                instance = null;
                return false;
            }

            instance = (T)manager;
            return true;
        }

        private static T TryAutoCreate<T>() where T : MonoBehaviour
        {
            if (!Application.isPlaying)
                return null;
#if UNITY_EDITOR
            if (_isQuitting)
                return null;
#endif
            if (!CanAutoCreate(typeof(T)))
            {
                var placed = UnityEngine.Object.FindObjectOfType<T>();
                if (placed != null) return placed;
                
                Log.Error($"[Singletons::Get] {typeof(T).Name} 가 씬에 없습니다 ([PlacedInScene] 이거나 SingletonBehaviour 가 아니면 자동 생성하지 않음).");
                return null;
            }

            IsAutoCreating = true;
            try
            {
                // AddComponent 시점에 Awake 가 즉시 호출되어 레지스트리에 등록된다
                new GameObject(typeof(T).Name).AddComponent<T>();
            }
            finally
            {
                IsAutoCreating = false;
            }

            T instance;
            TryGet(out instance);
            return instance;
        }

        private static bool CanAutoCreate(Type type)
        {
            bool canCreate;
            if (_canAutoCreate.TryGetValue(type, out canCreate))
                return canCreate;

            // Luna(Bridge) 에서 지원되는 GetCustomAttributes 로 판정한다 (IsDefined 대신)
            canCreate = typeof(ISingletonBehaviour).IsAssignableFrom(type)
                        && type.GetCustomAttributes(typeof(PlacedInSceneAttribute), true).Length == 0;
            _canAutoCreate[type] = canCreate;
            return canCreate;
        }
    }
}
