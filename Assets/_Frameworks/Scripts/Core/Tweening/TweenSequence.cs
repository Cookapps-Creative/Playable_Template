using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Tweening
{
    /// <summary>
    /// 여러 Tween을 순차 또는 동시에 재생하는 시퀀스.
    /// <para>Append: 이전 트윈 완료 후 다음 트윈 재생.</para>
    /// <para>Join:   마지막 Append와 동일한 시작점에서 동시에 재생.</para>
    /// </summary>
    public class TweenSequence : ITweenable
    {
        private struct Entry
        {
            public float startTime;
            public float duration;
            public Tween tween;         // null이면 callback
            public Action callback;
            public bool callbackTriggered;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private float _cursor;              // 다음 Append 시작 시간
        private float _lastAppendStart;    // 가장 최근 Append의 시작 시간 (Join 기준점)
        private float _totalDuration;

        private float _elapsed;
        private Action _onComplete;
        private bool _loop;
        private bool _isKilled;
        private bool _useUnscaledTime;

        public bool IsComplete { get; private set; }
        public bool IsKilled => _isKilled;
        public bool UseUnscaledTime => _useUnscaledTime;

        // ─── 빌더 API ────────────────────────────────────────────

        /// <summary>이전 트윈 완료 후 다음 트윈 재생.</summary>
        public TweenSequence Append(Tween tween)
        {
            // 확장 메서드는 생성 즉시 매니저에 등록되므로 소유권을 시퀀스로 가져온다.
            TweenManager.Detach(tween);

            _lastAppendStart = _cursor;
            _entries.Add(new Entry
            {
                startTime = _cursor,
                duration = tween.Duration,
                tween = tween,
            });
            _cursor += tween.Duration;
            _totalDuration = Mathf.Max(_totalDuration, _cursor);
            return this;
        }

        /// <summary>마지막 Append와 동일한 시작점에서 동시에 재생.</summary>
        public TweenSequence Join(Tween tween)
        {
            TweenManager.Detach(tween);

            float end = _lastAppendStart + tween.Duration;
            _entries.Add(new Entry
            {
                startTime = _lastAppendStart,
                duration = tween.Duration,
                tween = tween,
            });
            // Join으로 전체 길이가 늘어날 수 있음
            if (end > _cursor) _cursor = end;
            _totalDuration = Mathf.Max(_totalDuration, end);
            return this;
        }

        /// <summary>현재 커서 위치에 딜레이를 추가.</summary>
        public TweenSequence AppendInterval(float duration)
        {
            _lastAppendStart = _cursor;
            _cursor += duration;
            _totalDuration = Mathf.Max(_totalDuration, _cursor);
            return this;
        }

        /// <summary>현재 커서 위치에서 콜백을 실행.</summary>
        public TweenSequence AppendCallback(Action callback)
        {
            _entries.Add(new Entry
            {
                startTime = _cursor,
                duration = 0f,
                callback = callback,
            });
            return this;
        }

        public TweenSequence OnComplete(Action callback)
        {
            _onComplete += callback;
            return this;
        }

        public TweenSequence SetLoop(bool loop)
        {
            _loop = loop;
            return this;
        }

        public TweenSequence SetUnscaledTime(bool useUnscaledTime)
        {
            _useUnscaledTime = useUnscaledTime;
            return this;
        }

        /// <summary>시퀀스를 TweenManager에 등록하고 재생.</summary>
        public TweenSequence Play()
        {
            return TweenManager.Run(this);
        }

        // ─── ITweenable ──────────────────────────────────────────

        public void Kill()
        {
            _isKilled = true;
        }

        public void Tick(float deltaTime)
        {
            if (_isKilled || IsComplete) return;

            _elapsed += deltaTime;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];

                // 콜백 처리
                if (entry.tween == null)
                {
                    if (!entry.callbackTriggered && _elapsed >= entry.startTime)
                    {
                        entry.callback?.Invoke();
                        entry.callbackTriggered = true;
                        _entries[i] = entry;
                    }
                    continue;
                }

                // 트윈: 활성 구간이면 정규화된 시간으로 구동
                if (_elapsed >= entry.startTime)
                {
                    float localT = entry.duration > 0f
                        ? (_elapsed - entry.startTime) / entry.duration
                        : 1f;
                    entry.tween.ApplyNormalized(localT < 1f ? localT : 1f);
                }
            }

            if (_elapsed >= _totalDuration)
            {
                if (_loop)
                {
                    _elapsed -= _totalDuration;
                    ResetCallbacks();
                }
                else
                {
                    IsComplete = true;
                    _onComplete?.Invoke();
                }
            }
        }

        private void ResetCallbacks()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                e.callbackTriggered = false;
                _entries[i] = e;
            }
        }
    }
}
