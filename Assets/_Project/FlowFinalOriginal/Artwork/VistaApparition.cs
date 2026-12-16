namespace FlowFinalOriginal
{
using System;
using UnityEngine;
using UnityEngine.Rendering;

// Luminous volumes from source sheets sampled offline.
// Only the current room's packed seeds go to the GPU (x, y and radiance).
internal sealed class VistaApparition : IDisposable
{
    internal enum Subject { Moth, Jelly, Nebula, SunCloud, Quartz, Seed,
        Stag, Whale, Comet, MoonCloud, Bat, Hare,
        Mushrooms, Sail, Corona, CloudBank, Falls, Blossom, Turtle,
        Feather, Fern, Coral, Reed, Limestone, Spiral, Wisteria }

    // Left/right staging keeps the focal point of the path clear. Sizes are
    // measured in wall heights so the orbital disc stays circular.
    readonly struct Setting
    {
        public readonly Subject subject;
        public readonly Vector4 frame;
        public readonly Color tint;
        public Setting(Subject subject,float x,float y,float size,int rgb)
        {
            this.subject=subject;
            frame=new Vector4(x,y,size,(int)subject);
            tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }
    }
    static readonly Setting[] rooms =
    {
        new(Subject.Stag,      0,0,0,0xd6ad64),
        new(Subject.Mushrooms, 0,0,0,0x83b897),
        new(Subject.Moth,      .56f,.40f,.162f,0xffdc91),
        new(Subject.Whale,     .52f,.30f,.47f,0x8bdaf1),
        new(Subject.Jelly,     .46f,.28f,.246f,0x60d5ce),
        new(Subject.Sail,      .71f,.61f,.12f,0xffd694),
        new(Subject.Nebula,    .77f,.38f,.61f,0xafa4ff),
        new(Subject.Comet,     .41f,.84f,.245f,0x84deff),
        new(Subject.Corona,    .61f,.195f,.251f,0xffb18a),
        new(Subject.CloudBank, .18f,.39f,.89f,0xb2bfff),
        new(Subject.SunCloud,  .938f,.173f,.77f,0x93a7bd),
        new(Subject.MoonCloud, .32f,.47f,1.12f,0xa8befb),
        new(Subject.Quartz,    .47f,.195f,.28f,0x99dbff),
        new(Subject.Bat,       .38f,.36f,.112f,0xdda978),
        new(Subject.Falls,     .45f,.52f,.225f,0x7df0ed),
        new(Subject.Hare,      0,0,0,0xdbad65),
        new(Subject.Seed,      .32f,.31f,.143f,0xecc381),
        new(Subject.Blossom,   .66f,.23f,.167f,0xe697bc)
    };
    readonly ComputeBuffer samples;
    readonly Material material;
    readonly MaterialPropertyBlock ink=new();
    readonly bool anchored;
    readonly Subject subject;
    readonly bool openSea;
    Vector4 landmark;
    internal void SetAnswers(MindSpaceProfile p)
    {
        landmark=SurveyPointField.Landmark(p,subject);
        if(anchored) ink.SetVector("_FootSlope",SurveyPointField.FootSlope(p,landmark));
    }
    Vector2 aim = Vector2.one*.5f;
    float attention;

    internal VistaApparition(MindSpaceProfile profile, Subject? companion=null)
    {
        Setting room=rooms[3*profile.Family+profile.Variant];
        openSea=room.subject==Subject.Whale;
        if(companion==Subject.Turtle) room=new Setting(Subject.Turtle,0,0,0,0x6fead3);
        if(companion==Subject.Jelly) room=new Setting(Subject.Jelly,.80f,.60f,.30f,0x90e7ff);
        if(companion==Subject.Spiral) room=new Setting(Subject.Spiral,.19f,.704f,.47f,0xffb980);
        if(companion==Subject.Feather) room=new Setting(Subject.Feather,.74f,.64f,.19f,0xcedfff);
        if(companion==Subject.Fern) room=new Setting(Subject.Fern,0,0,0,0xb8ed88);
        if(companion==Subject.Coral) room=new Setting(Subject.Coral,0,0,0,0xff998e);
        if(companion==Subject.Reed) room=new Setting(Subject.Reed,0,0,0,0xffcf89);
        if(companion==Subject.Limestone) room=new Setting(Subject.Limestone,0,0,0,0xe5b984);
        if(companion==Subject.Wisteria) room=new Setting(Subject.Wisteria,0,0,0,0xc5a0ff);
        subject=room.subject;
        // The sky is built from world-space cloud volumes. Do not draw a
        // second, screen-anchored cloud bank in front of the same horizon.
        if(subject is Subject.CloudBank or Subject.MoonCloud or Subject.SunCloud) return;
        landmark=SurveyPointField.Landmark(profile,subject);
        anchored=landmark.w>0;
        if(anchored) ink.SetVector("_FootSlope",SurveyPointField.FootSlope(profile,landmark));
        var shader=Resources.Load<Shader>("FlowFinalVista");
        bool swimmer=subject==Subject.Jelly || subject==Subject.Turtle;
        bool moth=subject==Subject.Moth;
        var asset=Resources.Load<TextAsset>(moth?"FlowFinalLuna":swimmer?"FlowFinalSwimmers":"FlowFinalApparitions");
        if(!shader || !shader.isSupported || !asset || !SystemInfo.supportsComputeShaders) return;
        var bytes=asset.GetData<byte>();
        int Count(int i)=>bytes[i*4] | bytes[i*4+1]<<8 | bytes[i*4+2]<<16 | bytes[i*4+3]<<24;
        // All studies now preserve 12 bits per axis for fine filaments.
        int offset=moth?4:swimmer?8:((int)Subject.Wisteria+1)*4;
        if(bytes.Length<offset) return;
        int id=swimmer?(subject==Subject.Jelly?0:1):(int)subject;
        const int stride=4;
        for(int i=0;i<id;i++)
        {
            int count=Count(i);
            if(count<0 || count>(bytes.Length-offset)/stride) return;
            offset+=stride*count;
        }
        if(Count(id)<=0 || Count(id)>(bytes.Length-offset)/stride) return;
        var records=new uint[Count(id)];
        for(int i=0;i<records.Length;i++,offset+=stride)
            records[i]=(uint)(bytes[offset] | bytes[offset+1]<<8 | bytes[offset+2]<<16)
                | (uint)bytes[offset+3]<<24;
        samples=new ComputeBuffer(records.Length,4,ComputeBufferType.Structured);
        samples.SetData(records);
        material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        material.SetBuffer("_Samples",samples);
        ink.SetVector("_Specimen",room.frame);
        ink.SetVector("_Hue",room.tint);
    }

    internal void Draw(CommandBuffer cmd,float age,float phase,float release,float aspect,int height,
        Vector2 pointer,bool inside,float opacity,SurveyHabitatView view=null)
    {
        if(samples==null || release>=7.9f || opacity<=0) return;
        if(subject==Subject.Stag && age<7.5f) return;
        // Cull only outside the zero-alpha ends of the swim paths.
        if(openSea && (subject==Subject.Whale ? age<8.42f || age>18.06f :
            subject==Subject.Jelly ? age<18.36f || age>29.24f : age<17.86f || age>25.8f)) return;
        if(anchored)
        {
            if(view==null) return;
            Vector4 root=landmark;
            Matrix4x4 vp=view.LandscapeVP;
            float distance=vp.m30*root.x+vp.m31*root.y+vp.m32*root.z+vp.m33;
            if(distance<=1.5f || distance>32) return;
            ink.SetVector("_Foot",root);
            ink.SetMatrix("_TrailVP",vp);
        }
        float ease=1f-Mathf.Exp(-4f*Mathf.Min(.12f,Time.unscaledDeltaTime));
        aim=Vector2.Lerp(aim,inside?pointer:Vector2.one*.5f,ease);
        attention=Mathf.Lerp(attention,inside?1:0,ease);
        ink.SetVector("_Travel",new Vector4(aspect,height,age,phase));
        ink.SetVector("_Look",new Vector4(aim.x,aim.y,attention,opacity));
        ink.SetFloat("_ExitAge",release);
        cmd.DrawProcedural(Matrix4x4.identity,material,2,MeshTopology.Triangles,6,samples.count,ink);
    }

    public void Dispose()
    {
        samples?.Release();
        if(material) UnityEngine.Object.Destroy(material);
    }
}
}
