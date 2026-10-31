using System;

namespace Core.Reactive
{
    /// <summary>
    /// 외부에 읽기 전용으로 노출되는 ReactiveValue 인터페이스.
    /// 소유자만 값을 변경하고 외부는 구독만 가능하게 할 때 사용.
    /// </summary>
    public interface IReadOnlyReactiveValue<T>
    {
        T Value { get; }

        /// <param name="invokeNow">true 면 구독 직후 현재 값으로 한 번 즉시 콜백.</param>
        /// <returns>구독 해제용 IDisposable 핸들.</returns>
        IDisposable Subscribe(Action<T> onNext, bool invokeNow = true);
    }
}
