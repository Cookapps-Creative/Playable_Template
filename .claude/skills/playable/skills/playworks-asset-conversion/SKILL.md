---
name: playworks-asset-conversion
description: Use when predicting or verifying how a texture will look and how big it will be in a Playworks (Luna) build without running the build — reproduces Luna's exact conversion locally with the bundled ImageMagick/pngquant, reads LunaTemp stats.json sizes, byte-compares against build output, and measures quality with alpha-aware PSNR. Covers the traps where luna.json field names differ from real behavior (format png32 still ships opaque textures as JPEG). Korean triggers — 이미지 변환, 압축 결과, 용량 예측, 화질, 밴딩, 빌드 용량, stats.json, pngquant, 텍스처 크기.
---

# Playworks Asset Conversion

빌드를 돌리지 않고도 Playworks 가 텍스처를 **어떤 포맷·용량·화질로** 내보낼지 정확히 재현한다. Luna 가 쓰는 툴이
`Packages/Playworks/tools/` 에 동봉돼 있어서 가능하며, 전 과정은 실제 빌드 산출물과 **바이트 단위 일치**를 확인했다.

## Scope

- 다루는 것: 텍스처 한 장의 변환 결과 재현, 빌드 용량 읽기, 산출물 대조, 화질 판정.
- 다루지 않는 것: 압축 정책·`luna.json` 필드 전반 → `playworks-build`.

## Critical Rules

- **`format: "png32"` 는 실제 출력 포맷이 아니다.** 알파 없는 텍스처는 **JPEG**, 알파 있는 텍스처만 PNG + pngquant.
- 알파 있는 텍스처는 `quality` 를 바꿔도 결과가 같다 (pngquant 플래그 하드코딩).
- 오버라이드는 `name` **경로가 정확히 일치**해야 걸린다. 아니면 조용히 default(512×512).
- 검증용 `_luna.jpg`/`_luna.png` 는 **확인 후 지우라고 안내**한다 (빌드에 포함되면 용량만 차지).
- 알파 이미지 화질은 **프리멀티플라이 PSNR** 로만 판정한다 (단순 RGB 비교는 오진).

## Step 1: 적용될 규칙 조회

```bash
python -c "
import json,io,sys
t=sys.argv[1]
r=json.load(io.open('luna.json',encoding='utf-8'))['assets']['rules']['texture']
h=next((o for o in r['overrides'] if o['name']==t), r['default'])
print('override' if h is not r['default'] else 'DEFAULT(오버라이드 없음)',
      {k:h[k] for k in ('maxWidth','maxHeight','format','compression','quality')})
" "<에셋 경로>"
```

`DEFAULT` 면 512×512 로 축소된다 — 사용자가 원본 해상도를 기대하면 **여기서 짚어 준다.**

## Step 2: 알파 유무 판정 (출력 포맷 결정)

```bash
MAGICK="Packages/Playworks/tools/imagemagick/win64/ImageMagick-7.1.1-29-portable-Q8-x64/magick.exe"
"$MAGICK" identify -format "%f  %wx%h  alpha=%A
" "<에셋 경로>"
```

`alpha=Undefined`(또는 알파가 전부 255) → **JPEG 경로**. 그 외 → **PNG + pngquant 경로**.

## Step 3: 변환 재현

Step 1 의 `maxWidth`/`maxHeight`/`quality`/`compression` 을 대입하고, 결과는 원본 옆 `<이름>_luna.jpg|png` 로 둔다.

```bash
PQ=Packages/Playworks/tools/pngquant/win64/pngquant.exe

# 불투명 → JPEG
"$MAGICK" <입력> -resize <maxW>x<maxH>\> -alpha off -quality <quality> -sampling-factor 2x2,1x1,1x1 <출력>.jpg

# 알파 → PNG32 후 pngquant (compression 별)
"$MAGICK" <입력> -resize <maxW>x<maxH>\> -alpha set PNG32:<중간>.png
"$PQ" --force --quality=1-65 --speed=1 --strip <중간>.png --output <출력>.png   # quantSize
"$PQ" --force --strip --quality 1-75 <중간>.png --output <출력>.png            # quantQuality (none 이면 생략)
```

## Common Pitfalls

- `-resize ...\>` 의 `>` 는 "더 클 때만 축소" 플래그다 — 셸에서 반드시 이스케이프한다.
- 불투명 배경의 "PNG 팔레트 밴딩"을 걱정하는 건 오진이다 — JPEG 로 나가므로 JPEG 아티팩트를 봐야 한다.
- Unity 임포터의 `maxTextureSize` 가 먼저 적용된다 — `luna.json` 만 키워도 Unity 쪽이 작으면 작게 나온다.
- 소스 파일 크기는 결과와 무관하다 (Unity 가 raw 픽셀로 디코드해 넘긴다).

## Verify

- 실제 빌드가 있으면 `LunaTemp/stage1/tmp/textures/convert|compressed/` 로 바이트 대조, `LunaTemp/stage3/stats.json` 으로 용량 확인.
- 화질은 알파 인지 PSNR 로 판정한다 (40dB↑ 무손실급 / 35dB↑ 육안 구분 어려움 / 30dB↓ 눈에 띔).

## References

- [references/conversion-rules.md](references/conversion-rules.md) — 포맷 결정 근거, pngquant 플래그, 디더링과 크기, `maxWidth` 캡
- [references/build-output.md](references/build-output.md) — `stats.json` 용량(base64 기준) 읽기, 산출물 바이트 대조
- [references/quality-check.md](references/quality-check.md) — 알파 인지 PSNR 스크립트, 자주 틀리는 진단
- `playworks-build` — `luna.json` 규칙 전반
