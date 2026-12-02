using UnityEngine;
using UnityEngine.UI;
using Utils;
#if UNITY_LUNA
using Luna.Unity.Engine;
#endif

namespace Core.UI
{
    /// <summary>
    /// ParticleSystem 을 uGUI Graphic 으로 그리는 경량 UIParticle (Luna 빌드용).
    /// 매 프레임 파티클 데이터를 읽어 빌보드 쿼드를 직접 만든다. BakeMesh·커스텀 셰이더 없이 기본 UI 셰이더로 그린다.
    /// 원래 ParticleSystemRenderer 는 플레이 중에만 꺼 둔다 (에디터 편집 중엔 원래 렌더러가 미리보기를 그린다).
    /// 지원: Billboard, 색·크기·Z 회전, Texture Sheet Animation(Grid).
    /// 가산 블렌드 등은 _isUseRendererMaterial 로 파티클 머티리얼을 그대로 쓴다. Mesh 렌더 모드는 빌보드 쿼드로 그린다.
    /// 미지원: Trails, Stretched 렌더 모드, 서브 이미터, 3D 회전.
    /// 시뮬레이션 공간은 Local 권장 - 위치·크기·속도가 캔버스 px 단위 그대로 쓰인다.
    /// <para>
    /// Luna 런타임은 Particle.GetCurrentSize3D / GetCurrentColor 의 JS 구현이 없어 호출하면 예외가 난다.
    /// 그래서 Luna 빌드에서는 ParticleSystemLowLevelApi 로 파티클 캐시 채널(현재 크기·색 포함)을 직접 읽는다.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIParticle : MaskableGraphic
    {
        [Tooltip("그릴 파티클 시스템. 비우면 같은 오브젝트에서 찾는다")]
        [SerializeField] private ParticleSystem _particleSystem;
        [Tooltip("파티클 텍스처. 비우면 파티클 머티리얼의 _BaseMap / _MainTex 를 쓴다")]
        [SerializeField] private Texture _texture;
        [Tooltip("파티클 크기 배율 (위치에는 영향 없음)")]
        [SerializeField] private float _scale = 1f;
        [Tooltip("파티클 렌더러의 머티리얼(가산 블렌드 등)로 그린다. 끄면 기본 UI 머티리얼(알파 블렌드). Material 슬롯이 우선한다")]
        [SerializeField] private bool _isUseRendererMaterial;

        private ParticleSystemRenderer _psRenderer;
        private float _pivotX;
        private float _pivotY;
        private Texture _resolvedTexture;
        private int _lastCount;
        private bool _isFailed;

        // 한 번의 OnPopulateMesh 동안 쓰는 값
        private bool _isLocal;
        private float _sizeScale;
        // 캔버스 평면의 가로·세로 축을 이 RectTransform 로컬로 옮긴 값 (오브젝트가 회전돼 있어도 쿼드는 화면을 향한다)
        private float _rightX, _rightY, _rightZ;
        private float _upX, _upY, _upZ;
        // 파티클 위치 → 이 RectTransform 로컬 (3x4 행렬)
        private float _m00, _m01, _m02, _m03;
        private float _m10, _m11, _m12, _m13;
        private float _m20, _m21, _m22, _m23;
        // Graphic.color
        private float _tintR, _tintG, _tintB, _tintA;
        private ParticleSystem.TextureSheetAnimationModule _sheet;
        private int _frameCount;

    #if !UNITY_LUNA
        private ParticleSystem.Particle[] _particles;
    #else
        // Luna는 Limit Velocity의 dampen을 프레임마다 그대로 적용함 (Unity는 30fps 기준으로 보정)
        // 원래 값을 들고 dt로 환산
        private const float DAMPEN_REFERENCE_FPS = 30;
        private bool _isDampenCaptured;
        private bool _hasLimitDampen;
        private float _baseDampen;
    #endif

        public override Texture mainTexture
        {
            get { return _resolvedTexture != null ? _resolvedTexture : s_WhiteTexture; }
        }

        public override Material defaultMaterial
        {
            get
            {
                if (_isUseRendererMaterial && _psRenderer != null && _psRenderer.sharedMaterial != null)
                    return _psRenderer.sharedMaterial;
                return base.defaultMaterial;
            }
        }

        /// <summary>그리는 파티클 시스템</summary>
        public ParticleSystem ParticleSystem { get { return _particleSystem; } }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying) return;

