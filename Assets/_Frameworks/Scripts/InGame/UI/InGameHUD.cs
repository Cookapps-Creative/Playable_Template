using UnityEngine;
using Core;
using Core.UI;

namespace InGame
{
    /// <summary>
    /// 인게임 씬에서 표시되는 HUD UI (체력, 스코어, 타이머, 보유 재화 등...)
    /// </summary>
    public class InGameHUD : InGameUI
    {
        [Header("InGameHUD Settings")]


        [Header("Sound Toggle Button")]
        [SerializeField] private GameObject _soundOnGO;
        [SerializeField] private GameObject _soundOffGO;

        [Header("Idle Hint")]
        [SerializeField] private UIIdleHint _idleHint;      // 일정 시간 입력이 없으면 손가락 힌트. 시간은 GameplayConfig.IdleHintSeconds

        public override void ShowUI()
        {
            base.ShowUI();

            // 닫혔다 다시 열리거나 다른 경로로 음소거된 경우에도 아이콘이 실제 상태를 따르게 한다
            RefreshSoundIcon(Singletons.Get<AudioManager>().IsMuted);
            ApplyIdleHintSeconds();
        }

        // 대시보드 값이 있으면 힌트 시간을 덮어쓴다 (없으면 프리팹 값 유지)
        private void ApplyIdleHintSeconds()
        {
            if (_idleHint == null) return;

            ConfigManager configManager;
            if (!Singletons.TryGet(out configManager)) return;

            var config = configManager.Get<GameplayConfig>();
            if (config != null)
                _idleHint.SetIdleSeconds(config.IdleHintSeconds);
        }

        public void OnClickSoundToggleButton()
        {
            var audioManager = Singletons.Get<AudioManager>();

            bool isMuted = !audioManager.IsMuted;
            audioManager.SetMuteAll(isMuted);
            RefreshSoundIcon(isMuted);
        }

        private void RefreshSoundIcon(bool isMuted)
        {
            _soundOnGO.SetActive(!isMuted);
            _soundOffGO.SetActive(isMuted);
        }
    }
}
