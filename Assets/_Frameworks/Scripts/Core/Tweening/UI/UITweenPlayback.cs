using UnityEngine;

namespace Core.Tweening
{
    /// <summary>UI 수명주기(BaseUI)에서 트윈 트리거를 일괄 발동시키는 헬퍼.</summary>
    public static class UITweenPlayback
    {
        /// <summary>
        /// root 하위에서 Trigger 가 OnUIShow 인 시퀀서와 모션을 재생한다.
        /// 시퀀서에 등록된 모션은 Trigger 가 Manual 이므로 중복 재생되지 않는다.
        /// </summary>
        public static void PlayOnUIShow(GameObject root)
        {
            if (root == null) return;

            var sequencers = root.GetComponentsInChildren<UITweenSequencer>(true);
            for (int i = 0; i < sequencers.Length; i++)
            {
                if (sequencers[i].Trigger != UITweenSequencer.TriggerMode.OnUIShow) continue;
                sequencers[i].Play();
            }

            var motions = root.GetComponentsInChildren<UITweenMotion>(true);
            for (int i = 0; i < motions.Length; i++)
            {
                if (motions[i].Trigger != UITweenMotion.TriggerMode.OnUIShow) continue;
                motions[i].Play();
            }
        }
    }
}
