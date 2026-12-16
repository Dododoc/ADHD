using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ADHD.Flow
{
    public partial class LowerScreen
    {
        [Header("마지막 질문 · 일기에서 생각 공간으로")]
        [SerializeField] bool questionStage1217 = true;
        [SerializeField, Min(.1f)] float questionWriteSeconds = 1.2f;
        [SerializeField, Min(0)] float questionInkHoldSeconds = 1.2f;
        [SerializeField, Min(.1f)] float questionFadeSeconds = 1.2f;
        [SerializeField, Min(0)] float questionBeforeLiftSeconds = .4f;
        [SerializeField, Min(.1f)] float questionLiftSeconds = 2f;
        [SerializeField, Min(.01f)] float questionOverlapSeconds = .3f;
        [SerializeField, Min(0)] float questionReadSeconds = 5f;
        [SerializeField, Min(.1f)] float questionBreathSeconds = 5f;
        [SerializeField, Min(.1f)] float questionScatterSeconds = 2.5f;
        [SerializeField, Min(0)] float questionClearSeconds = 2f;

        internal event System.Action<string, Rect> DiaryQuestionLift;
        internal bool QuestionStageActive { get; private set; }
        internal float QuestionStageTime { get; private set; }
        float FadeAt => questionWriteSeconds + questionInkHoldSeconds;
        float LiftAt => FadeAt + questionFadeSeconds + questionBeforeLiftSeconds;
        float ReadAt => LiftAt + questionLiftSeconds;
        float ScatterAt => ReadAt + questionReadSeconds;
        float ScatterEnd => ScatterAt + questionScatterSeconds;
        float Lift => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LiftAt, ReadAt, QuestionStageTime));
        float Scatter => Mathf.InverseLerp(ScatterAt, ScatterEnd, QuestionStageTime);
        internal float QuestionMotionRate => QuestionStageActive ? 1f - .5f * Lift * (1f - Mathf.SmoothStep(0, 1, Scatter)) : 1f;
        internal float QuestionFilmFade => QuestionStageActive ? Mathf.InverseLerp(FadeAt, FadeAt + questionFadeSeconds, QuestionStageTime) : 0f;

        Material questionMaterial;
        Mesh questionMesh;
        RenderTexture questionAtlas;
        Rect questionBounds;
        float questionSize;
        [Tooltip("12/17 사용자: 마지막 질문을 더 크게 (예전 56 · 화면 폭 84%까지)")]
        [SerializeField] float questionFinalEm = 84f;
        bool questionClaimed;

        void ResetQuestionStage()
        {
            QuestionStageActive = questionClaimed = false;
            QuestionStageTime = 0f;
            questionBounds = default;
            if (questionAtlas) questionAtlas.Release();
        }

        bool PrepareQuestionInk()
        {
            if (questionMaterial) return true;
            var shader = Resources.Load<Shader>("FlowFinalQuestion");
            if (!shader || !shader.isSupported) return false;
            questionMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            questionMesh = new Mesh { name = "Diary · question" };
            owned.Add(questionMaterial);
            owned.Add(questionMesh);
            return true;
        }

        IEnumerator StageQuestion(string prefix, string text, string rgb, float rate)
        {
            QuestionStageActive = true;
            bool lifted = false, scattered = false;
            string solid = "<color=#" + rgb + ">" + text + "</color>";
            var pen = new StringBuilder(prefix.Length + text.Length * 26);
            var ink = diaryQuestionInk;
            // Keep the final lines on the page even on the longest diary paths.
            ink.text = prefix + solid;
            if (ink.preferredHeight > ink.rectTransform.rect.height && prefix.EndsWith("\n\n"))
                prefix = prefix.Substring(0, prefix.Length - 1);

            for (float t = 0; t < ScatterEnd + questionClearSeconds; t += Time.deltaTime * rate)
            {
                QuestionStageTime = t;
                if (t < questionWriteSeconds)
                {
                    float u = t / questionWriteSeconds;
                    float head = u * (text.Length + 4f);
                    float pressure = Mathf.Lerp(.88f, 1f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.8f, 1f, u)));
                    pen.Clear().Append(prefix);
                    for (int i = 0; i < text.Length; i++)
                    {
                        // Transparent trailing characters keep the final wrap from the first frame.
                        int a = Mathf.RoundToInt(255 * pressure * Mathf.Clamp01((head - i) / 4f));
                        pen.Append("<color=#").Append(rgb).Append(a.ToString("X2")).Append('>').Append(text[i]).Append("</color>");
                    }
                    ink.text = pen.ToString();
                }
                else if (questionBounds.width <= 0)
                {
                    ink.text = prefix + solid;
                    Canvas.ForceUpdateCanvases();
                    if (!CaptureQuestion())
                    {
                        Debug.LogWarning("Diary: no visible pen strokes, using original rise.");
                        ResetQuestionStage();
                        yield break;
                    }
                }

                if (!lifted && t >= LiftAt)
                {
                    lifted = true;
                    DiaryQuestionLift?.Invoke(text, questionBounds);
                    CutMarker?.Invoke(diaryClip, "question_rise");
                }
                if (!scattered && t >= ScatterAt)
                {
                    scattered = true;
                    CutMarker?.Invoke(diaryClip, "question_scatter");
                }
                diaryQuestionGroup.alpha = 1f - Handoff;
                yield return null;
            }
            QuestionStageTime = ScatterEnd + questionClearSeconds;
            diaryQuestionGroup.alpha = 0;
        }

        // The question box also contains transparent spacer lines. Only its
        // actual ink quads define the origin, including automatic line wraps.
        bool CaptureQuestion()
        {
            var label = diaryQuestionInk;
            var vertices = label.cachedTextGenerator.verts;
            var canvas = label.canvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var rt = label.rectTransform;
            float px = label.pixelsPerUnit;
            Vector2 ScreenPoint(Vector3 p)
            {
                Vector2 v = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(p / px));
                return new Vector2(v.x, Screen.height - v.y);
            }
            var glyphs = new List<int>();
            var lo = new Vector2(Screen.width, Screen.height);
            var hi = Vector2.zero;
            for (int i = 0; i + 3 < vertices.Count; i += 4)
            {
                if (vertices[i].color.a == 0) continue;
                Vector2 a = ScreenPoint(vertices[i].position), b = ScreenPoint(vertices[i + 2].position);
                if (Mathf.Abs(a.x - b.x) < .5f || Mathf.Abs(a.y - b.y) < .5f) continue;
                lo = Vector2.Min(lo, Vector2.Min(a, b));
                hi = Vector2.Max(hi, Vector2.Max(a, b));
                glyphs.Add(i);
            }
            if (glyphs.Count == 0 || !label.mainTexture) return false;
            var wall = new Vector2(Screen.width, Screen.height);
            questionBounds = new Rect(lo / wall, (hi - lo) / wall);
            questionSize = Vector2.Distance(ScreenPoint(Vector3.zero), ScreenPoint(Vector3.up * (label.fontSize * px))) / wall.x;
            BuildQuestionMesh(vertices, glyphs, ScreenPoint, lo, hi);

            // Dynamic fonts may repack the atlas while the question is in flight.
            var atlas = label.mainTexture;
            if (!questionAtlas)
            {
                questionAtlas = new RenderTexture(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                { name = "Diary · ink atlas", filterMode = FilterMode.Bilinear };
                owned.Add(questionAtlas);
            }
            var previous = RenderTexture.active;
            try { Graphics.Blit(atlas, questionAtlas); }
            finally { RenderTexture.active = previous; }
            questionMaterial.SetTexture("_Ink", questionAtlas);
            return true;
        }

        // Both layers use the original handwriting UVs. No re-typesetting or
        // screen readback at the projector boundary. The mesh is built once.
        void BuildQuestionMesh(IList<UIVertex> v, List<int> glyphs, System.Func<Vector3, Vector2> screenPoint, Vector2 lo, Vector2 hi)
        {
            var points = new List<Vector3>();
            var tex = new List<Vector2>();
            var grains = new List<Vector4>();
            var paper = new List<int>();
            var dust = new List<int>();
            var random = new System.Random(1217);
            Vector2[] corners = { new(-1,-1), new(1,-1), new(1,1), new(-1,1) };
            void Quad(List<int> triangles)
            {
                int n = points.Count;
                triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
                triangles.Add(n); triangles.Add(n+2); triangles.Add(n+3);
            }
            for (int g = 0; g < glyphs.Count; g++)
            {
                int i = glyphs[g];
                Quad(paper);
                for (int j = i; j < i+4; j++)
                {
                    points.Add((screenPoint(v[j].position) - lo) / (hi - lo));
                    tex.Add(v[j].uv0);
                    grains.Add(Vector4.zero);
                }
                Vector2 a = screenPoint(v[i].position), b = screenPoint(v[i+2].position);
                int nx = Mathf.Max(1, Mathf.RoundToInt(19 * Mathf.Abs(a.x-b.x) / (Screen.width * questionSize)));
                int ny = Mathf.Max(1, Mathf.RoundToInt(19 * Mathf.Abs(a.y-b.y) / (Screen.width * questionSize)));
                float rank = (glyphs.Count-1-g) / (float)Mathf.Max(1,glyphs.Count-1);
                for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    float u = (x + .23f + .54f * (float)random.NextDouble()) / nx;
                    float w = (y + .23f + .54f * (float)random.NextDouble()) / ny;
                    Vector2 ink = Vector2.Lerp(Vector2.Lerp(v[i].uv0, v[i+1].uv0, u),
                        Vector2.Lerp(v[i+3].uv0, v[i+2].uv0, u), w);
                    Vector2 center = (a + (b-a)*new Vector2(u,w) - lo) / (hi - lo);
                    float seed = (float)random.NextDouble();
                    Quad(dust);
                    foreach (var corner in corners)
                    {
                        points.Add(center);
                        tex.Add(ink);
                        grains.Add(new Vector4(corner.x, corner.y, seed, rank));
                    }
                }
            }
            questionMesh.Clear();
            questionMesh.indexFormat = points.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            questionMesh.SetVertices(points);
            questionMesh.SetUVs(0, tex);
            questionMesh.SetUVs(1, grains);
            questionMesh.subMeshCount = 2;
            questionMesh.SetTriangles(paper, 0);
            questionMesh.SetTriangles(dust, 1);
        }

        float Handoff => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LiftAt, LiftAt + questionOverlapSeconds, QuestionStageTime));
        internal void TakeQuestion() => questionClaimed = true;
        internal void PaintQuestionOnPaper()
        {
            if (QuestionFilmFade <= 0 || questionBounds.width <= 0) return;
            // The compositor covers the UI as the edge fades. Keep its exact
            // glyphs over the scenery until the upper painter takes ownership.
            float ink = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .65f, QuestionFilmFade));
            DrawQuestion(questionBounds, ink * (questionClaimed ? 1f - Handoff : 1f));
        }
        internal void PaintQuestionFlight(Rect origin)
        {
            if (questionClaimed) DrawQuestion(origin, Mathf.Min(1f, 2f * Handoff));
        }

        void DrawQuestion(Rect origin, float alpha)
        {
            if (alpha <= 0 || Scatter >= 1 || !questionMesh || !questionMaterial) return;
            var wall = new Vector2(Screen.width, Screen.height);
            float scale = Mathf.Min(questionFinalEm / (FlowFinalOriginal.ThoughtFringe.CanvasSize.x * questionSize), .9f / origin.width);
            float breath = Mathf.Max(0, QuestionStageTime - ReadAt) / Mathf.Max(.1f, questionBreathSeconds);
            float growth = Mathf.Lerp(1f, scale, Lift) * (1 + .01f * Mathf.Sin(2 * Mathf.PI * breath) * (1 - Scatter));
            var center = Vector2.Lerp(origin.center, new Vector2(.5f, .42f), Lift) * wall;
            var size = origin.size * wall * growth;
            float dots = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, 1f, Lift));
            questionMaterial.SetVector("_Bounds", new Vector4(center.x, center.y, size.x, size.y));
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
                void Layer(int sub, float brightness)
                {
                    if (brightness <= 0) return;
                    questionMaterial.SetVector("_Flight", new Vector4(Scatter, QuestionStageTime, brightness, wall.x * questionSize * growth));
                    if (questionMaterial.SetPass(0)) Graphics.DrawMeshNow(questionMesh, Matrix4x4.identity, sub);
                }
                Layer(0, alpha * (1f - dots));
                Layer(1, alpha * dots);
            }
            finally { GL.PopMatrix(); }
        }
    }
}
