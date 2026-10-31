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

        #region LifeCycle

        #endregion


        public void OnClickSoundToggleButton()
        {
            var audioManager = Singletons.Get<AudioManager>();

            bool isMuted = audioManager.IsMuted;
            audioManager.SetMuteAll(!isMuted);

            _soundOnGO.SetActive(isMuted);
            _soundOffGO.SetActive(!isMuted);
        }
    }
}
