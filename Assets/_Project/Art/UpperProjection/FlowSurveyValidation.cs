using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using System.IO;
using UnityEngine.InputSystem;
#endif

// Both FlowFinal and its editor rehearsal measure the same transition lights.
// The numbered comparison, its recording and its UI exist only in the editor.
public sealed class FlowSurveyValidation : MonoBehaviour
{
    internal const float Settle = 1.8f;
    public static bool TransitionTrial
    {
        get
        {
            if (FlowFinalOriginal.FlowRehearsal.Exhibition) return true;
#if UNITY_EDITOR
            return UniGazeUnityClient.FriendPlus && !UniGazeUnityClient.EyePair &&
                UnityEditor.SessionState.GetBool(TransitionKey,false);
#else
            return false;
#endif
        }
    }
    static float Mid(List<float> data)
    {
        if (data.Count == 0) return float.NaN;
        data.Sort();
        return (data[(data.Count-1)/2]+data[data.Count/2])*.5f;
    }
#if UNITY_EDITOR
    const string Report = "Library/FlowLiveGaze.status";
    internal const float Measure = 4f;
    const int FirstTrials = 8;
    public const string ParticleSession = "FlowFinal.LiveGaze.ParticlePreviewForPlay";
    bool particlePreview, paired;
    HeadCheck head;
    public const string TransitionKey = "FlowFinal.LiveGaze.TransitionCheckForPlay";
    TransitionCheck afterTransition;
    internal bool ShowingTargets => afterTransition != null;
    public bool ReadingTransition => afterTransition != null || (trial == 1 && Now < started + Settle + .25);
    public const string HeadSession = "FlowFinal.LiveGaze.HeadCondition";
    public static string HeadCondition
    {
        get
        {
            if (!UniGazeUnityClient.FriendPlus) return "";
            string value = UnityEditor.SessionState.GetString(HeadSession,"");
            return value == "glasses" || value == "bare" ? value : "";
        }
    }
    public string FinishReason { get; private set; } = "completed";
    bool anchorTrial;
    const double CueDelay = .45, CueDuration = 1.0;
    Reference reference;
    [System.Serializable] sealed class Reference
    {
        public int width, height;
        public float[] viewport;
        public double start, shown = -1, hidden = -1, measure;
        public bool geometryChanged;
        public List<Reading> cue = new(), words = new();
    }
    [System.Serializable] sealed class Reading
    {
        public int id;
        public double time, age;
        public string reason, probe;
        public float[] uv, angles, ear, head, face, origin;
        public int[] light;
    }
    [System.Serializable] sealed class State
    {
        public int id, faces;
        public double t, delay;
        public string reason;
        public bool valid;
        public float[] uv, angle, eyes, face, rotation, head, origin;
        public string pairReason;
        public float[] pairAngles, pairHead, pairEar;
        public float pairMs;
        public int[] light;
    }
    public static string FrameState(UniGazeReply r)
    {
        if (FlowFinalOriginal.FlowRehearsal.Exhibition) return string.Empty;
        return JsonUtility.ToJson(new State {
            id=r.id, faces=r.measuredFaces, t=r.sampleTime, delay=r.ageAtRead, reason=r.reason,
            valid=r.valid && r.ageAtRead>=0 && r.ageAtRead<=.25,
            uv=r.probeAvailable ? new[]{.5f+r.probeX, .5f-r.probeY} : null,
            angle=r.inputPitchYaw, eyes=r.measuredEar, face=r.probeFace,
            rotation=r.probeRotation, head=r.probeHead, origin=r.probeOrigin,
            pairReason=r.pairReason, pairAngles=r.pairAngles, pairHead=r.pairHead,
            pairEar=r.pairEar, pairMs=r.pairMs,
            light=r.meteredEyes ? new[]{r.leftLuma,r.rightLuma} : null
        });
    }
#else
    public static string FrameState(UniGazeReply r) => string.Empty;
#endif

    // Each posture is fitted exclusively from the three known lights.
    internal sealed class PoseBias
    {
        readonly List<float> rotations = new(), heights = new();
        readonly List<float> spans = new();
        float eyeSpan;
        readonly List<(double t,float rotation,float height)> recent = new();
        readonly List<float> xs = new(), ys = new();
        float rotation, height, rotationScale, heightScale, bias;
        int previous;
        public bool Ready { get; private set; }
        public int Applied { get; private set; }
        internal float Support { get; private set; }
        public void Add(float[] r,float[] face)
        {
            if (!Complete(r,face)) return;
            rotations.Add(r[0]);
            heights.Add(face[1]);
            if(face.Length>2 && float.IsFinite(face[2]) && face[2]>0) spans.Add(face[2]);
        }
        static bool Complete(float[] r,float[] face) =>
            r!=null && r.Length>0 && face!=null && face.Length>1 &&
            float.IsFinite(r[0]) && float.IsFinite(face[1]);
        static float Scale(List<float> values,float centre)
        {
            var differences = new List<float>(values.Count);
            foreach(float v in values) differences.Add(Mathf.Abs(v-centre));
            return 1.4826f*Mid(differences);
        }
        public void Fit(float? y)
        {
            Ready=false;
            Clear();
            if (!y.HasValue || !float.IsFinite(y.Value) || rotations.Count<15) return;
            bias=y.Value;
            rotation=Mid(rotations);
            height=Mid(heights);
            rotationScale=Scale(rotations,rotation);
            heightScale=Scale(heights,height);
            eyeSpan=spans.Count==heights.Count ? Mid(spans) : 0;
            Ready=rotationScale>1e-6f && heightScale>1e-6f;
        }
        public void Clear()
        {
            previous=0;
            recent.Clear();
            Applied=0;
            Candidate=Support=0;
        }
        // The candidate uses only the original measured offset. Decay it on the
        // scale of small head motion, not just landmark jitter at a fixed point.
        // Keep the unmodified support for selecting among measured poses.
        internal float Candidate { get; private set; }
        public float Offset(int id,double t,bool usable,float[] r,float[] face)
        {
            Candidate=Support=0;
            if (!Ready || !usable || !double.IsFinite(t) || !Complete(r,face))
            {
                recent.Clear();
                return 0;
            }
            if (recent.Count>0)
            {
                double dt=t-recent[recent.Count-1].t;
                if (id!=previous+1 || dt<=0 || dt>.25) recent.Clear();
            }
            previous=id;
            while (recent.Count>0 && recent[0].t<t-.5) recent.RemoveAt(0);
            recent.Add((t,r[0],face[1]));
            if (recent.Count<3) return 0;
            xs.Clear();
            ys.Clear();
            foreach (var v in recent) { xs.Add(v.rotation); ys.Add(v.height); }
            float dr=Mid(xs)-rotation, dh=Mid(ys)-height;
            float a=dr/rotationScale, b=dh/heightScale;
            Applied++;
            Support=1f/(1+a*a+b*b);
            float original=bias/(1+a*a+b*b);
            Candidate=original;
            if(eyeSpan>0 && face.Length>2 && float.IsFinite(face[2]) &&
                Mathf.Abs(face[2]-eyeSpan)<=.12f*eyeSpan)
            {
                float x=dr/Mathf.Max(.05f,rotationScale), y=dh/Mathf.Max(.10f*eyeSpan,heightScale);
                Candidate=bias/(1+x*x+y*y);
            }
            return original;
        }
    }

