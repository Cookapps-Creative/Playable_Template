namespace Core.Tweening
{
    /// <summary>
    /// 코드 수정 없이 인스펙터 드롭다운에서 고르는 UI 트윈 프리셋.
    /// <para>
    /// ⚠ 카테고리 판정(<see cref="UITweenPresetInfo"/>)이 선언 순서에 의존한다.
    /// 항목을 추가할 때는 반드시 해당 카테고리 구간 안에 넣을 것.
    /// </para>
    /// </summary>
    public enum UITweenPreset
    {
        // ─── 등장 (Entrance) ─────────────────────────────────────
        FadeIn,         // 서서히 나타남
        ScaleIn,        // 작은 점에서 확대
        PopIn,          // 확대하며 살짝 넘어갔다가 제자리 (가장 무난한 팝업 등장)
        BounceIn,       // 확대하며 통통 튀는 착지
        ElasticIn,      // 확대하며 탄성 진동
        SlideIn,        // 지정 방향에서 밀려 들어옴
        SlideFadeIn,    // 밀려 들어오며 페이드인
        BackIn,         // 방향에서 축소된 채 넘어오며 오버슈트
        FlipInX,        // X축 회전하며 펼쳐짐 (가로 접힘 → 펼침)
        FlipInY,        // Y축 회전하며 펼쳐짐 (세로 접힘 → 펼침)
        RollIn,         // 굴러 들어옴 (이동 + 회전 + 페이드)
        SpinIn,         // 회전하며 확대
        UnfoldIn,       // 세로로 펼쳐짐 (블라인드)
        DropIn,         // 위에서 낙하 + 착지 스쿼시
        Slam,           // 거대한 상태에서 내리꽂힘 + 착지 흔들림

        // ─── 퇴장 (Exit) ─────────────────────────────────────────
        FadeOut,        // 서서히 사라짐
        ScaleOut,       // 축소되며 사라짐
        PopOut,         // 살짝 커졌다가 빨려 들어감
        SlideOut,       // 지정 방향으로 밀려 나감
        SlideFadeOut,   // 밀려 나가며 페이드아웃
        FlipOutX,       // X축 회전하며 접힘
        SpinOut,        // 회전하며 축소
        DropOut,        // 아래로 떨어지며 기울고 사라짐

        // ─── 강조 (Attention / 반복 재생 권장) ───────────────────
        Pulse,          // 부드럽게 커졌다 작아짐
        HeartBeat,      // 심장박동 (두 번 튐)
        Bounce,         // 제자리 점프
        Shake,          // 좌우로 떨림
        Wobble,         // 좌우로 기울며 흔들림
        Swing,          // 진자처럼 흔들림
        Tada,           // 작아졌다 커지며 흔들림 (짜잔)
        RubberBand,     // 고무줄처럼 가로/세로 늘어남
        Jello,          // 젤리처럼 출렁임
        Flash,          // 깜빡임
        Float,          // 위아래로 부유 (반복)
        Spin,           // 제자리 회전 (반복)
        Breathe,        // 크기 + 투명도 호흡 (반복)
        Punch,          // 한 번 툭 커졌다 복귀 (클릭 피드백)
        Wiggle,         // 좌우로 까딱까딱
        Nod,            // 위아래로 끄덕임
    }

    /// <summary>등장/퇴장 방향. 등장은 "이 방향에서 들어옴", 퇴장은 "이 방향으로 나감".</summary>
    public enum UITweenDirection
    {
        Left,
        Right,
        Up,
        Down,
    }

    /// <summary>프리셋의 성격을 조회하는 헬퍼. 인스펙터에서 불필요한 필드를 숨기는 데도 사용.</summary>
    public static class UITweenPresetInfo
    {
        /// <summary>등장 프리셋인가. (재생 전 시작 상태를 강제로 적용해야 하는 부류)</summary>
        public static bool IsEntrance(this UITweenPreset preset)
        {
            return preset <= UITweenPreset.Slam;
        }

        /// <summary>퇴장 프리셋인가.</summary>
        public static bool IsExit(this UITweenPreset preset)
        {
            return preset >= UITweenPreset.FadeOut && preset <= UITweenPreset.DropOut;
        }

        /// <summary>반복 재생을 전제로 하는 강조 프리셋인가.</summary>
        public static bool IsAttention(this UITweenPreset preset)
        {
            return preset >= UITweenPreset.Pulse;
        }

        /// <summary>방향 설정이 의미 있는 프리셋인가.</summary>
        public static bool UsesDirection(this UITweenPreset preset)
        {
            switch (preset)
            {
                case UITweenPreset.SlideIn:
                case UITweenPreset.SlideFadeIn:
                case UITweenPreset.BackIn:
                case UITweenPreset.RollIn:
                case UITweenPreset.SlideOut:
                case UITweenPreset.SlideFadeOut:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>알파를 건드리는 프리셋인가. (CanvasGroup 필요)</summary>
        public static bool UsesAlpha(this UITweenPreset preset)
        {
            switch (preset)
            {
                case UITweenPreset.FadeIn:
                case UITweenPreset.PopIn:
                case UITweenPreset.SlideFadeIn:
                case UITweenPreset.BackIn:
                case UITweenPreset.FlipInX:
                case UITweenPreset.FlipInY:
                case UITweenPreset.RollIn:
                case UITweenPreset.Slam:
                case UITweenPreset.FadeOut:
                case UITweenPreset.PopOut:
                case UITweenPreset.SlideFadeOut:
                case UITweenPreset.FlipOutX:
                case UITweenPreset.DropOut:
                case UITweenPreset.Flash:
                case UITweenPreset.Breathe:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>기본 권장 재생 시간 (초). 인스펙터에서 프리셋을 바꾸면 이 값이 자동 적용된다.</summary>
        public static float DefaultDuration(this UITweenPreset preset)
        {
            switch (preset)
            {
                case UITweenPreset.Punch:
                case UITweenPreset.Flash:
                case UITweenPreset.Wiggle:
                    return 0.25f;
                case UITweenPreset.Slam:
                case UITweenPreset.DropIn:
                case UITweenPreset.HeartBeat:
                    return 0.5f;
                case UITweenPreset.ElasticIn:
                case UITweenPreset.BounceIn:
                case UITweenPreset.Tada:
                case UITweenPreset.Swing:
                    return 0.7f;
                case UITweenPreset.Float:
                case UITweenPreset.Breathe:
                case UITweenPreset.Spin:
                    return 1.5f;
                default:
                    return 0.35f;
            }
        }
    }
}
