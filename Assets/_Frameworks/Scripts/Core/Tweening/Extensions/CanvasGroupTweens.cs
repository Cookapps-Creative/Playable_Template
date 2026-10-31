using UnityEngine;

namespace Core.Tweening
{
    public static class CanvasGroupTweens
    {
        public static Tween DOFade(this CanvasGroup target, float to, float duration)
        {
            float from = target.alpha;
            return TweenManager.Run(new Tween(duration, t =>
                target.alpha = Mathf.LerpUnclamped(from, to, t)));
        }
    }
}
