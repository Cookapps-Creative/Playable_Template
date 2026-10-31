using UnityEditor;
using Core.Localization;

namespace Utils
{
    /// <summary>LocalizedUIImage 인스펙터. 스프라이트 테이블(LocalSprite)에서 테이블 / Key 를 고른다.</summary>
    [CustomEditor(typeof(LocalizedUIImage))]
    public class LocalizedUIImageEditor : LocalizedComponentEditor<LocalSprite>
    {
        protected override string TargetFieldName => "_targetImage";
        protected override string DefaultTableName => LocalSprite.DefaultTableName;
        protected override string ValueFieldName => "Sprite";
    }
}
