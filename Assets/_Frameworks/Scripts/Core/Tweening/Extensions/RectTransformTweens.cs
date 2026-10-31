using UnityEngine;

namespace Core.Tweening
{
    public static class RectTransformTweens
    {
        public static Tween DOAnchoredPosition(this RectTransform target, Vector2 to, float duration)
        {
            Vector2 from = target.anchoredPosition;
            return TweenManager.Run(new Tween(duration, t =>
                target.anchoredPosition = Vector2.LerpUnclamped(from, to, t)));
        }

        public static Tween DOAnchoredPositionX(this RectTransform target, float toX, float duration)
        {
            float fromX = target.anchoredPosition.x;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var p = target.anchoredPosition;
                p.x = Mathf.LerpUnclamped(fromX, toX, t);
                target.anchoredPosition = p;
            }));
        }

        public static Tween DOAnchoredPositionY(this RectTransform target, float toY, float duration)
        {
            float fromY = target.anchoredPosition.y;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var p = target.anchoredPosition;
                p.y = Mathf.LerpUnclamped(fromY, toY, t);
                target.anchoredPosition = p;
            }));
        }

        public static Tween DOSizeDelta(this RectTransform target, Vector2 to, float duration)
        {
            Vector2 from = target.sizeDelta;
            return TweenManager.Run(new Tween(duration, t =>
                target.sizeDelta = Vector2.LerpUnclamped(from, to, t)));
        }
    }
}
