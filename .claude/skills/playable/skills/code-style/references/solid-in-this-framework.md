# SOLID — 이 프레임워크의 실제 적용 예

광고용 단발성 코드에 원칙을 명분으로 과한 추상화를 만들지 않는다. 아래는 **이미 프레임워크가
따르고 있는 방식**이며, 새 코드도 같은 결을 따른다.

## S — 단일 책임 (SRP)

- 매니저는 한 도메인만 담당 (`AudioManager`=오디오, `ResourceManager`=로드).
- UI 는 표시만 하고 상태 소유는 매니저/데이터에 둔다.
- 파일 500줄·메서드 25줄 초과는 책임 분리 신호.

## O — 개방·폐쇄 (OCP)

- 공통 동작은 베이스(`Character`, `BaseCameraManager<T>`), 확장 메서드(Tween),
  제네릭 매니저(`BaseUIManager<T>`)에 둔다.
- 게임별 동작은 서브클래스(`Player`/`Enemy`, `InGameUI`)·신규 enum 항목으로 추가한다.
- 기존 베이스의 분기문을 늘리지 않는다.

## L — 리스코프 치환 (LSP)

- `override` 시 `base.OnSingletonAwake()` / `base.OnSingletonDestroy()` / `base.SetInfo()` / `base.OnGet()` 등
  **베이스 호출 규약을 반드시 지킨다.** 싱글턴 등록, `Disposables` 해제, 풀 상태 복원이 전부
  베이스에서 일어난다.
- 베이스가 기대하는 불변식을 서브클래스에서 위반하지 않는다.

## I — 인터페이스 분리 (ISP)

- `IDamageable` / `IReadOnlyReactiveValue<T>` / `IPoolCallbacks` 처럼 좁게 나눈다. 구현 하나·소비자 0 인 인터페이스는 두지 않는다 (삭제가 추가를 이긴다).
- 게임 로직이 안 맞으면 `ICollectable` / `IMergable` 등 전용 인터페이스를 정의한다.

## D — 의존 역전 (DIP)

- 상태는 `private ReactiveValue<T>` 로 소유하고 외부엔 `IReadOnlyReactiveValue<T>` 만 노출한다.
- 매니저 접근은 `Singletons.Get<T>()` 레지스트리 경유 (`FindObjectOfType` / `new` 금지).
- 광고 SDK 호출은 `PlayworksManager` / `PlayableAnalytics` 단일 진입점 뒤에 숨긴다.
