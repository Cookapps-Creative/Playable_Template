# 변환 규칙 — 필드명과 실제 동작이 다른 지점

## `format` 필드는 실제 출력 포맷이 아니다

`luna.json` 에 `"format": "png32"` 라고 적혀 있어도, **알파가 없는 텍스처는 JPEG 로 나간다.**

| 소스 텍스처 | 실제 출력 | `quality` 반영 |
|---|---|---|
| 알파 **없음**(불투명) | **JPEG** (`quality` 값으로 인코딩, 4:2:0) | **✓ 반영됨** |
| 알파 **있음** | PNG + pngquant | ✗ (플래그 하드코딩) |

한 빌드의 텍스처 121개를 전수 조사한 결과 **예외 0건** — 불투명 8개 전부 JPEG, 알파 있는 113개 전부 PNG.

**따라서** 불투명 배경 이미지에 대해 "PNG 로 나가니 팔레트 밴딩이 생긴다"고 판단하면 틀린다. JPEG 로 나가므로
밴딩이 아니라 JPEG 아티팩트를 봐야 한다. 반대로 알파 있는 UI/스프라이트는 `quality` 를 만져도 소용없다.

## pngquant 플래그 (quality 필드와 무관)

| `compression` | 명령 |
|---|---|
| `quantSize` | `pngquant --force --quality=1-65 --speed=1 --strip` |
| `quantQuality` | `pngquant --force --strip --quality 1-75` |
| `none` | pngquant 건너뜀 |

## pngquant 출력 크기를 지배하는 건 디더링이다

색상 수가 아니라 **Floyd-Steinberg 디더링**이 크기를 좌우한다. 실측 예: 6색으로 줄어든 결과가 105KB →
`--nofs` 추가 시 34KB. "6색인데 왜 이렇게 크지?" 하고 헤매지 말 것.
(단 `--nofs` 는 Luna 가 쓰지 않으므로 재현용으로 넣으면 안 된다. 크기 원인 분석용으로만.)

## `maxWidth`/`maxHeight` 는 하드 캡이 아니다

- `assets.rules.texture.default` 가 512×512 일 뿐, `overrides[]` 로 얼마든지 키울 수 있다
  (실제 빌드에 2048×610 텍스처가 나간 사례 있음).
- **Unity 임포터의 `maxTextureSize` 가 먼저 적용되고, 그 다음 Luna 캡이 걸린다.**
  luna.json 만 1024 로 올려도 Unity 쪽이 512 면 512 로 나온다. (공식 MCP `get_import_settings` 로 확인)
- 오버라이드는 `name` 에 적힌 **경로가 정확히 일치**해야 한다. 파일을 옮기거나 복사하면 조용히 default 로
  떨어진다 — 배경 텍스처를 교체할 때 흔한 함정.
