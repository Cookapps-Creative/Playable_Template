using UnityEngine;
using UnityEngine.UI;
using Core.Tweening;

namespace Core.UI
{
    /// <summary>
    /// 검은 연기 화면 전환. Progress 0 = 투명, 1 = 화면 전체가 연기로 덮임.
    /// 트윈으로 Progress 를 0→1→0 으로 움직여 쓴다.
    ///
    /// 커스텀 셰이더를 쓰지 않는다 - Luna 빌드에서 커스텀 UI 셰이더가 그려지지 않아
    /// (에디터는 정상) fBm 노이즈를 CPU 로 굽고 Texture2D 알파만 매 프레임 갱신한다.
    /// 화면에는 기본 UI 셰이더를 쓰는 평범한 Image 하나만 있다.
    /// 노이즈는 Awake 에서 한 번만 계산하고, 매 프레임은 임계값 비교 + 알파 쓰기만 한다.
    ///
    /// 게임 정지(timeScale 0) 중에도 연기가 흐르도록 시간을 직접 넣어준다.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class UISmokeTransition : MonoBehaviour
    {
        private const int OCTAVES = 4;

        [Header("해상도")]
        [Tooltip("마스크 텍스처 가로. 풀스크린으로 늘어나므로 작아도 된다 (클수록 CPU·업로드 비용 증가)")]
        [SerializeField] private int _texWidth = 64;
        [Tooltip("마스크 텍스처 세로")]
        [SerializeField] private int _texHeight = 128;

        [Header("모양")]
        [Tooltip("연기 색 (알파는 전체 농도)")]
        [SerializeField] private Color _color = new Color(0.02f, 0.02f, 0.04f, 1f);
        [Tooltip("연기 덩어리 크기. 작을수록 큰 덩어리, 클수록 잘게 부서진 연기")]
        [SerializeField] private float _noiseScale = 3f;
        [Tooltip("가장자리 부드러움 (0.02 = 날카로운 경계, 0.3 = 안개처럼 흐림)")]
        [SerializeField] private float _softness = 0.12f;
        [Tooltip("연기가 흘러가는 속도")]
        [SerializeField] private float _scrollSpeed = 0.25f;
        [Tooltip("연기가 흐르는 총 시간(초). 이만큼의 노이즈를 미리 구워둔다. 연출보다 넉넉하게")]
        [SerializeField] private float _scrollSeconds = 4f;

        [Header("차오르는 방향")]
        [Tooltip("연기가 시작되는 가장자리. (0,-1)=아래에서, (-1,0)=왼쪽에서, (0,0)=사방에서 동시에")]
        [SerializeField] private Vector2 _origin = new Vector2(0f, -1f);
        [Tooltip("방향성 세기. 0 이면 방향 없이 노이즈만으로 차오르고, 클수록 한쪽에서 밀려오는 느낌이 강해진다")]
        [SerializeField] private float _directionBias = 0.7f;
        [Tooltip("노이즈가 경계를 얼마나 울퉁불퉁하게 만들지")]
        [SerializeField] private float _noiseAmount = 1f;

        [Tooltip("게임 정지(timeScale 0) 중에도 연기가 흐르게 할지 - 엔드카드는 켜 둘 것")]
        [SerializeField] private bool _useUnscaledTime = true;

        private Image _image;
        private Texture2D _tex;
        private Color32[] _pixels;
        private float[] _noise;     // _texWidth × _noiseRows, Awake 에서 한 번만 굽는다
        private int _noiseRows;
        private int _scrollRows;
        private float _progress;
        private float _time;
        private bool _ready;
        private bool _dirty;

        /// <summary>0 = 투명, 1 = 전부 덮임</summary>
        public float Progress
        {
            get { return _progress; }
            set
            {
                _progress = Mathf.Clamp01(value);
                EnsureBuilt();
                _dirty = true;
            }
        }

        private void Awake()
        {
            EnsureBuilt();
            Progress = 0f;
            Redraw();   // 새 Texture2D 는 내용이 미정의라 첫 프레임 전에 반드시 한 번 채운다
            _dirty = false;
        }

        // 트윈이 프레임당 여러 번 Progress 를 건드려도 그리기는 프레임당 한 번만 한다
        private void Update()
        {
            if (_progress > 0.0005f)
            {
                _time += _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            else if (!_dirty)
            {
                return;
            }

            Redraw();
            _dirty = false;
        }

        /// <summary>Progress 를 duration 동안 to 까지 움직이는 트윈. TweenSequence 에 Append/Join 해서 쓴다.</summary>
        public Tween DOProgress(float to, float duration)
        {
            float from = _progress;
            return TweenManager.Run(new Tween(duration, t => Progress = Mathf.LerpUnclamped(from, to, t)));
        }

        private void EnsureBuilt()
        {
            if (_ready) return;
            _ready = true;

            _texWidth = Mathf.Max(_texWidth, 8);
            _texHeight = Mathf.Max(_texHeight, 8);

            _image = GetComponent<Image>();
            _image.raycastTarget = false;
            // Image.enabled 는 절대 끄지 않는다. Luna 는 한 번도 안 그려진 Graphic 을 껐다 켜면
            // 캔버스 렌더러 목록엔 되돌아가지만 메시 인스턴스를 구성하지 않아 영영 드로우콜이 생기지 않는다.
            // Progress 0 이면 알파가 0 이라 켜 둬도 보이지 않는다.
            _image.enabled = true;
            _image.color = Color.white;
            _image.type = Image.Type.Simple;

            _tex = new Texture2D(_texWidth, _texHeight, TextureFormat.RGBA32, false);
            _tex.wrapMode = TextureWrapMode.Clamp;
            _tex.filterMode = FilterMode.Bilinear;
            _pixels = new Color32[_texWidth * _texHeight];

            _image.sprite = Sprite.Create(_tex, new Rect(0f, 0f, _texWidth, _texHeight),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

            BakeNoise();
        }

        // 스크롤에 쓸 만큼 세로로 더 긴 노이즈를 한 번만 굽는다 (매 프레임은 여기서 읽기만 한다)
        private void BakeNoise()
        {
            _scrollRows = Mathf.Max(0, Mathf.CeilToInt(_scrollSpeed * _scrollSeconds * _texHeight));
            _noiseRows = _texHeight + _scrollRows;
            _noise = new float[_texWidth * _noiseRows];

            float aspect = (float)Screen.width / Mathf.Max(Screen.height, 1);

            for (int j = 0; j < _noiseRows; j++)
            {
                float uvY = (j + 0.5f) / _texHeight;
                int row = j * _texWidth;
                for (int i = 0; i < _texWidth; i++)
                {
                    float uvX = (i + 0.5f) / _texWidth;
                    _noise[row + i] = Fbm(uvX * aspect * _noiseScale, uvY * _noiseScale);
                }
            }
        }

        private void Redraw()
        {
            float range = _noiseAmount + _directionBias;
            float threshold = Mathf.Lerp(-_softness, range + _softness, _progress);
            float hi = threshold + _softness;
            float lo = threshold - _softness;

            // 시간에 따라 노이즈를 아래에서 위로 흘려 뭉게뭉게 움직이는 느낌을 준다
            int offset = Mathf.Clamp(Mathf.RoundToInt(_time * _scrollSpeed * _texHeight), 0, _scrollRows);
            int shadeOffset = Mathf.Clamp(offset + (_scrollRows >> 1), 0, _scrollRows);

            float baseR = _color.r;
            float baseG = _color.g;
            float baseB = _color.b;
            float baseA = _color.a;

            for (int j = 0; j < _texHeight; j++)
            {
                float uvY = (j + 0.5f) / _texHeight;
                float dY = (uvY - 0.5f) * _origin.y;
                int dst = j * _texWidth;
                int src = (j + offset) * _texWidth;
                int src2 = (j + shadeOffset) * _texWidth;

                for (int i = 0; i < _texWidth; i++)
                {
                    float uvX = (i + 0.5f) / _texWidth;
                    float d = 0.5f - ((uvX - 0.5f) * _origin.x + dY);

                    float n = _noise[src + i];
                    float field = n * _noiseAmount + d * _directionBias;
                    float cover = SmoothStepDown(hi, lo, field);

                    // 연기 덩어리 안쪽은 조금 밝게, 골은 어둡게 - 입체감
                    float shade = 0.75f + 0.5f * _noise[src2 + i];

                    _pixels[dst + i] = new Color32(
                        ToByte(baseR * shade),
                        ToByte(baseG * shade),
                        ToByte(baseB * shade),
                        ToByte(baseA * cover));
                }
            }

            _tex.SetPixels32(_pixels);
            _tex.Apply(false);
        }

        // 셰이더의 smoothstep(hi, lo, x) 과 동일 (hi > lo 인 역방향 램프)
        private static float SmoothStepDown(float hi, float lo, float x)
        {
            float span = lo - hi;
            if (span > -1e-6f && span < 1e-6f) return x <= lo ? 1f : 0f;
            float t = Mathf.Clamp01((x - hi) / span);
            return t * t * (3f - 2f * t);
        }

        private static byte ToByte(float v)
        {
            int b = Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
            return (byte)b;
        }

        private static float Hash(float x, float y)
        {
            float v = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static float ValueNoise(float x, float y)
        {
            float ix = Mathf.Floor(x);
            float iy = Mathf.Floor(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float a = Hash(ix, iy);
            float b = Hash(ix + 1f, iy);
            float c = Hash(ix, iy + 1f);
            float d = Hash(ix + 1f, iy + 1f);

            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Fbm(float x, float y)
        {
            float v = 0f;
            float amp = 0.5f;
            for (int k = 0; k < OCTAVES; k++)
            {
                v += amp * ValueNoise(x, y);
                x = x * 2.03f + 17.3f;
                y = y * 2.03f + 9.1f;
                amp *= 0.5f;
            }
            return v;
        }

        private void OnDestroy()
        {
            if (_image != null && _image.sprite != null)
                Destroy(_image.sprite);
            if (_tex != null)
                Destroy(_tex);
        }
    }
}
