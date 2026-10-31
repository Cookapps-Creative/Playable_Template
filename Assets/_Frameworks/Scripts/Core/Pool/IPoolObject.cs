using UnityEngine;

namespace Core.Pool
{
    public interface IPoolObject
    {
        IPoolBase OwnPool { get; set; }
        void OnGenerate();
        void OnGet();
        void OnReturn();
        void OnTerminate();
    }
}