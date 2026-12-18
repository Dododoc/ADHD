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
        // 12/17 사용자: "가만히 봐도 시선은 떨리는데, 아예 멈춰야 하면 발동이 안 됨" → '멈춤'이 아니라 '모여 있음'.
        // 최근 StillSeconds 동안의 점 중 75% 이상이 그 중앙값 둘레(tol) 안이면 머무는 것으로 봄. 가끔 튀는 점은 무시.
        readonly System.Collections.Generic.Queue<(float t, Vector2 p)> recent = new();
        readonly System.Collections.Generic.List<float> xs = new(), ys = new();
        internal float StillFor { get; private set; }
        /// 12/17 사용자: "안경 반사로 시선이 구석으로 튀거나 휙 움직일 때 근처 답이 저절로 골라지면 안 됨"
        /// → 가까운 답은 지금 점이 아니라 '모인 곳의 중앙값'으로 재고(튄 점 하나로 옆 답이 잡히지 않게),
        ///   지금 점이 모인 곳 밖(튐)이거나 화면 가장자리(카메라가 놓쳐 끝으로 붙은 값)면 보조하지 않음
        internal Vector2 Center { get; private set; }
        const float EdgeBand = .03f;   // 화면 끝 3% 안의 점은 믿지 않음 (추적이 놓치면 끝에 붙음)
        static bool AtEdge(Vector2 p) => p.x < EdgeBand || p.x > 1f - EdgeBand || p.y < EdgeBand || p.y > 1f - EdgeBand;

        internal void Reset() { recent.Clear(); StillFor = 0f; }

        // tol: 중앙값에서 이만큼 안이면 같은 곳 (포인터 좌표, 가로 · 세로). Tol()로 관객 흔들림에 맞춘 값을 씀
        internal bool Still(Vector2 p, float now, Vector2 tol)
        {
            recent.Enqueue((now, p));
            while (recent.Count > 0 && now - recent.Peek().t > StillSeconds) recent.Dequeue();
            float span = recent.Count > 0 ? now - recent.Peek().t : 0f;
            if (recent.Count < 6 || span < StillSeconds * .9f) { StillFor = 0f; return false; }
            xs.Clear(); ys.Clear();
            foreach (var r in recent) { xs.Add(r.p.x); ys.Add(r.p.y); }
            xs.Sort(); ys.Sort();
            float mx = xs[xs.Count / 2], my = ys[ys.Count / 2];
            int inside = 0;
            foreach (var r in recent) if (Mathf.Abs(r.p.x - mx) <= tol.x && Mathf.Abs(r.p.y - my) <= tol.y) inside++;
            Center = new Vector2(mx, my);
            bool now_in = Mathf.Abs(p.x - mx) <= tol.x && Mathf.Abs(p.y - my) <= tol.y;
            bool still = inside >= recent.Count * .75f && now_in && !AtEdge(Center) && !AtEdge(p);
            StillFor = still ? span : 0f;
            return still;
        }

        // 둘레 크기: 기본 150px, 흔들림이 큰 관객은 흔들림(68% 백분위)의 3배까지. spacePx = 포인터 좌표 0~1이 차지하는 화면 픽셀
        internal static Vector2 Tol(Vector2 spacePx)
        {
            float px = FlowRehearsal.StillTolPx;
            return new Vector2(px / Mathf.Max(1f, spacePx.x), px / Mathf.Max(1f, spacePx.y));
        }

        // 12/18 사용자: "공간 선택 다음 선택 장면들이 판정이 다른 느낌 → 모두 비슷하게". 풍경 질문과 같은 방식:
        // 칸(판정 상자) 반 크기로 나눈 거리가 1.25(후함 1.5) 안인 가장 가까운 대상. 보던 대상은 1.3배까지 유지.
        // 두 대상의 중간쯤(가까운 쪽이 15% 이상 더 가깝지 않음)은 보던 대상이 아니면 안 셈. 칸 사이 빈 곳도 가까운 쪽으로 들어감
        internal static float ChoiceRadius => FlowRehearsal.GenerousNow ? 1.5f : 1.25f;
        internal static int Closest(int count, Func<int, Rect> rect, Func<int, bool> usable, Vector2 p, int current)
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
            if (best < 0) return -1;
            float radius = ChoiceRadius * (best == current ? 1.3f : 1f);
            if (dBest > radius) return -1;
            if (best != current && dSecond < float.MaxValue && dSecond < dBest * 1.15f) return -1;
            return best;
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
