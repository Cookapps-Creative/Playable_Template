using UnityEngine;

namespace Core.Tweening
{
    public static class SpriteRendererTweens
    {
        public static Tween DOFade(this SpriteRenderer target, float to, float duration)
        {
            float from = target.color.a;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var c = target.color;
                c.a = Mathf.LerpUnclamped(from, to, t);
                target.color = c;
            }));
        }

        public static Tween DOColor(this SpriteRenderer target, Color to, float duration)
        {
            Color from = target.color;
            return TweenManager.Run(new Tween(duration, t =>
                target.color = Color.LerpUnclamped(from, to, t)));
        }
    }
}
