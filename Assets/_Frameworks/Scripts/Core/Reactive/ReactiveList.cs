using System;
using System.Collections;
using System.Collections.Generic;

namespace Core.Reactive
{
    /// <summary>
    /// 항목 추가/제거/교체/초기화를 구독자들에게 통지하는 관찰 가능한 리스트.
    /// Rx 의 ObservableList 와 동일한 역할.
    /// </summary>
    public class ReactiveList<T> : IReadOnlyReactiveList<T>, IEnumerable<T>
    {
        private readonly List<T> _items;
        private Action<int, T> _onAdd;
        private Action<int, T> _onRemove;
        private Action<int, T, T> _onReplace;
        private Action _onClear;
        private Action<int> _onCountChanged;

        public ReactiveList() { _items = new List<T>(); }
        public ReactiveList(int capacity) { _items = new List<T>(capacity); }
        public ReactiveList(IEnumerable<T> items) { _items = new List<T>(items); }

        public int Count => _items.Count;

        public T this[int index]
        {
            get => _items[index];
            set
            {
                T old = _items[index];
                if (EqualityComparer<T>.Default.Equals(old, value)) return;
                _items[index] = value;
                _onReplace?.Invoke(index, old, value);
            }
        }

        public void Add(T item)
        {
            int idx = _items.Count;
            _items.Add(item);
            _onAdd?.Invoke(idx, item);
            _onCountChanged?.Invoke(_items.Count);
        }

        public void Insert(int index, T item)
        {
            _items.Insert(index, item);
            _onAdd?.Invoke(index, item);
            _onCountChanged?.Invoke(_items.Count);
        }

        /// <summary>
        /// 첫 번째로 일치하는 항목 제거. 반환값은 실제로 제거됐는지 여부.
        /// </summary>
        public bool Remove(T item)
        {
            int idx = _items.IndexOf(item);
            if (idx < 0) return false;
            RemoveAt(idx);
            return true;
        }

        public void RemoveAt(int index)
        {
            T removed = _items[index];
            _items.RemoveAt(index);
            _onRemove?.Invoke(index, removed);
            _onCountChanged?.Invoke(_items.Count);
        }

        /// <summary>
        /// 모든 항목 제거. 비어 있으면 통지하지 않음.
        /// </summary>
        public void Clear()
        {
            if (_items.Count == 0) return;
            _items.Clear();
            _onClear?.Invoke();
            _onCountChanged?.Invoke(0);
        }

        public bool Contains(T item) => _items.Contains(item);
        public int IndexOf(T item) => _items.IndexOf(item);

        // List<T>.Enumerator 를 직접 노출해 foreach 시 박싱·할당 회피
        public List<T>.Enumerator GetEnumerator() => _items.GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => _items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

        public IDisposable ObserveAdd(Action<int, T> onAdd, bool invokeForExisting = false)
        {
            if (onAdd == null) return EmptyDisposable.Instance;

            if (invokeForExisting)
            {
                for (int i = 0; i < _items.Count; i++) onAdd(i, _items[i]);
            }

            _onAdd += onAdd;
            return new Subscription(() => _onAdd -= onAdd);
        }

        public IDisposable ObserveRemove(Action<int, T> onRemove)
        {
            if (onRemove == null) return EmptyDisposable.Instance;
            _onRemove += onRemove;
            return new Subscription(() => _onRemove -= onRemove);
        }

        public IDisposable ObserveReplace(Action<int, T, T> onReplace)
        {
            if (onReplace == null) return EmptyDisposable.Instance;
            _onReplace += onReplace;
            return new Subscription(() => _onReplace -= onReplace);
        }

        public IDisposable ObserveClear(Action onClear)
        {
            if (onClear == null) return EmptyDisposable.Instance;
            _onClear += onClear;
            return new Subscription(() => _onClear -= onClear);
        }

        public IDisposable ObserveCountChanged(Action<int> onCountChanged, bool invokeNow = true)
        {
            if (onCountChanged == null) return EmptyDisposable.Instance;
            _onCountChanged += onCountChanged;
            if (invokeNow) onCountChanged(_items.Count);
            return new Subscription(() => _onCountChanged -= onCountChanged);
        }

        private class Subscription : IDisposable
        {
            private Action _dispose;
            public Subscription(Action a) { _dispose = a; }
            public void Dispose() { _dispose?.Invoke(); _dispose = null; }
        }
    }
}
