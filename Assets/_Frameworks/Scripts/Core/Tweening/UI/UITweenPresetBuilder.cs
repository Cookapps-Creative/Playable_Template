using UnityEngine;

namespace Core.Tweening
{
    /// <summary>
    /// 프리셋 조립에 필요한 대상 정보와 인스펙터 설정값 묶음.
    /// Base* 값은 애니메이션 이전의 원본 상태이며, 모든 프리셋은 이 값을 기준으로 상대 계산한다.
    /// </summary>
    public struct UITweenContext
    {
        public UITweenPreset Preset;
        public RectTransform Rect;
        public CanvasGroup Group;

        public Vector2 BasePosition;
        public Vector3 BaseScale;
        public Vector3 BaseEuler;
        public float BaseAlpha;

        public float Duration;
        public float Intensity;
        public UITweenDirection Direction;
        public bool UseCustomEase;
        public Ease CustomEase;

        /// <summary>인스펙터에서 Ease를 직접 지정했으면 그것을, 아니면 프리셋 고유 Ease를 쓴다.</summary>
        public Ease Resolve(Ease presetDefault)
        {
            return UseCustomEase ? CustomEase : presetDefault;
        }
    }

    /// <summary>
    /// UITweenPreset 하나를 TweenSequence 로 조립한다.
    /// <para>
    /// 확장 메서드(DOScale 등)를 쓰지 않고 <see cref="Tween"/> 을 직접 만드는 이유:
    /// 확장 메서드는 "생성 시점의 현재 값"을 시작값으로 캡처하므로,
    /// 여러 단계를 이어 붙이면 2번째 이후 트윈이 전부 같은 시작값을 잡아 연출이 죽는다.
    /// 여기서는 from/to 를 명시적으로 지정한다.
    /// </para>
    /// </summary>
    public static class UITweenPresetBuilder
    {
        /// <summary>
        /// 재생 직전 상태를 적용한다. 등장 프리셋은 여기서 "보이지 않는/화면 밖" 상태가 되며,
        /// 그 외 프리셋은 원본 상태를 유지한다.
        /// </summary>
        public static void ApplyStartState(UITweenContext ctx)
        {
            float i = ctx.Intensity;

            switch (ctx.Preset)
            {
                case UITweenPreset.FadeIn:
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.ScaleIn:
                case UITweenPreset.BounceIn:
                case UITweenPreset.ElasticIn:
                    SetScale(ctx, 0f);
                    break;

                case UITweenPreset.PopIn:
                    SetScale(ctx, 0f);
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.SpinIn:
                    SetScale(ctx, 0f);
                    SetEulerZ(ctx, 360f * i);
                    break;

                case UITweenPreset.SlideIn:
                    SetOffset(ctx, SlideOffset(ctx));
                    break;

                case UITweenPreset.SlideFadeIn:
                    SetOffset(ctx, SlideOffset(ctx));
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.BackIn:
                    SetOffset(ctx, SlideOffset(ctx) * 0.5f);
                    SetScale(ctx, 0.7f);
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.FlipInX:
                    SetEuler(ctx, new Vector3(90f, 0f, 0f));
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.FlipInY:
                    SetEuler(ctx, new Vector3(0f, 90f, 0f));
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.RollIn:
                    SetOffset(ctx, SlideOffset(ctx));
                    SetEulerZ(ctx, 120f * i * RollDirection(ctx));
                    SetAlpha(ctx, 0f);
                    break;

                case UITweenPreset.UnfoldIn:
                    SetScale(ctx, new Vector2(1f, 0f));
                    break;

                case UITweenPreset.DropIn:
                    SetOffset(ctx, new Vector2(0f, RefHeight(ctx) * 1.5f * i));
                    break;

                case UITweenPreset.Slam:
                    SetScale(ctx, 1f + 1.2f * i);
                    SetAlpha(ctx, 0f);
                    break;
            }
        }

