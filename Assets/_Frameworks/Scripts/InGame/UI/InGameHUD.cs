using UnityEngine;
using Core;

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

        public override void ShowUI()
        {
            base.ShowUI();

            // 닫혔다 다시 열리거나 다른 경로로 음소거된 경우에도 아이콘이 실제 상태를 따르게 한다
            RefreshSoundIcon(Singletons.Get<AudioManager>().IsMuted);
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
