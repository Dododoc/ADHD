using System.Collections.Generic;
using UnityEngine;

// The review controls occupy two distinct gaze areas in the upper camera's viewport.
internal sealed class GazeChoiceOverlay
{
    GUIStyle type;
    internal readonly GazeWordGrains Grains = new GazeWordGrains();

    internal void Paint(Camera camera, GazeChoice choice, string label, float targetSeconds,
        bool mouse, GazeChoiceSettings settings, bool inPlace, PlaceQuestionPrint surveyPrint = null)
    {
        if (camera == null || string.IsNullOrEmpty(label) || Event.current.type != EventType.Repaint) return;
        if (choice.Locked < 0 && !mouse && inPlace) return;
        Rect viewport = camera.pixelRect;
        Rect frame = new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height);
        Rect reviewWord = Pixels(new Rect(.317f,.29f,.366f,.43f),frame);
        Color oldColor = GUI.color;
        int oldDepth = GUI.depth;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.depth = -100;
        GUI.matrix = Matrix4x4.identity;
        GUI.BeginGroup(frame);
        try
        {
            type ??= new GUIStyle(GUI.skin.label) { font = MarketLettering.GetFont(),
                alignment = TextAnchor.MiddleCenter, wordWrap = true, padding = new RectOffset(3, 3, 1, 1) };
            if (choice.Locked < 0)
            {
                var banner = new Rect(frame.width*.22f, frame.height*.025f, frame.width*.56f, frame.height*.14f);
                Fill(banner, new Color(.025f,.02f,.017f,.67f));
                Write(banner, label, frame.height*.04f, new Color(1f,.91f,.77f));
                Dots(banner, Mathf.Clamp01(choice.Seconds / targetSeconds), frame.height);
                return;
            }

            Fill(new Rect(0,0,frame.width,frame.height),new Color(.025f,.019f,.017f,.87f));
            Write(Pixels(new Rect(.06f,.74f,.88f,.16f),frame),
                mouse ? "이 생각으로 들어갈까요?  아래에서 눌러주세요" :
                choice.Armed ? "왼쪽을 보면 다시 고르고, 오른쪽을 보면 들어갑니다" : "먼저 가운데 단어를 바라보세요",
                frame.height*.043f, new Color(.90f,.84f,.75f));
            if (surveyPrint == null)
                Write(reviewWord, label, frame.height*.064f,new Color(1f,.95f,.83f));
            Action(Pixels(GazeChoice.Cancel,frame),"다시 고르기",0,choice,frame.height,settings);
            Action(Pixels(GazeChoice.Confirm,frame),"들어가기",1,choice,frame.height,settings);
        }
        finally
        {
            GUI.EndGroup();
            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;
            GUI.color = oldColor;
        }
        if (surveyPrint != null)
        {
            // The grain renderer uses absolute screen pixels, outside the viewport GUI group.
            reviewWord.position += frame.position;
            surveyPrint.DrawReviewedWord(reviewWord, label);
        }
    }

    static Rect Pixels(Rect uv, Rect frame) => new Rect(uv.x*frame.width, (1f-uv.yMax)*frame.height,
        uv.width*frame.width, uv.height*frame.height);

    void Action(Rect rect, string text, int id, GazeChoice choice, float height, GazeChoiceSettings settings)
    {
        bool hover = choice.Action == id;
        float alpha = choice.Armed ? 1f : .45f;
        Write(rect,text,height*.052f,new Color(1f,.88f,.70f,alpha));
        var dots = new Rect(rect.x+rect.width*.17f,rect.y+rect.height*.51f,rect.width*.66f,rect.height*.19f);
        Dots(dots,hover ? Mathf.Clamp01(choice.ActionSeconds/settings.confirmationSeconds) : 0,height);
    }

    void Write(Rect rect, string text, float size, Color color)
    {
        GUI.color = Color.white;
        type.normal.textColor = color;
        type.fontSize = Mathf.Max(12,Mathf.RoundToInt(size));
        GUI.Label(rect,text,type);
    }

    static void Dots(Rect area, float progress, float height)
    {
        const int count = 24;
        float size = Mathf.Max(1.5f,height*.0046f);
        for (int i = 0; i < count; i++)
        {
            float t = (i+.5f)/count;
            float x = area.x + t*area.width;
            float y = area.yMax-size*3f - Mathf.Pow(2*t-1,2)*height*.012f;
            bool lit = t <= progress;
            float d = lit ? size : size*.72f;
            Fill(new Rect(x-d*.5f,y,d,d),lit ? new Color(1f,.86f,.66f) : new Color(.72f,.52f,.34f,.5f));
        }
    }

    static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
    }
}

