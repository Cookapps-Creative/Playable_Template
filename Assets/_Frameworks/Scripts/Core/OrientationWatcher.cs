using System;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// 화면 크기·safeArea 변화를 한 곳에서 감시한다. 세로/가로 전환은 Luna 가 이벤트로 알려주지 않아 폴링이 필요한데,
    /// 폴링은 여기 한 곳만 하고 SafeArea·OrientationLayoutSwitcher·카메라 연출은 <see cref="Changed"/> 를 구독한다.
    /// </summary>
    public sealed class OrientationWatcher : SingletonBehaviour<OrientationWatcher>
    {
        private Vector2Int _screenSize;
        private Rect _safeArea;

        public Vector2Int ScreenSize => _screenSize;
        public Rect SafeArea => _safeArea;
        /// <summary>세로(또는 정사각) 화면인지. 비율은 float 로 계산한다 — int 나눗셈 함정 주의</summary>
        public bool IsPortrait => _screenSize.y >= _screenSize.x;

        /// <summary>화면 크기 또는 safeArea 가 바뀐 프레임에 1회</summary>
        public event Action Changed;

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();
            Capture();
        }

        private void Update()
        {
            if (!HasChanged()) return;

            Capture();
            Changed?.Invoke();
        }

        #endregion

        private bool HasChanged()
        {
            return Screen.width != _screenSize.x || Screen.height != _screenSize.y || Screen.safeArea != _safeArea;
        }

        private void Capture()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            _safeArea = Screen.safeArea;
        }
    }
}
