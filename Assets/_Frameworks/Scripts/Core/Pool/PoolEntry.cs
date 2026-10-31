using System;
using UnityEngine;

namespace Core.Pool
{
    /// <summary>
    /// <see cref="ObjectPoolManager"/> 인스펙터에서 구성하는 풀 1개의 정의.
    /// Awake 시점에 이 정의대로 풀이 생성/등록된다.
    /// </summary>
    [Serializable]
    public class PoolEntry
    {
        [Tooltip("풀 조회 키. 비워두면 프리팹 이름을 그대로 사용한다. 코드에서 Get<T>(key) 로 꺼낼 때 이 값을 쓴다.")]
        [SerializeField] private string _key;

        [Tooltip("풀링할 프리팹. 서브클래스를 넣으면 런타임 타입이 그대로 유지된다.")]
        [SerializeField] private PooledObject _prefab;

        [Tooltip("풀 내부 배열의 초기 크기. 부족하면 2배씩 자동 확장된다.")]
        [SerializeField] private int _capacity = 16;

        [Tooltip("Awake 시점에 미리 생성해 둘 개수. 0이면 사전 생성하지 않는다.")]
        [SerializeField] private int _prewarmCount;

        [Tooltip("씬에 미리 배치해 둔 오브젝트들. 풀 루트 하위로 옮겨져 대기 상태로 등록된다.")]
        [SerializeField] private PooledObject[] _bakedObjects;

        public PooledObject Prefab => _prefab;
        public int Capacity => Mathf.Max(1, _capacity);
        public int PrewarmCount => Mathf.Max(0, _prewarmCount);
        public PooledObject[] BakedObjects => _bakedObjects;

        /// <summary>키가 비어 있으면 프리팹 이름을 키로 사용한다. 프리팹이 없으면 null.</summary>
        public string ResolvedKey
        {
            get
            {
                if (!string.IsNullOrEmpty(_key)) return _key;
                return _prefab != null ? _prefab.name : null;
            }
        }
    }
}