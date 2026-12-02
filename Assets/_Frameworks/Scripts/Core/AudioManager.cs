using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;
using Playworks.Config;
using Utils;

namespace Core
{
    public enum BGMType
    {
        None = 0,

        Count,
    }

    public enum SFXType
    {
        None = 0,

        Count,
    }

    [Serializable]
    public struct BGMData
    {
        public BGMType Type;
        public AudioClip AudioClip;
    }

    [Serializable]
    public struct SFXData
    {
        public SFXType Type;
        public AudioClip AudioClip;
    }

    [PlacedInScene]
    public class AudioManager : SingletonBehaviour<AudioManager>
    {
        private const string BGM_VOLUME_PARAM = "BGMVolume";
        private const string SFX_VOLUME_PARAM = "SFXVolume";
        private const float MIN_VOLUME_DB = -80f;

        [Header("Audio Mixer")]
        [Tooltip("BGM/SFX 볼륨 일괄 제어용 AudioMixer, AudioManager가 관리하는 AudioSource 외에 외부가 직접 붙인 AudioSource도 아래 그릅으로 라우팅하면 동일하게 볼륨 / 음소거가 적용된다.")]
        [SerializeField] private AudioMixer _audioMixer;
        [SerializeField] private AudioMixerGroup _bgmAudioMixerGroup;
        [SerializeField] private AudioMixerGroup _sfxAudioMixerGroup;

        public AudioMixerGroup BGMMixerGroup => _bgmAudioMixerGroup;
        public AudioMixerGroup SFXMixerGroup => _sfxAudioMixerGroup;

        [Header("Audio Resources")]
        [SerializeField] private List<BGMData> _bgmDatas = new List<BGMData>();
        [SerializeField] private List<SFXData> _sfxDatas = new List<SFXData>();
        private Dictionary<BGMType, AudioClip> _bgmAudioClips = new Dictionary<BGMType, AudioClip>();
        private Dictionary<SFXType, AudioClip> _sfxAudioClips = new Dictionary<SFXType, AudioClip>();

        // BGM
        private AudioSource _bgmAudioSource;

        // SFX
        // 효과음의 경우 여러 효과음이 동시에, 빈번하게 다시 재생될 수 있어 큐를 활용한 풀 형태로 오디오 소스를 재활용함
        private const int INIT_SFX_POOL_SIZE = 5;
        private const float SFX_MIN_INTERVAL = 0.05f;                                                   // 같은 효과음이 해당 시간 안에 다시 불리면 무시
        private Queue<AudioSource> _sfxAudioSourcePool = new Queue<AudioSource>();
        private List<AudioSource> _activeSFXAudioSources = new List<AudioSource>();
        private List<float> _activeSFXEndTimes = new List<float>();     // _activeSFXAudioSources 와 같은 순서. 실제 시간 기준 종료 시각
        private Dictionary<SFXType, float> _lastSFXTimes = new Dictionary<SFXType, float>();
        private bool _isSFXPaused;
        private float _sfxPausedAt;

        private float _bgmVolume = 1.0f;
        private bool _isBGMMuted = false;

        private float _sfxVolume = 1.0f;
        private bool _isSFXMuted = false;

        private bool _isReady;

        // 브라우저는 첫 사용자 입력 전 오디오 재생을 막는다 — 그 전 BGM 요청은 보류했다가 첫 입력에 재생, SFX 는 버린다
        private bool _isUnlocked;
        private BGMType _pendingBGM = BGMType.None;
        private float _pendingBGMVolume = 1f;

        /// <summary>
        /// BGM 또는 SFX 가 음소거된 상태 여부 — 전체 음소거 토글 UI 기준 (하나라도 꺼져 있으면 "음소거 중"으로 보고 다음 토글은 모두 켠다)
        /// </summary>
        public bool IsMuted => _isBGMMuted || _isSFXMuted;

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[AudioManager::Awake]");
            EnsureReady();
        }

        private void Update()
        {
            ReturnFinishedSFX();
        }