            if (_particleSystem == null)
                _particleSystem = GetComponent<ParticleSystem>();
            if (_particleSystem == null)
            {
                Log.Warning("[UIParticle::OnEnable] ParticleSystem 이 없습니다: " + name);
                return;
            }

            _psRenderer = _particleSystem.GetComponent<ParticleSystemRenderer>();
            _psRenderer.enabled = false;
        #if !UNITY_LUNA
            // 렌더러를 끄면 Automatic 컬링이 '화면 밖'으로 보고 루프 시뮬레이션을 멈춘다
            var main = _particleSystem.main;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        #else
            CaptureDampen();
        #endif
            ResolveTexture();
        }

        protected override void OnDisable()
        {
            if (_psRenderer != null)
                _psRenderer.enabled = true;
            base.OnDisable();
        }

        private void LateUpdate()
        {
            if (_psRenderer == null || _isFailed) return;
        #if UNITY_LUNA
            ApplyDampen();
        #endif
            
            // 살아있는 파티클이 있거나, 직전 프레임에 있었으면(마지막 지우기) 다시 그린다
            if (_particleSystem.particleCount > 0 || _lastCount > 0)
                SetVerticesDirty();
        }

#if UNITY_LUNA
        private void CaptureDampen()
        {
            if (_isDampenCaptured) return;
            _isDampenCaptured = true;
            var limit = _particleSystem.limitVelocityOverLifetime;
            _baseDampen = limit.dampen;
            _hasLimitDampen = limit.enabled && _baseDampen > 0f && _baseDampen < 1f;
        }
        
        private void ApplyDampen()
        {
            if (!_hasLimitDampen) return;
            var limit = _particleSystem.limitVelocityOverLifetime;
            limit.dampen = 1f - Mathf.Pow(1f - _baseDampen, Time.deltaTime * DAMPEN_REFERENCE_FPS);
        }
