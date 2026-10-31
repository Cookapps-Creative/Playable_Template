using System;
using System.Collections.Generic;

namespace Core.Reactive
{
    /// <summary>
    /// 값의 변화를 구독자들에게 통지하는 관찰 가능한 값 홀더.
    /// Rx 의 ReactiveProperty 와 동일한 역할.
    /// </summary>
    public class ReactiveValue<T> : IReadOnlyReactiveValue<T>
    {
        private T _value;
        private Action<T> _onChanged;

        public ReactiveValue(T initial = default)
        {
            _value = initial;
        }

        /// <summary>
        /// 값에 접근/변경. 같은 값을 대입하면 통지하지 않음.
        /// </summary>
        public T Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_value, value)) return;
                _value = value;
                _onChanged?.Invoke(_value);
            }
        }

        /// <summary>
        /// 값이 같아도 강제로 현재 값을 재통지.
        /// (예: 리스트/컬렉션 내부 변경 후 구독자에게 알려야 할 때)
        /// </summary>
        public void ForceNotify()
        {
            _onChanged?.Invoke(_value);
        }

        public IDisposable Subscribe(Action<T> onNext, bool invokeNow = true)
        {
            if (onNext == null) return EmptyDisposable.Instance;

            _onChanged += onNext;
            if (invokeNow) onNext(_value);

            return new Subscription(this, onNext);
        }

        private void Unsubscribe(Action<T> onNext)
        {
            _onChanged -= onNext;
        }

        private class Subscription : IDisposable
        {
            private ReactiveValue<T> _owner;
            private Action<T> _handler;

            public Subscription(ReactiveValue<T> owner, Action<T> handler)
            {
                _owner = owner;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_owner == null) return;
                _owner.Unsubscribe(_handler);
                _owner = null;
                _handler = null;
            }
        }
    }
}
