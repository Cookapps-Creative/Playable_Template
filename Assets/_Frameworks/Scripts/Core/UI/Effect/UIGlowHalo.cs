using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// UI 요소 뒤에 깔리는 아우터 글로우 (텍스처 에셋 0장).
    ///
    /// 대상의 실제 크기·모서리 둥글기에 맞춘 형태를 거리 계산(SDF)으로 즉석 생성.
    /// 글로우는 시작 지점(스트로크 바깥)에서 멀어질수록 알파가 연속으로 감쇠한다.
    /// 기본 UI 셰이더(알파 블렌드)만 쓴다 — 커스텀 UI 셰이더는 Luna 빌드에서 그려지지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UIGlowHalo : MonoBehaviour
    {
        [Tooltip("글로우 색 (win: #ffa100 / lose: #642eff)")]
        [SerializeField] private Color _glowColor = new Color(1f, 0xa1 / 255f, 0x00 / 255f, 1f);
        [Tooltip("글로우가 퍼지는 거리 (px) - 멀어질수록 알파 감쇠")]
        [SerializeField] private float _spread = 55f;
        [Tooltip("시작 지점 알파 (거리 0에서의 세기)")]
        [SerializeField, Range(0f, 1f)] private float _alpha = 0.9f;
        [Tooltip("감쇠 곡선 지수 (클수록 안쪽에 몰림)")]
        [SerializeField] private float _falloff = 1.8f;
        [Tooltip("버튼 이미지의 모서리 둥글기 (px). 알약형이면 높이의 절반")]
        [SerializeField] private float _cornerRadius = 110f;
        [Tooltip("글로우가 시작되는 바깥 오프셋 (px) - 스트로크 두께만큼 주면 스트로크 밖에서 시작")]
        [SerializeField] private float _startOutset = 12f;
        [Tooltip("켜진 뒤 글로우가 나타나기까지 대기 시간(초) - 버튼 등장 연출에 맞출 때 사용")]
        [SerializeField] private float _startDelay = 0f;

        [Header("맥동")]
        [SerializeField] private bool _isPulse = true;
        [SerializeField] private float _pulseSpeed = 2.5f;
        [SerializeField, Range(0f, 1f)] private float _pulseMin = 0.6f;

        private RectTransform _rect;
        private RectTransform _holder;
        private Image _glowImage;
        private Texture2D _tex;
        private Sprite _sprite;
        private float _delayClock;

        // 라운드 사각형까지의 부호 거리 (안쪽 음수, 바깥 양수. 버튼 픽셀 단위)
        private static float RoundRectDistance(Vector2 p, Vector2 half, float radius)
        {
            Vector2 b = half - new Vector2(radius, radius);
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
            Vector2 qc = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return qc.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private void OnEnable()
        {
            _rect = (RectTransform)transform;
            _delayClock = 0f;
            if (_startDelay <= 0f)
                Build();
        }

        private void Build()
        {
            float bw = _rect.rect.width, bh = _rect.rect.height;
            float r = Mathf.Min(_cornerRadius, Mathf.Min(bw, bh) * 0.5f);
            // 글로우 시작 모양 = 버튼 + _startOutset, 거기서 _spread 만큼 감쇠
            float innerW = bw + _startOutset * 2f, innerH = bh + _startOutset * 2f;
            float outW = innerW + _spread * 2f, outH = innerH + _spread * 2f;

            const float res = 0.5f; // 절반 해상도 (그라데이션이라 충분)
            int tw = Mathf.Max(8, Mathf.RoundToInt(outW * res));
            int th = Mathf.Max(8, Mathf.RoundToInt(outH * res));
            _tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            _tex.hideFlags = HideFlags.DontSave;
            var innerHalf = new Vector2(innerW * 0.5f, innerH * 0.5f);
            float shapeR = r + _startOutset;
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    var p = new Vector2((x + 0.5f) / res - outW * 0.5f, (y + 0.5f) / res - outH * 0.5f);
                    float d = RoundRectDistance(p, innerHalf, shapeR);
                    // 안쪽은 꽉 채움(버튼·스트로크에 가려짐), 바깥은 거리 비례 감쇠
                    float a = d <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d / _spread), _falloff);
                    _tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _tex.Apply();
            _sprite = Sprite.Create(_tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f));
            _sprite.hideFlags = HideFlags.DontSave;

            var go = new GameObject("GlowHalo", typeof(RectTransform));
            go.transform.SetParent(_rect.parent, false);
            go.transform.SetSiblingIndex(_rect.GetSiblingIndex()); // 자기 바로 뒤
            _holder = (RectTransform)go.transform;
            _glowImage = go.AddComponent<Image>();
            _glowImage.sprite = _sprite;
            _glowImage.raycastTarget = false;
            _glowImage.color = new Color(_glowColor.r, _glowColor.g, _glowColor.b, _alpha);
            _holder.anchorMin = _rect.anchorMin;
            _holder.anchorMax = _rect.anchorMax;
            _holder.pivot = _rect.pivot;
            _holder.sizeDelta = new Vector2(outW, outH);
            Sync();
        }

        private void OnDisable()
        {
            if (_holder != null) Destroy(_holder.gameObject);
            if (_sprite != null) Destroy(_sprite);
            if (_tex != null) Destroy(_tex);
            _holder = null;
            _sprite = null;
            _tex = null;
            _glowImage = null;
        }

        private void Sync()
        {
            _holder.position = _rect.position;
            _holder.localScale = _rect.localScale;
            _holder.rotation = _rect.rotation;
        }

        private void LateUpdate()
        {
            // 시작 지연: 시간이 되면 그때 생성 (게임 정지 중에도 진행되도록 unscaled)
            if (_holder == null)
            {
                if (_startDelay > 0f)
                {
                    _delayClock += Time.unscaledDeltaTime;
                    if (_delayClock >= _startDelay)
                        Build();
                }
                return;
            }
            Sync();

            if (_isPulse && _glowImage != null)
            {
                float k = Mathf.Lerp(_pulseMin, 1f,
                    0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _pulseSpeed * Mathf.PI));
                _glowImage.color = new Color(_glowColor.r, _glowColor.g, _glowColor.b, _alpha * k);
            }
        }
    }
}
