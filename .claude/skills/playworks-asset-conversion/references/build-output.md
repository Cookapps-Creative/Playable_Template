# 빌드 산출물 — 용량 읽기와 바이트 대조

## 용량 — `LunaTemp/stage3/stats.json`

빌드 리포트에 뜨는 숫자의 출처다. 구조는 `types[].assets[]` 에 `title` / `path` / `lunaPath` / `size`.

**`size` 는 디스크 크기가 아니라 base64 인코딩 후 크기(× 4/3)** 다. HTML 에 실제로 박히는 양.

```
디스크 파일     58,817 bytes  (57.4 KiB)
stats.json size 78,587        (76.7 KiB)  ← 리포트에 보이는 값
```

번들 예산을 볼 땐 `size` 를, 실제 파일을 대조할 땐 `÷ 4/3` 을 쓴다.

```python
import json, io, os
d = json.load(io.open('LunaTemp/stage3/stats.json', encoding='utf-8'))
for grp in d['types']:
    for a in grp.get('assets', []):
        if '<검색어>' in str(a.get('path', '')):
            print(a['title'], a['size'], os.path.basename(a['lunaPath']))
```

## 검증 — 빌드 산출물과 바이트 대조

빌드가 변환 전/후를 모두 남기므로 재현이 맞는지 **바이트 단위로 확인할 수 있다.**

```
LunaTemp/stage1/tmp/textures/convert/     # 변환 후·양자화 전 (pngquant 입력)
LunaTemp/stage1/tmp/textures/compressed/  # 양자화 후 (pngquant 출력)
```

같은 파일명끼리 짝이다. `convert/<id>.png` 를 pngquant 명령에 넣어 `compressed/<id>.png` 와 비교하면
플래그가 맞는지 즉시 판정된다.

```bash
"$PQ" --force --quality=1-65 --speed=1 --strip convert/49846.png --output /tmp/r.png
cmp /tmp/r.png compressed/49846.png && echo IDENTICAL
```

JPEG 는 재인코딩 시 JFIF density 3바이트가 달라질 수 있다. **크기가 같고 `cmp -l` 결과가 3바이트면
픽셀 데이터는 동일**한 것이니 일치로 판단해도 된다.
