using Core;
using Utils;

namespace InGame.Characters
{
    [PlacedInScene]
    public class PlayerManager : SingletonBehaviour<PlayerManager>
    {
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[PlayerManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[PlayerManager::OnDestroy]");
        }

        #endregion
    }
}
