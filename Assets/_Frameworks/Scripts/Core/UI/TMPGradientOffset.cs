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

        [Tooltip("적용할 그라데이션 (키 위치는 자유)")]
        [SerializeField] private Gradient _gradient;
        [Tooltip("그라데이션 시작 위치 이동 (0 = 텍스트 시작점)")]
        [Range(-1f, 1f)] [SerializeField] private float _offset = 0f;
        [Tooltip("그라데이션 폭 배율 (클수록 좁은 구간에 몰린다)")]
        [Range(0.01f, 5f)] [SerializeField] private float _scale = 1f;
        [Tooltip("가로 대신 세로 방향으로 적용")]
        [SerializeField] private bool _isVertical = false;

        private TMP_Text _text;
        // Apply 안의 ForceMeshUpdate 가 TEXT_CHANGED_EVENT 를 다시 쏘기 때문에 재진입을 막는다.
        private bool _isApplying;

        private void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            Apply();
        }

        private void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled)
            {
                Apply();
            }
        }

        private void OnTextChanged(UnityEngine.Object obj)
        {
            if (obj == _text)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_text == null || _gradient == null || _isApplying)
            {
                return;
            }

            _isApplying = true;
            _text.ForceMeshUpdate();
            _isApplying = false;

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
                    meshInfo.colors32[vertexIndex + j] = _gradient.Evaluate(t);
                }
            }

            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
