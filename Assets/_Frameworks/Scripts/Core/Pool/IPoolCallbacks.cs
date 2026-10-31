namespace Core.Pool
{
    /// <summary>
    /// 풀링 오브젝트(자식 포함)의 컴포넌트가 구현하면 대여·반환 시점에 호출된다.
    /// PooledObject 를 상속하지 않는 부품(파티클 리셋, 트레일 클리어 등)에 쓴다.
    /// </summary>
    public interface IPoolCallbacks
    {
        /// <summary>풀에서 꺼내 활성화된 직후 (OnGet 이후)</summary>
        void OnRent();

        /// <summary>풀로 반환되기 직전 (아직 활성 상태)</summary>
        void OnReturn();
    }
}