        /// <summary>프리셋을 시퀀스로 조립한다. 총 길이는 ctx.Duration 과 일치한다.</summary>
        public static void Build(TweenSequence seq, UITweenContext ctx)
        {
            float d = ctx.Duration;
            float i = ctx.Intensity;

            switch (ctx.Preset)
            {
                // ─── 등장 ────────────────────────────────────────
                case UITweenPreset.FadeIn:
                    seq.Append(Alpha(ctx, 0f, 1f, d, ctx.Resolve(Ease.OutQuad)));
                    break;

                case UITweenPreset.ScaleIn:
                    seq.Append(Scale(ctx, 0f, 1f, d, ctx.Resolve(Ease.OutCubic)));
                    break;

                case UITweenPreset.PopIn:
                {
                    float over = 1f + 0.25f * i;
                    seq.Append(Scale(ctx, 0f, over, d * 0.6f, ctx.Resolve(Ease.OutQuad)));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.45f, Ease.OutQuad));
                    seq.Append(Scale(ctx, over, 1f, d * 0.4f, Ease.InOutQuad));
                    break;
                }

                case UITweenPreset.BounceIn:
                    seq.Append(Scale(ctx, 0f, 1f, d, ctx.Resolve(Ease.OutBounce)));
                    break;

                case UITweenPreset.ElasticIn:
                    seq.Append(Scale(ctx, 0f, 1f, d, ctx.Resolve(Ease.OutElastic)));
                    break;

                case UITweenPreset.SlideIn:
                    seq.Append(Move(ctx, SlideOffset(ctx), Vector2.zero, d, ctx.Resolve(Ease.OutCubic)));
                    break;

