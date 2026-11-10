using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 연기 조각 / 꽃잎 파편 이미터 (텍스처 0장 - 런타임 절차 생성 스프라이트, 코드 구동 쿼드).
    /// 자기 RectTransform 영역 안에서 조각이 태어나 바람 방향으로 흘러가며 커지고 사라진다.
    /// 검은 연기(Blob)와 달빛 파편(Petal) 두 가지 모양을 인스펙터에서 고른다.
    /// 스폰 영역 = 이 오브젝트의 RectTransform (선택하면 노란 사각형으로 표시).
    /// </summary>
    public class UIWispEmitter : MonoBehaviour
    {
        public enum EWispShape
        {
            Blob,   // 둥글고 가장자리가 울퉁불퉁한 연기 덩어리
            Petal,  // 길쭉한 잎사귀/파편
        }

        private const int SPRITE_SIZE = 96;
        private const float MAX_DELTA_TIME = 0.1f;   // 긴 프레임 끊김 뒤 조각이 한 번에 튀지 않게

        [Header("모양·색")]
        [SerializeField] private EWispShape _shape = EWispShape.Blob;
        [SerializeField] private Color _colorA = new Color(0.05f, 0.06f, 0.1f, 0.9f);   // 두 색 사이를 랜덤으로 섞는다
        [SerializeField] private Color _colorB = new Color(0.1f, 0.12f, 0.2f, 0.9f);
        [SerializeField, Range(0.1f, 1f)] private float _edgeSoftness = 0.7f;          // 0.1 또렷한 덩어리 ~ 1 중심부터 안개처럼

        [Header("개수")]
        [SerializeField] private int _maxCount = 24;             // 동시에 떠 있을 수 있는 최대 개수 (풀 크기)
        [SerializeField] private float _emitPerSecond = 8f;      // 초당 생성 개수. 0 이면 Burst 로만
        [SerializeField] private bool _isAutoEmit = true;        // 켜지면 자동 생성. 끄면 SetEmitting/Burst 로 제어
        [SerializeField] private float _startDelay = 0f;         // 켜진 뒤 생성 시작까지 대기(초)

        [Header("불똥 글로우 (Petal 전용)")]
        [SerializeField] private Color _coreColor = new Color(0x7a / 255f, 0x94 / 255f, 0xb4 / 255f, 1f);   // 본체 색
        [SerializeField] private Color _glowColor = new Color(0x6e / 255f, 0x9e / 255f, 0xd6 / 255f, 1f);   // 본체를 감싸는 아우터 글로우 색
        [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.7f;
        [SerializeField, Range(0.2f, 0.9f)] private float _coreRatio = 0.5f;          // 본체가 차지하는 비율. 작을수록 글로우가 넓다

        [Header("크기·수명")]
        [SerializeField] private Vector2 _sizeRange = new Vector2(40f, 260f);         // 태어날 때 크기(px) 범위
        [SerializeField] private Vector2 _endScaleRange = new Vector2(1.5f, 3f);      // 사라질 때 크기 배율 범위
        [SerializeField] private Vector2 _lifetimeRange = new Vector2(0.8f, 1.6f);    // 수명(초) 범위
        [SerializeField, Range(0.05f, 0.9f)] private float _fadeInRatio = 0.2f;       // 수명 중 페이드인에 쓰는 비율

        [Header("움직임")]
        [SerializeField] private Vector2 _velocity = new Vector2(0f, 120f);           // 기본 속도(px/s). 위로 피어오르면 (0, 120)
        [SerializeField] private Vector2 _velocityJitter = new Vector2(60f, 40f);     // 속도에 더해지는 랜덤 폭
        [SerializeField] private float _sway = 140f;                                  // 꼬불꼬불 방황 세기(px/s). 0 이면 직선
        [SerializeField] private float _swayFrequency = 1.2f;                         // 방황 방향이 바뀌는 빠르기
        [SerializeField] private Vector2 _spinRange = new Vector2(-40f, 40f);         // 회전 속도(도/s) 범위
        [SerializeField] private float _stretch = 0f;                                 // 이동 방향으로 늘어나는 정도. Petal 에 어울린다
        [SerializeField] private bool _isUseUnscaledTime = true;                      // timeScale 0 에서도 재생 (엔드카드)

        private Sprite _sprite;
        private RectTransform _area;
        private RectTransform[] _rects;
        private Image[] _images;
        private float[] _ages;
        private float[] _lifetimes;
        private float[] _baseSizes;
        private float[] _endScales;
        private Vector2[] _velocities;
        private float[] _spins;
        private float[] _swayPhases;
        private Color[] _colors;
        private bool _isEmitting;
        private float _emitAccumulator;
        private float _delayLeft;

        /// <summary>생성 중인지. SetEmitting 으로 바꾼다</summary>
        public bool IsEmitting { get { return _isEmitting; } }

        #region LifeCycle

        private void Awake()
        {
            _area = (RectTransform)transform;
        }

        private void OnEnable()
        {
            EnsurePool();
            for (int i = 0; i < _rects.Length; i++)
            {
                Kill(i);
            }
            _isEmitting = _isAutoEmit;
            _emitAccumulator = 0f;
            _delayLeft = _startDelay;
        }

        private void Update()
        {
            if (_rects == null) return;

            float dt = _isUseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            dt = Mathf.Min(dt, MAX_DELTA_TIME);

            if (_delayLeft > 0f)
                _delayLeft -= dt;
            else if (_isEmitting && _emitPerSecond > 0f)
                EmitContinuous(dt);

            for (int i = 0; i < _rects.Length; i++)
            {
                if (_ages[i] < 0f) continue;
                Step(i, dt);
            }
        }

        private void OnDestroy()
        {
            if (_sprite == null) return;
            Destroy(_sprite.texture);
            Destroy(_sprite);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            var rt = (RectTransform)transform;
            Gizmos.matrix = rt.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(rt.rect.center, rt.rect.size);
        }
#endif

        #endregion

        /// <summary>연속 생성 켜기/끄기. 이미 떠 있는 조각은 수명대로 사라진다</summary>
        public void SetEmitting(bool isEmitting)
        {
            _isEmitting = isEmitting;
        }

        /// <summary>한 번에 count 개를 터뜨린다 (풀 여유분만큼)</summary>
        public void Burst(int count)
        {
            EnsurePool();
            for (int n = 0; n < count; n++)
            {
                int slot = FindFreeSlot();
                if (slot < 0) return;
                Spawn(slot);
            }
        }

        #region Simulation

        private void EmitContinuous(float dt)
        {
            _emitAccumulator += _emitPerSecond * dt;
            while (_emitAccumulator >= 1f)
            {
                _emitAccumulator -= 1f;
                int slot = FindFreeSlot();
                if (slot < 0) return;
                Spawn(slot);
            }
        }

        private int FindFreeSlot()
        {
            for (int i = 0; i < _ages.Length; i++)
            {
                if (_ages[i] < 0f) return i;
            }
            return -1;
        }

        private void Spawn(int i)
        {
            Rect rect = _area.rect;
            _rects[i].anchoredPosition = new Vector2(Random.Range(rect.xMin, rect.xMax), Random.Range(rect.yMin, rect.yMax));
            _rects[i].localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            _ages[i] = 0f;
            _lifetimes[i] = Random.Range(_lifetimeRange.x, _lifetimeRange.y);
            _baseSizes[i] = Random.Range(_sizeRange.x, _sizeRange.y);
            _endScales[i] = Random.Range(_endScaleRange.x, _endScaleRange.y);
            _velocities[i] = _velocity + new Vector2(
                Random.Range(-_velocityJitter.x, _velocityJitter.x),
                Random.Range(-_velocityJitter.y, _velocityJitter.y));
            _spins[i] = Random.Range(_spinRange.x, _spinRange.y);
            _swayPhases[i] = Random.Range(0f, 100f);
            _colors[i] = Color.Lerp(_colorA, _colorB, Random.value);

            _images[i].enabled = true;
            Step(i, 0f);
        }

        private void Step(int i, float dt)
        {
            _ages[i] += dt;
            float u = _ages[i] / _lifetimes[i];
            if (u >= 1f)
            {
                Kill(i);
                return;
            }

            // 이동 + 꼬불꼬불 방황 (펄린 노이즈로 부드럽게 방향이 바뀌는 곡선 경로)
            float wx = Mathf.PerlinNoise(_swayPhases[i], _ages[i] * _swayFrequency) * 2f - 1f;
            float wy = Mathf.PerlinNoise(_ages[i] * _swayFrequency * 0.7f, _swayPhases[i]) * 2f - 1f;
            Vector2 wander = new Vector2(wx * _sway, wy * _sway * 0.5f);
            Vector2 move = _velocities[i] + wander;
            _rects[i].anchoredPosition += move * dt;

            // 크기: 수명 동안 커진다. 늘어남: 이동 방향으로 길쭉하게
            float size = _baseSizes[i] * Mathf.Lerp(1f, _endScales[i], u);
            _rects[i].sizeDelta = new Vector2(size * (1f + _stretch), size);

            // 길쭉한 조각은 실제 진행 방향(방황 포함)을 따라 회전해 구불구불한 궤적을 그린다
            if (_stretch > 0f || _shape == EWispShape.Petal)
                _rects[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg);
            else
                _rects[i].localRotation = _rects[i].localRotation * Quaternion.Euler(0f, 0f, _spins[i] * dt);

            // 알파: 빠르게 나타나서 천천히 사라진다
            float alpha = u < _fadeInRatio
                ? u / _fadeInRatio
                : 1f - (u - _fadeInRatio) / (1f - _fadeInRatio);
            var c = _colors[i];
            c.a *= alpha;
            _images[i].color = c;
        }

        private void Kill(int i)
        {
            _ages[i] = -1f;
            _images[i].enabled = false;
        }

        #endregion

        #region Pool

        private void EnsurePool()
        {
            if (_rects != null && _rects.Length == _maxCount) return;

            if (_rects != null)
            {
                for (int i = 0; i < _rects.Length; i++)
                {
                    if (_rects[i] != null) Destroy(_rects[i].gameObject);
                }
            }

            _rects = new RectTransform[_maxCount];
            _images = new Image[_maxCount];
            _ages = new float[_maxCount];
            _lifetimes = new float[_maxCount];
            _baseSizes = new float[_maxCount];
            _endScales = new float[_maxCount];
            _velocities = new Vector2[_maxCount];
            _spins = new float[_maxCount];
            _swayPhases = new float[_maxCount];
            _colors = new Color[_maxCount];

            if (_sprite == null)
            {
                _sprite = _shape == EWispShape.Blob
                    ? CreateBlobSprite(_edgeSoftness)
                    : CreatePetalSprite(_edgeSoftness, _coreColor, _glowColor, _glowAlpha, _coreRatio);
            }

            for (int i = 0; i < _maxCount; i++)
            {
                var go = new GameObject("Wisp", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.sprite = _sprite;
                img.raycastTarget = false;
                img.enabled = false;
                _rects[i] = (RectTransform)go.transform;
                _images[i] = img;
                _ages[i] = -1f;
            }
        }

        #endregion

        #region Sprite

        // 연기 덩어리: 가장자리는 각도별로 울퉁불퉁하고, softness 만큼 안쪽부터 흐릿하게 번진다
        private static Sprite CreateBlobSprite(float softness)
        {
            const int size = SPRITE_SIZE;
            const float half = size * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float edge = 0.8f + 0.1f * Mathf.Sin(ang * 3f + 0.7f) + 0.06f * Mathf.Sin(ang * 5f - 1.3f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, SoftFalloff(r / edge, softness));
                }
            }
            return CreateSprite(pixels, size);
        }

        // 불똥: 길쭉한 본체(coreColor) 위에 넓게 번지는 아우터 글로우(glowColor)를 한 장에 굽는다
        private static Sprite CreatePetalSprite(float softness, Color core, Color glow, float glowAlpha, float coreRatio)
        {
            const int size = SPRITE_SIZE;
            const float half = size * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    // 오른쪽으로 갈수록 가늘어지는 타원
                    float width = 0.32f * (1f - dx * 0.55f);
                    float r = Mathf.Sqrt(dx * dx + (dy * dy) / Mathf.Max(width * width, 0.0001f));

                    float coreA = SoftFalloff(r / coreRatio, softness * 0.6f);
                    float glowA = SoftFalloff(r, softness) * glowAlpha * (1f - coreA);
                    float a = coreA + glowA;
                    Color rgb = a > 0f ? (core * coreA + glow * glowA) / a : glow;
                    pixels[y * size + x] = new Color(rgb.r, rgb.g, rgb.b, a);
                }
            }
            return CreateSprite(pixels, size);
        }

        // 정규화 거리 t(0=중심, 1=가장자리)의 알파. 가우시안 퍼짐 - softness 가 클수록 중심부터 넓게 번진다
        private static float SoftFalloff(float t, float softness)
        {
            if (t >= 1f) return 0f;
            float sigma = 0.12f + 0.45f * softness;
            float gauss = Mathf.Exp(-(t * t) / (2f * sigma * sigma));
            float edge = 1f - t;
            return gauss * edge * edge * (3f - 2f * edge);
        }

        private static Sprite CreateSprite(Color[] pixels, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        #endregion
    }
}
