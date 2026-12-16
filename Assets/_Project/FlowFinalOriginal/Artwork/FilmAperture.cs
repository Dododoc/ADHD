using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using ADHD.Flow;

namespace ADHD.Flow
{
    public partial class LowerScreen
    {
        // Read the image the player already holds, including storyboard cuts.
        // No seek, extra decoder, handoff callback or changes to the UI.
        internal Texture HeldImage => imgStart && imgStart.color.a>.01f ? imgStart.texture : null;
        // Follow the player's zoom and crossfade for surface colour samples.
        internal void BindPigment(Material mat)
        {
            // Match the transparent cut effect in LowerLook. Closing a lid must
            // reveal the whole landscape, including across the projector seam.
            bool lids=Centred && lidTransparent && look && lidNow>0f;
            mat.SetVector("_FilmLid",lids
                ? new Vector4((.5f+lidArc+lidFeather)*lidNow,lidArc,lidFeather,1f)
                : Vector4.zero);
            bool previous=imgFade && imgFade.texture && imgFade.color.a>0;
            mat.SetTexture("_Previous",previous ? imgFade.texture : Texture2D.blackTexture);
            mat.SetVector("_PigmentUV",new Vector4(1f/Mathf.Max(.01f,FrameScale),
                previous ? 1f/Mathf.Max(.01f,imgFade.rectTransform.localScale.x) : 1,
                previous ? imgFade.color.a : 0,subtitle ? subtitle.alpha : 0));
            if(subtitle && subtitle.alpha>0)
            {
                var box=(RectTransform)subtitle.transform;
                Vector2 Within(Vector2 p)=>Rect.PointToNormalized(frame.rect,
                    frame.InverseTransformPoint(box.TransformPoint(p)));
                Vector2 lo=Within(box.rect.min),hi=Within(box.rect.max);
                mat.SetVector("_Caption",new Vector4(lo.x,lo.y,hi.x,hi.y));
            }
        }
        internal bool Centred { get; private set; }
        internal Texture WallFall => Centred && fallingInk ? fallingInk.texture : null;
        // Move the whole overlay, including phone, diary, subtitles and the
        // raycast frame. Leave the upper formation's own projection untouched.
        internal void CentreMovie(bool active)
        {
            if(Centred!=active && frame && frame.parent is RectTransform host && host.name=="Lower_Video")
            {
                Centred=active;
                float y=active ? .25f : 0;
                host.anchorMin=new Vector2(host.anchorMin.x,y);
                host.anchorMax=new Vector2(host.anchorMax.x,y+.5f);
                // Replace the old black matte only while this compositor owns
                // the film. The video and its hit-test alpha remain untouched.
                if(edgeImg) edgeImg.canvasRenderer.SetAlpha(active ? 0 : 1);
                // The wall controls the dissolve. Keep dimOn for sound ducking.
                if(dim) dim.canvasRenderer.SetAlpha(active ? 0 : 1);
            }
            // The joined descent is composited once across the full wall.
            if(fallingInk && fallingInk.texture) fallingInk.enabled=!Centred;
        }
        internal Vector4 WallRect()
        {
            // Frame16x9 uses FitInParent, so allow for letterboxed previews.
            Vector2 Pixel(Vector2 p) => RectTransformUtility.WorldToScreenPoint(null,frame.TransformPoint(p));
            Vector2 lo=Pixel(frame.rect.min), hi=Pixel(frame.rect.max);
            return new Vector4(lo.x/Screen.width,lo.y/Screen.height,(hi.x-lo.x)/Screen.width,(hi.y-lo.y)/Screen.height);
        }
    }
}

