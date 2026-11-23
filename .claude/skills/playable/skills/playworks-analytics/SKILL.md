---
name: playworks-analytics
description: Use when adding, mapping, or verifying analytics events for the playable ad — PlayableAnalytics.Track(PlayableAnalyticsEvent) is the single entry point that fires Luna and AppLovin channels from one mapping table, some events already fire automatically through PlayworksManager, and where stats actually land depends on how the campaign is uploaded (direct network upload needs HTML post-processing). Direct Luna/AppLovin SDK calls and .jslib are not allowed. Korean triggers — 분석, 이벤트 트래킹, 퍼널, 진행도, 애널리틱스, AppLovin, 통계, 엔드카드 노출.
---

# Playworks Analytics

게임 코드는 `PlayableAnalytics.Track(PlayableAnalyticsEvent)` 하나만 호출하고, 매핑 테이블이 Luna·AppLovin
채널을 발화한다. 통계가 **어느 대시보드에 쌓이는지는 캠페인 투입 경로**가 결정한다.

> **현재 사내 워크플로** — 빌드는 Playworks 로 하지만 캠페인은 각 광고 네트워크 대시보드에 **직접** 투입한다.
> 따라서 **HTML 후처리가 분석 활성화의 사실상 유일한 경로**이며, 후처리 없이 투입하면 모든 통계가 비어 있다.

## Scope

- 다루는 것: 분석 진입점과 이벤트 매핑, 호출 지점, 투입 경로별 채널, 검증.
- 다루지 않는 것: HTML 후처리 도구 자체(프로젝트 외부, 빌드/배포 담당 관리) — 산출물 조건만 references 에 있다.

**핵심 파일** — `Assets/_Frameworks/Scripts/Playworks/PlayableAnalytics.cs` (네임스페이스 `Playworks`)

## Critical Rules

- 게임 코드는 **`PlayableAnalytics.Track(PlayableAnalyticsEvent)` 만** 호출한다.
- `Luna.Unity.Analytics.*` / `Luna.Unity.Analytics.Applovin.*` **직접 호출 금지.** `.jslib` 사용 불가.
- `GameStart` / `Cleared` / `Failed` / `EndCardShown` 은 `PlayworksManager` 가, `TutorialStart` / `TutorialComplete` 는 `TutorialUI` 가 이미 발화한다 — **중복 호출 금지.**
- `Awake`/초기화 단계에서 호출하지 않는다 (Luna SDK 준비 전이라 누락된다).
- `TutorialStart`·`TutorialComplete`·`GameStart`·`Progress25/50/75`·`EndCardShown` 은 세션당 **1회만** — `PlayableAnalytics.Track` 이 두 번째 호출부터 무시한다(Luna 동일 이름 32회 한도). `Cleared`/`Failed`/`Retry` 는 1회 제한이 없어 호출할 때마다 나간다.

## 이벤트 매핑

```csharp
PlayableAnalytics.Track(PlayableAnalyticsEvent.Progress50);
```

| `PlayableAnalyticsEvent` | Luna | AppLovin |
|---|---|---|
| `TutorialStart` | `EventType.TutorialStarted` | — |
| `TutorialComplete` | `EventType.TutorialComplete` | — |
| `GameStart` | `EventType.LevelStart` | `ChallengeStarted` |
| `Progress25` / `50` / `75` | 커스텀 `"ChallengePass25/50/75"` | `ChallengePass25/50/75` |
| `Cleared` | `EventType.LevelWon` | `ChallengeSolved` |
| `Failed` | `EventType.LevelFailed` | `ChallengeFailed` |
| `Retry` | `EventType.LevelRetry` | `ChallengeRetry` |
| `EndCardShown` | `EventType.EndCardShown` | — |

- 정의된 채널만 발화한다. 저수준 `TrackLuna(...)` / `TrackApplovin(...)` 은 매핑에 없는 특수 이벤트에만 쓴다.
- 새 퍼널 이벤트는 `PlayableAnalyticsEvent` 항목과 `Map` 딕셔너리 행을 **한 쌍으로** 추가한다.

## 호출 지점

| 이벤트 | 발화 위치 | 게임 코드가 할 일 |
|---|---|---|
| `TutorialStart` | `TutorialUI.ShowUI()` | 없음 — 튜토리얼이 화면에 뜰 때 나간다 (HUD 위에 띄워도 같다) |
| `TutorialComplete` | `TutorialUI.OnPointerDown()` | 없음 — 탭으로 닫힐 때, 콜백(`OnGameStarted`)보다 먼저 나간다. 완료 조건이 탭 한 번이 아닌 튜토리얼은 게임 코드가 완료 시점에 직접 호출 |
| `GameStart` | `PlayworksManager.OnGameStarted()` | 없음 — `InGameManager.OnGameStarted()` 만 |
| `Cleared` / `Failed` | `PlayworksManager.OnGameEnded(isCleared)` | 없음 — `InGameManager.OnGameEnded(isCleared)` 만 |
| `Progress25/50/75` | — | 게임 로직에서 직접 호출 |
| `EndCardShown` | `PlayworksManager.OnEndCardShown()` | 없음 — `InGameManager.OnGameEnded` 가 엔드카드를 연 뒤, `PlayworksManager.OnGameEnded`(= `LifeCycle.GameEnded()`) **앞에** 호출 |
| `Retry` | — (템플릿에는 재도전이 없다) | 재도전을 구현하는 게임이면 직접 호출 |

**마일스톤 기준** — 흐름을 4구간으로 나눈다. 라운드 기반이면 ⌈N/4⌉·⌈N/2⌉·⌈3N/4⌉, 단일 라운드면 진행 게이지 도달 시점.

## 투입 경로별 채널

| 캠페인 투입 경로 | 분석 종착지 | HTML 후처리 | 활성 채널 |
|---|---|---|---|
| Playworks 웹사이트 → 네트워크 | Playworks 대시보드 | 불필요 | Luna |
| 네트워크 직접 (AppLovin) | AppLovin Playable Analytics | **필수** | AppLovin |
| 네트워크 직접 (Mintegral/IronSource) | 각 네트워크 대시보드 | **필수** | (미구현) |

## Common Pitfalls

- Playworks 무료 플랜은 UnityAds 타깃 빌드만 지원한다 — AppLovin 바인딩은 빈 stub 이라 후처리 없이 호출하면 런타임 에러가 날 수 있다.
- 정수 파라미터에 매번 다른 값을 넣으면 Luna unique 한도를 초과한다 — 임계값 형태로 넣는다.
- 인터랙션 3회 미만 또는 5초 미만 redirect 광고에는 분석을 넣지 않는다.

## Verify

- **에디터** — `editor_play` → 진행 → `console` 의 `[PlayableAnalytics::Track...]` 로그로 발화 순서·횟수 확인 (대시보드 전송은 서빙 환경에서만).
- **후처리 HTML** — 브라우저에 stub 을 주입해 `[AL] DISPLAYED` → `CHALLENGE_STARTED` → `CHALLENGE_SOLVED|FAILED` 순서 확인.

## References

- [references/channels-and-postprocess.md](references/channels-and-postprocess.md) — 채널별 배경, HTML 후처리 조건, 네트워크 확장, 검증 스니펫, 공식 문서 링크
- `scene-structure` — 게임 시작/종료 흐름
