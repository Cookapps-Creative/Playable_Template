using UnityEngine;
using UnityEngine.UI;

namespace Core.Tweening
{
    public static class GraphicTweens
    {
        /// <summary>Image, Text 등 Graphic 계열의 alpha를 트윈.</summary>
        public static Tween DOFade(this Graphic target, float to, float duration)
        {
            float from = target.color.a;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var c = target.color;
                c.a = Mathf.LerpUnclamped(from, to, t);
                target.color = c;
            }));
        }

        /// <summary>Image, Text 등 Graphic 계열의 Color를 트윈.</summary>
        public static Tween DOColor(this Graphic target, Color to, float duration)
        {
            Color from = target.color;
            return TweenManager.Run(new Tween(duration, t =>
                target.color = Color.LerpUnclamped(from, to, t)));
        }

        /// <summary>Image fillAmount 트윈 (Image.Type = Filled 일 때 사용).</summary>
        public static Tween DOFillAmount(this Image target, float to, float duration)
        {
            float from = target.fillAmount;
            return TweenManager.Run(new Tween(duration, t =>
                target.fillAmount = Mathf.LerpUnclamped(from, to, t)));
        }
    }
}
