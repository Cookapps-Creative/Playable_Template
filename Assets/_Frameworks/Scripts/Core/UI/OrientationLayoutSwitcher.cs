using UnityEngine;

namespace Core.UI
{
    /// <summary>
    /// 세로/가로용 레이아웃 루트를 화면 방향에 맞춰 바꿔 켠다 (OrientationWatcher 구독).
    /// 한쪽만 지정하면 그 루트는 해당 방향에서만 켜진다. 반응형 앵커만으로 부족한 화면(배치가 아예 다른 경우)에 쓴다.
    /// </summary>
    public class OrientationLayoutSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject _portraitRoot;
        [SerializeField] private GameObject _landscapeRoot;

        #region LifeCycle

        private void OnEnable()
        {
            Singletons.Get<OrientationWatcher>().Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            OrientationWatcher watcher;
            if (Singletons.TryGet(out watcher))
                watcher.Changed -= Apply;
        }

        #endregion

        private void Apply()
        {
            bool isPortrait = Singletons.Get<OrientationWatcher>().IsPortrait;
            if (_portraitRoot != null) _portraitRoot.SetActive(isPortrait);
            if (_landscapeRoot != null) _landscapeRoot.SetActive(!isPortrait);
        }
    }
}
