using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Core.Tweening;

namespace Utils
{
    /// <summary>
    /// 플레이 모드 밖에서 트윈을 구동해 씬뷰/게임뷰에 미리보기를 보여준다.
    /// <para>
    /// TweenManager 는 Update 기반이라 에디터에서는 아무것도 굴러가지 않는다.
    /// 그래서 에디터 훅을 가로채, 미리보기 중 생성되는 트윈(시퀀서의 콜백이 만드는 것 포함)을
    /// 전부 이 드라이버가 모아서 Tick 한다.
    /// </para>
    /// </summary>
    public static class TweenPreviewDriver
    {
        /// <summary>반복 프리셋은 스스로 끝나지 않으므로 상한을 둔다.</summary>
        private const float MaxPreviewSeconds = 8f;

        private static readonly List<ITweenable> Items = new List<ITweenable>();
        private static readonly List<ITweenable> Buffer = new List<ITweenable>();

        private static UnityEngine.Object _owner;
        private static Action _onStop;
        private static double _lastTime;
        private static float _elapsed;
        private static bool _receivedAny;

        public static bool IsPreviewing(UnityEngine.Object owner)
        {
            return _owner != null && _owner == owner;
        }

        /// <summary>
        /// 미리보기를 시작한다. 이 호출 뒤에 재생을 시작해야 트윈이 수집된다.
        /// onStop 에서 원본 상태 복원을 처리할 것.
        /// </summary>
        public static void Begin(UnityEngine.Object owner, Action onStop)
        {
            Stop();

            _owner = owner;
            _onStop = onStop;
            _lastTime = EditorApplication.timeSinceStartup;
            _elapsed = 0f;
            _receivedAny = false;

            TweenManager.EditorRunHook = OnRun;
            TweenManager.EditorDetachHook = OnDetach;
            EditorApplication.update += Tick;
        }

        public static void Stop()
        {
            if (_owner == null && _onStop == null && Items.Count == 0) return;

            EditorApplication.update -= Tick;
            TweenManager.EditorRunHook = null;
            TweenManager.EditorDetachHook = null;

            for (int i = 0; i < Items.Count; i++)
                Items[i].Kill();
            Items.Clear();

            Action onStop = _onStop;
            _onStop = null;
            _owner = null;

            onStop?.Invoke();
            RepaintAll();
        }

        private static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || _owner == null)
            {
                Stop();
                return;
            }

            double now = EditorApplication.timeSinceStartup;
            var deltaTime = (float)(now - _lastTime);
            _lastTime = now;
            _elapsed += deltaTime;

            // Tick 도중 콜백이 새 트윈을 등록할 수 있으므로 복사본을 순회한다.
            Buffer.Clear();
            Buffer.AddRange(Items);
            for (int i = 0; i < Buffer.Count; i++)
            {
                ITweenable item = Buffer[i];
                if (item.IsComplete || item.IsKilled) continue;

                item.Tick(deltaTime);
            }

            Items.RemoveAll(item => item.IsComplete || item.IsKilled);
            RepaintAll();

            if (_elapsed > MaxPreviewSeconds || (_receivedAny && Items.Count == 0))
                Stop();
        }

        private static void OnRun(ITweenable item)
        {
            _receivedAny = true;
            Items.Add(item);
        }

        private static void OnDetach(ITweenable item)
        {
            Items.Remove(item);
        }

        private static void RepaintAll()
        {
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }
}