    // A single texture pair serves both sides of the transition and optional refreshes.
    static Texture2D currentLight, stardust;
    public static void ReleaseLights()
    {
        static void Release(Texture2D texture)
        {
            if (!texture) return;
            if (Application.isPlaying) Destroy(texture);
            else DestroyImmediate(texture);
        }
        Release(currentLight);
        Release(stardust);
        currentLight=stardust=null;
    }
    internal static Texture2D LightTexture(bool ribbon)
    {
        int w=ribbon?1280:256,h=256;
        var ink=new Color32[w*h];
        var random=new System.Random(ribbon?721:834);
        float Rand()=>(float)random.NextDouble();
        void Dot(float x,float y,float radius,float alpha)
        {
            int l=Mathf.Max(0,Mathf.FloorToInt(x-radius)), r=Mathf.Min(w-1,Mathf.CeilToInt(x+radius));
            int b=Mathf.Max(0,Mathf.FloorToInt(y-radius)), t=Mathf.Min(h-1,Mathf.CeilToInt(y+radius));
            for(int j=b;j<=t;j++)for(int i=l;i<=r;i++)
            {
                float a=Mathf.Max(0,1-((i-x)*(i-x)+(j-y)*(j-y))/(radius*radius));
                int k=j*w+i;
                ink[k]=new Color32(255,211,162,(byte)Mathf.Min(255,ink[k].a+255*alpha*a*a));
            }
        }
        if(!ribbon)Dot(128,128,94,.084f);
        for(int i=0;i<(ribbon?8800:560);i++)
        {
            float u=Rand(), v=Rand()+Rand()+Rand()-1.5f;
            if(ribbon)
            {
                float lane=i%3-1;
                float y=128+Mathf.Sin(6.283f*u+lane*.3f)*(31+lane*14)+
                    Mathf.Sin(14*u+lane*.5f)*14 + v*(6+23*Mathf.Abs(Mathf.Sin(9*u)));
                Dot(u*w,y,.85f+Rand(),(.10f+.37f*Rand())*Mathf.Sin(Mathf.PI*u));
            }
            else
            {
                float angle=u*5.6f+(i%3)*2.094f;
                float radius=18+u*79+v*12;
                Dot(128+Mathf.Cos(angle)*radius,128+Mathf.Sin(angle)*radius,
                    1.1f+Rand()*1.5f,(1-u)*.72f+.12f);
            }
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,true) {hideFlags=HideFlags.HideAndDontSave,
            filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(ink);
        tex.Apply(true,true);
        return tex;
    }
    internal sealed class TransitionCheck
    {
        const double Intro = 1.15, Dwell = 1.8, Drain = .30;
        static readonly float[] X = { .19f, .5f, .81f };
        const float Y = .71f; // bottom origin on the whole display
        readonly int width = Screen.width, height = Screen.height;
        readonly string phase;
        readonly double[] starts={-1,-1,-1};
        readonly List<float>[] residuals={new(),new(),new()};
        internal readonly PoseBias pose = new();
        readonly List<Vector2>[] errors={new(),new(),new()};
        readonly List<(int slot, int id, double t, float[] rotation, float[] face, Vector2 error)> checks=new();
        // Evaluate a model fitted before the handoff against later labelled
        // targets. Word positions and selections never become training data.
        internal bool BetterTransfer(PoseBias prior)
        {
            if(prior==null || !prior.Ready || !CheckedBias().HasValue || checks.Count==0)return false;
            var hits=new int[3];
            float oldError=0,newError=0;
            prior.Clear();
            foreach(var s in checks)
            {
                float old=prior.Offset(s.id,s.t,true,s.rotation,s.face);
                float a=Mathf.Abs(s.error.y-old),b=Mathf.Abs(s.error.y-prior.Candidate);
                oldError+=a;newError+=b;
                if(Mathf.Abs(s.error.x)<=.093f)hits[s.slot]+=(b<=.055f?1:0)-(a<=.055f?1:0);
            }
            prior.Clear();
            return newError<oldError && hits[0]>=0 && hits[1]>=0 && hits[2]>=0 &&
                hits[0]+hits[1]+hits[2]>0;
        }
        // Fit a single translation on the earlier accepted reference only.
        // Later dots may veto it, but never provide a fitted offset or admit
        // a rejected pose. Word positions are not observed here.
        internal readonly struct Lateral
        {
            public readonly float bias;
            readonly Vector3 eyes;
            readonly Vector2 angles;
            public Lateral(float b,Vector3 e,Vector2 a){bias=b;eyes=e;angles=a;}
            public float At(float[] face,float[] rotation)
            {
                if(bias==0 || face==null || face.Length<3 || rotation==null || rotation.Length<2 ||
                   !float.IsFinite(face[0]+face[1]+face[2]+rotation[0]+rotation[1]) || face[2]<=0)return 0;
                // Fade to the original map outside the measured neighbourhood.
                float lateral=new Vector2(face[0]-eyes.x,face[1]-eyes.y).magnitude/(.5f*eyes.z);
                float depth=Mathf.Abs(face[2]-eyes.z)/(.2f*eyes.z);
                float turn=(new Vector2(rotation[0],rotation[1])-angles).magnitude/.20f;
                float distance=Mathf.Max(lateral,Mathf.Max(depth,turn));
                return bias*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.55f,1f,distance));
            }
        }
        float XCentre(int slot)
        {
            var values=new List<float>();
            foreach(var e in errors[slot])values.Add(e.x);
            return Mid(values);
        }
        internal Lateral VerifyLateral(TransitionCheck later)
        {
            if(later==null || later==this || !pose.Ready || !CheckedBias().HasValue ||
               later.aborted || !later.BiasY().HasValue)return default;
            var centres=new List<float>{XCentre(0),XCentre(1),XCentre(2)};
            float dx=Mid(centres);
            if(!float.IsFinite(dx) || dx==0 || Mathf.Abs(dx)>.0474f)return default;
            var xs=new List<float>();var ys=new List<float>();var spans=new List<float>();
            var pitch=new List<float>();var yaw=new List<float>();
            foreach(var s in checks)
            {
                var f=s.face;var h=s.rotation;
                if(f==null || f.Length<3 || h==null || h.Length<2 || f[2]<=0 ||
                   !float.IsFinite(f[0]+f[1]+f[2]+h[0]+h[1]))return default;
                xs.Add(f[0]);ys.Add(f[1]);spans.Add(f[2]);pitch.Add(h[0]);yaw.Add(h[1]);
            }
            var trial=new Lateral(dx,new Vector3(Mid(xs),Mid(ys),Mid(spans)),new Vector2(Mid(pitch),Mid(yaw)));
            int gained=0;
            for(int i=0;i<3;i++)
            {
                if(centres[i]*dx<=0 || later.errors[i].Count!=later.residuals[i].Count ||
                   later.XCentre(i)*dx<=0)return default;
                float improvement=0;
                int narrow=0,wide=0;
                foreach(var s in later.checks)
                {
                    if(s.slot!=i)continue;
                    float a=Mathf.Abs(s.error.x),b=Mathf.Abs(s.error.x-trial.At(s.face,s.rotation));
                    improvement+=a-b;
                    if(Mathf.Abs(s.error.y)>.055f)continue;
                    narrow+=(b<=.0474f?1:0)-(a<=.0474f?1:0);
                    wide+=(b<=.093f?1:0)-(a<=.093f?1:0);
                }
                if(improvement<=0 || narrow<0 || wide<0)return default;
                gained+=narrow;
            }
            return gained>0 ? trial : default;
        }
        bool aborted;
        // Additional references require complete, stable measurements of all three known points.
        internal float? CheckedBias()
        {
            var bias=BiasY();
            if(aborted || !bias.HasValue || Mathf.Abs(bias.Value)>.085f)return null;
            for(int i=0;i<3;i++)
            {
                if(errors[i].Count!=residuals[i].Count ||
                   Mathf.Abs(Mid(residuals[i])-bias.Value)>.055f)return null;
                int steady=0;
                // Both coordinates must be supported by the same observations.
                foreach(var e in errors[i])
                    if(Mathf.Abs(e.x)<=.093f && Mathf.Abs(e.y-bias.Value)<=.055f)steady++;
                if(steady*2<=errors[i].Count)return null;
            }
            return bias;
        }
        // Only called for a fitted reference. Measure residual error in whole-wall
        // coordinates once, giving each dot equal weight regardless of frame rate.
        internal Vector2 ChoiceHitScale(float biasY, Lateral lateral)
        {
            var x=new List<float>();
            var y=new List<float>();
            var widths=new List<float>(3);
            var heights=new List<float>(3);
            for(int i=0;i<3;i++)
            {
                x.Clear();
                y.Clear();
                foreach(var sample in checks)
                {
                    if(sample.slot!=i)continue;
                    x.Add(Mathf.Abs(sample.error.x-lateral.At(sample.face,sample.rotation)));
                    y.Add(Mathf.Abs(sample.error.y-biasY));
                }
                if(x.Count<5)return Vector2.one;
                x.Sort();
                y.Sort();
                // Ignore isolated spikes within a dot, then one outlying dot.
                int q=3*(x.Count-1)/4;
                widths.Add(x[q]);
                heights.Add(y[q]);
            }
            return Vector2.one + .20f*new Vector2(
                Mathf.InverseLerp(.025f,.075f,Mid(widths)),
                Mathf.InverseLerp(.018f,.050f,Mid(heights)));
        }
        readonly double[] first={-1,-1,-1}, last={-1,-1,-1};
        internal void ReadProbe(UniGazeReply r)
        {
            if(!r.valid || !r.calibrated || !r.probeAvailable || !r.HasViewer ||
               !(r.ageAtRead>=0 && r.ageAtRead<=.25) || !float.IsFinite(r.probeY))return;
            for(int i=0;i<3;i++) if(starts[i]>=0 && r.sampleTime>=starts[i]+.45 && r.sampleTime<starts[i]+Dwell)
            {
                if(first[i]<0)first[i]=r.sampleTime;
                last[i]=r.sampleTime;
                if(float.IsFinite(r.probeX))
                {
                    var error=new Vector2(.5f+r.probeX-X[i],.5f-r.probeY-Y);
                    errors[i].Add(error);
                    checks.Add((i,r.id,r.sampleTime,r.probeRotation,r.probeFace,error));
                }
                pose.Add(r.probeRotation,r.probeFace);
                residuals[i].Add(.5f-r.probeY-Y);
            }
        }
        // 12/17 사용자: 보정 확인 단계 — 지금 보는 점(0~2, 없으면 -1)과 점별 시선 오차(px, 표본 4개 미만이면 null). 읽기만
        internal int Slot => index < 0 || ended >= 0 ? -1 : Mathf.Min(2, index);
        internal Vector2? SlotErrorPx(int i)
        {
            var e = errors[i];
            if (e.Count < 4) return null;
            var xs = new List<float>(); var ys = new List<float>();
            foreach (var v in e) { xs.Add(v.x); ys.Add(v.y); }
            xs.Sort(); ys.Sort();
            return new Vector2(Mathf.Abs(xs[xs.Count / 2]) * width, Mathf.Abs(ys[ys.Count / 2]) * height);
        }
        // 12/17: 점별 부호 있는 오차 중앙값(px) — 공통 치우침을 빼고 판정하려고
        internal Vector2? SlotSignedErrorPx(int i)
        {
            var e = errors[i];
            if (e.Count < 4) return null;
            var xs = new List<float>(); var ys = new List<float>();
            foreach (var v in e) { xs.Add(v.x); ys.Add(v.y); }
            xs.Sort(); ys.Sort();
            return new Vector2(xs[xs.Count / 2] * width, ys[ys.Count / 2] * height);
        }
        internal float? BiasY()
        {
            if(ended<0 || width!=Screen.width || height!=Screen.height)return null;
            List<float> centres=new();
            for(int i=0;i<3;i++)
            {
                var xs=residuals[i];
                if(xs.Count<5 || last[i]-first[i]<.45)return null;
                xs.Sort();
                centres.Add((xs[(xs.Count-1)/2]+xs[xs.Count/2])*.5f);
            }
            centres.Sort();
            return centres[1];
        }
        readonly double created;
        double intro = -1, shown = -1, ended = -1;
        int index = -1;
        GUIStyle label;

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Log(System.FormattableString line)
        {
#if UNITY_EDITOR
            if (FlowFinalOriginal.FlowRehearsal.Exhibition) return;
            if (FlowFinalOriginal.FlowRehearsal.Enabled)
            {
                FlowFinalOriginal.FlowRehearsal.Note(System.FormattableString.Invariant(line));
                return;
            }
            try { File.AppendAllText(Report, System.FormattableString.Invariant(line) + "\n"); }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            { Debug.LogWarning("[Transition] " + e.Message); }
#endif
        }
        public TransitionCheck(bool before, double now,bool refresh=false)
        {
            if (FlowFinalOriginal.FlowRehearsal.Enabled)
            {
                if(!currentLight)currentLight=LightTexture(false);
                if(!stardust)stardust=LightTexture(true);
            }
            phase = refresh ? "refresh" : before ? "pre" : "post";
            created = now;
            Log($"TR_START {phase} {now:F6} {width} {height} full-bottom");
        }
        public bool Finished(double now, bool alive)
        {
            string reason = !alive ? "tracking" :
                Screen.width != width || Screen.height != height ? "resized" :
                now-created > 11 ? "timeout" : null;
            if (reason != null)
            {
                aborted=true;
                Log($"TR_ABORT {phase} {now:F6} {reason}");
                return true;
            }
            return ended >= 0 && now-ended >= Drain;
        }
        internal static float LightX(int slot,float age)
        {
            // Finish travel before ReadProbe opens at 0.45s.
            if(age>=.36f)return X[slot];
            return Mathf.SmoothStep(slot==0?.50f:X[slot-1],X[slot],age/.36f);
        }
        void DrawLights(double now,float cy,float unit)
        {
            float age=(float)(now-intro);
            float opacity=ended<0?1:1-Mathf.SmoothStep(0,1,(float)(now-ended)/.29f);
            for(int i=0;i<2;i++)
            {
                float y=cy+unit*(.04f*Mathf.Sin(age*.63f+i*2.2f));
                GUI.color=new Color(1,.88f,.79f,opacity*(i==0?.28f:.13f)*Mathf.SmoothStep(0,1,age/.6f));
                GUI.DrawTexture(new Rect(0,y-unit*.23f,width,unit*.46f),stardust);
            }
            GUI.color=Color.white;
            if(index<0)return;
            int slot=Mathf.Min(2,index);
            float elapsed=(float)(now-shown);
            var center=new Vector2(width*LightX(slot,elapsed),cy);
            var matrix=GUI.matrix;
            try
            {
                for(int i=0;i<2;i++)
                {
                    float size=unit*(.17f+i*.07f+.23f*(1-Mathf.SmoothStep(0,1,elapsed/.4f))+
                        .012f*Mathf.Sin(age*2.6f+i));
                    GUI.matrix=matrix;
                    GUIUtility.RotateAroundPivot(age*(i==0?24:-18)+i*110,center);
                    GUI.color=new Color(1,1,1,opacity*(i==0?.88f:.48f));
                    GUI.DrawTexture(new Rect(center.x-size*.5f,center.y-size*.5f,size,size),currentLight);
                }
            }
            finally {GUI.matrix=matrix;GUI.color=Color.white;}
            void Light(float r,float a)
            {
                GUI.DrawTexture(new Rect(center.x-r,cy-r,2*r,2*r),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,new Color(1,.94f,.82f,a*opacity),0f,r);
            }
            Light(unit*.027f,.07f);
            Light(unit*.015f,.19f);
            Light(unit*.008f,1);
        }
        public void Draw(double now)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (intro < 0) intro = now;
            var oldColor = GUI.color;
            int oldDepth = GUI.depth;
            GUI.depth = -600;
            try
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);
                GUI.color = Color.white;
                float unit = Mathf.Min(width,height*.5f);
                float cy = height*(1-Y);
                bool artwork=FlowFinalOriginal.FlowRehearsal.Enabled && currentLight && stardust;
                if (now-intro < Intro)
                {
                    if(artwork)DrawLights(now,cy,unit);
                    label ??= new GUIStyle(GUI.skin.label) {
                        alignment = TextAnchor.MiddleCenter, font = MarketLettering.GetFont(),
                        fontSize = Mathf.Max(13,Mathf.RoundToInt(unit*.034f))
                    };
                    label.normal.textColor = new Color(1,.94f,.81f);
                    string title = phase=="refresh"?"자세 보정":phase == "pre" ? "전환 전" : "전환 후";
                    if(artwork)GUI.color=new Color(1,1,1,Mathf.SmoothStep(0,1,(float)(now-intro)/.16f)*
                        Mathf.SmoothStep(0,1,(float)(Intro-(now-intro))/.20f));
                    GUI.Label(new Rect(0,cy-unit*.07f,width,unit*.14f),
                        artwork?"빛을 따라 시선을 옮겨 주세요":title + "   ·   빛 세 곳을 차례로 바라보세요",label);
                    return;
                }
                if (ended >= 0) { if(artwork)DrawLights(now,cy,unit);return; }
                if (index < 0 || now-shown >= Dwell)
                {
                    if (++index == X.Length)
                    {
                        ended = now;
                        if(artwork)DrawLights(now,cy,unit);
                        Log($"TR_END {phase} {now:F6}");
                        return;
                    }
                    shown = starts[index] = now;
                    Log($"TR_POINT {phase} {index+1} {shown:F6} {X[index]:F4} {Y:F4}");
                }
                if(artwork){ DrawLights(now,cy,unit);return; }
                float cx = width*X[index];
                void Disc(float radius,float alpha)
                {
                    GUI.DrawTexture(new Rect(cx-radius,cy-radius,2*radius,2*radius),
                        Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1,.94f,.81f,alpha),0f,radius);
                }
                Disc(unit*.029f,.06f);
                Disc(unit*.016f,.18f);
                Disc(unit*.008f,1);
            }
            finally { GUI.color = oldColor; GUI.depth = oldDepth; }
        }
    }

