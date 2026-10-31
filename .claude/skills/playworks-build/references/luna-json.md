# `luna.json` 에셋 압축 규칙

빌드 외부 툴(`Packages/Playworks/tools/`): ImageMagick, pngcrush, pngquant, libwebp(`cwebp`), FFmpeg.

## 텍스처 (`assets.rules.texture`)

| 필드 | 의미 |
|------|------|
| `maxWidth`/`maxHeight` | 초과 시 빌드 시점 다운스케일(인스펙터 Max Size 와 별개) |
| `format` | 요청 포맷. **실제 출력 포맷과 다를 수 있다** — 아래 참고 |
| `compression` | `none`/`quantSize`/`quantQuality`/`crush` |
| `quality` | 출력이 JPEG/WebP 로 결정된 경우에만 유효(1~100). pngquant 경로에선 무시 |
| `name`(overrides) | 오버라이드 대상 경로(와일드카드 지원) |

| `compression` | 툴 | 동작 | `quality` 반영 |
|------|-----|------|------|
| `none` | — | 재인코딩 없음(포맷 변환만) | ✗ |
| `quantSize` | pngquant | `--quality=1-65 --speed=1` 하드코딩(기본) | ✗ |
| `quantQuality` | pngquant | `--quality 1-75` 하드코딩 | ✗ |
| `crush` | pngcrush | 무손실 최적화 | ✗ |

- **`format: "png32"` 라도 알파가 없는(불투명) 텍스처는 JPEG 로 나간다.** 이때는 `quality` 가 JPEG 품질로 적용된다.
  알파가 있는 텍스처만 PNG + pngquant 경로를 타고, 거기서는 `quality` 가 무시된다.
  (한 빌드의 텍스처 121개 전수 조사에서 예외 0건.)
- 그러므로 불투명 배경에 "PNG 팔레트 밴딩" 을 걱정하는 건 오진이다 →
  [`playworks-asset-conversion`](../../playworks-asset-conversion/SKILL.md) 으로 재현해 확인.
- 가이드: 기본(`png32`+`quantSize`)에서 시작 → 용량 더 필요하면 ① `quantQuality`(밴딩 덜함)
  ② `format: "webp"` + `quality: 70`(가장 작음, 구형 네트워크 호환 확인). 원본 퀄 필요시 `overrides` 에 `none`.
- 알파 그라데이션 UI 는 `quantSize` 에서 밴딩 가능 → `quantQuality`/`none` 고려.
- 오버라이드 `name` 은 **경로가 정확히 일치**해야 한다. 파일을 옮기면 조용히 default(512×512)로 떨어진다.

## 오디오 (`assets.rules.sound`)

- `channels: 1` — 강제 모노(BGM 도 모노). 스테레오 필요하면 `overrides` 로 해당 클립만 `channels: 2`.
- `bitrate` — MP3 kbps(SFX 는 64~96 충분). `startTime`/`endTime` — 클립 트리밍으로 용량 절감.
- 인스펙터의 Audio Compression Format/Load Type 무시됨.

## 메쉬 / 애니메이션

- `meshes`: `halfPrecision`(float32→16), `useSimplification`+`simplificationPercentage`(폴리곤 감소, 모양 변형 확인), `linkCloseVertices`.
- `animations`: `halfPrecision`, `stripCurves`(상수 커브 제거 — 용량 대폭 감소).

## 폰트 (`assets.rules.font`)

- `alphabet` — 번들 포함 글리프 집합. 여기 없는 문자는 렌더 불가.
- **CJK 는 여기 넣지 말고 TMP 폰트 에셋 서브셋으로 처리** ([`playable-localization`](../../playable-localization/SKILL.md) 의 "폰트").

## 규칙

- 용량 최적화는 **인스펙터가 아닌 `luna.json`** 에서.
- 특정 에셋만 다른 압축은 `overrides` 배열에 `name` 경로 지정.
- `luna.json` 변경 후 반드시 Playworks 빌드로 실제 용량/퀄리티 검증. Unity Play 모드는 미반영.
- `force*`(`forceUncompressed`/`forceBase64`)는 디버깅 외 켜지 말 것(용량 폭증).
- 빌드 리포트의 에셋별 크기는 `LunaTemp/stage3/stats.json` — base64 기준(× 4/3)이다.
