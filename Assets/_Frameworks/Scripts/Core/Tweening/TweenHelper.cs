using System;
using UnityEngine;

namespace Core.Tweening
{
    /// <summary>
    /// 특정 컴포넌트에 종속되지 않는 범용 트윈 생성 헬퍼.
    /// </summary>
    public static class TweenHelper
    {
        /// <summary>임의의 float 값을 트윈.</summary>
        public static Tween DOVirtualFloat(float from, float to, float duration, Action<float> onUpdate)
        {
            return TweenManager.Run(new Tween(duration, t =>
                onUpdate(Mathf.LerpUnclamped(from, to, t))));
        }

        /// <summary>임의의 Vector3 값을 트윈.</summary>
        public static Tween DOVirtualVector3(Vector3 from, Vector3 to, float duration, Action<Vector3> onUpdate)
        {
            return TweenManager.Run(new Tween(duration, t =>
                onUpdate(Vector3.LerpUnclamped(from, to, t))));
        }

        /// <summary>임의의 Color 값을 트윈.</summary>
        public static Tween DOVirtualColor(Color from, Color to, float duration, Action<Color> onUpdate)
        {
            return TweenManager.Run(new Tween(duration, t =>
                onUpdate(Color.LerpUnclamped(from, to, t))));
        }

        /// <summary>
        /// 새 TweenSequence를 생성. Play()를 호출해야 재생 시작.
        /// <code>
        /// TweenHelper.Sequence()
        ///     .Append(transform.DOScale(1.2f, 0.3f).SetEase(Ease.OutBack))
        ///     .AppendInterval(0.1f)
        ///     .Append(canvasGroup.DOFade(0f, 0.2f))
        ///     .OnComplete(() => gameObject.SetActive(false))
        ///     .Play();
        /// </code>
        /// </summary>
        public static TweenSequence Sequence() => new TweenSequence();
    }
}
