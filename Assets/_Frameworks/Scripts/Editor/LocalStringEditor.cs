using UnityEditor;
using UnityEngine;
using Core.Localization;

namespace Utils
{
    /// <summary>
    /// 문자열 테이블(LocalString) 그리드 인스펙터. 값 셀은 여러 줄 입력이 가능한 텍스트 영역이다.
    /// </summary>
    [CustomEditor(typeof(LocalString))]
    public class LocalStringEditor : LocalizationTableEditor
    {
        protected override string ValueFieldName => "Content";

        protected override void DrawValueCell(SerializedProperty valueProp, float width)
        {
            valueProp.stringValue = EditorGUILayout.TextArea(valueProp.stringValue, EditorStyles.textArea, GUILayout.Width(width));
        }
    }
}
