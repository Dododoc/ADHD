using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class CampFormation
{
    private const int ParticleLimit = 65000;
    private static readonly Vector2[] Corners = { new(-1,-1), new(1,-1), new(1,1), new(-1,1) };
    private readonly Material material;
    private readonly UpperProjectionFlowField gazeFlow;
    private readonly Mesh mesh;
    private readonly int motif;
    private readonly bool imageDots;
    private int frame = -1;
    private Vector2 pointerPosition;
    private float pointerVisibility;
    private readonly ProjectionPointerWake pointerWake = new();

    internal RenderTexture Surface { get; }

    internal CampFormation(Shader shader, CampThoughts.Image image, int choice,
        Vector2 origin, List<Vector3> lettering, float glyphScale, Vector2 echoCenter, List<Vector3> echoLetters,
        UpperProjectionFlowField sharedFlow)
    {
        gazeFlow = sharedFlow;
        motif = (int)image;
        if (shader == null || !shader.isSupported) return;
        string resource = image switch
        {
            CampThoughts.Image.Fire => "CampFire",
            CampThoughts.Image.Family => "CampFamily",
            CampThoughts.Image.Phone => "CampCalendar",
            CampThoughts.Image.Music => "CampMusic",
            CampThoughts.Image.Table => "CampTable",
            CampThoughts.Image.Solitude => "CampSolitude",
            CampThoughts.Image.Smoke => "CampSmoke",
            _ => null
        };
        List<Vector4> imagePoints = null;
        imageDots = resource != null && ImageDotAsset.TryLoad("FormationDots/" + resource, out imagePoints);
        List<CampPointForms.Point> points = imageDots ? null : CampPointForms.Build(image,choice);
        if (!imageDots && points.Count == 0) return;
        material = new Material(shader) { hideFlags = HideFlags.DontSave };
        Surface = new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32) {
            name = "캠핑장 형체화 입자", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        Surface.Create();

        int count = imageDots ? Mathf.Clamp(imagePoints.Count,46000,ParticleLimit) : Mathf.Min(points.Count,ParticleLimit);
        var sources = new Vector3[count*4];
        var destinations = new List<Vector3>(count*4);
        var corners = new List<Vector2>(count*4);
        var echoes = new List<Vector2>(count*4);
        var details = new List<Vector4>(count*4);
        var triangles = new int[count*6];
        var rng = new System.Random(377 + choice * 71);
        var sections = imageDots ? new ImageDotAsset.CrossSections(imagePoints) : null;
        int letterCount = lettering.Count;
        for (int i = 0; i < count; i++)
        {
            Vector3 destination;
            float light, motion;
            if (imageDots)
            {
                bool permanent = i < imagePoints.Count;
                Vector4 point = imagePoints[permanent ? i : rng.Next(imagePoints.Count)];
                destination = new Vector3(point.x, point.y, sections.ToEdge(point));
                light = permanent ? point.w : 0;
                motion = point.z;
            }
            else
            {
                int pick = rng.Next(i,points.Count);
                (points[i], points[pick]) = (points[pick], points[i]);
                CampPointForms.Point point = points[i];
                destination = point.Position;
                light = point.Light;
                motion = point.Motion;
            }
            Vector3 glyph = letterCount > 0 ? lettering[rng.Next(letterCount)] : Vector3.zero;
            Vector3 source = new(origin.x + glyphScale * glyph.x / 1600, 1 - origin.y + glyphScale * glyph.y / 900, 0);
            var data = new Vector4(light,motion,(float)rng.NextDouble(),(float)rng.NextDouble());
            // Sample both ends once. Gathering and release share a stable particle identity.
            Vector2 echo = source;
            if ((i & 3) == 0 && echoLetters.Count > 0)
            {
                Vector3 letter = echoLetters[rng.Next(echoLetters.Count)];
                echo = new Vector2(echoCenter.x + letter.x / 1600, 1 - echoCenter.y + letter.y / 900);
            }
            int first = i * 4;
            for (int c = 0; c < 4; c++)
            {
                sources[first+c] = source;
                corners.Add(Corners[c]);
                destinations.Add(destination);
                details.Add(data);
                echoes.Add(echo);
            }
            int offset = i*6;
            triangles[offset] = first;
            triangles[offset+1] = first+1;
            triangles[offset+2] = first+2;
            triangles[offset+3] = first;
            triangles[offset+4] = first+2;
            triangles[offset+5] = first+3;
        }

        mesh = new Mesh { name = "캠핑장 입자 변환", indexFormat = IndexFormat.UInt32 };
        mesh.vertices = sources;
        mesh.SetUVs(0,corners);
        mesh.SetUVs(1,destinations);
        mesh.SetUVs(2,details);
        mesh.SetUVs(3,echoes);
        mesh.SetIndices(triangles,MeshTopology.Triangles,0,false);
        mesh.bounds = new Bounds(Vector3.one * .5f,Vector3.one * 8);
        mesh.UploadMeshData(true);
    }

    internal void Render(float age, Vector2 cursor)
    {
        if (material == null || frame == Time.frameCount) return;
        frame = Time.frameCount;
        gazeFlow.Bind(material);
        material.SetVector("_Form",new Vector4(age,motif,1f / Surface.width,1f / Surface.height));
        material.SetFloat("_ImageDots",imageDots ? 1f : 0f);
        bool inside = cursor.x >= 0 && cursor.x <= 1 && cursor.y >= 0 && cursor.y <= 1;
        if (inside) pointerPosition = new Vector2(cursor.x,1-cursor.y);
        pointerVisibility = Mathf.Lerp(pointerVisibility,inside ? 1f : 0f,1f-Mathf.Exp(-16f*Time.unscaledDeltaTime));
        material.SetVector("_ImagePointer", new Vector4(pointerPosition.x,pointerPosition.y,pointerVisibility,0));
        material.SetVectorArray("_PointerWake",pointerWake.Update(pointerPosition,inside,.18f));
        material.SetVectorArray("_PointerWakeDirection",pointerWake.Directions);
        RenderTexture previous = RenderTexture.active;
        try
        {
            RenderTexture.active = Surface;
            GL.Clear(false,true,Color.clear);
            if (material.SetPass(0)) Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
        }
        finally
        {
            RenderTexture.active = previous;
        }
    }

    internal void Dispose()
    {
        if (Surface != null)
        {
            Surface.Release();
            Object.Destroy(Surface);
        }
        if (mesh != null) Object.Destroy(mesh);
        if (material != null) Object.Destroy(material);
    }
}
