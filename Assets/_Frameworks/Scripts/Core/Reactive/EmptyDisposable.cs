using System;

namespace Core.Reactive
{
    /// <summary>
    /// 아무 동작도 하지 않는 IDisposable 공용 인스턴스.
    /// 구독 핸들러가 null 일 때 등, 의미 없는 경로에서 할당을 피하기 위해 사용.
    /// </summary>
    internal sealed class EmptyDisposable : IDisposable
    {
        public static readonly EmptyDisposable Instance = new EmptyDisposable();
        private EmptyDisposable() { }
        public void Dispose() { }
    }
}
