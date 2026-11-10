using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 이미지 모양 안에서만 지나가는 빛줄기 (커스텀 셰이더·마스크 없음).
    /// 실루엣 스프라이트(비우면 사각형)를 격자 메시로 그리고, 정점마다 띠 그라데이션의 알파를 넣어
    /// 기본 UI 셰이더만으로 띠를 표현한다. Play 하면 duration 동안 띠가 흐르고, loop 면 Stop 까지 반복한다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIGlint : MaskableGraphic
    {
        public enum EShape
        {
            Diagonal,   // 왼쪽 아래 → 오른쪽 위 사선
            Conic,      // 중심을 도는 원뿔
        }

        [SerializeField] private Sprite _silhouette;                 // 흰색 실루엣. 비우면 사각형 전체
        [SerializeField] private EShape _shape = EShape.Diagonal;
        [SerializeField] private Gradient _band = new Gradient();    // 띠 색·알파 (t 0~1)
        [SerializeField] private bool _isSmooth;                     // 알파 키 사이를 부드럽게 (smoothstep)
        [SerializeField] private bool _isRepeat;                     // t 를 0~1 로 반복 (아니면 범위 밖은 끝 키)
        [SerializeField] private float _offset;
        [SerializeField] private float _scrollSpeed = 4f;            // 초당 t 이동량
        [SerializeField] private float _duration = 0.5f;
        [SerializeField] private bool _isLoop;
        [SerializeField, Range(4, 64)] private int _resolution = 32;

        private const int BAND_SAMPLES = 128;   // 띠 그라데이션 미리 계산 개수

        private float _scroll;
        private float[] _distances;   // 정점별 모양 거리 — 모양·해상도가 같으면 변하지 않는다
        private Color[] _bandTable;   // t(0~1) → 띠 색. Gradient.Evaluate 를 정점마다 부르지 않는다
        private float _elapsed;
        private bool _isPlaying;

        public override Texture mainTexture => _silhouette != null ? _silhouette.texture : s_WhiteTexture;

        #region LifeCycle

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            if (Application.isPlaying)
                enabled = false;
        }

        private void Update()
        {
            if (!_isPlaying)
                return;

            float dt = Time.deltaTime;
            _scroll += _scrollSpeed * dt;
            _elapsed += dt;
            if (_elapsed >= _duration)
                OnCycleEnd();
            SetVerticesDirty();
        }

        #endregion

        public void Play()
        {
            _scroll = 0f;
            _elapsed = 0f;
            _isPlaying = true;
            enabled = true;
            SetVerticesDirty();
        }

        public void Stop()
        {
            _isPlaying = false;
            enabled = false;
        }

        private void OnCycleEnd()
        {
            if (!_isLoop)
            {
                Stop();
                return;
            }
            _scroll = 0f;
            _elapsed = 0f;
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            _distances = null;
            _bandTable = null;
        }
#endif

        #region Mesh

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            EnsureCache();
            Rect r = GetPixelAdjustedRect();
            Vector4 uv = _silhouette != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(_silhouette) : new Vector4(0f, 0f, 1f, 1f);
            int n = _resolution;
            for (int y = 0; y <= n; y++)
            {
                for (int x = 0; x <= n; x++)
                {
                    float u = (float)x / n;
                    float v = (float)y / n;
                    Color32 c = Evaluate(_distances[y * (n + 1) + x]) * color;
                    var pos = new Vector3(r.xMin + r.width * u, r.yMin + r.height * v);
                    var tex = new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.y, uv.w, v));
                    vh.AddVert(pos, c, tex);
                }
            }
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int i = y * (n + 1) + x;
                    vh.AddTriangle(i, i + n + 1, i + n + 2);
                    vh.AddTriangle(i, i + n + 2, i + 1);
                }
            }
        }

        // 정점 거리와 띠 색표를 처음 그릴 때 한 번 만든다
        private void EnsureCache()
        {
            int n = _resolution;
            int count = (n + 1) * (n + 1);
            if (_distances == null || _distances.Length != count)
            {
                _distances = new float[count];
                for (int y = 0; y <= n; y++)
                {
                    for (int x = 0; x <= n; x++)
                        _distances[y * (n + 1) + x] = Distance((float)x / n, (float)y / n);
                }
            }

            if (_bandTable == null)
            {
                _bandTable = new Color[BAND_SAMPLES + 1];
                GradientAlphaKey[] keys = _band.alphaKeys;
                for (int i = 0; i <= BAND_SAMPLES; i++)
                {
                    float t = (float)i / BAND_SAMPLES;
                    Color c = _band.Evaluate(t);
                    if (_isSmooth)
                        c.a = SmoothAlpha(keys, t);
                    _bandTable[i] = c;
                }
            }
        }

        // 모양별 거리 (0~1)
        private float Distance(float u, float v)
        {
            return _shape == EShape.Conic
                ? (Mathf.Atan2(0.5f - u, 0.5f - v) + Mathf.PI) / (Mathf.PI * 2f)
                : 0.5f * (u - v + 1f);
        }

        // 거리 → 스크롤 → 반복/끝 키 → 색표
        private Color Evaluate(float distance)
        {
            float t = distance + _offset + _scroll;
            t = _isRepeat ? t - Mathf.Floor(t) : Mathf.Clamp01(t);

            float f = t * BAND_SAMPLES;
            int i = Mathf.Min((int)f, BAND_SAMPLES - 1);
            return Color.LerpUnclamped(_bandTable[i], _bandTable[i + 1], f - i);
        }

        private static float SmoothAlpha(GradientAlphaKey[] keys, float t)
        {
            if (t <= keys[0].time)
                return keys[0].alpha;
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].time)
                    continue;
                float k = Mathf.InverseLerp(keys[i - 1].time, keys[i].time, t);
                return Mathf.Lerp(keys[i - 1].alpha, keys[i].alpha, k * k * (3f - 2f * k));
            }
            return keys[keys.Length - 1].alpha;
        }

        #endregion
    }
}