#if UNITY_EDITOR
    // Measurement only. Schedule fixed locations on the first actual repaint,
    // then use capture times to assign frames even when a reply arrives late.
    sealed class HeadCheck
    {
        const double Intro = 5, Block = 11;
        static readonly float[] X = { .5f, .19f, .81f };
        const float Y = .71f; // full-display bottom origin, upper word line
        static readonly string[] Cues = {
            "빛에 시선을 고정하세요", "편하게 정면", "천천히 끄덕이기",
            "고개만 살짝 좌우로", "몸을 살짝 앞뒤로", "다시 정면"
        };
        readonly int width = Screen.width, height = Screen.height;
        readonly string condition;
        readonly double created;
        readonly System.Text.StringBuilder buffer = new(65536);
        double introAt = -1, shown = -1, done = -1, previous = -1;
        int index = -1, batch;
        public HeadCheck(string label,double now)
        {
            created=now; condition=label;
            buffer.Append($"HEAD_START {condition} {width} {height} full-viewport-bottom-origin\n");
            Flush();
        }
        public void Flush()
        {
            if (buffer.Length == 0) return;
            File.AppendAllText(Report,buffer.ToString());
            buffer.Clear();
            batch=0;
        }
        public void Observe(UniGazeReply frame)
        {
            if (index<0 || frame.sampleTime<0 || frame.sampleTime<=previous ||
                (done>=0 && frame.sampleTime>=done)) return;
            previous=frame.sampleTime;
            buffer.Append("HEAD_FRAME ").Append(FrameState(frame)).Append('\n');
            if (++batch>=16) Flush();
        }
        public string Tick(double now,bool alive)
        {
            if (done>=0 && now-done>1.3) return "completed";
            if (!alive) return "pose-tracking-lost";
            if (width!=Screen.width || height!=Screen.height) return "pose-resized";
            if (now-created>75) return "pose-display-timeout";
            return null;
        }
        public void Draw(double now,GUIStyle style)
        {
            if (introAt<0) introAt=now;
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);
            GUI.color=Color.white;
            var mid = new Vector2(width*.5f,height*(1-Y));
            float unit=Mathf.Min(width,height*.5f);
            void Label(Vector2 pos,string msg,float scale)
            {
                style.fontSize=Mathf.Max(13,Mathf.RoundToInt(unit*scale));
                GUI.Label(new Rect(pos.x-width*.47f,pos.y-unit*.075f,width*.94f,unit*.15f),msg,style);
            }
            if (now-introAt<Intro)
            {
                Label(mid-Vector2.up*unit*.09f,
                    (condition=="glasses" ? "안경 착용" : "안경 없이")+"   ·   시선은 빛에 고정",.036f);
                Label(mid,"눈은 빛에 두고 안내에 맞춰 작게 움직여 주세요",.028f);
                Label(mid+Vector2.up*unit*.09f,"정면     →     끄덕이기     →     좌우     →     앞뒤     →     정면",.025f);
                return;
            }
            if (done<0 && (index<0 || now-shown>=Block))
            {
                if (++index==X.Length)
                {
                    done=now;
                    buffer.Append(System.FormattableString.Invariant($"HEAD_END {done:F6}\n"));
                }
                else
                {
                    shown=now;
                    buffer.Append(System.FormattableString.Invariant($"HEAD_POINT {index+1} {shown:F6} {X[index]:F4} {Y:F4}\n"));
                }
                Flush();
            }
            if (done>=0) { Label(mid,"고개 움직임 검사가 끝났어요",.033f); return; }
            double elapsed=now-shown;
            int cue=elapsed<1 ? 0 : elapsed<2.5 ? 1 : elapsed<5 ? 2 : elapsed<7.5 ? 3 : elapsed<10 ? 4 : 5;
            float cx=X[index]*width, cy=mid.y;
            void Disc(float radius,float alpha)
            {
                GUI.DrawTexture(new Rect(cx-radius,cy-radius,2*radius,2*radius),
                    Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1,.94f,.81f,alpha),0f,radius);
            }
            Disc(unit*.029f,.06f); Disc(unit*.016f,.18f); Disc(unit*.008f,1);
            Label(new Vector2(cx,cy+unit*.066f),Cues[cue],.023f);
            style.normal.textColor=new Color(.65f,.68f,.72f);
            Label(new Vector2(width*.5f,height*.475f),$"{index+1} / 3     시선은 빛에 계속 고정해 주세요",.022f);
        }
    }
    SurveyWordBurst paintBurst;
    internal static bool NumericAnswers =>
        UniGazeTracker.FriendTrial ||
        UnityEditor.SessionState.GetBool("FlowFinal.LiveGaze.NativeFaceForPlay", false) &&
        UnityEditor.SessionState.GetBool("FlowFinal.LiveGaze.PeakForPlay", false);
    bool keyboardAnswers;
    static readonly Key[] Digits = {Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6};
    static readonly Key[] Pad = {Key.Numpad1,Key.Numpad2,Key.Numpad3,Key.Numpad4,Key.Numpad5,Key.Numpad6};

    internal static int AnswerIndex(int mask, int count)
    {
        if (count != 3 && count != 6) return -1;
        for (int i=0; i<count; i++) if (mask == (1 << i)) return i;
        return -1;
    }

    int ReadAnswer()
    {
        if (keyboardAnswers)
        {
            var kb = Keyboard.current;
            if (kb == null || kb.ctrlKey.isPressed || kb.altKey.isPressed || kb.shiftKey.isPressed) return -1;
            int mask = 0;
            for (int i=0; i<Digits.Length; i++)
                if (kb[Digits[i]].wasPressedThisFrame || kb[Pad[i]].wasPressedThisFrame) mask |= 1 << i;
            return AnswerIndex(mask, survey.Count);
        }
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return -1;
        var mouse = Mouse.current.position.ReadValue();
        mouse.y = Screen.height - mouse.y;
        for (int i=0; i<survey.Count; i++) if (Answer(i).Contains(mouse)) return i;
        return -1;
    }
    int predicted, strongest;
    float best;
    readonly float[] peakAssembly = new float[6];
    int renderedFrames;
    string feedback = "";
    UniGazeTracker tracker;
    UpperProjectionParticles art;
    MindSpaceSurvey survey => art.CheckPage;
    readonly List<float> xs = new(), ys = new(), ages = new();
    readonly int[] hits = new int[6];
    int trial, closed, invalid, stale, outside, filtered;
    int eyeReadings, leftSum, rightSum, darkFrames, faceMisses;
    double started;
    bool asking;
    readonly WordFixationProbe probe = new();
    // All candidates freeze before the answer prompt and never trigger a visible choice.
    readonly FlowFinalOriginal.FlowRehearsal.Stream blinkProbe=new(), verticalProbe=new(), spatialProbe=new();
    PoseBias pose;
    float? verticalBias;
    public event System.Action OnComparisonFinished;
    public bool CompletedComparison { get; private set; }
    double showFinalUntil;
    GUIStyle style;
    double Now => Time.realtimeSinceStartupAsDouble;
    internal bool Measuring => head == null && afterTransition == null && !asking && showFinalUntil == 0 &&
        Now >= started + Settle && Now < started + Settle + Measure;
    internal bool CanMeasureGaze => Measuring && tracker && tracker.IsCalibrated;
    public void Begin(UniGazeTracker source, UpperProjectionParticles target)
    {
        tracker = source;
        keyboardAnswers = tracker.IsWordComparison && NumericAnswers;
        particlePreview = keyboardAnswers && UnityEditor.SessionState.GetBool(ParticleSession,false);
        anchorTrial = particlePreview && UnityEditor.SessionState.GetBool(UniGazeUnityClient.AnchorSession,false);
        if (tracker.IsWordComparison)
            File.AppendAllText(Report, $"INPUT answers={(keyboardAnswers ? "digits" : "mouse")} width={Screen.width} height={Screen.height}\n");
        art = target;
        art.CheckObserver = this;
        tracker.SurveyFrameChecked += Observe;
        if (HeadCondition.Length != 0)
        {
            head = new HeadCheck(HeadCondition,Now);
            return;
        }
        paired = particlePreview && UniGazeUnityClient.FriendPlus;
        if (paired && TransitionTrial)
        {
            afterTransition = new TransitionCheck(false,Now);
            return;
        }
        StartTrial();
    }
    void StartTrial()
    {
        trial++;
        paintBurst = default;
        probe.Clear(paired);
        blinkProbe.Clear(); verticalProbe.Clear(); spatialProbe.Clear(); pose?.Clear();
        predicted = strongest = -1;
        best = 0;
        renderedFrames = 0;
        System.Array.Clear(peakAssembly, 0, peakAssembly.Length);
        art.ResetCheck(Settle);
        xs.Clear(); ys.Clear(); ages.Clear();
        System.Array.Clear(hits, 0, hits.Length);
        closed = invalid = stale = outside = filtered = 0;
        eyeReadings = leftSum = rightSum = darkFrames = faceMisses = 0;
        asking = false;
        started = Now;
        if (trial == 1 && TransitionTrial)
            TransitionCheck.Log($"TR_WORD {started:F6} {started+Settle:F6} {Screen.width} {Screen.height}");
        if (anchorTrial)
            reference = new Reference { start=started, measure=started+Settle, width=Screen.width, height=Screen.height };
    }
    // The target is the centre of the upper camera, not the seam of the two displays.
    // Record actual repaints and the capture clock. A delayed reply may belong to the cue.
    bool PaintReference()
    {
        if (!anchorTrial || asking || !art || !art.CompanionCamera) return false;
        double now = Now;
        var p = art.CompanionCamera.pixelRect;
        if (reference.viewport == null) reference.viewport = new[]{p.x,p.y,p.width,p.height};
        var v = reference.viewport;
        if (Screen.width != reference.width || Screen.height != reference.height ||
            p != new Rect(v[0],v[1],v[2],v[3])) reference.geometryChanged = true;
        if (reference.hidden >= 0) return false;
        if (now >= reference.measure || (reference.shown >= 0 && now >= reference.shown + CueDuration))
        {
            reference.hidden = now;
            return false;
        }
        var rect = new Rect(p.x, Screen.height-p.yMax, p.width, p.height);
        GUI.color = Color.black;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (now < started + CueDelay) return true;
        if (reference.shown < 0) reference.shown = now;
        float r = Mathf.Max(4f,Mathf.Min(rect.width,rect.height)*.009f);
        void Disc(float size, float alpha)
        {
            float a = size*r;
            GUI.DrawTexture(new Rect(rect.center.x-a,rect.center.y-a,2*a,2*a),
                Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1f,.94f,.81f,alpha),0f,a);
        }
        Disc(3.8f,.035f); Disc(2.4f,.08f); Disc(1.55f,.20f); Disc(1,1);
        return true;
    }
    void RecordReference(UniGazeReply r)
    {
        bool word = r.sampleTime >= reference.measure;
        if (!word && (reference.shown < 0 || r.sampleTime < reference.shown ||
            (reference.hidden >= 0 && r.sampleTime >= reference.hidden))) return;
        var sample = new Reading {
            id=r.id, time=r.sampleTime, age=r.ageAtRead, reason=r.inputReason, probe=r.probeReason,
            angles=r.inputPitchYaw, head=r.probeHead, face=r.probeFace, origin=r.probeOrigin,
            ear=r.hasEyes ? new[]{r.leftEar,r.rightEar} : null,
            light=r.meteredEyes ? new[]{r.leftLuma,r.rightLuma} : null
        };
        if (r.probeAvailable)
        {
            Vector2 u = art.CompanionCamera.ScreenToViewportPoint(
                new Vector3((r.probeX+.5f)*Screen.width,(.5f-r.probeY)*Screen.height,0));
            if (float.IsFinite(u.x) && float.IsFinite(u.y)) sample.uv = new[]{u.x,u.y};
        }
        (word ? reference.words : reference.cue).Add(sample);
    }
    void OnDisable()
    {
        head?.Flush();
        if (tracker) tracker.SurveyFrameChecked -= Observe;
        if (art && art.CheckObserver == this) art.CheckObserver = null;
    }
    // Visual only. Never feed a diagnostic sample to the exhibition decision or the answer.
    internal void DisplayChoice(ref int option,ref float assembly,ref float release)
    {
        if (!art || !tracker) return;
        if (head != null || afterTransition != null) { option = -1; assembly = release = 0; return; }
        float now = Time.unscaledTime;
        // Allow a frame already captured in the 4-second interval to paint
        // its completed lock during the existing reply drain. No extra samples.
        bool render = Measuring || AwaitingFinalPaint;
        if (particlePreview)
        {
            option = -1;
            assembly = 0;
            if (render) probe.Preview(Now,art.ProbeSettings,art.ProbeSeconds,out option,out assembly);
        }
        if (render && !paintBurst.Active && option >= 0 && assembly >= 1f)
            paintBurst = new SurveyWordBurst(option,survey.Page.Center(option,true),now);
        if (!paintBurst.Active) return;
        if (paintBurst.Finished(now))
        {
            option = -1;
            assembly = 0;
            return;
        }
        option = paintBurst.Option;
        assembly = 1f;
        release = paintBurst.Progress(now);
    }

    bool AwaitingFinalPaint => particlePreview && head == null && afterTransition == null && !asking && showFinalUntil == 0 &&
        predicted < 0 && probe.PreviewLocked && Now >= started + Settle + Measure &&
        Now < started + Settle + Measure + .4;
    // Called only after the upper view has painted the question for this frame.
    internal void WordPainted(int option, float assembly)
    {
        if (!Measuring && !(AwaitingFinalPaint && assembly >= 1f)) return;
        renderedFrames++;
        if (option < 0 || option >= survey.Count || assembly <= 0) return;
        peakAssembly[option] = Mathf.Max(peakAssembly[option], assembly);
        if (assembly > best) { best = assembly; strongest = option; }
        if (assembly >= 1f && predicted < 0) predicted = option;
    }

    string PaintedWords()
    {
        if (renderedFrames == 0) return "표시 확인 안 됨";
        var labels = new List<string>();
        for (int i = 0; i < survey.Count; i++)
        {
            if (peakAssembly[i] >= 1f) labels.Add(survey.Options[i]);
            else if (peakAssembly[i] > 0) labels.Add(survey.Options[i] + " (일부만 모임)");
        }
        return labels.Count == 0 ? "반응 없음" : string.Join(", ", labels);
    }
    void Observe(UniGazeReply r)
    {
        if (afterTransition != null) { afterTransition.ReadProbe(r); return; }
        if (head != null) { head.Observe(r); return; }
        if (asking || showFinalUntil > 0 || !art || !art.CompanionCamera ||
            r.sampleTime >= started + Settle + Measure) return;
        if (anchorTrial && double.IsFinite(r.sampleTime)) RecordReference(r);
        if (r.sampleTime < started + Settle) return;
        ages.Add((float)(r.ageAtRead * 1000));
        if (tracker.IsWordComparison)
        {
            Vector2 upper = r.probeAvailable ? (Vector2)art.CompanionCamera.ScreenToViewportPoint(
                new Vector3((r.probeX+.5f)*Screen.width,(.5f-r.probeY)*Screen.height,0)) : default;
            double readAt=Now;
            probe.Observe(r, upper, started + Settle, survey, art.ProbeSettings, art.ProbeSeconds, readAt);
            if(TransitionTrial)
            {
                bool ok=r.probeAvailable && r.valid && r.calibrated;
                blinkProbe.Feed(readAt,r.id,r.sampleTime,r.ageAtRead,upper,ok,survey.Page,art.ProbeSeconds,
                    !ok && r.reason=="eyes-closed" && r.measuredFaces==1);
                Vector2 shifted=upper;
                if(verticalBias.HasValue) shifted.y-=verticalBias.Value*Screen.height/art.CompanionCamera.pixelRect.height;
                verticalProbe.Feed(readAt,r.id,r.sampleTime,r.ageAtRead,shifted,ok && upper.x>=0 &&
                    upper.x<=1 && upper.y>=0 && upper.y<=1,survey.Page,art.ProbeSeconds);
                if(pose!=null && pose.Ready)
                {
                    bool usable=ok && r.measuredFaces==1 && r.ageAtRead>=0 && r.ageAtRead<=.25 &&
                        upper.x>=0 && upper.x<=1 && upper.y>=0 && upper.y<=1;
                    var adjusted=upper;
                    float offset=pose.Offset(r.id,r.sampleTime,usable,r.probeRotation,r.probeFace);
                    adjusted.y-=offset*Screen.height/art.CompanionCamera.pixelRect.height;
                    spatialProbe.Feed(readAt,r.id,r.sampleTime,r.ageAtRead,adjusted,usable,survey.Page,art.ProbeSeconds);
                }
            }
        }
        if (r.ageAtRead > .25) { stale++; return; }
        if (r.meteredEyes)
        {
            eyeReadings++;
            leftSum += r.leftLuma;
            rightSum += r.rightLuma;
        }
        if (r.inputReason == "camera-exposure" || r.inputReason == "eye-exposure") darkFrames++;
        if (r.inputReason == "need-one-face") faceMisses++;
        if (!r.valid || !r.calibrated) { if (r.reason == "eyes-closed") closed++; else invalid++; return; }
        Vector2 uv = art.CompanionCamera.ScreenToViewportPoint(new Vector3((r.x+.5f)*Screen.width,(.5f-r.y)*Screen.height,0));
        if (!(uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1)) { outside++; return; }
        xs.Add(uv.x); ys.Add(uv.y);
        if (tracker.SurveyGaze.HasValue) filtered++;
        int hit = art.RequireExplicitChoice ? survey.ChoiceAt(uv, -1, true).Id : survey.GazeHit(uv, -1);
        if (hit >= 0) hits[hit]++;
    }
    Rect Answer(int i) => survey.Count == 6 ? new Rect(Screen.width*(.034f+i*.158f), Screen.height*.70f, Screen.width*.142f, Screen.height*.125f) : new Rect(Screen.width*(.115f + (i%3)*.265f),
        Screen.height*(survey.Count == 3 ? .72f : i<3 ? .665f : .80f),Screen.width*.24f,Screen.height*.11f);
    void Update()
    {
        if (afterTransition != null)
        {
            if (!afterTransition.Finished(Now,tracker && tracker.CalibrationFinished && art && art.SurveyWaiting)) return;
            verticalBias=afterTransition.BiasY();
            pose=afterTransition.pose;
            pose.Fit(verticalBias);
            afterTransition = null;
            if (!tracker || !tracker.CalibrationFinished || !art || !art.SurveyWaiting)
            {
                FinishReason = "transition-lost";
                CompletedComparison = true;
                OnComparisonFinished?.Invoke();
                Destroy(this);
                return;
            }
            StartTrial();
            return;
        }
        if (head != null)
        {
            if (CompletedComparison) return;
            string outcome = head.Tick(Now, tracker && tracker.CalibrationFinished);
            if (outcome == null) return;
            head.Flush();
            FinishReason = outcome;
            CompletedComparison = true;
            OnComparisonFinished?.Invoke();
            Destroy(this);
            return;
        }
        if (showFinalUntil > 0)
        {
            if (!CompletedComparison && Now >= showFinalUntil)
            {
                CompletedComparison = true;
                OnComparisonFinished?.Invoke();
                Destroy(this);
            }
            return;
        }
        if (!art || !art.SurveyWaiting || !tracker || !tracker.CalibrationFinished) { Destroy(this); return; }
        if (!asking)
        {
            if (Now - started >= Settle+Measure+.25 && !AwaitingFinalPaint &&
                (!paintBurst.Active || paintBurst.Finished(Time.unscaledTime)))
            {
                asking = true;
                if (tracker.IsWordComparison)
                {
                    if (anchorTrial)
                        File.AppendAllText(Report, $"ANCHOR {trial} {JsonUtility.ToJson(reference)}\n");
                    probe.Finish(Report, trial, survey, started + Settle + Measure);
                    if(TransitionTrial)
                    {
                        string bias=verticalBias?.ToString("F7",System.Globalization.CultureInfo.InvariantCulture)??"unavailable";
                        File.AppendAllText(Report,$"POSE_SHADOW {trial} available={pose?.Ready==true} spatial={spatialProbe.Locked} frames={pose?.Applied??0}\n");
                        File.AppendAllText(Report,System.FormattableString.Invariant($"SHADOW {trial} blink={blinkProbe.Locked} vertical={verticalProbe.Locked} y={bias} start={started+Settle:F7} seconds={art.ProbeSeconds:F3}\n"));
                    }
                    string levels = eyeReadings > 0 ? $"{leftSum / (float)eyeReadings:F1}/{rightSum / (float)eyeReadings:F1}" : "n/a";
                    File.AppendAllText(Report, $"LIGHT {trial} eyeLightLR={levels} metered={eyeReadings} exposureRejects={darkFrames} faceCountRejected={faceMisses} fresh={ages.Count - stale}\n");
                }
                File.AppendAllText(Report, $"CHECK {trial} stage={survey.Stage} coverage={tracker.GazeCoverage} picked={predicted} bestAssembly={best:F2} repaints={renderedFrames} frames={ages.Count} delay={Mid(ages):F0}ms closed={closed} other={invalid} stale={stale} outside={outside} upper={xs.Count} usable={filtered} median={Mid(xs):F3},{Mid(ys):F3} hits={string.Join(",",hits)}\n");
            }
            return;
        }
        int i = ReadAnswer();
        if (i >= 0)
        {
            string gathered = PaintedWords();
            if (tracker.IsWordComparison) probe.Score(Report, trial, survey, i);
            string source = particlePreview ? "시선 미리보기" : "파티클";
            feedback = $"내가 본 단어  {survey.Options[i]}     ·     {source}  {gathered}";
            File.AppendAllText(Report, $"ACTUAL {trial} answer={i} partial={strongest} viewedLabel={survey.Options[i]} particleLabel={gathered}\n");
            bool last = trial == FirstTrials + 3;
            if (trial >= FirstTrials && !(last && tracker.IsWordComparison)) art.CommitCheck(i);
            if (trial < FirstTrials + 3) StartTrial();
            else
            {
                // The editor exits this diagnostic after showing the participant's last comparison.
                if (!tracker.IsWordComparison) art.EndSurveyCheck();
                showFinalUntil = Now + 2;
            }
            return;
        }
    }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (afterTransition != null) { afterTransition.Draw(Now); return; }
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = MarketLettering.GetFont() };
        style.fontSize = Mathf.RoundToInt(Screen.height*.031f);
        style.normal.textColor = new Color(1,.92f,.8f);
        GUI.depth = -500;
        if (head != null) { head.Draw(Now,style); return; }
        if (showFinalUntil > 0)
        {
            GUI.color = Color.white;
            GUI.Box(new Rect(0,Screen.height*.72f,Screen.width,Screen.height*.12f), GUIContent.none);
            GUI.Label(new Rect(0,Screen.height*.72f,Screen.width,Screen.height*.12f),feedback,style);
            return;
        }
        GUI.color = new Color(.025f,.025f,.035f,1);
        GUI.DrawTexture(new Rect(0,Screen.height*.5f,Screen.width,Screen.height*.5f),Texture2D.whiteTexture);
        GUI.color = Color.white;
        bool cue = PaintReference();
        string msg = cue ? "위 화면 가운데 빛을 보세요. 사라지면 답 하나를 바라보세요" : asking
            ? (keyboardAnswers ? $"방금 본 답의 숫자키를 눌러 주세요  (1~{survey.Count})" : "방금 바라본 단어를 아래에서 클릭해 주세요")
            : "위에서 한 답을 골라 계속 바라보세요";
        if (keyboardAnswers) style.fontSize = Mathf.RoundToInt(Screen.height*.022f);
        GUI.Label(new Rect(0,Screen.height*.54f,Screen.width,Screen.height*.10f),(trial <= FirstTrials ? trial + " / 8" : "후속 질문 " + (trial - FirstTrials) + " / 3") + "     " + msg,style);
        if (particlePreview)
        {
            GUI.Label(new Rect(0,Screen.height*.62f,Screen.width,Screen.height*.05f),
                "시선 후보 미리보기  ·  자동 선택 없음  ·  숫자키로만 진행",style);
        }
        else if (tracker.IsWordComparison && tracker.GazeCoverage != "full")
        {
            string coverage = tracker.GazeCoverage == "local" ? "시선 실측 · 검증된 일부 영역만 추적 중" : "시선 실측 · 보정된 좌표 없음";
            GUI.Label(new Rect(0, Screen.height*.62f, Screen.width, Screen.height*.05f), coverage, style);
        }
        if (asking)
        {
            for(int i=0;i<survey.Count;i++)
            {
                var rect=Answer(i);
                GUI.color = new Color(.19f,.16f,.14f,1);
                GUI.DrawTexture(rect,Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(rect,keyboardAnswers ? $"{i+1}  {survey.Options[i]}" : survey.Options[i],style);
            }
        }
        else
        {
            if (Now - started < Settle && (!cue || reference.shown < 0))
                GUI.Label(new Rect(0,Screen.height*.80f,Screen.width,Screen.height*.08f),feedback,style);
            GUI.color = new Color(.84f,.71f,.55f,1);
            GUI.DrawTexture(new Rect(Screen.width*.18f,Screen.height*.73f,Screen.width*.64f*Mathf.Clamp01((float)(Now-started)/(Settle+Measure)),Screen.height*.005f),Texture2D.whiteTexture);
        }
    }
