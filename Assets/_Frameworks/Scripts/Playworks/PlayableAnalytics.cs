using System.Collections.Generic;
using EventType = Luna.Unity.Analytics.EventType;
using Utils;

namespace Playworks
{
    /// <summary>
    /// 게임 퍼널 통합 이벤트. 각 값이 어떤 채널(Luna / AppLovin)로 나가는지는
    /// <see cref="PlayableAnalytics"/> 의 매핑 테이블에 정의된다.
    /// </summary>
    public enum PlayableAnalyticsEvent
    {
        GameStart,
        Progress25,
        Progress50,
        Progress75,
        Cleared,
        Failed,
        Retry,
        EndCardShown,
        TutorialStart,
        TutorialComplete,
    }

    /// <summary>
    /// AppLovin Playable Analytics 의 사전 정의 챌린지 이벤트.
    /// <c>Luna.Unity.Analytics.Applovin.LogChallenge*()</c> 메서드와 1:1 매핑.
    ///
    /// 여기 포함되지 않는 이벤트:
    ///   - <c>LOADING</c> / <c>LOADED</c> / <c>CTA_CLICKED</c> — Luna SDK 가 광고 로딩/클릭 시점에 자동 송출
    ///   - <c>DISPLAYED</c> — Luna 유료 AppLovin 타겟 빌드는 자동, 무료 unityads 빌드는 HTML 후처리 단계에서
    ///     <c>luna:started</c> 이벤트에 바인딩해 발화시켜야 함 (자세한 내용은 playable:playworks-analytics 스킬 참고)
    /// </summary>
    public enum ApplovinEvent
    {
        ChallengeStarted,
        ChallengePass25,
        ChallengePass50,
        ChallengePass75,
        ChallengeSolved,
        ChallengeFailed,
        ChallengeRetry,
    }

    /// <summary>
    /// 광고 분석 이벤트 통합 진입점. 두 채널을 한 곳에서 호출:
    ///   - Luna 대시보드 (<see cref="TrackLuna(Luna.Unity.Analytics.EventType, int)"/> / <see cref="TrackLuna(string, int)"/>)
    ///   - Applovin Playable Analytics (<see cref="TrackApplovin"/>)
    ///
    /// 두 채널은 서로 다른 종착지를 가진 별개 흐름이며, 활성 조건이 캠페인 투입 경로에 따라 달라진다:
    ///   - TrackLuna: Playworks 웹사이트를 통해 광고 네트워크에 캠페인 투입 시 Playworks 통계 대시보드로 수집
    ///   - TrackApplovin: AppLovin 대시보드에 빌드 결과 HTML 을 직접 업로드해 캠페인 투입 시 AppLovin Playable Analytics 로 수집
    ///
    /// 사내 워크플로우는 광고 네트워크 대시보드에 직접 투입하는 방식만 사용하므로, 실제 통계는 TrackApplovin
    /// 경로에서만 수집된다. 다만 향후 Playworks 직접 투입 경로를 병행할 가능성에 대비해 두 채널을 모두
    /// 호출 지점에 박아두는 것을 표준으로 한다. (자세한 내용은 playable:playworks-analytics 스킬 참고)
    ///
    /// 무료 플랜의 unityads 빌드는 <c>Luna.Unity.Analytics.Applovin</c> 네임스페이스가 빈 stub 으로만 존재하므로,
    /// AppLovin 캠페인에 직접 투입하기 전에 <b>HTML 후처리로 7개 LogChallenge* 메서드를 주입</b>해야 한다.
    /// 후처리 없이 투입하면 TrackApplovin 호출이 빈 stub 으로 떨어져 통계 미수집 + 런타임 에러.
    /// </summary>
    public static class PlayableAnalytics
    {
        #region Unity Ads(Luna)

