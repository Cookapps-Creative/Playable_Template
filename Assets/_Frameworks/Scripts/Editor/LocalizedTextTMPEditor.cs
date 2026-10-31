using UnityEditor;
using Core.Localization;

namespace Utils
{
    /// <summary>LocalizedTextTMP 인스펙터. 문자열 테이블(LocalString)에서 테이블 / Key 를 고른다.</summary>
    [CustomEditor(typeof(LocalizedTextTMP))]
    public class LocalizedTextTMPEditor : LocalizedComponentEditor<LocalString>
    {
        protected override string TargetFieldName => "_targetText";
        protected override string DefaultTableName => LocalString.DefaultTableName;
        protected override string ValueFieldName => "Content";
    }
}
