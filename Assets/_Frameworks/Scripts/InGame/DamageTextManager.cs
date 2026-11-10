using UnityEngine;
using Core;
using Utils;

namespace InGame
{
    /// <summary>
    /// [템플릿] 데미지 텍스트 매니저. 인스펙터 설정이 없어 씬 배치 없이 Singletons.Get 으로 자동 생성된다.
    /// 풀 키·연출 등 설정이 생기면 [PlacedInScene] 을 붙이고 씬에 배치한다.
    /// </summary>
    public class DamageTextManager : SingletonBehaviour<DamageTextManager>
    {
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[DamageTextManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[DamageTextManager::OnDestroy]");
        }

        #endregion
    }
}
