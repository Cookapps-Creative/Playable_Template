using UnityEngine;

namespace Core
{
    /// <summary>
    /// 씬 카메라 스택의 Base 카메라(MainCamera)에 부착되는 씬 종속 싱글턴 매니저.
    /// 씬 고유의 카메라 동작은 서브클래스에서 구현한다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [PlacedInScene]
    public abstract class BaseCameraManager<T> : SingletonBehaviour<T> where T : BaseCameraManager<T>
    {
        public Camera MainCamera { get; private set; }

        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            MainCamera = GetComponent<Camera>();
        }

        #endregion
    }
}