#endif
}

// FlowFinal uses the same causal rolling median as the editor comparison.
internal sealed class WordFixationProbe
{
    readonly List<Vector2> rawWindow = new(32);
    readonly List<double> rawTimes = new(32);
    readonly List<float> axis = new(32);
    internal void Break()
    {
        rawWindow.Clear();
        rawTimes.Clear();
#if UNITY_EDITOR
        window.Clear();
        stamps.Clear();
        run = 0;
#endif
    }
#if UNITY_EDITOR
    readonly GazeChoice rolling = new();
    readonly System.Text.StringBuilder stateLog = new(24576);
    bool paired;
    bool showRolling;
    GazeChoice Visible => showRolling ? rolling : med3;
    internal bool PreviewLocked => Visible.Locked >= 0;
    readonly GazeChoice raw = new(), med3 = new(), sustained = new();
    readonly System.Text.StringBuilder log = new(8192);
    readonly System.Text.StringBuilder telemetry = new(12288);
    void Vector(float[] values, int length)
    {
        for (int i=0; i<length; i++)
            telemetry.Append(',').Append(values != null && values.Length == length && float.IsFinite(values[i])
                ? values[i].ToString("G8",System.Globalization.CultureInfo.InvariantCulture) : "-");
    }
    void RecordPose(UniGazeReply r)
    {
        telemetry.Append(F($" {r.id},{r.probeFlags},{1000*r.ageAtJpeg:F3},{1000*r.ageAtRead:F3}"));
        Vector(r.probeTimes,4);
        Vector(r.probeOrigin,3);
        Vector(r.probeRotation,3);
        Vector(r.probeHead,2);
        Vector(r.probeFace,3);
    }
    readonly List<Vector2> window = new(32);
    readonly List<double> stamps = new(32);
    Vector2 a, b, lastMedian;
    int run, previousId, available, windowCount, lastRegion, lastXRegion;
    double previous, lastTime;
    static string F(System.FormattableString text) => System.FormattableString.Invariant(text);

