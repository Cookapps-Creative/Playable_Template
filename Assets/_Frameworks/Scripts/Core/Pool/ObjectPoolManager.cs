using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace Core.Pool
{
    /// <summary>
    /// 모든 오브젝트 풀을 한곳에서 소유/관리한다.
    /// 풀은 인스펙터의 Pool Entries 로 구성하는 것이 기본이고, 런타임 CreatePool 도 병행 사용 가능하다.
    /// 모든 풀은 string 키 하나로 식별된다.
    /// </summary>
    [PlacedInScene]
    public class ObjectPoolManager : SingletonBehaviour<ObjectPoolManager>
    {
        private const string PoolRootSuffix = "_POOL";

        [Header("Pools")]
        [Tooltip("Awake 시점에 자동으로 생성되는 풀 목록.")]
        [SerializeField] private List<PoolEntry> _poolEntries = new List<PoolEntry>();

        private readonly Dictionary<string, IPoolBase> _pools = new Dictionary<string, IPoolBase>();
        
        #region LifeCycle

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            // 중복 인스턴스는 OnSingletonAwake 가 호출되지 않으므로 별도 확인이 필요 없다.
            BuildInspectorPools();

            Log.Info($"[ObjectPoolManager::Awake] {_pools.Count} pool(s) built from inspector.");
        }

        protected override void OnSingletonDestroy()
        {
            base.OnSingletonDestroy();

            ClearAll();
            Log.Info("[ObjectPoolManager::OnDestroy]");
        }

        #endregion

        #region Inspector Build

        /// <summary>
        /// 인스펙터에 등록된 <see cref="PoolEntry"/> 들로 풀을 생성/워밍업/베이킹한다.
        /// 프리팹을 직접 참조하므로 ResourceManager 등 다른 매니저의 초기화 순서에 의존하지 않는다.
        /// </summary>
        private void BuildInspectorPools()
        {
            if (_poolEntries == null) return;

            for (int i = 0; i < _poolEntries.Count; i++)
            {
                var entry = _poolEntries[i];
                if (entry == null || entry.Prefab == null)
                {
                    Log.Warning($"[ObjectPoolManager::BuildInspectorPools] Entry[{i}] has no prefab. Skipped.");
                    continue;
                }

                var key = entry.ResolvedKey;
                if (_pools.ContainsKey(key))
                {
                    Log.Warning($"[ObjectPoolManager::BuildInspectorPools] Entry[{i}] key '{key}' is duplicated. Skipped.");
                    continue;
                }

                var pool = RegisterPool(key, entry.Prefab, entry.Capacity);
                pool.Prewarm(entry.PrewarmCount);

                PrebakeAll(pool, entry.BakedObjects);
            }
        }

        #endregion

        #region Create

        /// <summary>
        /// Resources 폴더 경로로 프리팹을 로드하여 풀 생성. 풀 키는 resourcePath 가 된다.
        /// </summary>
        public ObjectPool CreatePool<T>(string resourcePath, int capacity = 16) where T : PooledObject
        {
            var resources = Singletons.Get<ResourceManager>();
            var prefab = resources != null ? resources.Load<T>(resourcePath) : null;
            if (prefab == null)
            {
                Log.Error($"[ObjectPoolManager::CreatePool] Prefab not found at {resourcePath}.");
                return null;
            }

            return CreatePool(resourcePath, prefab, capacity);
        }

        /// <summary>
        /// 프리팹 이름을 키로 사용해 풀 생성. 풀 루트 오브젝트 이름은 "{prefab.name}_POOL".
        /// </summary>
        public ObjectPool CreatePool(PooledObject prefab, int capacity = 16)
        {
            if (prefab == null)
            {
                Log.Error("[ObjectPoolManager::CreatePool] Prefab is null.");
                return null;
            }

            return CreatePool(prefab.name, prefab, capacity);
        }

        /// <summary>
        /// string 키로 풀 생성. 풀 루트 오브젝트 이름은 "{key}_POOL".
        /// </summary>
        public ObjectPool CreatePool(string key, PooledObject prefab, int capacity = 16)
        {
            if (prefab == null)
            {
                Log.Error($"[ObjectPoolManager::CreatePool] Prefab for '{key}' is null.");
                return null;
            }

            if (_pools.TryGetValue(key, out var exist))
            {
                Log.Warning($"[ObjectPoolManager::CreatePool] Pool '{key}' already exists.");
                return exist as ObjectPool;
            }

            return RegisterPool(key, prefab, capacity);
        }

        /// <summary>
        /// 풀 인스턴스 생성 + 루트 생성 + 등록. 인스펙터 경로와 런타임 경로가 공유한다.
        /// </summary>
        private ObjectPool RegisterPool(string key, PooledObject prefab, int capacity)
        {
            var poolRoot = CreatePoolRoot(key);
            var pool = new ObjectPool(prefab, poolRoot, capacity);

            _pools[key] = pool;
            return pool;
        }

        private Transform CreatePoolRoot(string name)
        {
            var go = new GameObject(name + PoolRootSuffix);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        #endregion

        #region Prewarm / Prebake

        /// <summary>
        /// 풀을 미리 워밍업: count개의 오브젝트를 생성 후 즉시 반환해 대기 상태로 유지.
        /// CreatePool 이후에 호출.
        /// </summary>
        public void Prewarm(string key, int count)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                Log.Error($"[ObjectPoolManager::Prewarm] Pool '{key}' not found. Call CreatePool first.");
                return;
            }

            pool.Prewarm(count);
        }

        /// <summary>
        /// 씬에 미리 배치된 오브젝트들을 풀에 등록 (베이킹). 풀 루트의 자식으로 재배치된다.
        /// CreatePool 이후에 호출.
        /// </summary>
        public void Prebake(string key, PooledObject[] bakedObjects)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                Log.Error($"[ObjectPoolManager::Prebake] Pool '{key}' not found. Call CreatePool first.");
                return;
            }

            PrebakeAll(pool, bakedObjects);
        }

        private static void PrebakeAll(IPoolBase pool, PooledObject[] bakedObjects)
        {
            if (bakedObjects == null) return;

            for (int i = 0; i < bakedObjects.Length; i++)
            {
                var obj = bakedObjects[i];
                if (obj == null) continue;

                obj.Parent = pool.Root;
                obj.OwnPool = pool;
                obj.transform.SetParent(pool.Root, false);
                obj.gameObject.SetActive(false);
                pool.Prebake(obj);
            }
        }

        #endregion

        #region Get

        /// <summary>
        /// 풀에서 오브젝트 꺼내기. T 는 반환 타입 캐스팅에만 쓰이며, 풀 식별은 key 로만 한다.
        /// </summary>
        public T Get<T>(string key) where T : PooledObject
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                Log.Error($"[ObjectPoolManager::Get] Pool '{key}' not found.");
                return null;
            }

            var obj = pool.Get();
            if (obj == null) return null;

            var typed = obj as T;
            if (typed != null) return typed;

            // 캐스팅에 실패하면 꺼낸 오브젝트가 유실되지 않도록 즉시 풀에 되돌린다.
            Log.Error($"[ObjectPoolManager::Get] Type mismatch on '{key}': pool holds {obj.GetType().Name}, requested {typeof(T).Name}.");
            pool.Return(obj);
            return null;
        }

        #endregion

        #region Remove

        /// <summary>
        /// 특정 풀 제거
        /// </summary>
        public void RemovePool(string key)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                Log.Warning($"[ObjectPoolManager::RemovePool] Pool '{key}' not found.");
                return;
            }

            pool.Clear();
            DestroyPoolRoot(pool);
            _pools.Remove(key);
        }

        /// <summary>
        /// 모든 풀 제거
        /// </summary>
        public void ClearAll()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Clear();
                DestroyPoolRoot(pool);
            }

            _pools.Clear();
        }

        private void DestroyPoolRoot(IPoolBase pool)
        {
            if (pool.Root != null)
                Destroy(pool.Root.gameObject);
        }

        #endregion

        /// <summary>풀별 사용 현황을 로그로 출력한다 (에디터 전용, Capacity·Prewarm 튜닝용).</summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void LogStats()
        {
            foreach (var pair in _pools)
            {
                var pool = pair.Value as ObjectPool;
                if (pool == null) continue;

                Log.Info($"[ObjectPoolManager::LogStats] {pair.Key}: created={pool.CreatedCount} active={pool.ActiveCount} " +
                            $"peak={pool.PeakActiveCount} inactive={pool.Count}");
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Log Pool Stats")]
        private void LogStatsFromMenu() => LogStats();

        private void OnValidate()
        {
            if (_poolEntries == null) return;

            var seen = new HashSet<string>();
            for (int i = 0; i < _poolEntries.Count; i++)
            {
                var entry = _poolEntries[i];
                if (entry == null || entry.Prefab == null) continue;

                if (!seen.Add(entry.ResolvedKey))
                    Log.Warning($"[ObjectPoolManager] Pool Entries[{i}] 의 키 '{entry.ResolvedKey}' 가 중복됩니다.");
            }
        }
#endif
    }
}