#endif
        
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _lastCount = 0;
            if (_psRenderer == null || _isFailed) return;

            _isLocal = _particleSystem.main.simulationSpace == ParticleSystemSimulationSpace.Local;
            _sizeScale = (_isLocal ? _particleSystem.transform.lossyScale.x : 1f) * _scale;
            Transform axis = canvas != null ? canvas.rootCanvas.transform : rectTransform;
            CacheFrame(axis);
            _sheet = _particleSystem.textureSheetAnimation;
            _frameCount = GetFrameCount(_sheet);
            Vector3 pivot = _psRenderer.pivot;
            _pivotX = pivot.x;
            _pivotY = pivot.y;
            
            // 여기서 난 예외는 캔버스 리빌드 전체를 멈춰 같은 캔버스의 UI 가 통째로 안 그려진다 - 이 컴포넌트만 끈다
            try
            {
            #if UNITY_LUNA
                _lastCount = PopulateFromLunaChannels(vh);
            #else
                _lastCount = PopulateFromParticles(vh);
            #endif
            }
            catch (System.Exception e)
            {
                _isFailed = true;
                vh.Clear();
                Log.Error("[UIParticle::OnPopulateMesh] 파티클 메시 생성 실패, 비활성화합니다: " + name + " / " + e.Message);
            }
        }

        // 이번 OnPopulateMesh 동안 바뀌지 않는 변환·축·색을 float 로 풀어 둔다
        private void CacheFrame(Transform axis)
        {
            // 기존 TransformPoint(로컬 시뮬레이션) → InverseTransformPoint 두 단계를 행렬 하나로 합친다
            Matrix4x4 m = rectTransform.worldToLocalMatrix;
            if (_isLocal)
                m = m * _particleSystem.transform.localToWorldMatrix;
            _m00 = m.m00; _m01 = m.m01; _m02 = m.m02; _m03 = m.m03;
            _m10 = m.m10; _m11 = m.m11; _m12 = m.m12; _m13 = m.m13;
            _m20 = m.m20; _m21 = m.m21; _m22 = m.m22; _m23 = m.m23;

            Vector3 right = rectTransform.InverseTransformVector(axis.right);
            Vector3 up = rectTransform.InverseTransformVector(axis.up);
            _rightX = right.x; _rightY = right.y; _rightZ = right.z;
            _upX = up.x; _upY = up.y; _upZ = up.z;

            Color tint = color;
            _tintR = tint.r; _tintG = tint.g; _tintB = tint.b; _tintA = tint.a;
        }

    #if UNITY_LUNA
        private int PopulateFromLunaChannels(VertexHelper vh)
        {
            int count = _particleSystem.particleCount;
            if (count == 0) return 0;

            // 채널은 복사본이 아니라 캐시의 typed array 그대로다 (위치·크기 xyz, 색 rgba 로 interleave)
            float[] positions = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.Transform);
            float[] sizes = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.Scale);
            float[] rotations = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.Rotation3D);
            float[] colors = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.Color);
            float[] elapsed = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.ElapsedTime);
            float[] lifetimes = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.Lifetime);
            float[] seeds = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.Seed);
            float[] startFrames = ParticleSystemLowLevelApi.ReadParticlesChannel(_particleSystem, ParticleChannel.StartFrame);
            count = Mathf.Min(count, lifetimes.Length);
            float positionScale = LunaPositionScale();

            for (int i = 0; i < count; i++)
            {
                int i3 = i * 3;
                int i4 = i * 4;
                float age = elapsed[i] / Mathf.Max(lifetimes[i], 0.0001f);
                // Luna 의 StartFrame 채널은 프레임 단위
                float startFrame = startFrames[i] / _frameCount;
                AddQuad(vh,
                    positions[i3] / positionScale, positions[i3 + 1] / positionScale, positions[i3 + 2] / positionScale,
                    sizes[i3], sizes[i3 + 1], rotations[i3 + 2],
                    colors[i4], colors[i4 + 1], colors[i4 + 2], colors[i4 + 3],
                    age, (uint)seeds[i], startFrame);
            }
            return count;
        }
        
        // Luna는 로컬 시뮬레이션 위치에 스케일을 미리 곱해 둔다.
        // AddQuad의 변환 행렬(localToWorld)이 다시 곱하므로 나눠서 Unity와 같은 로컬 좌표로 되돌린다
        private float LunaPositionScale()
        {
            if (!_isLocal) return 1f;
            Transform t = _particleSystem.transform;
            float scale = _particleSystem.main.scalingMode == ParticleSystemScalingMode.Hierarchy
                ? t.lossyScale.x
                : t.localScale.x;
            return Mathf.Abs(scale) > 0.000001f ? scale : 1f;
        }
        
    #else
        
        private int PopulateFromParticles(VertexHelper vh)
        {
            int max = _particleSystem.main.maxParticles;
            if (_particles == null || _particles.Length < max)
                _particles = new ParticleSystem.Particle[max];

            int count = _particleSystem.GetParticles(_particles);
            for (int i = 0; i < count; i++)
            {
                ParticleSystem.Particle p = _particles[i];
                float rand = ToRandom(p.randomSeed);
                float age = 1f - p.remainingLifetime / Mathf.Max(p.startLifetime, 0.0001f);
                float startFrame = Evaluate(_sheet.startFrame, 0f, rand);
                Vector3 position = p.position;
                Vector3 size = p.GetCurrentSize3D(_particleSystem);
                Color particleColor = p.GetCurrentColor(_particleSystem);
                AddQuad(vh, position.x, position.y, position.z, size.x, size.y, p.rotation,
                    particleColor.r, particleColor.g, particleColor.b, particleColor.a,
                    age, p.randomSeed, startFrame);
            }
            return count;
        }
    #endif

        // 위치·크기·색을 float 로 받아 쿼드 하나를 추가한다
        private void AddQuad(VertexHelper vh, float px, float py, float pz, float sizeX, float sizeY, float rotation,
            float r, float g, float b, float a, float age, uint seed, float startFrame)
        {
            float cx = _m00 * px + _m01 * py + _m02 * pz + _m03;
            float cy = _m10 * px + _m11 * py + _m12 * pz + _m13;
            float cz = _m20 * px + _m21 * py + _m22 * pz + _m23;
            sizeX *= _sizeScale;
            sizeY *= _sizeScale;
            var tint = new Color32(ToByte(r * _tintR), ToByte(g * _tintG), ToByte(b * _tintB), ToByte(a * _tintA));

            // 파티클 회전(도)은 화면 기준 시계 방향이 양수
            float rad = -rotation * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            float u0, v0, u1, v1;
            GetFrameUV(age, seed, startFrame, out u0, out v0, out u1, out v1);

            int start = vh.currentVertCount;
            AddCorner(vh, cx, cy, cz, -0.5f, -0.5f, sizeX, sizeY, cos, sin, tint, u0, v0);
            AddCorner(vh, cx, cy, cz, -0.5f, 0.5f, sizeX, sizeY, cos, sin, tint, u0, v1);
            AddCorner(vh, cx, cy, cz, 0.5f, 0.5f, sizeX, sizeY, cos, sin, tint, u1, v1);
            AddCorner(vh, cx, cy, cz, 0.5f, -0.5f, sizeX, sizeY, cos, sin, tint, u1, v0);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        private void AddCorner(VertexHelper vh, float cx, float cy, float cz, float cornerX, float cornerY,
            float sizeX, float sizeY, float cos, float sin, Color32 tint, float u, float v)
        {
            float x = (cornerX + _pivotX) * sizeX;
            float y = (cornerY + _pivotY) * sizeY;
            float along = x * cos - y * sin;
            float across = x * sin + y * cos;
            vh.AddVert(
                new Vector3(cx + _rightX * along + _upX * across,
                            cy + _rightY * along + _upY * across,
                            cz + _rightZ * along + _upZ * across),
                tint,
                new Vector2(u, v));
        }

        // Color → Color32 암묵 변환과 같은 반올림
        private static byte ToByte(float v)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
        }

        private static int GetFrameCount(ParticleSystem.TextureSheetAnimationModule sheet)
        {
            int tilesX = Mathf.Max(1, sheet.numTilesX);
            if (sheet.animation == ParticleSystemAnimationType.SingleRow) return tilesX;
            return tilesX * Mathf.Max(1, sheet.numTilesY);
        }

        // (xMin, yMin, xMax, yMax). Texture Sheet Animation 이 꺼져 있으면 텍스처 전체.
        // age 는 수명 진행도(0~1), startFrame 은 0~1 로 정규화된 시작 프레임
        private void GetFrameUV(float age, uint seed, float startFrame,
            out float xMin, out float yMin, out float xMax, out float yMax)
        {
            if (!_sheet.enabled || _sheet.mode != ParticleSystemAnimationMode.Grid)
            {
                xMin = 0f; yMin = 0f; xMax = 1f; yMax = 1f;
                return;
            }

            int tilesX = Mathf.Max(1, _sheet.numTilesX);
            int tilesY = Mathf.Max(1, _sheet.numTilesY);
            bool isSingleRow = _sheet.animation == ParticleSystemAnimationType.SingleRow;

            // frameOverTime 은 0~1 로 정규화된 값이다 (인스펙터는 프레임 단위로 보여 줄 뿐)
            float cycle = Mathf.Repeat(age * Mathf.Max(1, _sheet.cycleCount), 1f);
            float normalized = Evaluate(_sheet.frameOverTime, cycle, ToRandom(seed)) + startFrame;
            int frame = Mathf.FloorToInt(Mathf.Repeat(normalized, 1f) * _frameCount);
            frame = Mathf.Clamp(frame, 0, _frameCount - 1);

            int col = frame % tilesX;
            // Luna 에는 rowMode 가 없어 구형 useRandomRow 를 쓴다
        #pragma warning disable 0618
            int row = isSingleRow
                ? (_sheet.useRandomRow ? (int)(seed % (uint)tilesY) : _sheet.rowIndex)
                : frame / tilesX;
        #pragma warning restore 0618

            // 시트의 0행은 텍스처 맨 위
            float w = 1f / tilesX;
            float h = 1f / tilesY;
            xMin = col * w;
            yMin = 1f - (row + 1) * h;
            xMax = (col + 1) * w;
            yMax = yMin + h;
        }

        private static float ToRandom(uint seed)
        {
            return (seed % 10000u) / 10000f;
        }

        private static float Evaluate(ParticleSystem.MinMaxCurve curve, float t, float rand)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant:
                    return curve.constant;
                case ParticleSystemCurveMode.TwoConstants:
                    return Mathf.Lerp(curve.constantMin, curve.constantMax, rand);
                case ParticleSystemCurveMode.Curve:
                    return curve.curve.Evaluate(t) * curve.curveMultiplier;
                default:
                    return Mathf.Lerp(curve.curveMin.Evaluate(t), curve.curveMax.Evaluate(t), rand) * curve.curveMultiplier;
            }
        }

        private void ResolveTexture()
        {
            _resolvedTexture = _texture;
            Material mat = _psRenderer.sharedMaterial;
            if (_resolvedTexture == null && mat != null)
                _resolvedTexture = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.GetTexture("_MainTex");
            SetMaterialDirty();
        }

    #if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }
    #endif
    }
}
