using System.Collections.Generic;
using UnityEngine;

internal static class ImageDotAsset
{
    // Use the actual outermost grains at each height as a transient landing surface.
    // The destination remains the original sample as the interior fills in.
    internal sealed class CrossSections
    {
        const int Rows=112;
        readonly Vector2[] limits=new Vector2[Rows];
        readonly float bottom, rowsPerUnit;

        internal CrossSections(List<Vector4> points)
        {
            bottom=float.PositiveInfinity;
            float top=float.NegativeInfinity;
            foreach (var p in points) { bottom=Mathf.Min(bottom,p.y); top=Mathf.Max(top,p.y); }
            rowsPerUnit=(Rows-1)/Mathf.Max(.0001f,top-bottom);
            for (int i=0;i<Rows;i++) limits[i]=new Vector2(float.PositiveInfinity,float.NegativeInfinity);
            foreach (var p in points)
            {
                int i=Row(p.y);
                limits[i].x=Mathf.Min(limits[i].x,p.x);
                limits[i].y=Mathf.Max(limits[i].y,p.x);
            }
        }

        int Row(float y) => Mathf.Clamp(Mathf.RoundToInt((y-bottom)*rowsPerUnit),0,Rows-1);

        internal float ToEdge(Vector4 p)
        {
            var span=limits[Row(p.y)];
            return (p.x-span.x<span.y-p.x ? span.x : span.y)-p.x;
        }
    }

    internal static bool TryLoad(string resource, out List<Vector4> points)
    {
        const int header = 4, stride = 6;
        const float coordinateScale = 1f / 40000f;
        points = null;
        var asset = Resources.Load<TextAsset>(resource);
        if (asset == null) return false;
        byte[] bytes = asset.bytes;
        if (bytes.Length < header + stride || (bytes.Length - header) % stride != 0 ||
            bytes[2] != 'T' || bytes[3] != '1')
            return false;

        bool imageHeader = bytes[0] == 'D' && bytes[1] == 'O';
        bool legacyCatHeader = bytes[0] == 'C' && bytes[1] == 'A';
        if (!imageHeader && !legacyCatHeader) return false;

        // Signed little-endian x and y, followed by source luminance and interior weight.
        points = new List<Vector4>((bytes.Length - header) / stride);
        for (int offset = header; offset < bytes.Length; offset += stride)
        {
            short x = (short)(bytes[offset] | (bytes[offset + 1] << 8));
            short y = (short)(bytes[offset + 2] | (bytes[offset + 3] << 8));
            points.Add(new Vector4(x * coordinateScale, y * coordinateScale,
                bytes[offset + 5] / 255f, bytes[offset + 4] / 255f));
        }
        return true;
    }
}
