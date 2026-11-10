using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 반짝이 트윙클 이펙트 - 십자+글로우 반짝이가 제자리에서 부드럽게 빛났다 꺼진다 (이동 없음).
    /// 텍스처 파일 없이 런타임에 절차 생성한 스프라이트를 쓴다 (텍스처 추가 0장).
    /// 반복형 - 한 번 빛나고 꺼지면 영역 안의 다른 랜덤 위치에서 다시 반짝인다.
    /// 스폰 영역 = 이 오브젝트의 RectTransform 크기 (씬에서 직접 조정, 선택하면 노란 사각형으로 표시).
    /// </summary>
    public class SparkleFallEffect : MonoBehaviour
    {
        private const int SPRITE_SIZE = 64;
        private const int RESPAWN_ATTEMPTS = 30;   // 회피 영역을 피해 자리를 다시 고르는 최대 횟수

        [Header("개수·크기")]
        [SerializeField] private int _count = 12;                                           // 동시에 떠 있는 개수
        [SerializeField] private Vector2 _sizeRange = new Vector2(20f, 48f);                // px, 최소~최대 랜덤

        [Header("깜빡임")]
        [SerializeField] private Vector2 _twinklePeriodRange = new Vector2(0.8f, 1.6f);     // 한 번 깜빡이는 시간(초) 범위
        [SerializeField, Range(0f, 1f)] private float _minAlpha = 0.1f;                     // 가장 어두울 때의 투명도

        [Header("색·타이밍")]
        [SerializeField] private Color _color = new Color(1f, 1f, 1f, 0.7f);
        [SerializeField] private float _startDelay = 0f;                                    // 켜진 뒤 첫 반짝임까지 대기(초)
        [SerializeField] private float _spawnStagger = 1.5f;                                // 동시에 몰리지 않게 두는 최대 시차(초)
        [SerializeField] private bool _isUseUnscaledTime = true;                            // timeScale 0 에서도 재생 (엔드카드)

        [Header("캐릭터 회피")]
        [SerializeField] private Image _avoidImage;                                         // 이 이미지의 실루엣 안쪽에는 생기지 않는다. 비우면 회피 없음
        [SerializeField] private float _avoidEdgePadding = 4f;                              // 실루엣 테두리에서 이 거리(px)까지는 허용

        private static Sprite _sharedSprite;

        private RectTransform _area;
        private RectTransform[] _rects;
        private Image[] _images;
        private float[] _periods;
        private float[] _ages;
        private float _delayLeft;

        // 회피용 실루엣 (스프라이트 타이트 메시 - 텍스처 읽기 없이 판정)
        private Vector2[] _avoidVerts;
        private ushort[] _avoidTris;

        #region LifeCycle

        private void Awake()
        {
            _area = (RectTransform)transform;
        }

        private void OnEnable()
        {
            EnsurePool();
            CacheAvoidSilhouette();

            // 전부 영역 안 랜덤 위치에 놓고, 알파 0에서 시차를 두고 하나씩 반짝이게 한다
            for (int i = 0; i < _rects.Length; i++)
            {
                Respawn(i);
                _ages[i] = -Random.Range(0f, _spawnStagger);
            }
            _delayLeft = _startDelay;
        }

        private void Update()
        {
            if (_rects == null) return;

            float dt = _isUseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

            // 시작 지연 중에는 아무것도 보이지 않는다
            if (_delayLeft > 0f)
            {
                _delayLeft -= dt;
                return;
            }

            for (int i = 0; i < _rects.Length; i++)
            {
                StepSparkle(i, dt);
            }
        }

#if UNITY_EDITOR
        // 스폰 영역을 씬 뷰에 표시 (선택 시)
        private void OnDrawGizmosSelected()
        {
            var rt = (RectTransform)transform;
            Gizmos.matrix = rt.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(rt.rect.center, rt.rect.size);
        }
#endif

        #endregion

        private void StepSparkle(int i, float dt)
        {
            _ages[i] += dt;

            // 아직 자기 차례가 안 됨 - 알파 0 유지
            if (_ages[i] < 0f) return;

            // 한 번 빛나고 꺼지면 영역 안 다른 랜덤 위치에서 다시 스폰 (시차를 둬서 동시에 몰리지 않게)
            float u = _ages[i] / _periods[i];
            if (u >= 1f)
            {
                Respawn(i);
                _ages[i] = -Random.Range(0f, _spawnStagger);
                return;
            }

            // 제자리에서 부드럽게 밝아졌다가 어두워진다 (사인 곡선)
            float k = Mathf.Sin(u * Mathf.PI);
            var c = _color;
            c.a *= Mathf.Lerp(_minAlpha, 1f, k);
            _images[i].color = c;
        }

        // i번째 반짝이를 영역 안 랜덤 위치에 다시 스폰 (캐릭터 실루엣 깊숙한 곳은 피한다)
        private void Respawn(int i)
        {
            Rect rect = _area.rect;
            float size = Random.Range(_sizeRange.x, _sizeRange.y);

            Vector2 pos = Vector2.zero;
            for (int attempt = 0; attempt < RESPAWN_ATTEMPTS; attempt++)
            {
                pos = new Vector2(Random.Range(rect.xMin, rect.xMax), Random.Range(rect.yMin, rect.yMax));
                if (!IsDeepInsideAvoid(pos)) break;
            }
            _rects[i].anchoredPosition = pos;
            _rects[i].sizeDelta = new Vector2(size, size);
            _periods[i] = Random.Range(_twinklePeriodRange.x, _twinklePeriodRange.y);
            _ages[i] = 0f;

            // 새로 태어난 순간엔 보이지 않게
            var c = _color;
            c.a = 0f;
            _images[i].color = c;
        }

        #region Avoid

        // 회피 이미지의 스프라이트 타이트 메시(실루엣 폴리곤)를 캐시
        private void CacheAvoidSilhouette()
        {
            _avoidVerts = null;
            _avoidTris = null;
            if (_avoidImage == null || _avoidImage.sprite == null) return;

            _avoidVerts = _avoidImage.sprite.vertices;
            _avoidTris = _avoidImage.sprite.triangles;
        }

        // 반짝이 영역 로컬 좌표가 캐릭터 실루엣의 "테두리 여유보다 깊은 안쪽"인지 판정
        private bool IsDeepInsideAvoid(Vector2 areaLocalPos)
        {
            if (_avoidVerts == null) return false;

            Vector3 world = _area.TransformPoint(areaLocalPos);
            Vector2 p = _avoidImage.rectTransform.InverseTransformPoint(world);

            if (!IsInsideSilhouette(p)) return false;

            // 상하좌우로 여유 거리만큼 벗어난 지점 중 하나라도 실루엣 밖이면 테두리 근처 - 허용
            float pad = _avoidEdgePadding;
            return IsInsideSilhouette(p + new Vector2(pad, 0f))
                && IsInsideSilhouette(p - new Vector2(pad, 0f))
                && IsInsideSilhouette(p + new Vector2(0f, pad))
                && IsInsideSilhouette(p - new Vector2(0f, pad));
        }

        // 회피 이미지 로컬 좌표 → 스프라이트 메시 좌표로 변환해 삼각형 포함 검사
        private bool IsInsideSilhouette(Vector2 imageLocalPos)
        {
            var sprite = _avoidImage.sprite;
            Rect drawn = GetDrawnRect(sprite);

            float u = (imageLocalPos.x - drawn.xMin) / drawn.width;
            float v = (imageLocalPos.y - drawn.yMin) / drawn.height;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return false;

            // 메시 좌표(유닛) = (스프라이트 내부 픽셀 - 피벗) / PPU
            Vector2 mesh = (new Vector2(u * sprite.rect.width, v * sprite.rect.height) - sprite.pivot) / sprite.pixelsPerUnit;

            for (int t = 0; t < _avoidTris.Length; t += 3)
            {
                if (InTriangle(mesh, _avoidVerts[_avoidTris[t]], _avoidVerts[_avoidTris[t + 1]], _avoidVerts[_avoidTris[t + 2]]))
                    return true;
            }
            return false;
        }

        // Preserve Aspect 인 경우 스프라이트가 비율 유지로 축소돼 그려지는 실제 영역
        private Rect GetDrawnRect(Sprite sprite)
        {
            Rect r = _avoidImage.rectTransform.rect;
            if (!_avoidImage.preserveAspect || sprite.rect.height <= 0f || r.height <= 0f)
                return r;

            float spriteAspect = sprite.rect.width / sprite.rect.height;
            float rectAspect = r.width / r.height;
            if (spriteAspect > rectAspect)
            {
                float h = r.width / spriteAspect;
                return new Rect(r.xMin, r.center.y - h * 0.5f, r.width, h);
            }

            float w = r.height * spriteAspect;
            return new Rect(r.center.x - w * 0.5f, r.yMin, w, r.height);
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b);
            float d2 = Cross(p, b, c);
            float d3 = Cross(p, c, a);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static float Cross(Vector2 o, Vector2 a, Vector2 b)
        {
            return (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        }

        #endregion

        #region Pool

        private void EnsurePool()
        {
            if (_rects != null && _rects.Length == _count) return;

            // 개수가 바뀌면 기존 것을 지우고 다시 만든다
            if (_rects != null)
            {
                for (int i = 0; i < _rects.Length; i++)
                {
                    if (_rects[i] != null) Destroy(_rects[i].gameObject);
                }
            }

            _rects = new RectTransform[_count];
            _images = new Image[_count];
            _periods = new float[_count];
            _ages = new float[_count];

            for (int i = 0; i < _count; i++)
            {
                var go = new GameObject("Sparkle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.sprite = GetSharedSprite();
                img.raycastTarget = false;
                _rects[i] = (RectTransform)go.transform;
                _images[i] = img;
            }
        }

        // 십자 광선 + 중심 글로우 스프라이트를 런타임에 1회 생성해 공유
        private static Sprite GetSharedSprite()
        {
            if (_sharedSprite != null) return _sharedSprite;

            const int size = SPRITE_SIZE;
            const float half = size * 0.5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / half;

                    // 십자 광선: 형태가 도드라지지 않게 약하게만 깔린다
                    float rayX = Mathf.Max(0f, 1f - Mathf.Abs(dy) / 2.5f) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(dx) / half), 2f) * 0.45f;
                    float rayY = Mathf.Max(0f, 1f - Mathf.Abs(dx) / 2.5f) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(dy) / half), 2f) * 0.45f;
                    // 넓게 퍼지는 중심 글로우 (십자 모양을 감싸서 뭉개준다)
                    float glow = Mathf.Pow(Mathf.Max(0f, 1f - r), 1.4f) * 1.17f;

                    float a = Mathf.Clamp01(rayX + rayY + glow);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _sharedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _sharedSprite;
        }

        #endregion
    }
}
