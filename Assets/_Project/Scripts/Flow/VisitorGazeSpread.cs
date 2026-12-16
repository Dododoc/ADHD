using UnityEngine;

namespace FlowFinalOriginal
{
    // 12/17 사용자 (GPT 제안 ① 관람객별 판정 여유): 관람객마다 시선이 흔들리는 정도가 달라
    // 잘 잡히는 사람과 안 잡히는 사람이 갈림. 시선 점이 들어올 때마다 "이번 점 − 최근 중앙값"을
    // 가로 · 세로 따로 모아 그 사람의 흔들림(68번째 백분위)을 재고, 판정 상자의 '여유' 부분만 100~125%로 늘린다.
    //
    // 엉뚱한 곳이 선택되지 않게:
    //  - 글자 자체(잉크)는 키우지 않고 글자 둘레 여유만 늘림. 이웃 문구와는 기존 Exclusive로 계속 잘림
    //  - 최대 125%, 흔들림이 큰 축만 (위아래가 크면 세로만, 좌우가 크면 가로만)
    //  - 40개 샘플(약 3~4초)이 모이기 전에는 100%
    //  - 문구를 응시하는 중에는 값을 바꾸지 않음 (보는 도중 상자가 커져 지나가던 시선이 잡히지 않게)
    //  - 3.3초 응시 · 연속 프레임 · 안정 조건은 그대로
    //  - 흔들림이 아주 크면(화면 높이의 4.6% 넘게) 125%를 쓰고 운영 화면에 '재보정 권장(1 키)'을 띄움
    internal sealed class VisitorGazeSpread
    {
        const int Size = 120;
        const int Needed = 40;
        // 화면 높이 대비 비율 (2160 기준 약 20px → 100%, 60px → 125%, 100px 넘으면 재보정 권장)
        const float Low = .0093f, High = .028f, Poor = .046f, MaxExtra = .25f;

        readonly float[] xs = new float[Size], ys = new float[Size], sort = new float[Size];
        int count, next;
        internal int Count => count;
        internal Vector2 Sigma { get; private set; }
        internal Vector2 Scale { get; private set; } = Vector2.one;
        internal bool NeedsRecalibration { get; private set; }

        internal void Clear()
        {
            count = next = 0;
            Sigma = default;
            Scale = Vector2.one;
            NeedsRecalibration = false;
        }

        // residual: 화면 높이로 나눈 픽셀 거리. hold: 지금 어떤 문구를 응시 중이면 true (값 고정)
        internal void Add(Vector2 residual, bool hold)
        {
            if (!float.IsFinite(residual.x) || !float.IsFinite(residual.y)) return;
            float ax = Mathf.Abs(residual.x), ay = Mathf.Abs(residual.y);
            if (ax == 0f && ay == 0f) return;               // 창이 막 다시 시작된 첫 점 (중앙값 = 자기 자신)
            if (ax > .12f || ay > .12f) return;              // 다른 곳으로 옮겨 보는 중(사카드)은 흔들림이 아님
            xs[next] = ax; ys[next] = ay;
            next = (next + 1) % Size;
            count = Mathf.Min(count + 1, Size);
            if (count < Needed || hold) return;
            Sigma = new Vector2(Percentile(xs), Percentile(ys));
            NeedsRecalibration = Sigma.x > Poor || Sigma.y > Poor;
            Scale = new Vector2(Grow(Sigma.x), Grow(Sigma.y));
        }

        static float Grow(float sigma) => 1f + MaxExtra * Mathf.Clamp01((sigma - Low) / (High - Low));

        float Percentile(float[] values)
        {
            System.Array.Copy(values, sort, count);
            System.Array.Sort(sort, 0, count);
            return sort[Mathf.Clamp(Mathf.RoundToInt(.68f * (count - 1)), 0, count - 1)];
        }
    }
}