namespace FlowFinalOriginal
{
    // One compositor per visitor. The only spatial inputs are the existing wall
    // and film UVs. The projector camera keeps its original projection and rect.
    internal sealed class FilmAperture : System.IDisposable
    {
        readonly Material light;
        readonly CommandBuffer draw=new(){name="FlowFinal | full wall lettering"};
        RenderTexture page, entrance;
        float entered=-1, ready=-1;
        float headerNow=1;
        static bool MartCut(string c) => !string.IsNullOrEmpty(c) &&
            (c[0]=='S' || c[0]=='M' || c.StartsWith("K0") || c.StartsWith("K1") || c.StartsWith("K2"));
        LowerScreen firstFilm;
        internal float ThoughtShade { get; set; }
        internal bool Available => light && SystemInfo.graphicsShaderLevel>=35;
        internal FilmAperture()
        {
            var shader=Resources.Load<Shader>("FlowFinalAperture");
            if(shader && shader.isSupported) light=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        static void Release(ref RenderTexture value)
        {
            if(value){value.Release(); Object.Destroy(value);}
            value=null;
        }
        internal void Begin(Texture last,LowerScreen film)
        {
            if(!Available || !film) return;
            entered=Time.unscaledTime;
            firstFilm=film;
            if(!last) return;
            entrance=new RenderTexture(last.width,last.height,0,RenderTextureFormat.ARGB32) {
                wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave, name="Last landscape"
            };
            var original=RenderTexture.active;
            Graphics.Blit(last,entrance);
            RenderTexture.active=original;
        }
        const float AssembleSeconds=4.45f;
        float EntryAge => ready<0 ? 0 : Time.unscaledTime-ready;
        const int FullSteps=20, DefaultSteps=20;   // 12/17 사용자: 기본 불투명도 80% → 100% (생각 공간의 빛이 가운데 영상 위로 비치지 않게, ↑↓로 바꾸기는 그대로)
        int opacitySteps=DefaultSteps;
        float opacity=(float)DefaultSteps/FullSteps;
        float nextRepeat;
        internal void AdjustOpacity()
        {
            var keys=Keyboard.current;
            if(keys!=null && !LowerScreen.MemoOpen && !keys.ctrlKey.isPressed && !keys.altKey.isPressed &&
                !keys.shiftKey.isPressed)
            {
                var up=keys.upArrowKey;
                var down=keys.downArrowKey;
                bool tap=up.wasPressedThisFrame || down.wasPressedThisFrame;
                int direction=(up.isPressed || up.wasPressedThisFrame ? 1 : 0)
                    -(down.isPressed || down.wasPressedThisFrame ? 1 : 0);
                if(direction!=0 && (tap || Time.unscaledTime>=nextRepeat))
                {
                    opacitySteps=Mathf.Clamp(opacitySteps+direction,0,FullSteps);
                    nextRepeat=Time.unscaledTime+(tap ? .36f : .095f);
                }
            }
            opacity=Mathf.MoveTowards(opacity,(float)opacitySteps/FullSteps,Time.unscaledDeltaTime*.95f);
        }
        internal void Arrive(BranchLandscape room)
        {
            if(entered<0) return;
            // Stay in the living landscape while the first frame decodes.
            if(ready<0 && (!firstFilm || (firstFilm.Centred && firstFilm.HeldImage)))
                ready=Time.unscaledTime;
            room.SetOpening(1-Mathf.SmoothStep(0,1,EntryAge/AssembleSeconds));
            if(EntryAge>=AssembleSeconds)
            {
                Release(ref entrance);
                entered=ready=-1;
                firstFilm=null;
            }
        }
        internal static Matrix4x4 Layout(Rect area)
        {
            var size=ThoughtFringe.CanvasSize;
            return Matrix4x4.TRS(new Vector3(area.x,Screen.height-area.yMax,0),
                Quaternion.identity,new Vector3(area.width/size.x,area.height/size.y,1));
        }
        // Reuse one full-wall target for both chapters and their word flights.
        void EnsurePage()
        {
            if(!page || page.width!=Screen.width || page.height!=Screen.height)
            {
                Release(ref page);
                page=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32) {
                    wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave, name="Wall thoughts"
                };
            }
            if(!page.IsCreated()) page.Create();
        }
        // Share the same depth layer between live words, the memory replay
        // and C0 (which can already be collecting before the replay ends).
        int gatheredAt=-1;
        internal void BeginCollection(CommandBuffer buffer)
        {
            EnsurePage();
            buffer.SetRenderTarget(page);
            if(gatheredAt==Time.frameCount) return;
            gatheredAt=Time.frameCount;
            buffer.ClearRenderTarget(true,true,Color.black);
        }