        private void Start()
        {
            Log.Info("[AudioManager::Start]");

            ConfigManager configManager;
            if (Singletons.TryGet(out configManager))
            {
                var config = configManager.Get<AudioConfig>();
                if (config != null)
                {
                    _bgmVolume = config.BGMVolume;
                    _sfxVolume = config.SFXVolume;
                }
            }
            
            ApplyBGMMixerVolume();
            ApplySFXMixerVolume();

            var tracker = Singletons.Get<InputIdleTracker>();
            if (tracker.HasReceivedInput)
                _isUnlocked = true;
            else
                tracker.InputReceived += OnFirstInput;
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            InputIdleTracker tracker;
            if (Singletons.TryGet(out tracker))
                tracker.InputReceived -= OnFirstInput;

            Log.Info("[AudioManager::OnDestroy]");
        }

        #endregion

        private void EnsureReady()
        {
            if (_isReady) return;
            _isReady = true;

            foreach (var bgmData in _bgmDatas) _bgmAudioClips[bgmData.Type] = bgmData.AudioClip;
            foreach (var sfxData in _sfxDatas) _sfxAudioClips[sfxData.Type] = sfxData.AudioClip;

            _bgmAudioSource = CreateAudioSource("BGM Player", _bgmAudioMixerGroup, isLoop: true);
            
            for (int i = 0; i < INIT_SFX_POOL_SIZE; i++)
                _sfxAudioSourcePool.Enqueue(CreateAudioSource("SFX Player", _sfxAudioMixerGroup));
        }

        // 첫 입력 — 오디오 잠금이 풀린다. 보류해 둔 BGM 이 있으면 지금 재생
        private void OnFirstInput()
        {
            Singletons.Get<InputIdleTracker>().InputReceived -= OnFirstInput;
            _isUnlocked = true;

            if (_pendingBGM == BGMType.None) return;

            BGMType type = _pendingBGM;
            _pendingBGM = BGMType.None;
            PlayBGM(type, _pendingBGMVolume);
        }

        /// <summary>
        /// 런타임 AudioSource 생성 메서드
        /// AudioSource 컴포넌트가 부착된 Name의 이름의 게임오브젝트 생성
        /// AudioManager의 자식 오브젝트로 부착
        /// </summary>
        private AudioSource CreateAudioSource(string name, AudioMixerGroup mixerGroup, bool isLoop = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform);
            go.SetActive(false);

            AudioSource audioSource = go.AddComponent<AudioSource>();
            audioSource.loop = isLoop;
            audioSource.playOnAwake = false;
            audioSource.outputAudioMixerGroup = mixerGroup;

