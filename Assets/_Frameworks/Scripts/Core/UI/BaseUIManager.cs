using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Utils;

namespace Core.UI
{
    /// <summary>
    /// UI 매니저 공통 베이스. 열린 UI 는 열린 순서대로 보관하고 마지막 항목을 가장 앞(front)으로 본다.
    /// 닫힌 UI 는 파괴하지 않고 ClosedUITransform 아래에 비활성으로 두었다가 다음 OpenUI 때 재사용한다.
    /// </summary>
    [PlacedInScene]
    public abstract class BaseUIManager<T> : SingletonBehaviour<T> where T : BaseUIManager<T>
    {
        /// <summary>
        /// UI 가 붙는 부모. 캔버스가 아니라 캔버스 하위 SafeAreaPanel 을 가리킨다.
        /// </summary>
        [Header("Default Settings")]
        [FormerlySerializedAs("UICanvasTransform")]
        public Transform UIRootTransform;
        public Transform ClosedUITransform;
        public Camera UICamera;

        // 열린 순서대로 보관. 마지막이 가장 앞에 보이는 UI. 직접 비활성화·파괴된 항목은 조회 시 정리한다
        private readonly List<BaseUI> _openUIs = new List<BaseUI>();
        private readonly Dictionary<Type, BaseUI> _closedUIPool = new Dictionary<Type, BaseUI>();

    #if UNITY_EDITOR
        /// <summary>
        /// 에디터 전용 초기화 (씬의 UI 루트·닫힌 UI 루트·UI 카메라 연결)
        /// </summary>
        public virtual void Init(Transform uiRootTransform, Transform closedUITransform, Camera uiCamera)
        {
            UIRootTransform = uiRootTransform;
            ClosedUITransform = closedUITransform;
            UICamera = uiCamera;
        }
    #endif

        /// <summary>
        /// 특정 UI 를 연다. 이미 열려 있으면 경고 후 그 인스턴스를 반환하고, 로드 실패 시 null.
        /// </summary>
        public TUI OpenUI<TUI>(BaseUIData uiData) where TUI : BaseUI
        {
            Type uiType = typeof(TUI);

            Log.Info($"[{typeof(T).Name}::OpenUI] {uiType}");

            TUI openUI = GetActiveUI<TUI>();
            if (openUI != null)
            {
                Log.Warning($"[{typeof(T).Name}::OpenUI] {uiType} is already open.");
                return openUI;
            }

            var ui = GetOrCreateUI<TUI>();
            if (ui == null)
            {
                Log.Error($"[{typeof(T).Name}::OpenUI] {uiType} does not exists.");
                return null;
            }

            ui.Init(UIRootTransform);
            ui.transform.SetAsLastSibling();
            ui.gameObject.SetActive(true);
            _openUIs.Add(ui);

            ui.SetInfo(uiData);
            ui.ShowUI();

            return (TUI)ui;
        }

        /// <summary>
        /// UI 를 매니저에 반납한다 (비활성화 후 ClosedUITransform 으로 이동).
        /// 씬별 UI 베이스(InGameUI 등)의 CloseUI 가 호출한다. 게임 코드는 ui.CloseUI() 를 쓴다.
        /// </summary>
        public void CloseUI(BaseUI ui)
        {
            if (ui == null) return;

            Log.Info($"[{typeof(T).Name}::CloseUI] {ui.GetType()}");

            _openUIs.Remove(ui);
            ui.gameObject.SetActive(false);
            ui.transform.SetParent(ClosedUITransform, false);
            _closedUIPool[ui.GetType()] = ui;
        }

        /// <summary>
        /// 현재 열려있는 UI중 특정 UI를 반환
        /// </summary>
        public TUI GetActiveUI<TUI>() where TUI : BaseUI
        {
            RemoveClosedUIs();
            for (int i = 0; i < _openUIs.Count; i++)
            {
                if (_openUIs[i].GetType() == typeof(TUI))
                    return (TUI)_openUIs[i];
            }

            return null;
        }

