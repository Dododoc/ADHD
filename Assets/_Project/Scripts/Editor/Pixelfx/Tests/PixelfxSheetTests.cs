using System;
using NUnit.Framework;
using UnityEngine;

namespace ADHD.Pixelfx.Tests
{
    // 값은 실제 `render.mjs impacts/ground-slam --sheet --fps 12` 출력에서 가져옴 (시트 1728x1456, 프레임 288x208, 피벗 144,164)
    public class PixelfxSheetTests
    {
        const string Json =
            "{\"frames\":[{\"filename\":\"ground-slam 0\",\"frame\":{\"x\":0,\"y\":0,\"w\":288,\"h\":208},\"duration\":83}," +
            "{\"filename\":\"ground-slam 1\",\"frame\":{\"x\":288,\"y\":0,\"w\":288,\"h\":208},\"duration\":83}]," +
            "\"meta\":{\"size\":{\"w\":1728,\"h\":1456},\"pixelfx\":{\"id\":\"impacts/ground-slam\",\"fps\":12,\"loop\":false,\"frameSize\":[288,208],\"pivot\":[144,164]}}}";

        [Test]
        public void Parse_ReadsFpsLoopAndFrameCount()
        {
            PfxFile f = PixelfxSheet.Parse(Json);
            Assert.AreEqual(12, f.meta.pixelfx.fps);
            Assert.IsFalse(f.meta.pixelfx.loop);
            Assert.AreEqual(2, f.frames.Length);
        }

        [Test]
        public void Frames_FlipYToBottomLeft()
        {
            SheetFrame[] fr = PixelfxSheet.Frames(PixelfxSheet.Parse(Json));
            Assert.AreEqual(new Rect(288, 1248, 288, 208), fr[1].rect);
        }

        [Test]
        public void Frames_PivotNormalizedFromBottomLeft()
        {
            Vector2 p = PixelfxSheet.Frames(PixelfxSheet.Parse(Json))[0].pivot;
            Assert.AreEqual(0.5f, p.x, 1e-4f);
            Assert.AreEqual(1f - 164f / 208f, p.y, 1e-4f);
        }

        [Test]
        public void Parse_RejectsNonPixelfxJson()
        {
            Assert.Throws<FormatException>(() => PixelfxSheet.Parse("{\"frames\":[]}"));
        }
    }
}
