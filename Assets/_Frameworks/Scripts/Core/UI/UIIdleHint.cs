using UnityEngine;

namespace Core.UI
{
    /// <summary>
    /// 일정 시간 입력이 없으면 힌트 오브젝트(손가락 등)를 보이고, 입력이 오면 숨긴다.
    /// 시간은 인스펙터 값이 기본이고, 대시보드 값으로 바꾸려면 여는 쪽(InGameHUD 등)이 <see cref="SetIdleSeconds"/> 로 넘긴다.
    /// </summary>
    public class UIIdleHint : MonoBehaviour
    {
        [SerializeField] private GameObject _hintGO;         // 보일 오브젝트. 프리팹에서는 꺼 둔다
        [SerializeField] private float _idleSeconds = 3f;   // 0 이면 끔

        private bool _isShown;

        #region LifeCycle

        private void OnEnable()
        {
            Hide();
        }

        private void OnDisable()
        {
            Hide();
        }

        private void Update()
        {
            if (_idleSeconds <= 0f || _hintGO == null) return;

            bool isIdle = Singletons.Get<InputIdleTracker>().IdleSeconds >= _idleSeconds;
            if (isIdle == _isShown) return;

            _isShown = isIdle;
            _hintGO.SetActive(isIdle);
        }

        #endregion

        public void SetIdleSeconds(float seconds)
        {
            _idleSeconds = seconds;
        }

        private void Hide()
        {
            _isShown = false;
            if (_hintGO != null) _hintGO.SetActive(false);
        }
    }
}
