using System;
using UnityEngine;

namespace Core.Reactive
{
    /// <summary>
    /// IDisposable 구독 핸들을 라이프사이클에 바인딩하는 확장 메서드.
    /// UniRx/R3 의 AddTo 와 동일한 역할.
    /// </summary>
    public static class DisposableExtensions
    {
        /// <summary>
        /// MonoBehaviour 가 속한 GameObject 가 파괴될 때 자동 Dispose.
        /// </summary>
        public static T AddTo<T>(this T disposable, MonoBehaviour owner) where T : IDisposable
        {
            if (disposable == null || owner == null) return disposable;

            var tracker = owner.GetComponent<DisposeOnDestroy>();
            if (tracker == null)
                tracker = owner.gameObject.AddComponent<DisposeOnDestroy>();

            tracker.Add(disposable);
            return disposable;
        }

        /// <summary>
        /// GameObject 파괴 시 자동 Dispose (MonoBehaviour 가 아닌 GameObject 기준).
        /// </summary>
        public static T AddTo<T>(this T disposable, GameObject owner) where T : IDisposable
        {
            if (disposable == null || owner == null) return disposable;

            var tracker = owner.GetComponent<DisposeOnDestroy>();
            if (tracker == null)
                tracker = owner.AddComponent<DisposeOnDestroy>();

            tracker.Add(disposable);
            return disposable;
        }

        /// <summary>
        /// CompositeDisposable 에 묶어서 일괄 해제 대상으로 등록.
        /// </summary>
        public static T AddTo<T>(this T disposable, CompositeDisposable container) where T : IDisposable
        {
            if (disposable == null || container == null) return disposable;

            container.Add(disposable);
            return disposable;
        }
    }
}
