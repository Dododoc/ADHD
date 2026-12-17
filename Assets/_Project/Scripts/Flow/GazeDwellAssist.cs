using System;
using UnityEngine;

namespace FlowFinalOriginal
{
    // 12/17 사용자: "원하는 문구를 봤는데 동그라미가 그 문구 오른쪽 위에 가 있음 → 한곳에 몇 초 이상 머무르면 가까운 것이 점점 선택되게".
    // 판정 범위를 무작정 넓히지 않고, 시선이 한곳에 StillSeconds 이상 가만히 머물렀을 때만 가장 가까운 대상을 고른다.
    // 거리 = 대상 칸 반 크기로 나눈 타원 거리. 가까운 쪽이 두 번째보다 15% 이상 가깝지 않으면(중간쯤) 고르지 않음.
    internal sealed class GazeDwellAssist
    {
        internal const float StillSeconds = 1.2f;
        Vector2 anchor;
        float since = -1f;
        internal float StillFor { get; private set; }

        internal void Reset() { since = -1f; StillFor = 0f; }

        // tol: 같은 자리로 보는 거리 (포인터 좌표, 가로 · 세로)
        internal bool Still(Vector2 p, float now, Vector2 tol)
        {
            if (since < 0f || Mathf.Abs(p.x - anchor.x) > tol.x || Mathf.Abs(p.y - anchor.y) > tol.y)
            {
                anchor = p; since = now; StillFor = 0f; return false;
            }
            anchor = Vector2.Lerp(anchor, p, .08f);
            StillFor = now - since;
            return StillFor >= StillSeconds;
        }

        internal static int Nearest(int count, Func<int, Rect> rect, Func<int, bool> usable, Vector2 p, float radius)
        {
            int best = -1; float dBest = float.MaxValue, dSecond = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!usable(i)) continue;
                var r = rect(i);
                if (r.width <= 0f || r.height <= 0f) continue;
                Vector2 d = p - r.center;
                float e = new Vector2(d.x / (r.width * .5f), d.y / (r.height * .5f)).magnitude;
                if (e < dBest) { dSecond = dBest; dBest = e; best = i; }
                else if (e < dSecond) dSecond = e;
            }
            if (best < 0 || dBest > radius) return -1;
            if (dSecond < float.MaxValue && dSecond < dBest * 1.15f) return -1;
            return best;
        }
    }
}
