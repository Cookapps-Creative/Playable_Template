# 풀링된 오브젝트 구독 — 함정과 해결

## 함정

```csharp
// ❌ 장기 생존 HUD 가 개별 풀 인스턴스를 구독
enemy.CurrentHP.Subscribe(hp => _bossHpBar.value = hp / (float)enemy.Runtime.MaxHP).AddTo(this);
//   적 Despawn → 풀 재사용(다른 적) → 구독 그대로 → 엉뚱한 적의 HP 추적
```

`PooledObject` 를 상속한 엔티티(Character/Enemy)는 Return 시 `SetActive(false)` 만 되고
GameObject 는 살아 있다. `AddTo(MonoBehaviour/GameObject)` 는 `OnDestroy` 에만 해제된다.

## ✅ 해결 1 — 구독을 풀 오브젝트 내부(프리팹)로 이동

```csharp
public class EnemyHpBar : MonoBehaviour   // Enemy 프리팹 자식에 부착
{
    [SerializeField] private Slider _slider;
    [SerializeField] private Enemy _enemy;

    private void Start()
    {
        _enemy.CurrentHP.Subscribe(hp => _slider.value = hp / (float)_enemy.Runtime.MaxHP).AddTo(this);
    }
}
```

`Start` 는 인스턴스당 1회, 풀 재사용돼도 추가 호출 없음. 구독 수명이 풀 오브젝트와 자동 일치.
`Awake` 에서 구독하지 않는다 — 같은 오브젝트의 `Character.Awake`(스탯 초기화)보다 먼저 돌 수 있어 `Runtime` 이 null 일 수 있다
(Luna 는 실행 순서 지정을 지원하지 않는다). `Start` 는 모든 `Awake` 뒤에 돈다.

## ✅ 해결 2 — 컬렉션 이벤트로 동적 구독 페어링 (외부 HUD 가 목록 전체 추적 시)

```csharp
private readonly Dictionary<Enemy, IDisposable> _hpSubs = new Dictionary<Enemy, IDisposable>();

var mgr = Singletons.Get<EnemyManager>();
mgr.Enemies.ObserveAdd((i, m) =>
{
    _hpSubs[m] = m.CurrentHP.Subscribe(hp => _ui.UpdateEntry(m, hp));
}, invokeForExisting: true).AddTo(this);

mgr.Enemies.ObserveRemove((i, m) =>
{
    IDisposable s;
    if (_hpSubs.TryGetValue(m, out s))
    {
        s.Dispose();
        _hpSubs.Remove(m);
    }
}).AddTo(this);
```

## 선택 기준

| 상황 | 방법 |
|------|------|
| 개별 풀 오브젝트의 시각 요소(HP 바 등) | 해결 1 — 프리팹 내부 자식에서 구독 |
| 목록 전체 UI (적 리스트, 인벤토리) | 해결 2 — ObserveAdd/Remove 동적 페어링 |
| 단일 생명 싱글턴 매니저의 값 | 그냥 `AddTo(this)` / `AddTo(Disposables)` (풀 재사용 이슈 없음) |
