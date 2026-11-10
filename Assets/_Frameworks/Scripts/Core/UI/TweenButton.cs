using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Core.Tweening;

namespace Core.UI
{
    public class TweenButton : Button
    {
        [SerializeField] private Transform _targetTransform;
        [SerializeField] private float _pressedScale = 0.9f;
        [SerializeField] private float _tweenDuration = 0.1f;

        private Vector3 _defaultScale;
        private Tween _activeTween;
        private bool _isInitialized;

        private void Initialized()
        {
            if (_isInitialized) return;

            _isInitialized = true;
            transition = Transition.None;

            if (_targetTransform == null)
                _targetTransform = transform;

            _defaultScale = _targetTransform.localScale;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (!IsInteractable()) return;                                  // 꺼진 버튼이 눌리는 연출이 나타나지 않도록
            
            Initialized();
            PlayScaleTween(_defaultScale * _pressedScale);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            Initialized();

            PlayScaleTween(_defaultScale);
        }

        private void PlayScaleTween(Vector3 to)
        {
            KillActiveTween();

            _activeTween = _targetTransform.DOScale(to, _tweenDuration).SetUnscaledTime(true);
        }

        private void KillActiveTween()
        {
            if (_activeTween == null) return;

            if (!_activeTween.IsComplete && !_activeTween.IsKilled)
                _activeTween.Kill();

            _activeTween = null;
        }
    }
}