        /// <summary>
        /// Luna 대시보드용 사전 정의 이벤트. Playworks 웹사이트를 통해 캠페인을 투입한 경우에만 통계로 이어진다
        /// (사내 워크플로우에선 사용하지 않는 경로 — 표준 호출은 유지하되 실제 통계는 TrackApplovin 쪽에서 잡힘).
        /// value 는 임계값 형태로 사용 — 매번 다른 값을 넣으면 unique 이벤트 한도 초과.
        /// (Luna 한도: 세션당 256 events, 동일 이름당 32 events)
        /// </summary>
        public static void TrackLuna(Luna.Unity.Analytics.EventType type, int value = 0)
        {
            Log.Info($"[PlayableAnalytics::TrackLuna] {type}={value}");
            Luna.Unity.Analytics.LogEvent(type, value);
        }

        /// <summary>
        /// Luna 커스텀 string 이벤트. 사전 정의 EventType 에 없는 진행도 마커(예: ChallengePass25/50/75)를 AppLovin 이름과
        /// 1:1 매칭해 발화할 때 사용. 활성 조건은 사전 정의 오버로드와 동일 (Playworks 웹사이트 투입 경로에서만 통계 수집).
        /// 한도는 사전 정의와 동일 — 동일 이름당 32 events / 세션당 256 events. value 는 임계값 카테고리 권장.
        /// </summary>
        public static void TrackLuna(string eventName, int value = 0)
        {
            Log.Info($"[PlayableAnalytics::TrackLuna] {eventName}={value}");
            Luna.Unity.Analytics.LogEvent(eventName, value);
        }

        #endregion

        #region Applovin

        /// <summary>
        /// Applovin 챌린지 이벤트 발화. enum 값에 따라 대응되는 <c>Luna.Unity.Analytics.Applovin.LogChallenge*()</c> 호출.
        /// AppLovin 대시보드에 빌드 결과 HTML 을 직접 업로드해 캠페인 투입한 경우 AppLovin Playable Analytics 로 수집 — 사내
        /// 워크플로우의 실질적 분석 채널. 단, 무료 unityads 빌드는 LogChallenge* 가 빈 stub 이므로 <b>HTML 후처리로 7개 메서드를
        /// 실제 구현으로 채워넣어야</b> 정상 동작 (후처리 없이 호출 시 런타임 에러 가능).
        /// </summary>
        public static void TrackApplovin(ApplovinEvent type)
        {
            Log.Info($"[PlayableAnalytics::TrackAppLovin] {type}");
            switch (type)
            {
                case ApplovinEvent.ChallengeStarted: Luna.Unity.Analytics.Applovin.LogChallengeStarted(); break;
                case ApplovinEvent.ChallengePass25:  Luna.Unity.Analytics.Applovin.LogChallengePass25();  break;
                case ApplovinEvent.ChallengePass50:  Luna.Unity.Analytics.Applovin.LogChallengePass50();  break;
                case ApplovinEvent.ChallengePass75:  Luna.Unity.Analytics.Applovin.LogChallengePass75();  break;
                case ApplovinEvent.ChallengeSolved:  Luna.Unity.Analytics.Applovin.LogChallengeSolved();  break;
                case ApplovinEvent.ChallengeFailed:  Luna.Unity.Analytics.Applovin.LogChallengeFailed();  break;
                case ApplovinEvent.ChallengeRetry:   Luna.Unity.Analytics.Applovin.LogChallengeRetry();   break;
            }
        }

        #endregion

        #region Unified

