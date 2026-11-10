using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI;
using Core;
using Core.Tweening;
using Core.UI;
using Playworks;
using Utils;

namespace InGame
{
    public class EndCardUIData : BaseUIData
    {
        public bool IsCleared;
        public Action OnRetry;          // null 이면 재도전 버튼을 숨긴다. 무엇을 다시 시작할지는 열어 준 쪽(InGameManager)이 정한다
    }

    /// <summary>
    /// 게임이 끝나고 성공 / 실패 여부에 따라 보여줄 EndCard UI
    /// </summary>
    public class EndCardUI : InGameUI
    {
        [Header("EndCardUI Settings")]
        [SerializeField] private GameObject _clearRootGO;
        [SerializeField] private GameObject _failRootGO;
        [SerializeField] private GameObject _retryButtonGO;      // 실패 화면의 재도전 버튼. OnRetry 가 없으면 숨긴다

        [Header("Dashboard (EndCardConfig)")]
        [SerializeField] private Image _logoImg;                 // EndCardConfig.AppIcon 을 받는다
        [SerializeField] private Image[] _ctaButtonImgs;         // EndCardConfig.CtaColor 를 받는다

        [Tooltip("DimmedBg / BIIcon 등 분기와 무관한 공통 인트로. Trigger 는 Manual 이어야 한다.")]
        [SerializeField] private UITweenSequencer _introSequencer;

        private EndCardUIData _endCardUIData;
        private bool _isRetryRequested;
        private Sprite _appIconSprite;      // 대시보드 텍스처로 만든 스프라이트 (인스턴스당 1회)

        public override void SetInfo(BaseUIData uiData)
        {
            base.SetInfo(uiData);

            _endCardUIData = uiData as EndCardUIData;
            if (_endCardUIData == null)
            {
                Log.Error("[EndCardUI::SetInfo] EndCardUIData is null.");
                return;
            }

            // 분기 루트는 인트로가 끝난 뒤에 켠다. 여기서 미리 켜면 연출 전 모습이 그대로 노출된다.
            _clearRootGO.SetActive(false);
            _failRootGO.SetActive(false);

            _isRetryRequested = false;
            if (_retryButtonGO != null)
                _retryButtonGO.SetActive(_endCardUIData.OnRetry != null);

            ApplyDashboardConfig();
        }

        // 대시보드 값(색·아이콘)이 있으면 반영한다. 없으면 프리팹 값 유지
        private void ApplyDashboardConfig()
        {
            ConfigManager configManager;
            if (!Singletons.TryGet(out configManager)) return;

            var config = configManager.Get<EndCardConfig>();
            if (config == null) return;

            if (_ctaButtonImgs != null)
            {
                for (int i = 0; i < _ctaButtonImgs.Length; i++)
                {
                    if (_ctaButtonImgs[i] != null) _ctaButtonImgs[i].color = config.CtaColor;
                }
            }

            if (_logoImg != null && config.AppIcon != null)
            {
                if (_appIconSprite == null || _appIconSprite.texture != config.AppIcon)
                {
                    _appIconSprite = Sprite.Create(config.AppIcon,
                        new Rect(0f, 0f, config.AppIcon.width, config.AppIcon.height), new Vector2(0.5f, 0.5f));
                }
                _logoImg.sprite = _appIconSprite;
            }
        }

        /// <summary>재도전 버튼. 한 번만 받고 열어 준 쪽의 콜백을 부른다 (씬 재로드 중 중복 탭 방지).</summary>
        public void OnClickRetryButton()
        {
            if (_isRetryRequested || _endCardUIData == null || _endCardUIData.OnRetry == null) return;
            _isRetryRequested = true;

            _endCardUIData.OnRetry();
        }

        public override void ShowUI()
        {
            base.ShowUI();

            Log.Info($"[EndCardUI::ShowUI] IsCleared: {_endCardUIData.IsCleared}");

            _introSequencer.Play().OnComplete(ShowBranchRoot);
        }

        /// <summary>
        /// 결과에 맞는 루트만 켠다. 루트의 UITweenSequencer(Trigger = OnEnable)가
        /// 활성화와 동시에 시작 상태를 적용하며 재생하므로 깜빡임 없이 이어진다.
        /// </summary>
        private void ShowBranchRoot()
        {
            _clearRootGO.SetActive(_endCardUIData.IsCleared);
            _failRootGO.SetActive(!_endCardUIData.IsCleared);
        }
    }
}