                case UITweenPreset.SlideFadeIn:
                    seq.Append(Move(ctx, SlideOffset(ctx), Vector2.zero, d, ctx.Resolve(Ease.OutCubic)));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.6f, Ease.OutQuad));
                    break;

                case UITweenPreset.BackIn:
                    seq.Append(Move(ctx, SlideOffset(ctx) * 0.5f, Vector2.zero, d, ctx.Resolve(Ease.OutBack)));
                    seq.Join(Scale(ctx, 0.7f, 1f, d, Ease.OutBack));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.5f, Ease.OutQuad));
                    break;

                case UITweenPreset.FlipInX:
                {
                    var folded = new Vector3(90f, 0f, 0f);
                    var overshoot = new Vector3(-8f * i, 0f, 0f);
                    seq.Append(Rotate(ctx, folded, overshoot, d * 0.7f, ctx.Resolve(Ease.OutCubic)));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.4f, Ease.OutQuad));
                    seq.Append(Rotate(ctx, overshoot, Vector3.zero, d * 0.3f, Ease.OutQuad));
                    break;
                }

                case UITweenPreset.FlipInY:
                {
                    var folded = new Vector3(0f, 90f, 0f);
                    var overshoot = new Vector3(0f, -8f * i, 0f);
                    seq.Append(Rotate(ctx, folded, overshoot, d * 0.7f, ctx.Resolve(Ease.OutCubic)));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.4f, Ease.OutQuad));
                    seq.Append(Rotate(ctx, overshoot, Vector3.zero, d * 0.3f, Ease.OutQuad));
                    break;
                }

                case UITweenPreset.RollIn:
                    seq.Append(Move(ctx, SlideOffset(ctx), Vector2.zero, d, ctx.Resolve(Ease.OutCubic)));
                    seq.Join(RotateZ(ctx, 120f * i * RollDirection(ctx), 0f, d, Ease.OutCubic));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.5f, Ease.OutQuad));
                    break;

                case UITweenPreset.SpinIn:
                    seq.Append(Scale(ctx, 0f, 1f, d, ctx.Resolve(Ease.OutCubic)));
                    seq.Join(RotateZ(ctx, 360f * i, 0f, d, Ease.OutCubic));
                    break;

                case UITweenPreset.UnfoldIn:
                    seq.Append(Scale(ctx, new Vector2(1f, 0f), Vector2.one, d, ctx.Resolve(Ease.OutBack)));
                    break;

                case UITweenPreset.DropIn:
                {
                    var squash = new Vector2(1f + 0.2f * i, 1f - 0.2f * i);
                    seq.Append(Move(ctx, new Vector2(0f, RefHeight(ctx) * 1.5f * i), Vector2.zero,
                        d * 0.55f, ctx.Resolve(Ease.InQuad)));
                    seq.Append(Scale(ctx, Vector2.one, squash, d * 0.15f, Ease.OutQuad));
                    seq.Append(Scale(ctx, squash, Vector2.one, d * 0.3f, Ease.OutBack));
                    break;
                }

                case UITweenPreset.Slam:
                    seq.Append(Scale(ctx, 1f + 1.2f * i, 1f, d * 0.55f, ctx.Resolve(Ease.InCubic)));
                    seq.Join(Alpha(ctx, 0f, 1f, d * 0.3f, Ease.OutQuad));
                    seq.Append(ShakePosition(ctx, new Vector2(1f, 0.4f), 14f * i, d * 0.45f, 12));
                    break;

                // ─── 퇴장 ────────────────────────────────────────
                case UITweenPreset.FadeOut:
                    seq.Append(Alpha(ctx, 1f, 0f, d, ctx.Resolve(Ease.InQuad)));
                    break;

                case UITweenPreset.ScaleOut:
                    seq.Append(Scale(ctx, 1f, 0f, d, ctx.Resolve(Ease.InCubic)));
                    break;

                case UITweenPreset.PopOut:
                {
                    float over = 1f + 0.2f * i;
                    seq.Append(Scale(ctx, 1f, over, d * 0.3f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(Scale(ctx, over, 0f, d * 0.7f, Ease.InCubic));
                    seq.Join(Alpha(ctx, 1f, 0f, d * 0.7f, Ease.InQuad));
                    break;
                }

                case UITweenPreset.SlideOut:
                    seq.Append(Move(ctx, Vector2.zero, SlideOffset(ctx), d, ctx.Resolve(Ease.InCubic)));
                    break;

                case UITweenPreset.SlideFadeOut:
                    seq.Append(Move(ctx, Vector2.zero, SlideOffset(ctx), d, ctx.Resolve(Ease.InCubic)));
                    seq.Join(Alpha(ctx, 1f, 0f, d * 0.8f, Ease.InQuad));
                    break;

                case UITweenPreset.FlipOutX:
                    seq.Append(Rotate(ctx, Vector3.zero, new Vector3(90f, 0f, 0f), d, ctx.Resolve(Ease.InCubic)));
                    seq.Join(Alpha(ctx, 1f, 0f, d * 0.8f, Ease.InQuad));
                    break;

                case UITweenPreset.SpinOut:
                    seq.Append(Scale(ctx, 1f, 0f, d, ctx.Resolve(Ease.InCubic)));
                    seq.Join(RotateZ(ctx, 0f, 360f * i, d, Ease.InCubic));
                    break;

                case UITweenPreset.DropOut:
                    seq.Append(Move(ctx, Vector2.zero, new Vector2(0f, -RefHeight(ctx) * 1.5f * i), d,
                        ctx.Resolve(Ease.InQuad)));
                    seq.Join(RotateZ(ctx, 0f, 30f * i, d, Ease.InQuad));
                    seq.Join(Alpha(ctx, 1f, 0f, d, Ease.InQuad));
                    break;

                // ─── 강조 ────────────────────────────────────────
                case UITweenPreset.Pulse:
                {
                    float s = 1f + 0.08f * i;
                    seq.Append(Scale(ctx, 1f, s, d * 0.5f, ctx.Resolve(Ease.InOutSine)));
                    seq.Append(Scale(ctx, s, 1f, d * 0.5f, Ease.InOutSine));
                    break;
                }

                case UITweenPreset.HeartBeat:
                {
                    float s = 1f + 0.15f * i;
                    seq.Append(Scale(ctx, 1f, s, d * 0.14f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(Scale(ctx, s, 1f, d * 0.14f, Ease.InQuad));
                    seq.Append(Scale(ctx, 1f, s, d * 0.14f, Ease.OutQuad));
                    seq.Append(Scale(ctx, s, 1f, d * 0.14f, Ease.InQuad));
                    seq.AppendInterval(d * 0.44f);
                    break;
                }

                case UITweenPreset.Bounce:
                {
                    var up = new Vector2(0f, 40f * i);
                    seq.Append(Move(ctx, Vector2.zero, up, d * 0.4f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(Move(ctx, up, Vector2.zero, d * 0.6f, Ease.OutBounce));
                    break;
                }

                case UITweenPreset.Shake:
                    seq.Append(ShakePosition(ctx, Vector2.right, 20f * i, d, 12));
                    break;

                case UITweenPreset.Wobble:
                    seq.Append(ShakeRotation(ctx, 12f * i, d, 10));
                    break;

                case UITweenPreset.Swing:
                    seq.Append(RotateZ(ctx, 0f, 15f * i, d * 0.25f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(RotateZ(ctx, 15f * i, -10f * i, d * 0.25f, Ease.InOutQuad));
                    seq.Append(RotateZ(ctx, -10f * i, 5f * i, d * 0.25f, Ease.InOutQuad));
                    seq.Append(RotateZ(ctx, 5f * i, 0f, d * 0.25f, Ease.InOutQuad));
                    break;

                case UITweenPreset.Tada:
                {
                    float small = 1f - 0.1f * i;
                    float big = 1f + 0.15f * i;
                    seq.Append(Scale(ctx, 1f, small, d * 0.2f, ctx.Resolve(Ease.OutQuad)));
                    seq.Join(RotateZ(ctx, 0f, -4f * i, d * 0.2f, Ease.OutQuad));
                    seq.Append(Scale(ctx, small, big, d * 0.2f, Ease.OutQuad));
                    seq.Join(RotateZ(ctx, -4f * i, 5f * i, d * 0.2f, Ease.InOutQuad));
                    seq.Append(Scale(ctx, big, big, d * 0.2f, Ease.Linear));
                    seq.Join(RotateZ(ctx, 5f * i, -5f * i, d * 0.2f, Ease.InOutQuad));
                    seq.Append(Scale(ctx, big, 1f, d * 0.4f, Ease.OutQuad));
                    seq.Join(RotateZ(ctx, -5f * i, 0f, d * 0.4f, Ease.OutQuad));
                    break;
                }

                case UITweenPreset.RubberBand:
                {
                    var wide = new Vector2(1f + 0.25f * i, 1f - 0.25f * i);
                    var tall = new Vector2(1f - 0.15f * i, 1f + 0.15f * i);
                    seq.Append(Scale(ctx, Vector2.one, wide, d * 0.3f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(Scale(ctx, wide, tall, d * 0.3f, Ease.InOutQuad));
                    seq.Append(Scale(ctx, tall, Vector2.one, d * 0.4f, Ease.OutBack));
                    break;
                }

                case UITweenPreset.Jello:
                    seq.Append(JelloWave(ctx, 0.2f * i, d, 6));
                    break;

                case UITweenPreset.Flash:
                    seq.Append(Alpha(ctx, 1f, 0f, d * 0.25f, Ease.Linear));
                    seq.Append(Alpha(ctx, 0f, 1f, d * 0.25f, Ease.Linear));
                    seq.Append(Alpha(ctx, 1f, 0f, d * 0.25f, Ease.Linear));
                    seq.Append(Alpha(ctx, 0f, 1f, d * 0.25f, Ease.Linear));
                    break;

                case UITweenPreset.Float:
                {
                    var up = new Vector2(0f, 10f * i);
                    seq.Append(Move(ctx, Vector2.zero, up, d * 0.5f, ctx.Resolve(Ease.InOutSine)));
                    seq.Append(Move(ctx, up, Vector2.zero, d * 0.5f, Ease.InOutSine));
                    break;
                }

                case UITweenPreset.Spin:
                    seq.Append(RotateZ(ctx, 0f, -360f, d, ctx.Resolve(Ease.Linear)));
                    break;

                case UITweenPreset.Breathe:
                {
                    float s = 1f + 0.05f * i;
                    float a = Mathf.Clamp01(1f - 0.3f * i);
                    seq.Append(Scale(ctx, 1f, s, d * 0.5f, ctx.Resolve(Ease.InOutSine)));
                    seq.Join(Alpha(ctx, 1f, a, d * 0.5f, Ease.InOutSine));
                    seq.Append(Scale(ctx, s, 1f, d * 0.5f, Ease.InOutSine));
                    seq.Join(Alpha(ctx, a, 1f, d * 0.5f, Ease.InOutSine));
                    break;
                }

                case UITweenPreset.Punch:
                {
                    float s = 1f + 0.3f * i;
                    seq.Append(Scale(ctx, 1f, s, d * 0.35f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(Scale(ctx, s, 1f, d * 0.65f, Ease.OutBack));
                    break;
                }

                case UITweenPreset.Wiggle:
                    seq.Append(ShakeRotation(ctx, 8f * i, d, 8));
                    break;

                case UITweenPreset.Nod:
                {
                    var down = new Vector3(20f * i, 0f, 0f);
                    seq.Append(Rotate(ctx, Vector3.zero, down, d * 0.35f, ctx.Resolve(Ease.OutQuad)));
                    seq.Append(Rotate(ctx, down, Vector3.zero, d * 0.65f, Ease.OutBack));
                    break;
                }
            }
        }

        // ─── 상태 적용 ───────────────────────────────────────────

        private static void SetScale(UITweenContext ctx, float mul)
        {
            ctx.Rect.localScale = ctx.BaseScale * mul;
        }

        private static void SetScale(UITweenContext ctx, Vector2 mul)
        {
            ctx.Rect.localScale = new Vector3(ctx.BaseScale.x * mul.x, ctx.BaseScale.y * mul.y, ctx.BaseScale.z);
        }

        private static void SetOffset(UITweenContext ctx, Vector2 offset)
        {
            ctx.Rect.anchoredPosition = ctx.BasePosition + offset;
        }

        private static void SetEuler(UITweenContext ctx, Vector3 offset)
        {
            ctx.Rect.localEulerAngles = ctx.BaseEuler + offset;
        }

        private static void SetEulerZ(UITweenContext ctx, float offsetZ)
        {
            SetEuler(ctx, new Vector3(0f, 0f, offsetZ));
        }

        private static void SetAlpha(UITweenContext ctx, float mul)
        {
            ctx.Group.alpha = ctx.BaseAlpha * mul;
        }

        // ─── 트윈 팩토리 (from/to 는 원본 상태에 대한 배수 또는 오프셋) ───

        private static Tween Scale(UITweenContext ctx, float from, float to, float duration, Ease ease)
        {
            return Scale(ctx, new Vector2(from, from), new Vector2(to, to), duration, ease);
        }

        private static Tween Scale(UITweenContext ctx, Vector2 from, Vector2 to, float duration, Ease ease)
        {
            RectTransform rect = ctx.Rect;
            Vector3 baseScale = ctx.BaseScale;
            var a = new Vector3(baseScale.x * from.x, baseScale.y * from.y, baseScale.z);
            var b = new Vector3(baseScale.x * to.x, baseScale.y * to.y, baseScale.z);

            return new Tween(duration, t => rect.localScale = Vector3.LerpUnclamped(a, b, t)).SetEase(ease);
        }

        private static Tween Move(UITweenContext ctx, Vector2 fromOffset, Vector2 toOffset, float duration, Ease ease)
        {
            RectTransform rect = ctx.Rect;
            Vector2 a = ctx.BasePosition + fromOffset;
            Vector2 b = ctx.BasePosition + toOffset;

            return new Tween(duration, t => rect.anchoredPosition = Vector2.LerpUnclamped(a, b, t)).SetEase(ease);
        }

        private static Tween Rotate(UITweenContext ctx, Vector3 fromOffset, Vector3 toOffset, float duration, Ease ease)
        {
            RectTransform rect = ctx.Rect;
            Vector3 a = ctx.BaseEuler + fromOffset;
            Vector3 b = ctx.BaseEuler + toOffset;

            return new Tween(duration, t => rect.localEulerAngles = Vector3.LerpUnclamped(a, b, t)).SetEase(ease);
        }

        private static Tween RotateZ(UITweenContext ctx, float fromZ, float toZ, float duration, Ease ease)
        {
            return Rotate(ctx, new Vector3(0f, 0f, fromZ), new Vector3(0f, 0f, toZ), duration, ease);
        }

        private static Tween Alpha(UITweenContext ctx, float from, float to, float duration, Ease ease)
        {
            CanvasGroup group = ctx.Group;
            float a = ctx.BaseAlpha * from;
            float b = ctx.BaseAlpha * to;

            return new Tween(duration, t => group.alpha = Mathf.LerpUnclamped(a, b, t)).SetEase(ease);
        }

        // ─── 절차적 트윈 (Ease 대신 감쇠 사인파를 직접 계산하므로 Linear 유지) ───

        private static Tween ShakePosition(UITweenContext ctx, Vector2 axis, float strength, float duration, int vibrato)
        {
            RectTransform rect = ctx.Rect;
            Vector2 basePosition = ctx.BasePosition;

            return new Tween(duration, t =>
            {
                float wave = Mathf.Sin(t * vibrato * Mathf.PI) * strength * (1f - t);
                rect.anchoredPosition = basePosition + axis * wave;
            });
        }

        private static Tween ShakeRotation(UITweenContext ctx, float strength, float duration, int vibrato)
        {
            RectTransform rect = ctx.Rect;
            Vector3 baseEuler = ctx.BaseEuler;

            return new Tween(duration, t =>
            {
                float wave = Mathf.Sin(t * vibrato * Mathf.PI) * strength * (1f - t);
                rect.localEulerAngles = baseEuler + new Vector3(0f, 0f, wave);
            });
        }

        private static Tween JelloWave(UITweenContext ctx, float strength, float duration, int vibrato)
        {
            RectTransform rect = ctx.Rect;
            Vector3 baseScale = ctx.BaseScale;

            return new Tween(duration, t =>
            {
                float wave = Mathf.Sin(t * vibrato * Mathf.PI) * strength * (1f - t);
                rect.localScale = new Vector3(baseScale.x * (1f + wave), baseScale.y * (1f - wave), baseScale.z);
            });
        }

        // ─── 계산 헬퍼 ───────────────────────────────────────────

        /// <summary>화면 밖으로 나가는 오프셋. 자기 크기를 기준으로 하므로 해상도에 무관하다.</summary>
        private static Vector2 SlideOffset(UITweenContext ctx)
        {
            Rect rect = ctx.Rect.rect;
            float width = rect.width > 1f ? rect.width : 200f;
            float height = rect.height > 1f ? rect.height : 200f;
            float i = ctx.Intensity;

            switch (ctx.Direction)
            {
                case UITweenDirection.Left:  return new Vector2(-width * i, 0f);
                case UITweenDirection.Right: return new Vector2(width * i, 0f);
                case UITweenDirection.Up:    return new Vector2(0f, height * i);
                default:                     return new Vector2(0f, -height * i);
            }
        }

        private static float RefHeight(UITweenContext ctx)
        {
            float height = ctx.Rect.rect.height;
            return height > 1f ? height : 200f;
        }

        /// <summary>구르는 방향. 왼쪽에서 들어오면 시계 방향으로 굴러야 자연스럽다.</summary>
        private static float RollDirection(UITweenContext ctx)
        {
            return ctx.Direction == UITweenDirection.Right ? -1f : 1f;
        }
    }
}
