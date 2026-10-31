using UnityEngine;
using Core.Reactive;
using Utils;

namespace Core
{
    /// <summary>자동 생성 대상 판정용 마커. <see cref="SingletonBehaviour{T}"/> 만 구현한다.</summary>
    internal interface ISingletonBehaviour
    {
    }

    /// <summary>
    /// MonoBehaviour 기반 제네릭 싱글턴 베이스 클래스.
    /// - 접근은 <see cref="Singletons.Get{T}"/>. 씬에 없으면 첫 접근 시 자동 생성된다(자동 생성분은 항상 DontDestroyOnLoad).
    /// - 인스펙터 설정이 필요하거나 특정 씬 전용인 매니저는 [PlacedInScene] 을 붙인다. 자동 생성하지 않는다.
    /// - PersistAcrossScenes 매니저는 전용 루트 오브젝트에 둔다. 중복이면 오브젝트째(자식 포함) 제거된다.
    /// - 초기화·정리는 Awake/OnDestroy 대신 OnSingletonAwake/OnSingletonDestroy 를 오버라이드한다.
    ///   (하위 클래스에서 Awake/OnDestroy 를 선언하면 이 클래스의 것이 가려져 등록이 되지 않는다)
    /// </summary>
    /// <typeparam name="T">싱글턴으로 만들 컴포넌트 타입</typeparam>
    public abstract class SingletonBehaviour<T> : MonoBehaviour, ISingletonBehaviour where T : SingletonBehaviour<T>
    {
        private bool _isRegistered;

        /// <summary>
        /// 싱글턴 인스턴스. <see cref="Singletons.Get{T}"/> 와 같다 (없으면 생성).
        /// </summary>
        public static T Instance => Singletons.Get<T>();

        /// <summary>생성하지 않고 존재 여부만 확인한다.</summary>
        public static bool HasInstance
        {
            get
            {
                T instance;
                return Singletons.TryGet(out instance);
            }
        }

        /// <summary>
        /// 생성하지 않고 존재 여부만 확인한다. 정리 코드(OnDestroy/OnDisable)에서 사용.
        /// </summary>
        public static bool TryGetInstance(out T instance)
        {
            return Singletons.TryGet(out instance);
        }

        /// <summary>
        /// true: 씬 전환 시 파괴되지 않음 (DontDestroyOnLoad)
        /// false: 씬 전환 시 파괴됨 (기본값, 자동 생성된 인스턴스는 항상 유지)
        /// </summary>
        protected virtual bool PersistAcrossScenes => false;

        /// <summary>
        /// 이 매니저가 다른 ReactiveValue/ReactiveList 를 구독할 때 사용하는 컨테이너.
        /// 싱글턴 파괴 시점에 자동으로 Dispose 된다.
        /// 사용 예: `other.SomeValue.Subscribe(...).AddTo(Disposables);`
        /// </summary>
        protected readonly CompositeDisposable Disposables = new CompositeDisposable();

        // 하위 클래스가 Awake 를 선언하면 CS0108 경고로 드러나도록 virtual 이 아닌 protected 로 둔다
        protected void Awake()
        {
            T existing;
            if (Singletons.TryGet(out existing) && existing != this)
            {
                // 영구 매니저는 자기 계층(카메라·캔버스 등)을 통째로 가지므로 오브젝트째 제거한다.
                // 씬 전용 매니저는 같은 오브젝트의 다른 컴포넌트를 건드리지 않도록 컴포넌트만 제거한다
                if (PersistAcrossScenes)
                {
                    // 영구 매니저가 들어 있는 씬을 다시 로드하면 매번 생기는 정상 상황이라 경고로 남기지 않는다
                    Log.Info($"[{typeof(T).Name}] 이미 있는 영구 인스턴스를 사용하고 씬의 사본은 제거합니다: {name}");
                    Destroy(gameObject);
                }
                else
                {
                    Log.Warning($"[{typeof(T).Name}] 중복 인스턴스가 감지되어 컴포넌트가 제거됩니다: {name}");
                    Destroy(this);
                }

                return;
            }

            Singletons.Register((T)this);
            _isRegistered = true;

            if (PersistAcrossScenes || Singletons.IsAutoCreating)
            {
                // DontDestroyOnLoad 는 루트 오브젝트에만 동작한다
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }

            OnSingletonAwake();
        }

        protected void OnDestroy()
        {
            if (!_isRegistered) return;

            OnSingletonDestroy();
            Disposables.Dispose();
            Singletons.Unregister<T>();
            _isRegistered = false;
        }

        /// <summary>유효한 싱글턴 인스턴스로 등록된 직후 호출</summary>
        protected virtual void OnSingletonAwake() { }

        /// <summary>싱글턴 인스턴스가 파괴되기 직전 호출 (Disposables 정리 전)</summary>
        protected virtual void OnSingletonDestroy() { }
    }
}
