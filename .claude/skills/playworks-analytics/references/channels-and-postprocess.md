# 분석 채널 · HTML 후처리 · 검증

## 투입 경로와 채널

- **Playworks 웹사이트 통해 투입** → Luna SDK 이벤트가 Playworks 통계 대시보드에 수집.
- **HTML 을 광고 네트워크 대시보드에 직접 업로드** → Luna 통계 미수집. 네트워크 SDK 규격에 맞게
  **HTML 후처리**해야 그 네트워크 대시보드에서 통계 확인 가능.
- Luna 와 AppLovin 은 **서로 다른 종착지의 별개 채널**이다. `PlayableAnalytics.Track` 한 번 호출로 두 채널을
  모두 발화하지만, 어느 쪽이 실제로 수집되는지는 투입 경로가 결정한다.
- Luna 채널은 향후 Playworks 경로 병행 대비해 매핑에 함께 박아둔다.

## Luna Analytics (Playworks 대시보드용)

- 사전 정의 `EventType` 8종: `TutorialStarted` `TutorialComplete` `LevelStart` `LevelWon`
  `LevelFailed` `LevelRetry` `Score` `EndCardShown`. 그 외는 임의 string 커스텀 이벤트.
- **한도(세션당)**: 총 256 events, 동일 이름당 32 events(초과분 서버 드롭).
- 정수 파라미터는 **임계값(threshold)** 형태로 — 매번 다른 값을 넣으면 unique 한도를 초과한다.

## AppLovin Playable Analytics (네트워크 직접 업로드용)

- 광고 노출 시 AppLovin SDK 가 `window.ALPlayableAnalytics` 글로벌을 자동 주입.
- C# 에서는 `Luna.Unity.Analytics.Applovin.LogChallenge*()` 바인딩 경유(**AppLovin 타겟 빌드는 Luna 유료 플랜 필요**).
  무료 unityads 빌드는 **후처리로 브릿지 수동 주입** 필요.
- 주요 이벤트: `DISPLAYED`(인터랙션 가능 — **필수**), `CHALLENGE_STARTED`, `CHALLENGE_PASS_25/50/75`,
  `CHALLENGE_FAILED`, `CHALLENGE_RETRY`, `CHALLENGE_SOLVED`, `ENDCARD_SHOWN`, `CTA_CLICKED`.
- **자동 처리(수동 호출 불필요)**: `LOADING`/`LOADED`(로딩 시), `DISPLAYED`(변환 툴이 `luna:started` 에 바인딩),
  `CTA_CLICKED`(클릭 시).
- 이벤트 이름은 **정확히** 사전 정의 문자열만(오타/커스텀은 미트래킹).
- 인터랙션 <3회 또는 <5초 redirect 광고엔 분석을 넣지 말 것.

## 빌드 후처리 (네트워크 직접 배포용) — 현재 워크플로우의 핵심

**왜 필요한가** — Playworks 무료 플랜은 **UnityAds 타겟 빌드만 지원**. 이 HTML 에는 UnityAds
라이프사이클/분석 hook 만 포함되고 다른 네트워크 SDK 규격은 빠져 있다(예: `Luna.Unity.Analytics.Applovin`
가 빈 stub `{}` — `LogChallenge*()` 미구현). 후처리 안 하면 브릿지 미주입 + `TrackApplovin` 이 빈 stub 호출로
런타임 에러 가능.

> Luna 빌드는 자체 컴파일러(`UnityScriptsCompiler.js`)가 모든 JS 를 재번들링하므로 표준 Unity WebGL
> **`.jslib` 플러그인은 dead code 로 제거**된다 → `.jslib` 우회 불가. HTML 후처리 외 경로 없음.

**변환은 프로젝트 외부 도구로** 처리(빌드/배포 담당자 관리, 이 문서 범위 밖). 산출물 조건:

- AppLovin: `LogChallenge*()` 7개가 `window.ALPlayableAnalytics.trackEvent('CHALLENGE_*')` 로 라우팅 +
  `DISPLAYED` 가 인터랙션 가능 시점에 1회 발화.
- 멀티 네트워크 운영 시 AppLovin 외 결과물의 런타임 에러 방지: (a) 모든 분기에 7개 no-op stub 주입
  또는 (b) C# `TrackApplovin` 내부 try/catch 가드.

**다른 네트워크 확장 시**: ① 네트워크별 enum ② `Track[Network]` 메서드 ③ `Mapping` 구조체에 채널 추가
④ 후처리 변환에 브릿지 주입. 미확장 시 해당 네트워크 캠페인 분석은 빈 상태.

## 검증

**Luna 대시보드(Playworks 캠페인)** — Playworks 빌드 → 대시보드 업로드 → 캠페인 투입 → Insights 에서 확인.
에디터 Play 에선 `LogEvent` 자체는 호출되나 **대시보드 전송은 Playworks 서빙 환경에서만**.

**네트워크 대시보드(직접 캠페인)**

(a) 로컬 브라우저 사전 검증 — 변환 HTML 을 열고 개발자 콘솔에 stub 주입:

```js
window.ALPlayableAnalytics={trackEvent:n=>console.log('%c[AL] '+n,'color:#0f0;font-weight:bold')};
window.mraid={isViewable:()=>true,getState:()=>'default',addEventListener:()=>{},removeEventListener:()=>{},open:u=>open(u,'_blank')};
```

게임 진행하며 콘솔에 `[AL] DISPLAYED`, `[AL] CHALLENGE_STARTED`, `[AL] CHALLENGE_SOLVED|FAILED` 가 순서대로
찍히면 OK. "mraid API is not available..." 메시지는 로컬에서만 나오는 정상 동작.

(b) 실제 — 변환 ZIP 을 캠페인에 올려 노출 후 네트워크 대시보드 확인.

## 참고 문서

- Luna Custom Events: https://docs.lunalabs.io/docs/playable/playable-setup/analytics/custom-events
- Luna AppLovin 통합(유료): https://docs.lunalabs.io/docs/playable/ad-networks/applovin
- AppLovin Playable Analytics: https://support.axon.ai/en/growth/promoting-your-apps/creatives/playable-analytics-integration
