using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;
using Core.Config;

namespace Core
{
    /// <summary>
    /// 설정 에셋(<see cref="ConfigAsset"/>) 레지스트리. 값 자체는 각 카테고리 ScriptableObject 가 가진다.
    /// 새 카테고리: ConfigAsset 서브클래스 작성 → Resources/Config 에 에셋 생성 → 씬의 _configs 에 연결.
    /// 씬에서 참조돼야 Luna 빌드에 포함되고 [LunaPlaygroundField] 가 대시보드에 노출된다.
    /// 다른 매니저는 Awake 가 아니라 Start 이후(또는 첫 사용 시점)에 읽는다. Awake 에서 읽어야 하면
    /// Singletons.TryGet 으로 받아 null 이면 기본값을 쓴다.
    /// </summary>
    [PlacedInScene]
    public class ConfigManager : SingletonBehaviour<ConfigManager>
    {
        [Tooltip("설정 에셋 목록. 씬에서 참조돼야 Luna 빌드·대시보드에 포함된다")]
        [SerializeField] private List<ConfigAsset> _configs = new List<ConfigAsset>();

        private readonly Dictionary<Type, ConfigAsset> _byType = new Dictionary<Type, ConfigAsset>();

        #region LifeCycle

        protected override bool PersistAcrossScenes => true;

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();

            for (int i = 0; i < _configs.Count; i++)
            {
                if (_configs[i] == null) continue;
                _byType[_configs[i].GetType()] = _configs[i];
            }

            Log.Info($"[ConfigManager::Awake] {_byType.Count} config(s)");
        }

        #endregion

        #region API

        /// <summary>카테고리 에셋 조회. 리스트에 없으면 에러 로그 + null.</summary>
        public T Get<T>() where T : ConfigAsset
        {
            ConfigAsset asset;
            if (_byType.TryGetValue(typeof(T), out asset))
                return (T)asset;

            Log.Error($"[ConfigManager::Get] {typeof(T).Name} 이 _configs 에 없습니다.");
            return null;
        }

        #endregion
    }
}
