using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Utils
{
    /// <summary>
    /// MonoBehaviour 없이 코루틴 실행 + WaitForSeconds 캐싱 + 지연 호출(Call*).
    /// 러너는 첫 사용 시 숨김 DontDestroyOnLoad 오브젝트로 만들어지므로, 씬 전환 후에도 콜백이 이어진다.
    /// Call* 는 코루틴을 만들지 않고 러너의 Update 한 곳에서 타이머 목록을 돈다.
    /// 콜백은 러너 Update 안에서 불리며 다른 Update 와의 순서는 정해지지 않는다.
    /// owner 를 넘기면 owner 가 파괴된 뒤에는 콜백을 생략한다 (넘기지 않으면 씬이 바뀌어도 호출된다).
    /// </summary>
    public static class CoroutineUtils
    {
        public const int INVALID_ID = 0;

        private const float CACHE_KEY_SCALE = 1000f;    // WaitForSeconds 캐시 키 단위 (1ms)

        private enum TimerKind
        {
            Scaled,
            Realtime,
            Condition,
        }

        // Bridge(Luna) 에서 struct 는 복사되므로 class 로 두고 풀로 재사용한다
        private sealed class Timer
        {
            public int Id;
            public TimerKind Kind;
            public float EndTime;
            public Func<bool> Condition;
            public Action Callback;
            public Object Owner;
            public bool HasOwner;
            public bool IsDone;

            public void Clear()
            {
                Id = INVALID_ID;
                Condition = null;
                Callback = null;
                Owner = null;
                HasOwner = false;
                IsDone = false;
            }
        }

        private sealed class CoroutineRunner : MonoBehaviour
        {
            private void Update()
            {
                Tick();
            }
        }

        private static readonly Dictionary<int, WaitForSeconds> _waitCache = new Dictionary<int, WaitForSeconds>();
        private static readonly List<Timer> _timers = new List<Timer>();
        private static readonly Stack<Timer> _timerPool = new Stack<Timer>();
        private static CoroutineRunner _runner;
        private static int _lastId = INVALID_ID;

        /// <summary>대기 중인 Call* 타이머 수 (취소됐지만 아직 목록에서 빠지지 않은 것 제외).</summary>
        public static int ActiveTimerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _timers.Count; i++)
                {
                    if (!_timers[i].IsDone)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        // 첫 사용 시 생성. 파괴됐으면(Unity null) 다시 생성
        private static CoroutineRunner Runner
        {
            get
            {
                EnsureRunner();
                return _runner;
            }
        }

#if UNITY_EDITOR
        // 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 플레이마다 초기화한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            _timers.Clear();
            _timerPool.Clear();
            _waitCache.Clear();
            _lastId = INVALID_ID;
        }
#endif

        /// <summary>Time.timeScale 영향을 받는 캐시된 WaitForSeconds. 1ms 단위로 반올림해 캐시한다.</summary>
        public static WaitForSeconds WaitForSeconds(float seconds)
        {
            int key = Mathf.RoundToInt(seconds * CACHE_KEY_SCALE);
            WaitForSeconds wait;
            if (!_waitCache.TryGetValue(key, out wait))
            {
                wait = new WaitForSeconds(key / CACHE_KEY_SCALE);
                _waitCache[key] = wait;
            }

            return wait;
        }

        public static Coroutine StartCoroutine(IEnumerator routine)
        {
            return Runner.StartCoroutine(routine);
        }

        public static void StopCoroutine(Coroutine coroutine)
        {
            if (coroutine != null && _runner != null)
                _runner.StopCoroutine(coroutine);
        }

        /// <summary>
        /// 조건 만족 시 콜백 (매 프레임 검사). 이미 만족하면 즉시 호출하고 INVALID_ID 반환
        /// </summary>
        public static int CallWaitForCondition(Func<bool> condition, Action callback, Object owner = null)
        {
            if (IsOwnerDestroyed(owner))
            {
                return INVALID_ID;
            }

            if (condition())
            {
                InvokeNow(callback);
                return INVALID_ID;
            }

            var timer = Register(TimerKind.Condition, 0f, callback, owner);
            timer.Condition = condition;
            return timer.Id;
        }

        /// <summary>
        /// 대기 후 콜백 (Time.timeScale 영향을 받아 일시정지 중에는 멈춤). 0 이하면 즉시 호출하고 INVALID_ID 반환
        /// </summary>
        public static int CallWaitForSeconds(float seconds, Action callback, Object owner = null)
        {
            return CallAfter(TimerKind.Scaled, seconds, callback, owner);
        }

        /// <summary>
        /// 실제 시간 대기 후 콜백 (게임 종료로 timeScale 0 인 엔드카드 연출 등). 0 이하면 즉시 호출하고 INVALID_ID 반환
        /// </summary>
        public static int CallWaitForSecondsRealtime(float seconds, Action callback, Object owner = null)
        {
            return CallAfter(TimerKind.Realtime, seconds, callback, owner);
        }

        /// <summary>대기 중인 Call* 를 취소한다. 이미 끝났거나 없는 id 면 false.</summary>
        public static bool Cancel(int id)
        {
            if (id == INVALID_ID)
            {
                return false;
            }

            for (int i = 0; i < _timers.Count; i++)
            {
                var timer = _timers[i];
                if (timer.Id == id && !timer.IsDone)
                {
                    timer.IsDone = true;    // 목록에서는 다음 Tick 에서 빠진다
                    return true;
                }
            }

            return false;
        }

        /// <summary>대기 중인 Call* 를 모두 취소한다.</summary>
        public static void CancelAll()
        {
            for (int i = 0; i < _timers.Count; i++)
            {
                _timers[i].IsDone = true;
            }
        }

        private static int CallAfter(TimerKind kind, float seconds, Action callback, Object owner)
        {
            if (IsOwnerDestroyed(owner))
            {
                return INVALID_ID;
            }

            if (seconds <= 0f)
            {
                InvokeNow(callback);
                return INVALID_ID;
            }

            float now = kind == TimerKind.Realtime ? Time.unscaledTime : Time.time;
            return Register(kind, now + seconds, callback, owner).Id;
        }

        private static Timer Register(TimerKind kind, float endTime, Action callback, Object owner)
        {
            EnsureRunner();

            var timer = _timerPool.Count > 0 ? _timerPool.Pop() : new Timer();
            timer.Id = NextId();
            timer.Kind = kind;
            timer.EndTime = endTime;
            timer.Callback = callback;
            timer.Owner = owner;
            timer.HasOwner = !ReferenceEquals(owner, null);
            _timers.Add(timer);
            return timer;
        }

        private static void EnsureRunner()
        {
            if (_runner != null)
            {
                return;
            }

            var go = new GameObject(nameof(CoroutineRunner)) { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<CoroutineRunner>();
        }

        private static int NextId()
        {
            _lastId = _lastId == int.MaxValue ? INVALID_ID + 1 : _lastId + 1;
            return _lastId;
        }

        // 넘겼는데 이미 파괴된 경우만 true (넘기지 않은 null 은 false)
        private static bool IsOwnerDestroyed(Object owner)
        {
            return owner == null && !ReferenceEquals(owner, null);
        }

        private static void InvokeNow(Action callback)
        {
            if (callback != null)
            {
                callback();
            }
        }

        private static void Tick()
        {
            // 콜백 중 추가된 타이머는 다음 프레임부터 검사한다
            int count = _timers.Count;
            for (int i = 0; i < count; i++)
            {
                var timer = _timers[i];
                if (timer.IsDone)
                {
                    continue;
                }

                if (timer.HasOwner && timer.Owner == null)
                {
                    timer.IsDone = true;
                    continue;
                }

                if (IsReady(timer))
                {
                    timer.IsDone = true;
                    InvokeCallback(timer.Callback);
                }
            }

            RemoveDoneTimers();
        }

        private static bool IsReady(Timer timer)
        {
            switch (timer.Kind)
            {
                case TimerKind.Scaled:
                    return Time.time >= timer.EndTime;
                case TimerKind.Realtime:
                    return Time.unscaledTime >= timer.EndTime;
                default:
                    return CheckCondition(timer);
            }
        }

        // 콜백·조건은 호출자 코드라 어떤 예외든 날 수 있다 — 한 타이머의 예외가 다른 타이머를 막지 않게 잡는다
        private static bool CheckCondition(Timer timer)
        {
            try
            {
                return timer.Condition();
            }
            catch (Exception e)
            {
                Log.Error("[CoroutineUtils::CheckCondition] 조건 예외로 타이머를 끝낸다: " + e);
                timer.IsDone = true;
                return false;
            }
        }

        private static void InvokeCallback(Action callback)
        {
            if (callback == null)
            {
                return;
            }

            try
            {
                callback();
            }
            catch (Exception e)
            {
                Log.Error("[CoroutineUtils::InvokeCallback] 콜백 예외: " + e);
            }
        }

        // 끝난 타이머를 순서를 유지하며 빼고 풀로 돌린다
        private static void RemoveDoneTimers()
        {
            int write = 0;
            for (int read = 0; read < _timers.Count; read++)
            {
                var timer = _timers[read];
                if (timer.IsDone)
                {
                    timer.Clear();
                    _timerPool.Push(timer);
                }
                else
                {
                    _timers[write++] = timer;
                }
            }

            _timers.RemoveRange(write, _timers.Count - write);
        }
    }
}
