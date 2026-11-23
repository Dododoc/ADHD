using System;
using UnityEngine;

namespace ADHD.Pixelfx
{
    // pixelfx `render.mjs --sheet`이 쓰는 Aseprite 형식 JSON 중 필요한 필드만 읽는다.
    [Serializable] public class PfxRect { public int x, y, w, h; }
    [Serializable] public class PfxFrame { public PfxRect frame; public int duration; }
    [Serializable] public class PfxSize { public int w, h; }
    [Serializable] public class PfxMeta { public string id; public int fps; public bool loop; public int[] frameSize; public int[] pivot; }
    [Serializable] public class PfxMetaRoot { public PfxSize size; public PfxMeta pixelfx; }
    [Serializable] public class PfxFile { public PfxFrame[] frames; public PfxMetaRoot meta; }

    public struct SheetFrame
    {
        public Rect rect;     // Unity 텍스처 좌표 (왼쪽 아래 기준, 픽셀)
        public Vector2 pivot; // 0~1, 왼쪽 아래 기준
    }

    public static class PixelfxSheet
    {
        public static PfxFile Parse(string json)
        {
            var f = JsonUtility.FromJson<PfxFile>(json);
            if (f == null || f.frames == null || f.frames.Length == 0 || f.meta == null || f.meta.pixelfx == null || f.meta.size == null)
                throw new FormatException("pixelfx 시트 JSON이 아닙니다 (frames, meta.size, meta.pixelfx 중 없음)");
            return f;
        }

        // pixelfx 좌표는 왼쪽 위 기준이라 y를 뒤집는다.
        public static SheetFrame[] Frames(PfxFile f)
        {
            int texH = f.meta.size.h;
            int[] p = f.meta.pixelfx.pivot;
            var result = new SheetFrame[f.frames.Length];
            for (int i = 0; i < f.frames.Length; i++)
            {
                PfxRect r = f.frames[i].frame;
                result[i] = new SheetFrame
                {
                    rect = new Rect(r.x, texH - r.y - r.h, r.w, r.h),
                    pivot = new Vector2((float)p[0] / r.w, 1f - (float)p[1] / r.h),
                };
            }
            return result;
        }
    }
}
