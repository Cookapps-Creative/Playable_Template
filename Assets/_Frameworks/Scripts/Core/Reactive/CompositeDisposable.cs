using System;
using System.Collections.Generic;

namespace Core.Reactive
{
    /// <summary>
    /// 여러 구독(IDisposable)을 묶어서 한 번에 해제하는 컨테이너.
    /// Dispose 이후에 Add 된 항목은 즉시 Dispose 됨.
    /// </summary>
    public class CompositeDisposable : IDisposable
    {
        private readonly List<IDisposable> _items = new List<IDisposable>();
        private bool _disposed;

        public int Count => _items.Count;

        public void Add(IDisposable disposable)
        {
            if (disposable == null) return;
            if (_disposed)
            {
                disposable.Dispose();
                return;
            }
            _items.Add(disposable);
        }

        /// <summary>
        /// 보관 중인 모든 구독을 해제하되, 컨테이너 자체는 재사용 가능.
        /// </summary>
        public void Clear()
        {
            for (int i = 0; i < _items.Count; i++)
                _items[i]?.Dispose();
            _items.Clear();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Clear();
        }
    }
}
