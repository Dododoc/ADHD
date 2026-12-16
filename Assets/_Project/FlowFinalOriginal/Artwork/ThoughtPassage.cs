using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlowFinalOriginal
{
    // Owns the flight and the transparent overlay handed to ShowFallingInk.
    // The branch player still drives both its own playhead and the hand-off.
    internal sealed class ThoughtPassage : IDisposable
    {
        // uint2 per sample: XYZ in 10 bits each, luminance and the surface normal in 4 bytes.
        const int GrainCount = 18432;
        const int Motifs = 16, Planes = 6;
        // Order in the packed point bank. IDs, not row numbers, survive a
        // reorder or a shared tail between several different parent thoughts.
        static readonly string[] Tails = {
            "m_color","m_howmuch","m_list","m_plenty",
            "m_smell","m_taste","m_yum","m_put",
            "m_shop","m_katalk","m_homework","m_team",
            "m_notice","m_mallow","m_where","m_longtime",
            "m_pricey","m_kids","m_catdoll","m_s2",
            "m_bag","m_dmart","m_cute","c_warm",
            "c_wood","c_family","c_grad","c_future",
            "c_laugh","c_child","c_asmr","c_webtoon",
            "c_tomorrow","c_star","c_space","c_pop",
            "c_insta","c_table","c_angry","c_minsu","c_speaker"
        };

        internal static int TailSlot(string key) => Array.IndexOf(Tails,key switch
        {
            "m_catdoll_q" => "m_catdoll",
            // Reuse the matching relief only. The film, sound and diary keep
            // the original MA-6 tail id throughout the visit.
            "m_catbeer_q" => "m_cute",
            "m_catcamp" => "m_longtime",
            "m_catsend" => "m_katalk",
            "m_longtime_n" => "m_longtime",
            "m_katalk_memo" => "m_katalk", "m_notice_memo" => "m_notice",   // 12/15 밤 폰 메모 쪽 새 키 (Dododoc)
            _ => key
        });
        // x,y in screen heights, scale, time when this group meets the viewer.
        static readonly Vector4[] Path = {
            new(-.83f, .16f,.39f, 2.78f),
            new( .86f,-.16f,.46f, 4.46f),
            new(-.86f,-.19f,.44f, 5.65f),
            new( .76f, .12f,.56f, 7.25f),
            new(-.70f, .11f,.55f, 8.96f),
            new( .79f, .25f,.47f,10.27f),
            new(-.725f,-.025f,.61f,11.75f)
        };

        // Leave the authored hero (e.g. the two cans or the hearth) visible
        // when the selected memory comes into focus on the opposite side.
        static float TailSide(ThoughtPlate plate) => plate switch
        {
            ThoughtPlate.Meat or ThoughtPlate.Bricks or ThoughtPlate.Tent or
            ThoughtPlate.Smoke or ThoughtPlate.Table or ThoughtPlate.Feline or
            ThoughtPlate.Ramen => 1,
            _ => -1
        };

        readonly Material material;
        readonly ComputeBuffer grains;
        readonly CommandBuffer commands;
        readonly RenderTexture surface;
        readonly Material sky;
        readonly bool fullWall;
        CommandBuffer descent;
        RenderTexture joinedSurface;

        internal static ThoughtPassage Create(ThoughtPlate motif,string tail,RenderTexture surface,bool inRoom=false)
        {
            var data=Resources.Load<TextAsset>("FlowFinalPassage");
            var shader=Resources.Load<Shader>("FlowFinalPassageDots");
            if (!surface || !shader || !shader.isSupported || !data ||
                data.dataSize != (Motifs*Planes+Tails.Length)*GrainCount*sizeof(ulong))
            {
                Debug.LogWarning("추가 형체화 입자 리소스를 읽지 못했습니다. "+motif);
                return null;
            }
            return new ThoughtPassage(data,shader,(int)motif,TailSlot(tail),surface,inRoom);
        }

        ThoughtPassage(TextAsset data, Shader shader, int motif, int tail, RenderTexture target, bool inRoom)
        {
            surface=target;
            fullWall=inRoom && target.height==2*ThoughtGrainFormation.Height;
            int unitHeight=fullWall ? target.height/2 : target.height;
            int count=Planes+(tail>=0 ? 1 : 0);
            // Upload only this route. No texture decoding or per-frame readback.
            var bank=data.GetData<ulong>();
            grains=new ComputeBuffer(count*GrainCount,sizeof(ulong));
            for (int i=0;i<count;i++)
            {
                int slot=i<Planes ? i*Motifs+motif : Planes*Motifs+tail;
                grains.SetData(bank,slot*GrainCount,i*GrainCount,GrainCount);
            }
            material=new Material(shader) { hideFlags=HideFlags.DontSave };
            material.SetBuffer("_Reliefs",grains);
            material.SetInt("_GrainCount",GrainCount);
            material.SetVectorArray("_Path",Path);
            material.SetFloat("_TailSide",TailSide((ThoughtPlate)motif));
            material.SetFloat("_InRoom",fullWall ? 1 : 0);
            material.SetVector("_View",new Vector4(target.width,unitHeight,motif,ThoughtTiming.SubjectEnd));
            commands=new CommandBuffer { name="생각 사이를 지나가는 입자" };
            commands.SetRenderTarget(target,RenderBufferLoadAction.Load,RenderBufferStoreAction.Store);
            // Fade the hero and its baked trails first. Released dust and the
            // steady centre remain visible through the pause and surface swap.
            commands.DrawProcedural(Matrix4x4.identity,material,1,MeshTopology.Triangles,3);
            commands.DrawProcedural(Matrix4x4.identity,material,0,MeshTopology.Triangles,6,grains.count);

            var skyShader=Resources.Load<Shader>("FlowFinalStarfall");
            var spiral=Resources.Load<Texture2D>("FlowFinalSpiral");
            if (!skyShader || !skyShader.isSupported || !spiral)
            {
                Debug.LogWarning("형체화 배경을 읽을 수 없어 기존 입자 전환을 사용합니다.");
                return;
            }
            sky=new Material(skyShader) { hideFlags=HideFlags.DontSave };
            sky.SetTexture("_Spiral",spiral);
            sky.SetFloat("_InRoom",fullWall ? 1 : 0);
            sky.SetFloat("_Hold",ThoughtTiming.StarHoldSeconds);
            sky.SetVector("_Frame",new Vector4(target.width,unitHeight,ThoughtTiming.StarFallSeconds,
                ThoughtTiming.DropSeconds-ThoughtTiming.FilmDelay));
            AppendSky(commands, false);
        }

        void AppendSky(CommandBuffer buffer, bool joined)
        {
            buffer.DrawProcedural(Matrix4x4.identity,sky,0,MeshTopology.Triangles,3);
            buffer.DrawProcedural(Matrix4x4.identity,sky,1,MeshTopology.Triangles,6,36864);
            // Only the trail is needed before contact with the film.
            buffer.DrawProcedural(Matrix4x4.identity,sky,2,MeshTopology.Triangles,6,joined ? 18432 : 1536);
        }

        // Both targets use one absolute clock, including when seeking.
        void SetTime(float age, float fields)
        {
            material.SetFloat("_Seconds",age);
            material.SetFloat("_Fields",fields);
            if (!sky) return;
            sky.SetFloat("_Impact",age-ThoughtTiming.FilmAt);
            sky.SetFloat("_Fields",fields);
        }

        internal void Draw(float age)
        {
            if (!surface || age<=.48f || age>=ThoughtTiming.FlightSeconds) return;
            SetTime(age,fullWall ? 2 : 1);
            Graphics.ExecuteCommandBuffer(commands);
        }

        // The room keeps its full-size target, legacy cameras join theirs now.
        // Draw once into the shared transparent overlay at the film hand-off.
        internal bool DrawDescent(RenderTexture joined, float progress)
        {
            if (!sky || !joined || joined.height!=ThoughtGrainFormation.Height*2) return false;
            if (descent==null || joinedSurface!=joined)
            {
                descent?.Release();
                joinedSurface=joined;
                descent=new CommandBuffer { name="소실점에서 떨어지는 별" };
                descent.SetRenderTarget(joined,RenderBufferLoadAction.DontCare,RenderBufferStoreAction.Store);
                descent.ClearRenderTarget(false,true,Color.clear);
                // Keep the released grains on their original paths during the fall.
                descent.DrawProcedural(Matrix4x4.identity,material,0,MeshTopology.Triangles,6,grains.count);
                AppendSky(descent,true);
            }
            SetTime(ThoughtTiming.FlightSeconds+Mathf.Clamp01(progress)*ThoughtTiming.DropSeconds,2);
            Graphics.ExecuteCommandBuffer(descent);
            return true;
        }

        public void Dispose()
        {
            descent?.Release();
            if (sky) UnityEngine.Object.Destroy(sky);
            commands.Release();
            grains.Release();
            UnityEngine.Object.Destroy(material);
        }
    }
}