    internal void Clear(bool compare = false)
    {
        paired = compare;
        showRolling = paired && !UniGazeUnityClient.EyePair;
        rolling.Reset();
        stateLog.Clear();
        // A trial has a new capture interval and independent gaze choice state.
        log.Clear();
        telemetry.Clear();
        raw.Reset(); med3.Reset(); sustained.Reset();
        available = windowCount = 0;
        lastRegion = lastXRegion = -1;
        previous = lastTime = double.NegativeInfinity;
        Break();
    }
    static float Middle(float x, float y, float z) => Mathf.Max(Mathf.Min(x,y),Mathf.Min(Mathf.Max(x,y),z));
    float Axis(int start, int end, int which)
    {
        axis.Clear();
        for (int i=start; i<end; i++) axis.Add(window[i][which]);
        axis.Sort();
        return .5f * (axis[(axis.Count-1)/2] + axis[axis.Count/2]);
    }
    Vector2 Median(int start, int end) => new(Axis(start,end,0),Axis(start,end,1));
    static int Core(MindSpaceSurvey page, Vector2 at) => page.ChoiceAt(at,-1,true).Id;

    internal void Preview(double now,GazeChoiceSettings settings,float seconds,out int option,out float progress)
    {
        option = -1;
        progress = 0;
        var active = Visible;
        if (active.Locked >= 0) { option=active.Locked; progress=1; return; }
        if (now < previous || now-previous > settings.maximumSampleAge) return;
        if (run == 0 || active.Option < 0) return;
        option = active.Option;
        progress = Mathf.Min(.99f,active.Seconds/seconds);
    }

