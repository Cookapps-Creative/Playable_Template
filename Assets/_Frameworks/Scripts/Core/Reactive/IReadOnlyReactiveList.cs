using System;
using System.Collections.Generic;

namespace Core.Reactive
{
    /// <summary>
    /// 외부에 읽기 전용으로 노출되는 ReactiveList 인터페이스.
    /// 소유자만 항목을 추가/제거하고 외부는 구독·조회만 가능하게 할 때 사용.
    /// </summary>
    public interface IReadOnlyReactiveList<T> : IReadOnlyList<T>
    {
        /// <param name="invokeForExisting">true 면 구독 직후 현재 보유 중인 항목들을 인덱스 순서대로 1회씩 즉시 콜백.</param>
        IDisposable ObserveAdd(Action<int, T> onAdd, bool invokeForExisting = false);

        IDisposable ObserveRemove(Action<int, T> onRemove);

        /// <summary>
        /// 인덱서(`list[i] = x`) 로 항목이 교체될 때 (index, old, new) 콜백.
        /// </summary>
        IDisposable ObserveReplace(Action<int, T, T> onReplace);

        IDisposable ObserveClear(Action onClear);

        /// <param name="invokeNow">true(기본) 이면 구독 즉시 현재 Count 로 1회 콜백.</param>
        IDisposable ObserveCountChanged(Action<int> onCountChanged, bool invokeNow = true);
    }
}
