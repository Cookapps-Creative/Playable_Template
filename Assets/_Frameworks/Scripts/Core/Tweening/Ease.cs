using UnityEngine;

namespace Core.Tweening
{
    public enum Ease
    {
        Linear,
        InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic,
        InBack, OutBack, InOutBack,
        OutBounce,
        OutElastic,
        InSine, OutSine, InOutSine,
    }

    public static class EaseCalc
    {
        public static float Evaluate(Ease ease, float t)
        {
            switch (ease)
            {
                case Ease.Linear:     return t;
                case Ease.InQuad:     return t * t;
                case Ease.OutQuad:    return t * (2f - t);
                case Ease.InOutQuad:  return t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
                case Ease.InCubic:    return t * t * t;
                case Ease.OutCubic:   { float u = 1f - t; return 1f - u * u * u; }
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
                case Ease.InBack:     return t * t * (2.70158f * t - 1.70158f);
                case Ease.OutBack:    { float u = t - 1f; return u * u * (2.70158f * u + 1.70158f) + 1f; }
                case Ease.InOutBack:
                {
                    const float c = 1.70158f * 1.525f;
                    return t < 0.5f
                        ? Mathf.Pow(2f * t, 2f) * ((c + 1f) * 2f * t - c) / 2f
                        : (Mathf.Pow(2f * t - 2f, 2f) * ((c + 1f) * (2f * t - 2f) + c) + 2f) / 2f;
                }
                case Ease.OutBounce:  return EvalOutBounce(t);
                case Ease.OutElastic: return EvalOutElastic(t);
                case Ease.InSine:     return 1f - Mathf.Cos(t * Mathf.PI / 2f);
                case Ease.OutSine:    return Mathf.Sin(t * Mathf.PI / 2f);
                case Ease.InOutSine:  return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                default:              return t;
            }
        }

        private static float EvalOutBounce(float t)
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1)      { return n1 * t * t; }
            if (t < 2f / d1)      { t -= 1.5f / d1;   return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1)   { t -= 2.25f / d1;  return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1; return n1 * t * t + 0.984375f;
        }

        private static float EvalOutElastic(float t)
        {
            if (t == 0f || t == 1f) return t;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI) / 3f) + 1f;
        }
    }
}