        /// <summary>이벤트 1개가 발화할 채널 정의. Luna 는 사전정의(EventType) 또는 커스텀 string 중 하나, AppLovin 은 선택.</summary>
        private readonly struct Mapping
        {
            public readonly EventType? LunaType;   // 사전 정의 이벤트
            public readonly string LunaName;       // 커스텀 string (마일스톤). LunaType 과 배타적
            
            public readonly ApplovinEvent? Applovin;
            public readonly bool IsOncePerSession;  // true인 경우 두 번째 호출부터 무시

            public Mapping(EventType lunaType, ApplovinEvent applovin, bool isOncePerSession = false)
            {
                LunaType = lunaType; 
                LunaName = null; 
                Applovin = applovin;
                IsOncePerSession = isOncePerSession;
            }

            public Mapping(string lunaName, ApplovinEvent applovin, bool isOncePerSession = false)
            {
                LunaType = null;
                LunaName = lunaName;
                Applovin = applovin;
                IsOncePerSession = isOncePerSession;
            }

            public Mapping(EventType lunaType, bool isOncePerSession = false)
            {
                LunaType = lunaType;
                LunaName = null;
                Applovin = null;
                IsOncePerSession = isOncePerSession;
            }
        }

        // 어떤 이벤트가 어떤 채널로 나가는지 한눈에 보이는 표. AppLovin 이 없는 행(EndCard)은 Luna 만 발화.
        private static readonly Dictionary<PlayableAnalyticsEvent, Mapping> Map =
            new Dictionary<PlayableAnalyticsEvent, Mapping>
            {
                [PlayableAnalyticsEvent.GameStart]    = new Mapping(EventType.LevelStart, ApplovinEvent.ChallengeStarted, isOncePerSession: true),
                [PlayableAnalyticsEvent.Progress25]   = new Mapping("ChallengePass25", ApplovinEvent.ChallengePass25, isOncePerSession: true),
                [PlayableAnalyticsEvent.Progress50]   = new Mapping("ChallengePass50", ApplovinEvent.ChallengePass50, isOncePerSession: true),
                [PlayableAnalyticsEvent.Progress75]   = new Mapping("ChallengePass75", ApplovinEvent.ChallengePass75, isOncePerSession: true),
                [PlayableAnalyticsEvent.Cleared]      = new Mapping(EventType.LevelWon, ApplovinEvent.ChallengeSolved),
                [PlayableAnalyticsEvent.Failed]       = new Mapping(EventType.LevelFailed, ApplovinEvent.ChallengeFailed),
                [PlayableAnalyticsEvent.Retry]        = new Mapping(EventType.LevelRetry, ApplovinEvent.ChallengeRetry),
                [PlayableAnalyticsEvent.EndCardShown] = new Mapping(EventType.EndCardShown, isOncePerSession: true),               // Applovin 대응 없음
                [PlayableAnalyticsEvent.TutorialStart]    = new Mapping(EventType.TutorialStarted, isOncePerSession: true),        // Applovin 대응 없음
                [PlayableAnalyticsEvent.TutorialComplete] = new Mapping(EventType.TutorialComplete, isOncePerSession: true),       // Applovin 대응 없음
            };

        // 세션 안에서 이미 나간 1회성 이벤트, 광고는 세션이 하나라 정적이어도 무방
        private static readonly HashSet<PlayableAnalyticsEvent> Fired = new HashSet<PlayableAnalyticsEvent>();
        
#if UNITY_EDITOR                                                                                                     
        // 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 플레이마다 초기화
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            Fired.Clear();
        }
#endif     
        
        /// <summary>
        /// 통합 이벤트 1회 호출. 매핑 테이블에 정의된 채널만 발화한다(없는 채널은 자동 생략).
        /// 25/50/75 마일스톤은 세션당 이름당 1회만 호출할 것(Luna 32회 한도).
        /// </summary>
        public static void Track(PlayableAnalyticsEvent type)
        {
            if (!Map.TryGetValue(type, out var m))
            {
                Log.Warning($"[PlayableAnalytics::Track] No mapping for {type}.");
                return;
            }

            if (m.IsOncePerSession && !Fired.Add(type))
            {
                Log.Info($"[PlayableAnalytics::Track] {type} already fired this session - skipped.");
                return;
            }

            if (m.LunaType.HasValue)     TrackLuna(m.LunaType.Value);
            else if (m.LunaName != null) TrackLuna(m.LunaName);

            if (m.Applovin.HasValue)     TrackApplovin(m.Applovin.Value);
        }

        #endregion
    }
}
