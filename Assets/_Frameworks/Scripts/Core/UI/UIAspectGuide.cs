using UnityEngine;
using UnityEngine.Serialization;

namespace Core.UI
{
    /// <summary>
    /// 씬/프리팹 편집 중 기기 화면 비율 가이드를 씬 뷰에 그려주는 컴포넌트.
    /// 에디터 전용 - 플레이/빌드에서는 아무것도 하지 않는다.
    /// 자신의 RectTransform 폭을 기준으로, 비율별 실제 보이는 세로 범위를 색깔 사각형으로 표시한다.
    /// </summary>
    public class UIAspectGuide : MonoBehaviour
    {
        [Tooltip("가이드 표시 여부 (씬 뷰에만 보임)")]
        [FormerlySerializedAs("show")]
        [SerializeField] private bool _isShown = true;

#if UNITY_EDITOR
        private struct Guide
        {
            public string Label;
            public float HeightPerWidth;
            public Color Color;
        }

        private static readonly Guide[] Guides =
        {
            new Guide { Label = "4:3 (태블릿)", HeightPerWidth = 4f / 3f, Color = new Color(0.3f, 0.9f, 1f) },
            new Guide { Label = "16:9 (기본)", HeightPerWidth = 16f / 9f, Color = new Color(0.3f, 1f, 0.4f) },
            new Guide { Label = "19.5:9 (롱폰)", HeightPerWidth = 19.5f / 9f, Color = new Color(1f, 0.4f, 0.9f) },
        };

        private void OnDrawGizmos()
        {
            if (!_isShown)
            {
                return;
            }

            var rt = transform as RectTransform;
            if (rt == null)
            {
                return;
            }

            float width = rt.rect.width;
            if (width <= 0f)
            {
                return;
            }

            Vector2 center = rt.rect.center;
            Gizmos.matrix = rt.localToWorldMatrix;
            foreach (var guide in Guides)
            {
                float height = width * guide.HeightPerWidth;
                Gizmos.color = guide.Color;
                Gizmos.DrawWireCube(new Vector3(center.x, center.y, 0f), new Vector3(width, height, 0f));

                Vector3 labelPos = rt.TransformPoint(new Vector3(center.x - width * 0.5f, center.y + height * 0.5f, 0f));
                var style = new GUIStyle(UnityEditor.EditorStyles.boldLabel);
                style.normal.textColor = guide.Color;
                UnityEditor.Handles.Label(labelPos, "  " + guide.Label, style);
            }
        }
#endif
    }
}
