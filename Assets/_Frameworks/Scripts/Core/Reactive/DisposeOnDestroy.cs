using System.Collections.Generic;
using System;
using UnityEngine;

namespace Core.Reactive
{
    /// <summary>
    /// GameObject 가 파괴될 때 보관 중인 IDisposable 들을 일괄 해제하는 내부 컴포넌트.
    /// 사용자가 직접 추가할 일은 없고, AddTo(MonoBehaviour) 확장이 자동으로 부착/재사용한다.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    internal class DisposeOnDestroy : MonoBehaviour
    {
        private readonly List<IDisposable> _items = new List<IDisposable>();

        public void Add(IDisposable disposable)
        {
            if (disposable == null) return;
            _items.Add(disposable);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _items.Count; i++)
                _items[i]?.Dispose();
            _items.Clear();
        }
    }
}
