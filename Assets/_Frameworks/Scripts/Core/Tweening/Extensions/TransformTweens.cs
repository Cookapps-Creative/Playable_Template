using UnityEngine;

namespace Core.Tweening
{
    public static class TransformTweens
    {
        // ─── Position ────────────────────────────────────────────

        public static Tween DOMove(this Transform target, Vector3 to, float duration)
        {
            Vector3 from = target.position;
            return TweenManager.Run(new Tween(duration, t =>
                target.position = Vector3.LerpUnclamped(from, to, t)));
        }

        public static Tween DOLocalMove(this Transform target, Vector3 to, float duration)
        {
            Vector3 from = target.localPosition;
            return TweenManager.Run(new Tween(duration, t =>
                target.localPosition = Vector3.LerpUnclamped(from, to, t)));
        }

        public static Tween DOMoveX(this Transform target, float toX, float duration)
        {
            float fromX = target.position.x;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var p = target.position;
                p.x = Mathf.LerpUnclamped(fromX, toX, t);
                target.position = p;
            }));
        }

        public static Tween DOMoveY(this Transform target, float toY, float duration)
        {
            float fromY = target.position.y;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var p = target.position;
                p.y = Mathf.LerpUnclamped(fromY, toY, t);
                target.position = p;
            }));
        }

        public static Tween DOLocalMoveX(this Transform target, float toX, float duration)
        {
            float fromX = target.localPosition.x;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var p = target.localPosition;
                p.x = Mathf.LerpUnclamped(fromX, toX, t);
                target.localPosition = p;
            }));
        }

        public static Tween DOLocalMoveY(this Transform target, float toY, float duration)
        {
            float fromY = target.localPosition.y;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var p = target.localPosition;
                p.y = Mathf.LerpUnclamped(fromY, toY, t);
                target.localPosition = p;
            }));
        }

        // ─── Scale ───────────────────────────────────────────────

        public static Tween DOScale(this Transform target, Vector3 to, float duration)
        {
            Vector3 from = target.localScale;
            return TweenManager.Run(new Tween(duration, t =>
                target.localScale = Vector3.LerpUnclamped(from, to, t)));
        }

        public static Tween DOScale(this Transform target, float to, float duration)
        {
            return target.DOScale(new Vector3(to, to, to), duration);
        }

        // ─── Rotation ────────────────────────────────────────────

        public static Tween DORotate(this Transform target, Vector3 toEuler, float duration)
        {
            Quaternion from = target.rotation;
            Quaternion to = Quaternion.Euler(toEuler);
            return TweenManager.Run(new Tween(duration, t =>
                target.rotation = Quaternion.SlerpUnclamped(from, to, t)));
        }

        public static Tween DOLocalRotate(this Transform target, Vector3 toEuler, float duration)
        {
            Quaternion from = target.localRotation;
            Quaternion to = Quaternion.Euler(toEuler);
            return TweenManager.Run(new Tween(duration, t =>
                target.localRotation = Quaternion.SlerpUnclamped(from, to, t)));
        }

        /// <summary>Z축 회전 (2D 용).</summary>
        public static Tween DORotateZ(this Transform target, float toZ, float duration)
        {
            float fromZ = target.eulerAngles.z;
            return TweenManager.Run(new Tween(duration, t =>
            {
                var e = target.eulerAngles;
                e.z = Mathf.LerpUnclamped(fromZ, toZ, t);
                target.eulerAngles = e;
            }));
        }

        // ─── Punch / Shake ───────────────────────────────────────

        /// <summary>Scale을 순간적으로 키웠다가 원래대로 돌아오는 Punch 효과.</summary>
        public static Tween DOPunchScale(this Transform target, float punch, float duration)
        {
            Vector3 origin = target.localScale;
            Vector3 punched = origin * (1f + punch);
            return TweenManager.Run(new Tween(duration, t =>
            {
                // 0→1: origin→punched, 1→0: punched→origin (OutElastic 계열)
                float s = t < 0.5f
                    ? Mathf.LerpUnclamped(1f, 1f + punch, t * 2f)
                    : Mathf.LerpUnclamped(1f + punch, 1f, (t - 0.5f) * 2f);
                target.localScale = origin * s;
            }));
        }

        /// <summary>Position을 좌우로 흔드는 Shake 효과.</summary>
        public static Tween DOShakePosition(this Transform target, float strength, float duration, int vibrato = 10)
        {
            Vector3 origin = target.localPosition;
            return TweenManager.Run(new Tween(duration, t =>
            {
                float decay = 1f - t;
                float wave = Mathf.Sin(t * vibrato * Mathf.PI) * strength * decay;
                target.localPosition = origin + new Vector3(wave, 0f, 0f);
            }));
        }
    }
}
