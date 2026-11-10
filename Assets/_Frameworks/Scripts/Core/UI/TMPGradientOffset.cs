using TMPro;
using UnityEngine;

namespace Core.UI
{
    /// <summary>
    /// TMP 텍스트에 Gradient 를 정점 색으로 구워 넣는다.
    /// TMP 내장 Color Gradient 는 글자 하나마다 4정점을 보간해 문자 단위로 색이 끊기는데,
    /// 이 컴포넌트는 텍스트 전체 폭(또는 높이)을 기준으로 t 를 구해 이어진 그라데이션을 만든다.
    /// 그라데이션의 시작 위치는 offset, 폭은 scale 로 조절 (데미지 텍스트 등).
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class TMPGradientOffset : MonoBehaviour
    {
        // 0 나누기 방지용 최소 범위
        private const float MIN_RANGE = 0.0001f;
        private const int VERTEX_COUNT_PER_CHARACTER = 4;
        private const int GRADIENT_SAMPLES = 64;   // 정점마다 Gradient.Evaluate 를 부르지 않도록 미리 샘플링

        [SerializeField] private Gradient _gradient;                              // 키 위치는 자유
        [SerializeField, Range(-1f, 1f)] private float _offset = 0f;              // 시작 위치 이동 (0 = 텍스트 시작점)
        [SerializeField, Range(0.01f, 5f)] private float _scale = 1f;             // 폭 배율 (클수록 좁은 구간에 몰린다)
        [SerializeField] private bool _isVertical = false;                        // 가로 대신 세로 방향

        private TMP_Text _text;
        private Color32[] _lut;
        // Apply 안의 ForceMeshUpdate 가 TEXT_CHANGED_EVENT 를 다시 쏘기 때문에 재진입을 막는다.
        private bool _isApplying;

        private void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            BuildLut();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            Apply(true);
        }

        private void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled)
            {
                BuildLut();
                Apply(true);
            }
        }

        // TMP 는 메시를 다 만든 뒤 이 이벤트를 쏜다 — 다시 만들 필요 없이 색만 입힌다
        private void OnTextChanged(UnityEngine.Object obj)
        {
            if (obj == _text)
            {
                Apply(false);
            }
        }

        /// <summary>현재 메시에 그라데이션을 입힌다. isForceMeshUpdate 는 메시가 아직 없을 수 있는 시점(켜짐·인스펙터 변경)에만 true.</summary>
        public void Apply(bool isForceMeshUpdate)
        {
            if (_text == null || _gradient == null || _lut == null || _isApplying)
            {
                return;
            }

            if (isForceMeshUpdate)
            {
                _isApplying = true;
                _text.ForceMeshUpdate();
                _isApplying = false;
            }

            TMP_TextInfo textInfo = _text.textInfo;
            if (textInfo.characterCount == 0)
            {
                return;
            }

            Bounds bounds = _text.textBounds;
            float min = _isVertical ? bounds.min.y : bounds.min.x;
            float range = Mathf.Max(MIN_RANGE, (_isVertical ? bounds.max.y : bounds.max.x) - min);

            for (int i = 0; i < textInfo.characterCount; i++)
            {
                TMP_CharacterInfo characterInfo = textInfo.characterInfo[i];
                if (!characterInfo.isVisible)
                {
                    continue;
                }

                int vertexIndex = characterInfo.vertexIndex;
                TMP_MeshInfo meshInfo = textInfo.meshInfo[characterInfo.materialReferenceIndex];

                for (int j = 0; j < VERTEX_COUNT_PER_CHARACTER; j++)
                {
                    float position = _isVertical ? meshInfo.vertices[vertexIndex + j].y : meshInfo.vertices[vertexIndex + j].x;
                    float t = Mathf.Clamp01(((position - min) / range - _offset) * _scale);
                    meshInfo.colors32[vertexIndex + j] = _lut[Mathf.RoundToInt(t * (GRADIENT_SAMPLES - 1))];
                }
            }

            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private void BuildLut()
        {
            if (_gradient == null)
            {
                _lut = null;
                return;
            }

            if (_lut == null) _lut = new Color32[GRADIENT_SAMPLES];
            for (int i = 0; i < GRADIENT_SAMPLES; i++)
            {
                _lut[i] = _gradient.Evaluate(i / (float)(GRADIENT_SAMPLES - 1));
            }
        }
    }
}
