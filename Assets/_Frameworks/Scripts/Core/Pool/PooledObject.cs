using System;
using System.Collections;
using UnityEngine;
using Utils;

namespace Core.Pool
{
    public class PooledObject : MonoBehaviour, IPoolObject
    {
        public event Action OnPoolAction;
        public IPoolBase OwnPool { get; set; }
        public Transform Parent { get; set; }

        /// <summary>풀에서 꺼내져 사용 중인지. 반환되면 false.</summary>
        public bool IsRented { get; private set; }

        private Vector3 _initLocalPosition;
        private Quaternion _initLocalRotation;
        private Vector3 _initLocalScale;

        // 자식 포함 IPoolCallbacks 구현체. 첫 대여 시 한 번 수집한다
        private IPoolCallbacks[] _callbacks;
        // 지연 반환이 그 사이 재대여된 인스턴스를 반환하지 않도록 대여마다 올린다
        private int _rentVersion;

        protected virtual void Awake()
        {
            _initLocalPosition = transform.localPosition;
            _initLocalRotation = transform.localRotation;
            _initLocalScale = transform.localScale;
        }

        public virtual void OnGenerate()
        {
            transform.SetParent(Parent, false);
        }

        public virtual void OnGet()
        {
            gameObject.SetActive(true);
        }

        public void OnReturn()
        {
            gameObject.SetActive(false);
            transform.SetParent(Parent, false);
            transform.localPosition = _initLocalPosition;
            transform.localRotation = _initLocalRotation;
            transform.localScale = _initLocalScale;
        }

        public void OnTerminate() { }

        public virtual void ReturnSelf()
        {
            if (OwnPool != null)
                OwnPool.Return(this);
            else
                Destroy(gameObject);
        }

        /// <summary>
        /// 지정 시간 후 반환한다 (Time.timeScale 영향을 받아 일시정지 중에는 멈춤).
        /// 그 사이 반환 후 다시 대여됐다면 새 대여분은 반환하지 않는다.
        /// </summary>
        public void ReturnSelf(float delaySeconds)
        {
            if (delaySeconds <= 0f)
            {
                ReturnSelf();
                return;
            }

            StartCoroutine(ReturnDelayedCo(delaySeconds, _rentVersion));
        }

        public void InvokePoolAction() => OnPoolAction?.Invoke();
        public void ReleasePoolAction() => OnPoolAction = null;

        /// <summary>ObjectPool.Get 이 OnGet 직후 호출한다.</summary>
        internal void NotifyRented()
        {
            IsRented = true;
            _rentVersion++;

            var callbacks = GetCallbacks();
            for (int i = 0; i < callbacks.Length; i++)
                callbacks[i].OnRent();
        }

        /// <summary>ObjectPool.Return 이 OnReturn 직전 호출한다.</summary>
        internal void NotifyReturned()
        {
            IsRented = false;

            var callbacks = GetCallbacks();
            for (int i = 0; i < callbacks.Length; i++)
                callbacks[i].OnReturn();
        }

        private IPoolCallbacks[] GetCallbacks()
        {
            if (_callbacks == null)
                _callbacks = GetComponentsInChildren<IPoolCallbacks>(true);

            return _callbacks;
        }

        private IEnumerator ReturnDelayedCo(float delaySeconds, int rentVersion)
        {
            yield return CoroutineUtils.WaitForSeconds(delaySeconds);

            if (IsRented && _rentVersion == rentVersion)
                ReturnSelf();
        }
    }
}
