using UnityEngine;

namespace Core.Config
{
    /// <summary>
    /// 설정 카테고리 베이스. 카테고리마다 서브클래스 1개 + Resources/Config 에 에셋 1개를 두고
    /// <see cref="ConfigManager"/> 의 리스트에 연결한다.
    /// 대시보드(Playworks)에 노출할 필드만 public + [LunaPlaygroundField] (컨벤션 예외),
    /// 나머지 필드는 인스펙터에서만 정하는 정적 튜닝 값이다.
    /// </summary>
    public abstract class ConfigAsset : ScriptableObject
    {
    }
}