        // Four lanes along each long edge and three down each narrow edge.
        // Keep a reservation until its lettering is gone, across both chapters.
        const int Seats=14;
        readonly int[] lastSeen=new int[Seats];
        int previousSide=-1;
        static int Side(int seat) => seat<8 ? seat/4 : 2+(seat-8)/3;
        static Vector2 Anchor(int seat)
        {
            if(seat<8) return new Vector2(.143f+.238f*(seat%4),seat<4 ? .847f : .153f);
            return new Vector2(seat<11 ? .058f : .942f,.335f+.165f*((seat-8)%3));
        }
        internal Vector2 Reserve(ref int seat,Vector2 origin,bool narrow)
        {
            if(seat<0)
            {
                float best=float.MaxValue;
                for(int i=0;i<(narrow ? Seats : 8);i++)
                {
                    if(lastSeen[i]!=0 && lastSeen[i]>=Time.frameCount-1) continue;
                    Vector2 d=Anchor(i)-origin;
                    d.x*=1.156f;
                    float cost=d.sqrMagnitude+(Side(i)==previousSide ? .095f : 0);
                    if(cost>=best) continue;
                    best=cost;
                    seat=i;
                }
                if(seat<0) return default;
                previousSide=Side(seat);
            }
            lastSeen[seat]=Time.frameCount;
            return Anchor(seat);
        }
        // The room is already a clean, full-wall render. Never sample the text
        // layer or read it back to the CPU. Keep the words even with film opacity zero.
        internal static bool BindStrokeSource(Material ink,BranchLandscape room)
        {
            if(!room.Wall) return false;
            ink.SetTexture("_StrokeRoom",room.Wall);
            ink.SetVector("_StrokeFlow",new Vector4(room.OpenAmount,room.Family,ThoughtFringe.GatherSeconds,BranchLandscape.FilmClearSeconds));
            return true;
        }
        internal static void UnbindStrokeSource(Material ink)
        {
            ink.SetVector("_StrokeFlow",Vector4.zero);
            ink.SetTexture("_StrokeRoom",null);
        }
        internal void PaintWords(BranchLandscape room,LowerScreen film,Mesh mesh,Material ink,
            MaterialPropertyBlock values,Vector4 frame)
        {
            EnsurePage();
            gatheredAt=-1;
            var active=RenderTexture.active;
            bool gamma=GL.sRGBWrite;
            bool transfer=false;
            try
            {
                GL.sRGBWrite=page.sRGB;
                draw.Clear();
                draw.SetRenderTarget(page);
                draw.ClearRenderTarget(false,true,Color.black);
                draw.SetViewProjectionMatrices(Matrix4x4.identity,Matrix4x4.Ortho(frame.x,frame.z,frame.y,frame.w,-50,50));
                if(values!=null) values.SetFloat("_RoomWall",2); else ink.SetFloat("_RoomWall",2);
                float age=values!=null ? values.GetFloat("_ThoughtAge") : ink.GetFloat("_ThoughtAge");
                float tail=values!=null ? values.GetFloat("_TailBloomAge") : ink.GetFloat("_TailBloomAge");
                if(age>=0 && age<ThoughtFringe.LastArrival && tail<0)
                    transfer=BindStrokeSource(ink,room);
                draw.DrawMesh(mesh,Matrix4x4.identity,ink,0,0,values);
                Graphics.ExecuteCommandBuffer(draw);
            }
            finally
            {
                if(transfer) UnbindStrokeSource(ink);
                if(values!=null) values.SetFloat("_RoomWall",1); else ink.SetFloat("_RoomWall",1);
                RenderTexture.active=active;
                GL.sRGBWrite=gamma;
            }
            Paint(room,film,true);
        }
        // One continuous wall, including the final bursts and the star hand-off.
        internal void PaintFlight(BranchLandscape room,RenderTexture plate,float age,bool overWords)
        {
            var previous=RenderTexture.active;
            var matrix=GUI.matrix;
            var colour=GUI.color;
            bool srgb=GL.sRGBWrite;
            try
            {
                GUI.matrix=Matrix4x4.identity;
                GUI.color=Color.white;
                if(!overWords)
                {
                    room.Present(0,true,null,0);
                    RenderTexture.active=previous;
                    GL.sRGBWrite=srgb;
                    GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),room.Wall,ScaleMode.StretchToFill,false);
                }
                float amount=overWords ? ThoughtFringe.PictureOpacity(age) : 1;
                float focus=amount*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(ThoughtTiming.SubjectEnd,ThoughtTiming.FlightSeconds,age)));
                if(amount>0) DrawLight(plate,amount,focus);
            }
            finally
            {
                GUI.color=colour;
                GUI.matrix=matrix;
                RenderTexture.active=previous;
                GL.sRGBWrite=srgb;
            }
        }
        void DrawLight(Texture plate,float amount,float focus=0)
        {
            GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
            light.SetFloat("_PlateFocus",focus);
            light.SetVector("_FlightLayer",new Vector4(Screen.width,Screen.height,amount,0));
            Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),plate,light,2);
        }
        internal void Paint(BranchLandscape room,LowerScreen film,bool reading=false)
        {
            if(!Available || !room.Wall) return;
            bool entering=!reading && entered>=0;
            float open=room.OpenAmount;
            var prev=GUI.color;
            var matrix=GUI.matrix;
            bool srgb=GL.sRGBWrite;
            try
            {
                GUI.matrix=Matrix4x4.identity;
                GUI.color=Color.white;
                if(reading && open>=.9999f)
                {
                    GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),page,ScaleMode.StretchToFill,false);
                    return;
                }
                var source=film ? film.HeldImage : null;
                if(source) film.BindPigment(light);
                else light.SetVector("_PigmentUV",new Vector4(1,1,0,0));
                // 12/17: 페이드 중에는 영상이 투명하므로 그만큼 영상 자리를 비우지 않음 (검은 구멍 방지)
                light.SetVector("_Size",new Vector4(Screen.width,Screen.height,opacity*(1f-(film ? film.FilmDip : 0f)),room.Family));
                light.SetFloat("_ThoughtShade",reading ? 0 : ThoughtShade);
                light.SetFloat("_HasFilm",source ? 1 : 0);
                var cut=film ? film.CurrentCut : null;
                light.SetFloat("_Journal",cut=="D-0" || cut=="D-0r" ? 1 : 0);
                // 12/17 사용자: 위쪽 가운데 볼록한 테두리(시계 자리)는 마트 안에서만. 캠핑 · 엔딩 · 일기에서는 고른 테두리
                headerNow=Mathf.MoveTowards(headerNow,MartCut(cut) ? 1f : 0f,Time.unscaledDeltaTime*2f);
                light.SetFloat("_Header",headerNow);
                light.SetFloat("_JournalFade",film ? film.QuestionFilmFade : 0f);
                // S0 tilts down to the shopping memo and returns to the aisle.
                // Ease out of the perspective blend before the phone is raised.
                float aisleTime=film && film.IsVideo ? ThoughtObjectTracks.ReviewProgress(cut,film.CutTime01) : film ? film.CutTime01 : 0;
                float aisle=cut switch {
                    "S0-1" => Mathf.SmoothStep(1,0,Mathf.InverseLerp(.16f,.40f,aisleTime)),
                    "S0-2" => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.85f,aisleTime)),
                    "S1-1" or "S1-3" => 1,
                    _ => 0
                };
                light.SetFloat("_Aisle",aisle);
                light.SetVector("_Window",film ? film.WallRect() : new Vector4(0,0,1,1));
                light.SetFloat("_FilmClear",BranchLandscape.FilmClear);
                light.SetVector("_Stage",new Vector4(open,reading?1:0,entering?1:0,Time.unscaledTime));
                light.SetTexture("_From",entrance ? (Texture)entrance : room.Wall);
                bool collecting=!reading && gatheredAt==Time.frameCount;
                light.SetTexture("_Letters",reading || collecting ? page : Texture2D.blackTexture);
                light.SetFloat("_Collecting",collecting ? 1 : 0);
                light.SetTexture("_Film",source ? source : room.Wall);
                light.SetFloat("_OldView",entering && entrance ? 1-Mathf.SmoothStep(0,1,(Time.unscaledTime-entered)/1.62f) : 0);
                // Every pass of the visitor compositor uses one wall-sized viewport.
                // Only _Window is in film coordinates, even between cuts.
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),room.Wall,light,0);
                if(source && open>0 && open<1 && opacity>0)
                {
                    light.SetTexture("_MainTex",room.Wall);
                    // The same film samples now carry pigment out into the room.
                    // Stroke vertices arrive separately on each phrase's cue.
                    if(light.SetPass(1)) Graphics.DrawProceduralNow(MeshTopology.Triangles,6,49152);
                }
                if(!reading && film && film.WallFall)
                    DrawLight(film.WallFall,1);
                if(!reading && film && film.QuestionStageActive) film.PaintQuestionOnPaper();
            }
            finally
            {
                GL.sRGBWrite=srgb;
                GUI.color=prev;
                GUI.matrix=matrix;
            }
        }
        public void Dispose()
        {
            draw.Release();
            Release(ref entrance);
            Release(ref page);
            if(light) Object.Destroy(light);
        }
    }
}
