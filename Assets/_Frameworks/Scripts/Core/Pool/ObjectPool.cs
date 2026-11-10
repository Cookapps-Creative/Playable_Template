using System;
using UnityEngine;
using Utils;

namespace Core.Pool
{
    /// <summary>
    /// 단일 프리팹 전용 오브젝트 풀. 프리팹과 배치될 루트를 직접 들고 있어 외부 팩토리가 필요 없다.
    /// 인스펙터에서 풀을 구성할 수 있도록 제네릭이 아닌 <see cref="PooledObject"/> 기준으로 동작하며,
    /// 타입 캐스팅은 <see cref="ObjectPoolManager"/> 의 Get&lt;T&gt; 에서 처리한다.
    /// </summary>
    public class ObjectPool : IPoolBase
    {
        private const int GROW_FACTOR = 2;

        private readonly PooledObject _prefab;
        private readonly Transform _root;
        private PooledObject[] _pool;
        private int _size;
        private bool _isCleared;    // Clear 뒤에는 대여분이 돌아와도 보관하지 않고 파괴한다

        public PooledObject Prefab => _prefab;
        public Transform Root => _root;

        /// <summary>현재 풀에 대기 중인(반환된) 오브젝트 수.</summary>
        public int Count => _size;

        /// <summary>풀이 지금까지 생성한 인스턴스 수 (프리베이크 제외).</summary>
        public int CreatedCount { get; private set; }

        /// <summary>현재 대여 중인 인스턴스 수.</summary>
        public int ActiveCount { get; private set; }

        /// <summary>동시에 대여된 최대 인스턴스 수 (Capacity·Prewarm 튜닝용).</summary>
        public int PeakActiveCount { get; private set; }

        public ObjectPool(PooledObject prefab, Transform root, int defaultCapacity)
        {
            _prefab = prefab;
            _root = root;
            _pool = new PooledObject[Mathf.Max(1, defaultCapacity)];
            _size = 0;
        }

        public PooledObject Get()
        {
            if (_isCleared || _root == null)
            {
                Log.Error($"[ObjectPool::Get] Pool for '{(_prefab != null ? _prefab.name : "null")}' was cleared.");
                return null;
            }

            PooledObject obj;
            if (_size > 0)
            {
                obj = _pool[--_size];
                _pool[_size] = null;
            }
            else
            {
                if (_prefab == null)
                {
                    Log.Error("[ObjectPool::Get] Prefab is null.");
                    return null;
                }

                obj = UnityEngine.Object.Instantiate(_prefab, _root);
                obj.Parent = _root;
                obj.OwnPool = this;
                obj.OnGenerate();
                CreatedCount++;
            }

            obj.OnGet();

            ActiveCount++;
            PeakActiveCount = Mathf.Max(PeakActiveCount, ActiveCount);
            obj.NotifyRented();
            return obj;
        }

        public void Return(PooledObject obj)
        {
            if (obj == null)
                return;

            if (obj.OwnPool != null && obj.OwnPool != this)
            {
                Log.Warning($"[ObjectPool::Return] '{obj.name}' belongs to another pool. Ignored.");
                return;
            }

            // 같은 인스턴스가 두 번 들어가면 다음 Get 에서 두 곳에 동시에 나간다
            if (!obj.IsRented)
            {
                Log.Warning($"[ObjectPool::Return] '{obj.name}' is already returned. Ignored.");
                return;
            }

            obj.NotifyReturned();
            ActiveCount = Mathf.Max(0, ActiveCount - 1);

            // 풀이 제거된 뒤 돌아온 대여분 — 보관할 루트가 없으니 파괴한다 (파괴된 Transform 접근 방지)
            if (_isCleared || _root == null)
            {
                obj.OwnPool = null;
                UnityEngine.Object.Destroy(obj.gameObject);
                return;
            }

            obj.OnReturn();
            Enqueue(obj);
        }

        /// <summary>
        /// 에디터에서 미리 생성된 오브젝트를 풀에 직접 등록 (OnReturn 호출 없음)
        /// </summary>
        public void Prebake(PooledObject obj)
        {
            if (obj == null) return;

            Enqueue(obj);
        }

        /// <summary>
        /// 풀을 미리 워밍업: count개의 오브젝트를 생성 후 즉시 반환해 대기 상태로 유지.
        /// </summary>
        public void Prewarm(int count)
        {
            if (count <= 0) return;

            var temp = new PooledObject[count];
            for (int i = 0; i < count; i++)
                temp[i] = Get();
            for (int i = 0; i < count; i++)
                Return(temp[i]);
        }

        /// <summary>
        /// 대기 중인 인스턴스를 모두 파괴한다. 대여 중인 인스턴스는 돌아올 때 파괴되고, 이후 Get 은 null 을 돌려준다.
        /// </summary>
        public void Clear()
        {
            for (int i = 0; i < _size; i++)
            {
                if (_pool[i] == null) continue;

                _pool[i].OnTerminate();
                UnityEngine.Object.Destroy(_pool[i].gameObject);
                _pool[i] = null;
            }

            _size = 0;
            ActiveCount = 0;
            _isCleared = true;
        }

        private void Enqueue(PooledObject obj)
        {
            if (_size >= _pool.Length)
            {
                PooledObject[] grown = new PooledObject[_pool.Length * GROW_FACTOR];
                Array.Copy(_pool, grown, _pool.Length);
                _pool = grown;
            }

            _pool[_size++] = obj;
        }
    }
}
