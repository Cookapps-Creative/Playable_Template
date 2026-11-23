---
name: asset-audit
description: Use when cleaning up resources or checking what a playable ad will ship — the read-only asset audit that scans Assets/_Frameworks sprites, textures, audio, fonts, and prefabs against the naming and folder rules, the 2-5MB bundle budget, what the Resources folder drags into the build, font and audio weight, missing references, and orphan candidates, and issues COMPLIANT, WARNINGS, or NON-COMPLIANT. Korean triggers — 에셋 감사, 리소스 정리, 용량 점검, 번들 크기, 미사용 에셋, 고아 에셋, 누락 참조.
argument-hint: "[ui | audio | fonts | prefabs | all]"
allowed-tools: Read, Glob, Grep, Bash(stat *), Bash(file *), Bash(du *), Bash(wc *), Bash(find *)
---

# 에셋 감사

읽기 전용. 보고서만 내고 파일을 쓰지 않는다. **측정하지 못한 셀은 NOT ASSESSED** 로 둔다. 추정치로 채운 표는 빈 표보다 나쁘다.

## Scope

- 다루는 것: 원본 에셋의 이름·위치·무게, Resources 포함 범위, 누락 참조, 고아 후보.
- 다루지 않는 것: 빌드 후 실제 용량과 화질 → `playworks-asset-conversion`(텍스처 변환 재현, `stats.json`). 압축 규칙 → `playworks-build` 의 `luna.json`. 런타임 성능 → `playworks-perf`.

## Step 1: 기준 읽기

- 이름·폴더 규칙은 영역 스킬에서 가져온다: `ui-system` (UI 프리팹은 `Resources/UI/{타입명}`), `audio-system` (`Sounds/BGM|SFX|VOX`, `MainMixer`), `localization` (`Resources/Localization` 테이블, Static 폰트 서브셋), `playworks-config` (`Resources/Config`).
- 용량 예산은 번들 **2~5MB** 다. 대상 네트워크가 정해졌으면 그 한도를 쓴다 (`playworks-build` 의 업로드 전 체크리스트). 정해지지 않았으면 Size 섹션에 "대상 네트워크 미정 — 5MB 기준" 이라고 적는다.
- **원본 크기는 번들 크기가 아니다.** 빌드는 `luna.json` 규칙으로 전부 재인코딩한다. 원본 기준 수치는 "큰 순서" 를 보는 용도로만 쓰고, 실제 수치가 필요하면 `LunaTemp/stage3/stats.json` 이 있는지 본다. 없으면 `NOT ASSESSED — 빌드 산출물 없음`.

## Step 2: 스캔

대상 루트 `Assets/_Frameworks/` (스크립트 `*.cs`, `*.meta` 제외).

| 범주 | Glob |
|---|---|
| UI | `Assets/_Frameworks/Sprites/**/*.{png,psd,jpg}`, `Assets/_Frameworks/Resources/UI/**/*.prefab` |
| 오디오 | `Assets/_Frameworks/Sounds/**/*.{wav,ogg,mp3}` |
| 폰트 | `Assets/_Frameworks/Fonts/**/*.{ttf,otf,asset}` |
| 프리팹 | `Assets/_Frameworks/Prefabs/**/*.prefab`, `Assets/_Frameworks/Resources/**/*.prefab` |
| 텍스처·모델 | `Assets/_Frameworks/**/*.{png,tga,fbx}` |

스캔한 파일 수가 0 이면 그 범주는 `NOT ASSESSED — 대상 없음`.

## Step 3: 점검

- **이름·위치**: Unity 에셋은 PascalCase. UI 프리팹의 파일명이 클래스명과 같고 `Resources/UI/` 에 있는가. Config 에셋이 `Resources/Config/` 에 있는가.
- **Resources 포함 범위**: `luna.json` 의 `assets.export` 에 `resources` 가 있으면 `Resources/` 아래는 참조 여부와 무관하게 **전부** 빌드에 들어간다. 쓰지 않는 파일이 `Resources/` 에 있으면 크기와 함께 적는다.
- **크기**: `stat`/`du` 로 잰다. 범주별 상위 10개를 큰 순서로 적는다.
- **텍스처**: `file` 로 해상도를 읽는다. `luna.json` 의 `maxWidth`/`maxHeight` 를 넘는 원본은 빌드에서 줄어든다는 사실만 적는다 (위반이 아니다). 알파가 없는 텍스처는 JPEG 로 나간다 (`playworks-asset-conversion`).
- **오디오**: 포맷·채널·샘플레이트를 `file` 로 읽는다. 길이는 측정 불가 → `NOT ASSESSED`. 스테레오 SFX 와 긴 BGM 을 후보로 올린다.
- **폰트**: `.ttf`/`.otf` 를 직접 참조하는 프리팹·씬이 있는가 (guid Grep). TMP 폰트 에셋의 `m_AtlasPopulationMode` 가 Static(0) 인가 — Dynamic 이면 위반이다 (`localization`). 검증기의 폰트 경고와 대조한다.
- **누락 참조**: 코드의 `ResourceManager.Load<T>("경로")` 와 `OpenUI<T>()` 의 타입명을 `Resources/` 의 실제 파일과 대조해 없는 것을 찾는다.
- **고아 에셋**: Unity 는 참조가 프리팹·씬 YAML(guid) 안에 있어 코드 검색으로 판단할 수 없다. `.meta` 의 guid 를 `Assets/**/*.{prefab,unity,asset,mat,controller}` 에서 Grep 해 0건인 것만 "후보" 로 적고 판정은 `NOT ASSESSED` 로 둔다. 삭제는 사용자가 에디터에서 확인한다.

## Step 4: 보고

```markdown
# 에셋 감사 — [범주] — YYYY-MM-DD

## 요약
- 스캔: N개 · 이름 위반 N · Resources 미사용 N · 포맷 위반 N · 누락 참조 N · 고아 후보 N
- 미평가 섹션: (없음 | 섹션과 이유)

## 이름·위치 위반
| 파일 | 기대 규칙 | 문제 |
## 큰 에셋 (원본 기준)
| 파일 | 원본 크기 | 해상도·포맷 | 비고 |
## Resources 미사용
| 파일 | 크기 | 근거 |
## 포맷 위반
| 파일 | 기대 | 실제 |
## 누락 참조
| 참조 위치 | 기대 경로 |
## 고아 후보 (NOT ASSESSED)
| 파일 | 마지막 수정 | 크기 |

## 권고
(위반마다 구체적 조치: 옮길 위치, 바꿀 이름, 줄일 대상. 압축 값은 `luna.json` 에서 프로젝트가 정한다)

## 판정: [NOT ASSESSED / COMPLIANT / WARNINGS / NON-COMPLIANT]
```

판정은 먼저 맞는 것: **NON-COMPLIANT** (코드가 참조하는 에셋이 없음, Dynamic 폰트, 빌드 산출물 기준 예산 초과) → **WARNINGS** (이름·Resources 미사용·고아만) → **NOT ASSESSED** (스캔 0건 또는 어떤 섹션이 미평가) → **COMPLIANT**.

## Common Pitfalls

- 원본 파일 크기를 번들 크기처럼 보고하지 않는다. `stats.json` 의 값은 base64 기준(× 4/3)이다.
- Develop 빌드 크기는 압축이 빠져 있어 예산 판단의 기준이 아니다.

## References

- `playworks-asset-conversion` — 텍스처 변환 결과·`stats.json` · `playworks-build` — `luna.json`, 네트워크별 한도
- `ui-system` · `audio-system` · `localization` · `playworks-config`
