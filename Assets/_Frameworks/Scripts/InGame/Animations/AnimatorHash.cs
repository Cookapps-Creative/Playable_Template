using UnityEngine;

namespace InGame.Animations
{
    /// <summary>
    /// Animator 파라미터 이름의 사전 해시값 캐시.
    /// Animator.SetTrigger / SetBool / SetFloat 호출 시 매번 string + hash 변환 비용을 피함.
    /// 새 파라미터 추가 시 컨트롤러와 이 클래스에 같이 등록할 것.
    /// </summary>
    public static class AnimatorHash
    {
        public static readonly int IDLE = Animator.StringToHash("IDLE");
        public static readonly int ATK = Animator.StringToHash("ATK");
        public static readonly int MOVE = Animator.StringToHash("MOVE");
        public static readonly int DEAD = Animator.StringToHash("DEAD");

        // AnimationEvent.data 문자열 상수. 애니메이션 클립의 이벤트에서 data로 전달되는 이름과 매칭
        public const string AtkEvent = "ATK";
    }
}
