using UnityEngine;
using UnityEngine.UI;

// Samples colour from the adjoining pictures. The palette is never drawn to the canvas.
internal sealed class ProjectionFilmEdge : MonoBehaviour
{
    internal float strength = 1;
    const float Reach = .14f;
    RectTransform viewport;
    RawImage filmStart, filmEnd, artwork;
    Image filmDim;
    Camera upperCamera;
    bool fitArtwork;
    Material sampler, upperGrade, lowerGrade, originalArt, originalStart, originalEnd;
    RenderTexture palette;

    internal void Configure(RectTransform lower, RawImage start, RawImage end, Image dim)
    {
        viewport = lower;
        filmStart = start;
        filmEnd = end;
        filmDim = dim;
        var samplingShader = Resources.Load<Shader>("ProjectionEdgeSample");
        var gradingShader = Resources.Load<Shader>("ProjectionEdgeDiffusion");
        if (!samplingShader || !gradingShader || !samplingShader.isSupported || !gradingShader.isSupported) return;
        sampler = new Material(samplingShader) { hideFlags = HideFlags.DontSave };
        upperGrade = new Material(gradingShader) { hideFlags = HideFlags.DontSave };
        lowerGrade = new Material(gradingShader) { hideFlags = HideFlags.DontSave };
        palette = new RenderTexture(384,64,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
        {
            name = "인접 화면의 색 표본", wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear, useMipMap = true, autoGenerateMips = false
        };
        palette.Create();
        upperGrade.SetTexture("_Palette",palette);
        lowerGrade.SetTexture("_Palette",palette);
    }

    internal void Follow(RawImage source, Camera camera, bool fit)
    {
        artwork = source;
        upperCamera = camera;
        fitArtwork = fit;
        if (!palette) return;
        originalArt = artwork.material;
        originalStart = filmStart.material;
        originalEnd = filmEnd.material;
        artwork.material = upperGrade;
        filmStart.material = filmEnd.material = lowerGrade;
    }

    void LateUpdate()
    {
        if (!palette || !artwork || !artwork.texture || !upperCamera) return;
        var parent = (RectTransform)filmDim.transform.parent;
        Rect bounds = viewport.rect, frame = parent.rect;
        Vector2 min = parent.InverseTransformPoint(viewport.TransformPoint(bounds.min));
        Vector2 max = parent.InverseTransformPoint(viewport.TransformPoint(bounds.max));
        Vector2 size = max-min;
        if (size.x <= 0 || size.y <= 0 || frame.width <= 0 || frame.height <= 0) return;
        Vector4 filmMap = new(size.x/frame.width,size.y/frame.height,
            (min.x-frame.xMin)/frame.width,(max.y-frame.yMin)/frame.height);
        sampler.SetVector("_FilmMap",filmMap);
        float aspect = upperCamera.aspect / ((float)ThoughtGrainFormation.Width / ThoughtGrainFormation.Height);
        Vector2 fit = fitArtwork ? new Vector2(Mathf.Max(1,aspect),Mathf.Max(1,1/aspect)) : Vector2.one;
        Rect uv = artwork.uvRect;
        sampler.SetVector("_ArtMap",new Vector4(fit.x,fit.y,uv.y,uv.height));
        sampler.SetTexture("_FilmStart",filmStart.texture);
        sampler.SetTexture("_FilmEnd",filmEnd.texture);
        Color dim = filmDim.color;
        Color tone = QualitySettings.activeColorSpace == ColorSpace.Linear ? dim.linear : dim;
        sampler.SetVector("_Dim",new Vector4(tone.r,tone.g,tone.b,dim.a));
        float scale = filmStart.rectTransform.localScale.x;
        sampler.SetVector("_Film",new Vector4(scale,filmStart.color.a,filmEnd.color.a,Reach));
        RenderTexture previous = RenderTexture.active;
        bool srgb = GL.sRGBWrite;
        GL.sRGBWrite = palette.sRGB;
        Graphics.Blit(artwork.texture,palette,sampler);
        palette.GenerateMips();
        GL.sRGBWrite = srgb;
        RenderTexture.active = previous;

        // Convert each original image's UV to horizontal position and signed distance to the join.
        upperGrade.SetVector("_Panel",new Vector4(1/fit.x,1/(fit.y*uv.height),
            .5f-.5f/fit.x,.5f-(.5f+uv.y/uv.height)/fit.y));
        lowerGrade.SetVector("_Panel",new Vector4(scale/filmMap.x,scale/filmMap.y,
            ((1-scale)*.5f-filmMap.z)/filmMap.x,((1-scale)*.5f-filmMap.w)/filmMap.y));
        float amount = strength * artwork.color.a * Mathf.Max(filmStart.color.a,filmEnd.color.a);
        upperGrade.SetVector("_Grade",new Vector4(amount,Reach,1,0));
        lowerGrade.SetVector("_Grade",new Vector4(amount,Reach,0,0));
    }

    void OnDisable()
    {
        if (artwork && upperGrade && artwork.material == upperGrade) artwork.material = originalArt;
        if (filmStart && lowerGrade && filmStart.material == lowerGrade) filmStart.material = originalStart;
        if (filmEnd && lowerGrade && filmEnd.material == lowerGrade) filmEnd.material = originalEnd;
    }

    void OnDestroy()
    {
        if (palette) { palette.Release(); Destroy(palette); }
        if (upperGrade) Destroy(upperGrade);
        if (lowerGrade) Destroy(lowerGrade);
        if (sampler) Destroy(sampler);
    }
}
