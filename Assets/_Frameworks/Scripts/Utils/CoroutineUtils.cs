using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Utils
{
    /// <summary>
    /// MonoBehaviour 없이 코루틴 실행 + WaitForSeconds 캐싱.
    /// 러너는 첫 사용 시 숨김 DontDestroyOnLoad 오브젝트로 만들어지므로, 씬 전환 후에도 콜백이 이어진다.
    /// 씬 오브젝트에 묶여야 하는 대기는 해당 오브젝트의 StartCoroutine 을 쓴다 (파괴 시 함께 멈추도록).
    /// </summary>
    public static class CoroutineUtils
    {
        private sealed class CoroutineRunner : MonoBehaviour { }

        private static readonly Dictionary<float, WaitForSeconds> _waitCache = new Dictionary<float, WaitForSeconds>();
        private static CoroutineRunner _runner;

        // 첫 사용 시 생성. 파괴됐으면(Unity null) 다시 생성
        private static CoroutineRunner Runner
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject(nameof(CoroutineRunner)) { hideFlags = HideFlags.HideInHierarchy };
                    Object.DontDestroyOnLoad(go);
                    _runner = go.AddComponent<CoroutineRunner>();
                }

                return _runner;
            }
        }

        /// <summary>Time.timeScale 영향을 받는 캐시된 WaitForSeconds.</summary>
        public static WaitForSeconds WaitForSeconds(float seconds)
        {
            WaitForSeconds wait;
            if (!_waitCache.TryGetValue(seconds, out wait))
            {
                wait = new WaitForSeconds(seconds);
                _waitCache[seconds] = wait;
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
        /// 조건 만족 시 콜백. 이미 만족하면 즉시 호출하고 null 반환
        /// </summary>
        public static Coroutine CallWaitForCondition(Func<bool> condition, Action callback)
        {
            if (condition())
            {
                if (callback != null) callback();
                return null;
            }

            return StartCoroutine(DoCallWaitForCondition(condition, callback));
        }

        /// <summary>
        /// 대기 후 콜백 (Time.timeScale 영향을 받아 일시정지 중에는 멈춤). 0 이하면 즉시 호출하고 null 반환
        /// </summary>
        public static Coroutine CallWaitForSeconds(float seconds, Action callback)
        {
            if (seconds <= 0f)
            {
                if (callback != null) callback();
                return null;
            }

            return StartCoroutine(DoCallWaitForSeconds(seconds, callback));
        }

        /// <summary>
        /// 실제 시간 대기 후 콜백 (게임 종료로 timeScale 0 인 엔드카드 연출 등). 0 이하면 즉시 호출하고 null 반환
        /// </summary>
        public static Coroutine CallWaitForSecondsRealtime(float seconds, Action callback)
        {
            if (seconds <= 0f)
            {
                if (callback != null) callback();
                return null;
            }

            return StartCoroutine(DoCallWaitForSecondsRealtime(seconds, callback));
        }

        private static IEnumerator DoCallWaitForCondition(Func<bool> condition, Action callback)
        {
            while (!condition())
                yield return null;

            if (callback != null) callback();
        }

        private static IEnumerator DoCallWaitForSeconds(float seconds, Action callback)
        {
            yield return WaitForSeconds(seconds);
            if (callback != null) callback();
        }

        private static IEnumerator DoCallWaitForSecondsRealtime(float seconds, Action callback)
        {
            // WaitForSecondsRealtime 은 동시 대기 시 타이머가 공유되므로 여기서는 캐시하지 않는다
            yield return new WaitForSecondsRealtime(seconds);
            if (callback != null) callback();
        }
    }
}