        /// <summary>
        /// 현재 열려있는 UI가 있는지 여부를 반환
        /// </summary>
        public bool ExistsOpenUI() => GetCurrentFrontUI() != null;

        /// <summary>
        /// 현재 열려있는 UI중 가장 나중(가장 위)에 열린 UI를 반환
        /// </summary>
        public BaseUI GetCurrentFrontUI()
        {
            RemoveClosedUIs();
            return _openUIs.Count > 0 ? _openUIs[_openUIs.Count - 1] : null;
        }

        /// <summary>
        /// 현재 열려있는 UI중 가장 나중(가장 위)에 열린 UI를 닫음
        /// </summary>
        public void CloseCurrentFrontUI()
        {
            var frontUI = GetCurrentFrontUI();
            if (frontUI == null)
            {
                Log.Warning($"[{typeof(T).Name}::CloseCurrentFrontUI] Current front UI is null.");
                return;
            }

            CloseByUI(frontUI, false);
        }

        /// <summary>
        /// 현재 열려있는 모든 UI를 닫음. 각 UI 의 OnClose 이벤트는 호출하지 않는다.
        /// </summary>
        public void CloseAllUI()
        {
            RemoveClosedUIs();
            for (int i = _openUIs.Count - 1; i >= 0; i--)
            {
                if (i < _openUIs.Count)
                    CloseByUI(_openUIs[i], true);
            }
        }

        // UI 쪽 CloseUI 를 거쳐 닫아 구독 해제(Disposables)·OnClose 처리를 보장한다.
        // 씬별 베이스를 거치지 않고 BaseUI 를 직접 상속한 UI 는 반납되지 않으므로 여기서 마저 반납한다
        private void CloseByUI(BaseUI ui, bool isCloseAll)
        {
            ui.CloseUI(isCloseAll);
            if (_openUIs.Contains(ui))
                CloseUI(ui);
        }

        private BaseUI GetOrCreateUI<TUI>() where TUI : BaseUI
        {
            Type uiType = typeof(TUI);

            BaseUI closedUI;
            if (_closedUIPool.TryGetValue(uiType, out closedUI))
            {
                _closedUIPool.Remove(uiType);
                if (closedUI != null)
                    return closedUI;
            }

            var uiObjPrefab = Singletons.Get<ResourceManager>().Load<GameObject>($"UI/{uiType.Name}");
            if (uiObjPrefab == null)
                return null;

            return Instantiate(uiObjPrefab, UIRootTransform, false).GetComponent<BaseUI>();
        }

        private IEnumerator RefreshSortingNextFrame(BaseUI ui)
        {
            yield return null;
            if (ui == null || !ui.gameObject.activeInHierarchy) yield break;

            foreach (var canvas in ui.GetComponentsInChildren<Canvas>())
            {
                if (!canvas.enabled) continue;
                canvas.enabled = false;
                canvas.enabled = true;
            }
        }

        // 직접 비활성화됐거나 파괴된 UI 를 목록에서 뺀다
        private void RemoveClosedUIs()
        {
            _openUIs.RemoveAll(ui => ui == null || !ui.gameObject.activeSelf);
        }
        
        #region Optimization

        /// <summary>
        /// 열기 전에 미리 만들어 닫힌 상태로,
        /// 첫 OpenUI의 생성 비용을 한가한 시점에 진행할 수 있도록
        /// </summary>
        /// <typeparam name="TUI"></typeparam>
        /// <returns></returns>
        public TUI Preload<TUI>() where TUI : BaseUI
        {
            TUI openUI = GetActiveUI<TUI>();
            if (openUI != null)
                return openUI;
            
            var ui = GetOrCreateUI<TUI>();
            if (ui == null)
                return null;

            ui.gameObject.SetActive(false);
            ui.transform.SetParent(ClosedUITransform, false);
            _closedUIPool[typeof(TUI)] = ui;
            return (TUI)ui;
        }
        
        #endregion
    }
}
