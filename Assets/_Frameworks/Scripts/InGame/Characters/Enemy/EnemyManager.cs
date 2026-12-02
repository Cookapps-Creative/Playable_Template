using Core;
using Utils;

namespace InGame.Characters
{
    [PlacedInScene]
    public class EnemyManager : SingletonBehaviour<EnemyManager>
    {
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[EnemyManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[EnemyManager::OnDestroy]");
        }

        #endregion
    }
}
