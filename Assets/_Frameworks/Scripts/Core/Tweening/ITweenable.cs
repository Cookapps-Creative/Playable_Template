namespace Core.Tweening
{
    /// <summary>
    /// TweenManager가 구동할 수 있는 공통 인터페이스.
    /// Tween, TweenSequence가 이를 구현함.
    /// </summary>
    public interface ITweenable
    {
        bool IsComplete { get; }
        bool IsKilled { get; }
        bool UseUnscaledTime { get; }
        void Tick(float deltaTime);
        void Kill();
    }
}
