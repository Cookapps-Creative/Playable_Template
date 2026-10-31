---
name: playable-coding-discipline
description: Use whenever writing, editing, refactoring, or simplifying C# in this playable-ad project, or when a change feels over-engineered or bloated — think before coding, the lazy ladder (YAGNI), simplicity first, surgical changes, goal-driven execution with live-Editor verification, and SOLID applied only where it pays for itself under a 2–5MB bundle limit. Korean triggers — 코드 작성, 코드 수정, 리팩터링, 단순화, 오버엔지니어링, SOLID, 설계 원칙.
---

# Playable Coding Discipline

플레이어블 광고는 **번들 2~5MB** 제한이 있는 극도로 제약된 타깃이다. 코드 한 줄, 의존성 하나, 추상화 하나가
빌드 용량과 로딩 시간으로 직결되므로 "적게, 신중하게"는 스타일이 아니라 하드 제약이다.

## Scope

- 다루는 것: 코드를 *어떻게* 짤지 — 생각 먼저, 게으른 사다리, 단순함, 수술적 변경, 목표 기반 실행, SOLID.
- 다루지 않는 것: *무엇을* 지킬지(금지 API·아키텍처·컨벤션) → `playable-project-rules`.

## Critical Rules

- 가정하지 않는다. 모호하면 해석을 제시하고 **멈춰서 묻는다.**
- 게으른 사다리의 **첫 번째로 해결되는 단에서 멈춘다.**
- 바뀐 **모든 줄**이 사용자 요청으로 추적돼야 한다.
- 작업을 **검증 가능한 성공 기준**으로 바꾸고, 라이브 에디터로 확인한다.
- 설명이 코드보다 길면 설명을 지운다.

## 생각 먼저

- 코드를 짜기 전에 전제를 명시한다. 요구가 모호하면 여러 해석을 제시하고 묻는다 — 조용히 하나를 골라 진행하지 않는다.
- 모르는 것은 모른다고 말한다. 기존 시스템을 건드리기 전에 관련 `playable-*` 스킬을 먼저 읽는다.

## 게으른 사다리

1. **존재해야 하나?** — 요청되지 않은 투기적 작업은 건너뛴다 (YAGNI).
2. **코드베이스에 이미 있나?** — `Singletons.Get<T>()`, 커스텀 Tween, `ObjectPoolManager`, `CoroutineUtils`, `GamePause` …
3. **표준 라이브러리로 되나?** — C# 7.0 표준 기능.
4. **엔진/툴 기본 기능인가?** — UI 연출 → `UITweenMotion`, 씬 구성 → `InGameScene` 복제, 풀 → `Pool Entries`.
5. **이미 설치된 패키지가 있나?** — 새 패키지는 곧 용량이다. 추가는 최후의 수단이고 사용자 확인 필수.
6. **한 줄로 되나?** — 되면 한 줄로 끝낸다.
7. **그제서야** — 동작하는 최소 코드를 짠다.

> 가장 좋은 코드는 짜지 않은 코드다. 삭제가 추가를 이긴다. 지루함이 영리함을 이긴다.

## 단순함 · 수술적 변경

- 요청되지 않은 기능·옵션·설정 가능성, 단발성 코드의 추상화(인터페이스·제네릭·이벤트 버스)를 만들지 않는다.
- 막을 수 없는 오류가 아니면 방어적 `try-catch` 를 두르지 않는다.
- 멀쩡한 코드를 "겸사겸사" 리팩터링하지 않고, 주변 코드의 스타일·명명에 맞춘다.
- **내 변경이 만든** 미사용 import·메서드만 지운다. 버그는 증상이 아니라 근본 원인을 고친다.
- 자가 점검: 숙련된 엔지니어가 이걸 오버엔지니어링이라 할까? 그렇다면 덜어낸다.

## 목표 기반 실행

- 성공 기준 예: "InGameScene 플레이 진입 시 콘솔 에러 0개, 게임뷰에 캐릭터 렌더링됨".
- 여러 단계 작업은 간단한 계획과 단계별 검증 방법을 함께 둔다.
- 의도적 지름길은 천장을 표시한다: `// SIMPLIFIED: 광고용 단일 난이도만 처리. 필요 시 여기서 확장.`
- 결과 설명은 짧게 — 무엇을 건너뛰었고 언제 추가해야 하는지 2~3줄.

## SOLID — 변경 비용을 줄일 때만

단순함이 우선이다. SOLID 는 **여러 곳에서 쓰이거나 확장이 예상되는 코드**에만 적용한다.

- **S** 한 클래스 한 책임 · **O** 베이스/확장 메서드로 확장, 베이스 분기문을 늘리지 않기
- **L** `override` 시 `base.XXX()` 호출 규약 필수 (싱글턴 등록, `Disposables` 해제, 풀 상태 복원이 베이스에서 일어남)
- **I** 좁은 인터페이스(`IDamageable`, `IReadOnlyReactiveValue<T>`) · **D** 상태는 읽기 전용 인터페이스로 노출, SDK 는 단일 진입점 뒤에

원칙과 게으른 사다리가 충돌하면 "이게 실제로 확장·재사용되는가?"로 판단한다.

## Common Pitfalls

- 게으름은 **불필요한 일**을 피하는 것이지 부주의가 아니다. 사용자가 요청한 작업, 데이터 손실 방지, 프로젝트 강제 규칙은 생략하지 않는다.
- 에디터 밖에서 파일을 만들거나 옮기고 재컴파일하지 않으면 "심볼 해결 불가" 유령 에러가 뜬다.

## Verify

- `recompile` → `console(level=warn)` 에러 0 → `editor_play` → `capture_game_view`. 절차는 `playable-project-rules` 의 Verify.

## References

- [references/solid-in-this-framework.md](references/solid-in-this-framework.md) — 이 프레임워크의 SOLID 적용 예
- `playable-project-rules` — 금지 API·아키텍처·컨벤션