    internal void Observe(UniGazeReply r, Vector2 uv, double start, MindSpaceSurvey page,
                          GazeChoiceSettings settings, float seconds, double now)
    {
        double t = r.sampleTime;
        if (!double.IsFinite(t) || t <= previous) return;
        bool fresh = r.ageAtRead >= 0 && r.ageAtRead <= settings.maximumSampleAge &&
                     now >= t && now - t <= settings.maximumSampleAge;
        bool finite = float.IsFinite(uv.x) && float.IsFinite(uv.y);
        bool computed = fresh && r.probeAvailable && finite;
        bool inside = computed && uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1;
        bool gap = r.id != previousId+1 || t-previous > settings.maximumGap;
        if (!inside || gap) Break();
        previousId = r.id;
        previous = t;
        void Feed(GazeChoice choice, Vector2 pos, bool valid)
        {
            // Match the real preview and lock rules. Never simulate a confirmation.
            if (choice.Locked >= 0) return;
            if (gap) choice.Step(default,default,seconds,false,false,now,settings);
            var hit = valid ? page.ChoiceAt(pos,choice.Option,true) : default;
            choice.Step(new GazeChoiceSample(pos,valid,t),hit,seconds,false,false,now,settings);
        }
        string reason = !fresh ? "stale" : !r.probeAvailable ? r.probeReason ?? "unavailable" :
                        !finite ? "nonfinite" : !inside ? "outside" : "ok";
        log.Append(F($" {r.id},{t-start:F4},{reason}"));
        RecordPose(r);
        if (computed)
        {
            available++;
            log.Append(F($",{uv.x:F6},{uv.y:F6},{r.probePitch:F6},{r.probeYaw:F6}"));
        }
        Feed(raw,uv,inside);
        Vector2 filtered = uv;
        if (inside)
        {
            if (run >= 2) filtered = new Vector2(Middle(a.x,b.x,uv.x),Middle(a.y,b.y,uv.y));
            a=b; b=uv; run++;
            while (stamps.Count > 0 && t-stamps[0] > 1.0)
            {
                stamps.RemoveAt(0);
                window.RemoveAt(0);
            }
            stamps.Add(t);
            window.Add(filtered);
        }
        Feed(med3,filtered,inside);
        if (paired)
        {
            stateLog.Append(FlowSurveyValidation.FrameState(r)).Append('\n');
            Feed(rolling,inside ? RollingPosition(t,uv,settings) : default,inside);
        }
        // Use only past observations. A short gap invalidates the representative, not just its age.
        int n = window.Count;
        bool stable = false;
        if (inside && n >= Mathf.Max(8,settings.minimumSamples) && t-stamps[0] >= .7)
        {
            int half = 0;
            double mid = (stamps[0]+t)*.5;
            while (half < n && stamps[half] < mid) half++;
            if (half >= 3 && n-half >= 3)
            {
                lastMedian = Median(0,n);
                lastTime = t;
                windowCount++;
                lastRegion = Core(page,lastMedian);
                lastXRegion = Core(page,new Vector2(lastMedian.x,page.Page.Center(0,true).y));
                stable = lastRegion >= 0 && Core(page,Median(0,half)) == lastRegion &&
                         Core(page,Median(half,n)) == lastRegion && Core(page,filtered) == lastRegion;
            }
        }
        Feed(sustained,lastMedian,stable);
    }

#endif
    // Causal, target-independent median. Two consecutive observations displaced
    // in the same direction end the old fixation. Invalid samples clear both lists.
    internal Vector2 RollingPosition(double t, Vector2 uv, GazeChoiceSettings settings)
    {
        while (rawTimes.Count > 0 && t - rawTimes[0] > 1.0)
        {
            rawTimes.RemoveAt(0);
            rawWindow.RemoveAt(0);
        }
        rawWindow.Add(uv);
        rawTimes.Add(t);
        int n = rawWindow.Count;
        float Mid(int dimension)
        {
            axis.Clear();
            foreach (var point in rawWindow) axis.Add(point[dimension]);
            axis.Sort();
            return .5f * (axis[(n-1)/2] + axis[n/2]);
        }
        var center = new Vector2(Mid(0),Mid(1));
        if (n <= 3) return center;
        var prev = rawWindow[n-2] - center;
        var curr = uv - center;
        bool Shift(float p,float c,float limit) =>
            p*c > 0 && Mathf.Min(Mathf.Abs(p),Mathf.Abs(c)) > limit;
        if (!Shift(prev.x,curr.x,settings.stableWidth) && !Shift(prev.y,curr.y,settings.stableHeight))
            return center;
        rawWindow.RemoveRange(0,n-2);
        rawTimes.RemoveRange(0,n-2);
        return uv;
    }
#if UNITY_EDITOR
    bool recent;
    static void Append(string path, string text)
    {
        try { File.AppendAllText(path,text); }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
        { Debug.LogWarning("[Word probe] " + e.Message); }
    }
    internal void Finish(string path, int trial, MindSpaceSurvey page, double end)
    {
        recent = end - lastTime <= .25 && end >= lastTime && run >= 8 && previous == lastTime;
        if (paired) Append(path,F($"PAIRED {trial} median3={med3.Locked} rolling={rolling.Locked}\n") +
            F($"WORD_STATE {trial}\n") + stateLog.ToString());
        string xy = recent ? F($"{lastMedian.x:F5},{lastMedian.y:F5}") : "n/a";
        Append(path,F($"PROBE {trial} stage={page.Stage} samples={available} rawLock={raw.Locked} median3Lock={med3.Locked} sustainedLock={sustained.Locked} windows={windowCount} finalXY={xy} finalCore={(recent?lastRegion:-1)} xOnly={(recent?lastXRegion:-1)}\n") +
            F($"PROBE_FRAMES {trial} uv=upper pitchYaw=rad id,t,reason[,x,y,pitch,yaw]") + log + "\n" +
            F($"POSE_FRAMES {trial} id,flags,jpegMs,ageMs,decodeMs,inferMs,landmarkMs,networkMs,ox,oy,oz,rx,ry,rz,headPitchRad,headYawRad,eyeX,eyeY,eyeSpan") + telemetry + "\n");
    }
    internal void Score(string path, int trial, MindSpaceSurvey page, int answer)
    {
        string Grade(int index) => index < 0 ? "none" : index == answer ? "match" : "different";
        Vector2 delta = lastMedian - page.Page.Center(answer,true);
        string xy = recent ? F($"{delta.x:F5},{delta.y:F5}") : "n/a";
        Append(path,F($"PROBE_SCORE {trial} answer={answer} raw={Grade(raw.Locked)} median3={Grade(med3.Locked)} sustained={Grade(sustained.Locked)} finalCore={Grade(recent?lastRegion:-1)} xOnly={Grade(recent?lastXRegion:-1)} finalErrorUV={xy}\n"));
    }
#endif
}
#if UNITY_EDITOR
public sealed partial class UpperProjectionParticles
{
    internal GazeChoiceSettings ProbeSettings => gazeChoiceSettings;
    internal float ProbeSeconds => OpeningHoldSeconds;
    internal FlowSurveyValidation CheckObserver { get; set; }
    public bool CheckSurvey => CheckObserver != null;
    internal MindSpaceSurvey CheckPage => openingSurvey;
    public void ResetCheck(float delay)
    {
        ResetGazeChoice();
        blockedOpeningOption = openingOption = -1;
        openingHold = 0;
        surveyDwell.Reset();
        nextOpeningPageAt = PlaybackNow + delay;
    }
    public void CommitCheck(int i) => ChooseOpeningAnswer(i,openingSurvey.Page.Center(i,true), PlaybackNow);
    public void EndSurveyCheck()
    {
        ResetGazeChoice();
        CheckObserver = null;
        surveyDwell.Reset();
        openingOption = -1;
        openingHold = 0;
        nextOpeningPageAt = PlaybackNow + .65f;
    }
}
#endif
