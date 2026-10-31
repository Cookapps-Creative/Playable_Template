using System;
using UnityEngine;
using Core.Reactive;
using Core.Tweening;

namespace Core.UI
{
    public class BaseUIData
    {
        public Action OnShow;           // UI가 열릴 때 일어날 이벤트
        public Action OnClose;          // UI가 닫힐 때 일어날 이벤트
    }

    [RequireComponent(typeof(RectTransform))]
    public class BaseUI : MonoBehaviour
    {
        public Animation UIOpenAnim;
        public Animation UICloseAnim;

        private Action _onShow;
        private Action _onClose;

        /// <summary>
        /// UI 가 열려 있는 동안 유효한 ReactiveValue/ReactiveList 구독을 묶어두는 컨테이너.
        /// CloseUI 시점에 Clear 되어 다음 ShowUI 에서 재사용 가능하며, UI 파괴 시 완전 Dispose.
        /// 사용 예: `player.Hp.Subscribe(...).AddTo(Disposables);`
        /// GameObject 수명 전체에 묶고 싶으면 `AddTo(this)` 를 쓸 것.
        /// </summary>
        protected readonly CompositeDisposable Disposables = new CompositeDisposable();

        public virtual void Init(Transform anchor)
        {
            _onShow = null;
            _onClose = null;

            transform.SetParent(anchor, false);

            // 부모 영역 전체를 채우도록 stretch — 해상도·화면비가 바뀌어도 부모(SafeArea)를 따라간다
            var rectTransform = (RectTransform)transform;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
        }

        public virtual void SetInfo(BaseUIData uiData)
        {
            _onShow = uiData != null ? uiData.OnShow : null;
            _onClose = uiData != null ? uiData.OnClose : null;
        }

        public virtual void ShowUI()
        {
            if (UIOpenAnim != null)
                UIOpenAnim.Play();

            // Trigger 가 OnUIShow 인 UITweenMotion / UITweenSequencer 재생
            UITweenPlayback.PlayOnUIShow(gameObject);

            _onShow?.Invoke();
            _onShow = null;
        }

        public virtual void CloseUI(bool isCloseAll = false)
        {
            if (!isCloseAll)
                _onClose?.Invoke();
            _onClose = null;

            Disposables.Clear();
        }

        public virtual void OnClickCloseButton()
        {
            CloseUI();
        }

        protected virtual void OnDestroy()
        {
            Disposables.Dispose();
        }
    }
}