            return audioSource;
        }

        /// <summary>
        /// 변환 공식: Linear -> dB: 20 * log_(10)(Linear Value)
        /// AudioMixer의 group volume은 dB 단위, AudioSource.volume은 linear 단위이므로 변환이 필요.
        /// </summary>
        /// <param name="linear"></param>
        /// <returns></returns>
        private static float LinearTodB(float linear)
        {
            if (linear <= 0.0001f) return MIN_VOLUME_DB;
            return Mathf.Log10(linear) * 20f;
        }

        private void ApplyBGMMixerVolume()
        {
            if (_audioMixer == null) return;
            float linear = _isBGMMuted ? 0f : _bgmVolume;
            _audioMixer.SetFloat(BGM_VOLUME_PARAM, LinearTodB(linear));
        }

        private void ApplySFXMixerVolume()
        {
            if (_audioMixer == null) return;
            float linear = _isSFXMuted ? 0f : _sfxVolume;
            _audioMixer.SetFloat(SFX_VOLUME_PARAM, LinearTodB(linear));
        }

        #region Common

        /// <summary>
        /// 모든 사운드 재생 중지
        /// </summary>
        public void StopAll()
        {
            StopBGM();
            StopSFX();
        }

        /// <summary>
        /// 모든 사운드 재생 일시 정지
        /// </summary>
        public void PauseAll()
        {
            PauseBGM();
            PauseSFX();
        }

        /// <summary>
        /// 모든 사운드 재생 재개
        /// </summary>
        public void ResumeAll()
        {
            ResumeBGM();
            ResumeSFX();
        }

        /// <summary>
        /// 모든 사운드 음소거 설정/해제
        /// </summary>
        public void SetMuteAll(bool isMute)
        {
            SetMuteSFX(isMute);
            SetMuteBGM(isMute);
        }

        #endregion

        #region BGM

        /// <summary>
        /// 특정 배경음악 재생
        /// </summary>
        public void PlayBGM(BGMType type, float volume = 1.0f)
        {
            EnsureReady();
            if (!_bgmAudioClips.TryGetValue(type, out var audioClip))
            {
                Log.Error($"[AudioManager::PlayBGM] {type} clip not found.");
                return;
            }

            if (!_isUnlocked)
            {
                _pendingBGM = type;
                _pendingBGMVolume = volume;
                return;
            }

            // 현재 재생중인 동일한 배경음악을 재생하지 않도록
            if (_bgmAudioSource.isPlaying && _bgmAudioSource.clip == audioClip)
                return;

            _bgmAudioSource.gameObject.SetActive(true);
            _bgmAudioSource.clip = audioClip;
            _bgmAudioSource.volume = _bgmVolume * volume;
            _bgmAudioSource.mute = _isBGMMuted;
            _bgmAudioSource.Play();
        }

        /// <summary>
        /// 여러 배경음악 중 랜덤한 한 배경음악 재생
        /// </summary>
        public void PlayRandomBGM(params BGMType[] bgmTypes)
        {
            if (bgmTypes == null || bgmTypes.Length == 0)
                return;

            int randomIndex = Random.Range(0, bgmTypes.Length);
            PlayBGM(bgmTypes[randomIndex]);
        }

        /// <summary>
        /// 재생 중인 배경음악 중지
        /// </summary>
        public void StopBGM() => _bgmAudioSource.Stop();

        /// <summary>
        /// 재생 중인 배경음악 일시 중지
        /// </summary>
        public void PauseBGM() => _bgmAudioSource.Pause();

        /// <summary>
        /// 일시 중지된 배경음악을 다시 재생 재개
        /// </summary>
        public void ResumeBGM() => _bgmAudioSource.UnPause();

        /// <summary>
        /// 배경음악 음소거 설정/해제
        /// </summary>
        public void SetMuteBGM(bool isMute)
        {
            if (_isBGMMuted == isMute) return;

            _isBGMMuted = isMute;
            _bgmAudioSource.mute = isMute;

            // AudioManager가 직접 관리하지 않고 BGM 믹서 그룹으로 라우팅된 외부 AudioSource까지
            // 음소거되도록 믹서 볼륨도 함께 갱신 (ApplyBGMMixerVolume가 _isBGMMuted를 반영함)
            ApplyBGMMixerVolume();
        }

        #endregion

        #region SFX

        /// <summary>
        /// 특정 효과음 재생, delay 초 뒤에 효과음 재생
        /// 같은 효과음이 SFX_MIN_INTERVAL 안에 다시 불리면 무시
        /// </summary>
        public void PlaySFX(SFXType type, float volume = 1.0f, float delay = 0f)
        {
            EnsureReady();
            if (!_sfxAudioClips.TryGetValue(type, out AudioClip audioClip))
            {
                Log.Error($"[AudioManager::PlaySFX] {type} clip not found.");
                return;
            }

            if (!_isUnlocked) return;   // 첫 입력 전에는 브라우저가 소리를 내지 않는다 — 효과음은 버린다

            float now = Time.realtimeSinceStartup;
            if (_lastSFXTimes.TryGetValue(type, out float last) && now - last < SFX_MIN_INTERVAL)
                return;
            
            _lastSFXTimes[type] = now;

            AudioSource audioSource = GetPooledSFXAudioSource();
            audioSource.clip = audioClip;
            audioSource.volume = _sfxVolume * volume;
            audioSource.mute = _isSFXMuted;
            if (delay > 0f) audioSource.PlayDelayed(delay);
            else audioSource.Play();

            // 종료 시각을 기록해 두고 Update 에서 돌려보낸다 — 호출마다 코루틴·클로저 할당이 없다
            _activeSFXAudioSources.Add(audioSource);
            _activeSFXEndTimes.Add(now + audioClip.length + delay);
        }

        /// <summary>
        /// 여러 효과음 중 랜덤한 한 효과음 재생
        /// </summary>
        public void PlayRandomSFX(params SFXType[] sfxTypes)
        {
            if (sfxTypes == null || sfxTypes.Length == 0)
                return;

            int randomIndex = Random.Range(0, sfxTypes.Length);
            PlaySFX(sfxTypes[randomIndex]);
        }

        /// <summary>
        /// 풀에서 사용되지 않고 비활성화되어 있는 오디오 소스를 반환
        /// </summary>
        private AudioSource GetPooledSFXAudioSource()
        {
            // SFX AudioSource Pool에서 AudioSource를 가져와 재생 처리
            // 모든 SFX AudioSource가 재생 중이어서 풀(큐)가 비어있는 경우 SFX 재생을 위한 새로운 오디오 소스 생성
            AudioSource audioSource = _sfxAudioSourcePool.Count == 0
                ? CreateAudioSource("SFX Player", _sfxAudioMixerGroup)
                : _sfxAudioSourcePool.Dequeue();

            audioSource.gameObject.SetActive(true);
            return audioSource;
        }

        // 종료 시각이 지났고 실제로도 멈춘 소스를 풀로 되돌린다 (일시정지 중에는 세지 않는다)
        private void ReturnFinishedSFX()
        {
            if (_isSFXPaused || _activeSFXAudioSources.Count == 0) return;

            float now = Time.realtimeSinceStartup;
            for (int i = _activeSFXAudioSources.Count - 1; i >= 0; i--)
            {
                if (now < _activeSFXEndTimes[i] || _activeSFXAudioSources[i].isPlaying) continue;
                ReturnToPoolAt(i);
            }
        }

        private void ReturnToPoolAt(int index)
        {
            AudioSource audioSource = _activeSFXAudioSources[index];
            audioSource.Stop();
            audioSource.gameObject.SetActive(false);

            _activeSFXAudioSources.RemoveAt(index);
            _activeSFXEndTimes.RemoveAt(index);
            _sfxAudioSourcePool.Enqueue(audioSource);
        }

        /// <summary>
        /// 재생 중인 모든 효과음 즉시 중지 후 풀에 반환
        /// </summary>
        public void StopSFX()
        {
            for (int i = _activeSFXAudioSources.Count - 1; i >= 0; i--)
            {
                ReturnToPoolAt(i);
            }
        }

        /// <summary>
        /// 재생 중인 모든 효과음을 일시 중지. 재개할 때까지 종료 시각도 함께 멈춘다
        /// </summary>
        public void PauseSFX()
        {
            if (_isSFXPaused) return;
            _isSFXPaused = true;
            _sfxPausedAt = Time.realtimeSinceStartup;

            for (int i = 0; i < _activeSFXAudioSources.Count; i++)
            {
                if (_activeSFXAudioSources[i].isPlaying)
                    _activeSFXAudioSources[i].Pause();
            }
        }

        /// <summary>
        /// 일시 중지된 효과음을 다시 재생 재개
        /// </summary>
        public void ResumeSFX()
        {
            if (_isSFXPaused)
            {
                float pausedSeconds = Time.realtimeSinceStartup - _sfxPausedAt;
                for (int i = 0; i < _activeSFXEndTimes.Count; i++)
                {
                    _activeSFXEndTimes[i] += pausedSeconds;
                }
                _isSFXPaused = false;
            }

            for (int i = 0; i < _activeSFXAudioSources.Count; i++)
            {
                _activeSFXAudioSources[i].UnPause();
            }
        }

        /// <summary>
        /// 모든 효과음 음소거 설정/해제
        /// </summary>
        public void SetMuteSFX(bool isMute)
        {
            if (_isSFXMuted == isMute) return;

            _isSFXMuted = isMute;
            for (int i = 0; i < _activeSFXAudioSources.Count; i++)
            {
                _activeSFXAudioSources[i].mute = isMute;
            }

            // AudioManager가 직접 관리하지 않고 SFX 믹서 그룹으로 라우팅된 외부 AudioSource까지
            // 음소거되도록 믹서 볼륨도 함께 갱신 (ApplySFXMixerVolume가 _isSFXMuted를 반영함)
            ApplySFXMixerVolume();
        }

        #endregion
    }
}
