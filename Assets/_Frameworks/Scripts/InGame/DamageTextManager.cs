using UnityEngine;
using Core;
using Utils;

namespace InGame
{
    [PlacedInScene]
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
