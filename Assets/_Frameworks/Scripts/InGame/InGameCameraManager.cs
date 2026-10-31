using Core;
using Utils;

namespace InGame
{
    public class InGameCameraManager : BaseCameraManager<InGameCameraManager>
    {
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[InGameCameraManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[InGameCameraManager::OnDestroy]");
        }

        #endregion
    }
}
