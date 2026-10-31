using System;

namespace Core
{
    /// <summary>
    /// 씬에 배치해야 하는 싱글턴에 붙인다 (인스펙터 설정이 있거나 특정 씬 전용인 매니저).
    /// 붙은 타입은 <see cref="Singletons.Get{T}"/> 가 자동 생성하지 않으며, 씬에 없으면 null 을 반환하고 에러를 남긴다.
    /// 상속된다 (BaseUIManager 에 붙이면 모든 UI 매니저에 적용).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
    public sealed class PlacedInSceneAttribute : Attribute
    {
    }
}
