using System;
using UnityEngine;
using UnityEngine.Scripting;
using Utils;

namespace InGame.Animations
{
    /// <summary>
    /// Animator 의 Animation Event 를 수신해서 구독자에게 릴레이.
    /// 각 애니메이션 클립의 이벤트는 `functionName = OnAnimationEvent`, `data = {이벤트명}` 형태로 세팅.
    /// 소유 컴포넌트(Player / Fortress / Parts 등) 가 `Received` 를 구독해 이벤트명으로 분기.
    /// </summary>
    public class AnimationEventReceiver : MonoBehaviour
    {
        public event Action<string> Received;

        // Animator 가 reflection 으로 호출 — IL2CPP 스트리퍼가 제거하지 않도록 [Preserve].
        // Playworks (Luna) WebGL 빌드에서 이 attribute 없으면 strip 돼서 이벤트 무시됨.
        // 시그니처 변경 금지 (.anim 파일과 매칭).
        [Preserve]
        public void OnAnimationEvent(string eventName)
        {
            Log.Verbose($"[AnimationEventReceiver::OnAnimationEvent] {name} <- {eventName}");
            Received?.Invoke(eventName);
        }
    }
}