// Each mesh borrows positions from the lettering that was actually drawn. No font atlas
// readback or per-dot GUI draw is needed as the viewer's accepted dwell advances.
internal sealed class GazeWordGrains
{
    readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    static readonly Vector2[] Corners = { new(-1,-1), new(1,-1), new(1,1), new(-1,1) };
    static readonly int Pose = Shader.PropertyToID("_OriginScale");
    static readonly int Motion = Shader.PropertyToID("_Dwell");
    static readonly int Crop = Shader.PropertyToID("_Crop");
    Material ink;
    static Shader shader;
    static bool triedShader;
    internal static bool Supported
    {
        get
        {
            if (!triedShader)
            {
                shader = Resources.Load<Shader>("GazeWordGrains");
                triedShader = true;
            }
            return shader && shader.isSupported;
        }
    }

    internal void Cache(string word, List<Vector3> points)
    {
        if (meshes.ContainsKey(word) || points == null || points.Count == 0) return;
        int seed = 17;
        foreach (char c in word) seed = unchecked(seed * 31 + c);
        var noise = new System.Random(seed);
        int count = Mathf.Clamp(points.Count / 4, Mathf.Min(24, points.Count), 360);
        var positions = new Vector3[count*4];
        var corners = new Vector2[count*4];
        var seeds = new Vector2[count*4];
        var triangles = new int[count*6];
        for (int i=0; i<count; i++)
        {
            // Stratify in typesetting order so the last strokes receive grains as well.
            int index = (int)((i + noise.NextDouble()) * points.Count / count);
            Vector2 target = points[index];
            Vector2 phase = new((float)noise.NextDouble(), (float)noise.NextDouble());
            for (int j=0; j<4; j++)
            {
                positions[4*i+j] = target;
                corners[4*i+j] = Corners[j];
                seeds[4*i+j] = phase;
            }
            int v=4*i, k=6*i;
            triangles[k]=v; triangles[k+1]=v+1; triangles[k+2]=v+2;
            triangles[k+3]=v; triangles[k+4]=v+2; triangles[k+5]=v+3;
        }
        var mesh = new Mesh {name="응시한 단어의 획", hideFlags=HideFlags.DontSave};
        mesh.vertices = positions;
        mesh.uv = corners;
        mesh.uv2 = seeds;
        mesh.triangles = triangles;
        mesh.UploadMeshData(true);
        meshes.Add(word, mesh);
    }

    internal bool Draw(string word, Vector2 origin, Vector2 scale, Rect frame, float emPixels, float dwell, float opacity=1)
    {
        if (dwell <= 0 || opacity <= 0 || !meshes.TryGetValue(word, out Mesh mesh) || !Supported) return false;
        if (!ink) ink = new Material(shader) {hideFlags=HideFlags.DontSave};
        ink.SetVector(Pose, new Vector4(origin.x,origin.y,scale.x,scale.y));
        ink.SetVector(Motion, new Vector4(Mathf.Clamp01(dwell),emPixels,opacity,0));
        ink.SetVector(Crop, new Vector4(frame.xMin,frame.yMin,frame.xMax,frame.yMax));
        GL.PushMatrix();
        try
        {
            GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
            if (!ink.SetPass(0)) return false;
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
            return true;
        }
        finally { GL.PopMatrix(); }
    }

    internal void Dispose()
    {
        foreach (Mesh mesh in meshes.Values) Object.Destroy(mesh);
        meshes.Clear();
        if (ink) Object.Destroy(ink);
        ink = null;
    }
}
