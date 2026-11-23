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
    }

    /// <summary>
    /// 게임이 끝나고 성공 / 실패 여부에 따라 보여줄 EndCard UI
    /// </summary>
    public class EndCardUI : InGameUI
    {
        [Header("EndCardUI Settings")]
        [SerializeField] private GameObject _clearRootGO;
        [SerializeField] private GameObject _failRootGO;

        [Tooltip("DimmedBg / BIIcon 등 분기와 무관한 공통 인트로. Trigger 는 Manual 이어야 한다.")]
        [SerializeField] private UITweenSequencer _introSequencer;

        private EndCardUIData _endCardUIData;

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
