using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace Core
{
    public class ResourceManager : SingletonBehaviour<ResourceManager>
    {
        private Dictionary<string, UnityEngine.Object> _cache = new Dictionary<string, UnityEngine.Object>();

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            Log.Info("[ResourceManager::Awake]");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            Log.Info("[ResourceManager::OnDestroy]");
        }

        #endregion

        /// <summary>
        /// 리소스를 동기 로드. 이미 캐시된 경우 캐시에서 반환
        /// Instantiate(Singletons.Get<ResourceManager>().Load<GameObject>("Cube"));
        /// </summary>
        public T Load<T>(string path) where T : UnityEngine.Object
        {
            if (_cache.TryGetValue(path, out var cached))
                return cached as T;

            var resource = Resources.Load<T>(path);
            if (resource == null)
            {
                Log.Error($"[ResourceManager::Load] {path} not found.");
                return null;
            }

            _cache[path] = resource;
            return resource;
        }

        /// <summary>
        /// 특정 리소스를 캐시에서 제거하고 언로드
        /// </summary>
        public void Unload(string path)
        {
            if (!_cache.TryGetValue(path, out var resource))
                return;

            _cache.Remove(path);
            if (resource is GameObject || resource is Component)
                return;
            
            Resources.UnloadAsset(resource);
        }

        /// <summary>
        /// 캐시된 모든 리소스를 제거하고 언로드
        /// </summary>
        public void UnloadAll()
        {
            _cache.Clear();
            Resources.UnloadUnusedAssets();
        }
    }
}
