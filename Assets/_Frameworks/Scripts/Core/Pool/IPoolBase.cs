using UnityEngine;

namespace Core.Pool
{
    public interface IPoolBase
    {
        /// <summary>풀 오브젝트들이 대기하는 부모 Transform.</summary>
        Transform Root { get; }

        PooledObject Get();
        void Return(PooledObject obj);
        void Prewarm(int count);
        void Prebake(PooledObject obj);
        void Clear();
    }
}