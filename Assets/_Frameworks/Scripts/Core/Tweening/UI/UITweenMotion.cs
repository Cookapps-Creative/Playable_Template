using UnityEngine;
using Utils;

namespace Core.Tweening
{
    /// <summary>
    /// UI 요소 하나에 프리셋 트윈을 붙인다. 코드 수정 없이 인스펙터 설정과 미리보기 버튼만으로 완결된다.
    /// <para>여러 요소의 순서·간격을 맞추려면 <see cref="UITweenSequencer"/> 를 사용한다.</para>
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    [AddComponentMenu("Playable Ads/UI Tween Motion")]
    public class UITweenMotion : MonoBehaviour
    {
        public enum TriggerMode
        {
            OnEnable,   // GameObject 가 켜질 때
            OnUIShow,   // BaseUI.ShowUI() 가 호출될 때
            Manual,     // 코드 또는 UITweenSequencer 가 재생
        }

        [SerializeField] private UITweenPreset _preset = UITweenPreset.PopIn;
        [SerializeField] private TriggerMode _trigger = TriggerMode.OnEnable;

        [Header("Timing")]
        [Tooltip("재생 시간 (초)")]
        [SerializeField] private float _duration = 0.35f;
        [Tooltip("재생 전 대기 시간 (초). 반복 재생 시에는 매 반복 사이의 쉬는 시간이 된다.")]
        [SerializeField] private float _delay;
        [Tooltip("무한 반복 여부. Pulse/Float 같은 강조 프리셋에 사용.")]
        [SerializeField] private bool _loop;
        [Tooltip("Time.timeScale 의 영향을 받지 않음. UI 는 보통 켜 두는 편이 안전하다.")]
        [SerializeField] private bool _unscaledTime = true;

        [Header("Shape")]
        [Tooltip("연출 강도. 이동 거리·오버슈트·흔들림 세기를 한꺼번에 조절한다.")]
        [Range(0.1f, 3f)]
        [SerializeField] private float _intensity = 1f;
        [Tooltip("등장은 '이 방향에서 들어옴', 퇴장은 '이 방향으로 나감'.")]
        [SerializeField] private UITweenDirection _direction = UITweenDirection.Down;
        [Tooltip("프리셋 고유의 감속 곡선 대신 직접 지정한다.")]
        [SerializeField] private bool _customEase;
        [SerializeField] private Ease _ease = Ease.OutQuad;

        private RectTransform _rect;
        private CanvasGroup _group;
        private TweenSequence _current;
        private bool _captured;

        private Vector2 _basePosition;
        private Vector3 _baseScale;
        private Vector3 _baseEuler;
        private float _baseAlpha;

        public TriggerMode Trigger => _trigger;
        public UITweenPreset Preset => _preset;
        public bool IsLoop => _loop;

        /// <summary>
        /// 시퀀서가 다음 스텝의 시작 시각을 계산할 때 쓰는 길이.
        /// 반복 재생 프리셋은 끝나지 않으므로 대기 시간만 차지하는 것으로 본다.
        /// </summary>
        public float SequenceDuration => _loop ? _delay : _delay + _duration;

        private void Awake()
        {
            EnsureCaptured();
        }

        private void OnEnable()
        {
            if (_trigger != TriggerMode.OnEnable) return;

            Play();
        }

        private void OnDisable()
        {
            Stop();
            RestoreBase();
        }

        /// <summary>프리셋을 처음부터 재생한다. 진행 중이던 재생은 취소된다.</summary>
        public TweenSequence Play()
        {
            EnsureCaptured();
            if (_rect == null) return null;

            Stop();
            PrepareStartState();

            var sequence = new TweenSequence();
            if (_delay > 0f)
                sequence.AppendInterval(_delay);

            UITweenPresetBuilder.Build(sequence, CreateContext());
            sequence.SetLoop(_loop).SetUnscaledTime(_unscaledTime);

            _current = sequence;
            return sequence.Play();
        }

        /// <summary>
        /// 시퀀서 전용. 자기 차례가 오기 전까지 화면에 드러나지 않도록 시작 상태만 미리 적용한다.
        /// 이 호출이 없으면 뒤 순서의 요소가 잠깐 보였다가 다시 등장하는 깜빡임이 생긴다.
        /// </summary>
        public void PrepareForSequence()
        {
            EnsureCaptured();
            if (_rect == null) return;

            Stop();
            PrepareStartState();
        }

        /// <summary>진행 중인 재생을 중단한다. 상태는 중단된 지점에 남는다.</summary>
        public void Stop()
        {
            if (_current == null) return;

            _current.Kill();
            _current = null;
        }

        /// <summary>애니메이션 이전의 원본 상태로 되돌린다.</summary>
        public void RestoreBase()
        {
            if (!_captured || _rect == null) return;

            _rect.anchoredPosition = _basePosition;
            _rect.localScale = _baseScale;
            _rect.localEulerAngles = _baseEuler;
            if (_group != null)
                _group.alpha = _baseAlpha;
        }

        /// <summary>에디터 프리뷰용. 원본 상태를 다시 읽어들인다.</summary>
        public void RecaptureBase()
        {
            _captured = false;
            EnsureCaptured();
        }

    #if UNITY_EDITOR
        /// <summary>
        /// UITweenSequencer 에 등록될 때 호출된다. 시퀀서가 순서를 통제하므로
        /// 대상 모션이 스스로 재생되면 순서가 무너진다.
        /// </summary>
        public void ForceManualTrigger()
        {
            _trigger = TriggerMode.Manual;
        }
    #endif

        private void PrepareStartState()
        {
            RestoreBase();
            UITweenPresetBuilder.ApplyStartState(CreateContext());
        }

        private void EnsureCaptured()
        {
            if (_captured) return;

            _rect = transform as RectTransform;
            if (_rect == null)
            {
                Log.Error($"[UITweenMotion] {name} 은 RectTransform 이 아닙니다. UI 오브젝트에만 붙일 수 있습니다.");
                return;
            }

            _group = GetComponent<CanvasGroup>();

            _basePosition = _rect.anchoredPosition;
            _baseScale = _rect.localScale;
            _baseEuler = _rect.localEulerAngles;
            _baseAlpha = _group != null ? _group.alpha : 1f;
            _captured = true;
        }

        private UITweenContext CreateContext()
        {
            return new UITweenContext
            {
                Preset = _preset,
                Rect = _rect,
                Group = _group,
                BasePosition = _basePosition,
                BaseScale = _baseScale,
                BaseEuler = _baseEuler,
                BaseAlpha = _baseAlpha,
                Duration = Mathf.Max(0.01f, _duration),
                Intensity = _intensity,
                Direction = _direction,
                UseCustomEase = _customEase,
                CustomEase = _ease,
            };
        }

    #if UNITY_EDITOR
        private void OnValidate()
        {
            if (_duration < 0.01f) _duration = 0.01f;
            if (_delay < 0f) _delay = 0f;
        }
    #endif
    }
}
