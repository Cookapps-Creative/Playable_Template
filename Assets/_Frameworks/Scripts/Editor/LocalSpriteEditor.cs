using UnityEditor;
using UnityEngine;
using Core.Localization;

namespace Utils
{
    /// <summary>
    /// 스프라이트 테이블(LocalSprite) 그리드 인스펙터. 값 셀은 Sprite 오브젝트 필드다.
    /// </summary>
    [CustomEditor(typeof(LocalSprite))]
    public class LocalSpriteEditor : LocalizationTableEditor
    {
        protected override string ValueFieldName => "Sprite";

        protected override void DrawValueCell(SerializedProperty valueProp, float width)
        {
            EditorGUILayout.PropertyField(valueProp, GUIContent.none, GUILayout.Width(width));
        }
    }
}
