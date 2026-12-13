// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.IO;
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // A brush is an oriented 3D ellipsoid of pigment with its own depth spread.
    // Its axes describe a patch of bark, a tuft, a cloud rim or a crystal face.
    // The survey seed determines individual positions inside these volumes.
    void PopulateVolumes(TextAsset asset,Transform entry)
    {
        using var stream=new MemoryStream(asset.bytes,false);
        using var input=new BinaryReader(stream);
        const int orientedVolumeVersion=0x32564653;
        int count=input.ReadInt32();
        if(count==orientedVolumeVersion)
        {
            int sampleCount=input.ReadInt32();
            grains.Capacity=Mathf.Max(grains.Capacity,grains.Count+sampleCount);
            for(int i=0;i<sampleCount;i++) ReadOrientedGrain(input,entry);
            return;
        }
        // The initial volume format stored stochastic clusters.

        for(int i=0;i<count;i++){
            var centre=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            float major=input.ReadSingle(),minor=input.ReadSingle();
            float cos=input.ReadSingle(),sin=input.ReadSingle(),depth=input.ReadSingle();
            var pigment=new Vector3(input.ReadByte(),input.ReadByte(),input.ReadByte())/255f;
            int n=input.ReadByte(),kind=input.ReadByte();
            float flex=input.ReadByte()/255f,strength=input.ReadByte()/255f,group=input.ReadByte()*(Tau/255f);
            for(int j=0;j<n;j++){
                float a=Bell()*major,b=Bell()*minor,dz=Bell()*depth;
                var ray=centre*(1+dz/centre.z);
                var position=ray+new Vector3(a*cos-b*sin,a*sin+b*cos,0);
                float value=(.27f+.73f*strength)*Range(.77f,1.11f);
                Vector3 colour=pigment*(.31f+.69f*Mathf.Sqrt(strength));
                float radius=Range(.69f,1.17f);
                int motion=kind;
                if(kind==(int)Motion.Blade && flex>.65f && R()<.015f)motion=(int)Motion.Seed;
                if(kind==(int)Motion.Leaf && R()<.008f)motion=(int)Motion.Litter;
                if(kind==(int)Motion.Star)radius*=.85f+.42f*strength;
                grains.Add(new Grain{position=entry.TransformPoint(position),radius=radius,
                    ink=new Vector4(colour.x,colour.y,colour.z,value),
                    behaviour=new Vector4(motion,flex,R(),group)});
            }
        }
    }
    // Continue boundary fibres into the space outside the authored entrance.
    // Work in entrance-camera coordinates so each grain keeps its own depth.
    void ContinueEntrance(Transform entry,int first,int end)
    {
        var toLocal=entry.worldToLocalMatrix;
        var toWorld=entry.localToWorldMatrix;
        const float halfHeight=.520567f; // tan(55 degrees / 2)
        const float halfWidth=halfHeight*16f/9f;
        for(int i=first;i<end;i++)
        {
            Grain grain=grains[i];
            Vector3 p=toLocal.MultiplyPoint3x4(grain.position);
            if(p.z<=0) continue;
            float x=p.x/(halfWidth*p.z), y=p.y/(halfHeight*p.z);
            bool beside=Mathf.Abs(x)>.52f && Mathf.Abs(x)<=1;
            bool aboveOrBelow=Mathf.Abs(y)>.45f && Mathf.Abs(y)<=1;
            if(beside) ContinueGrain(grain,p.z,x,y,true,false,toWorld,halfWidth,halfHeight);
            if(aboveOrBelow) ContinueGrain(grain,p.z,x,y,false,true,toWorld,halfWidth,halfHeight);
            if(beside && aboveOrBelow)
                ContinueGrain(grain,p.z,x,y,true,true,toWorld,halfWidth,halfHeight);
        }
    }

    void ContinueGrain(Grain grain,float depth,float x,float y,bool side,bool cap,
        Matrix4x4 toWorld,float halfWidth,float halfHeight)
    {
        float dx=side ? 1-Mathf.Abs(x) : 0;
        float dy=cap ? 1-Mathf.Abs(y) : 0;
        float spread=Mathf.Max(dx/.48f,dy/.55f);
        // Gentle shear grows away from the join. At the join depth, colour and
        // density agree; at the outer edge the continuation dissolves into air.
        float u=side ? Mathf.Sign(x)*(1+1.42f*dx) : x;
        float v=cap ? Mathf.Sign(y)*(1+1.34f*dy) : y;
        u+=dy*.15f*Mathf.Sin(3*x+.09f*depth);
        v+=dx*.19f*Mathf.Sin(4*y+.11f*depth);
        depth*=1+.10f*(dx+dy)*Mathf.Sin(2*y+3*x);
        grain.position=toWorld.MultiplyPoint3x4(new Vector3(u*halfWidth*depth,v*halfHeight*depth,depth));
        if(side) grain.ellipse.z=-grain.ellipse.z;
        if(cap) grain.ellipse.w=-grain.ellipse.w;
        grain.ink.w*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,spread));
        grains.Add(grain);
    }

    void ReadOrientedGrain(BinaryReader input,Transform entry)
    {
        var centre=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        var ellipse=new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        float thickness=input.ReadSingle();
        var colour=new Vector3(input.ReadByte(),input.ReadByte(),input.ReadByte())/255f;
        float intensity=input.ReadByte()/63f;
        var role=(Motion)input.ReadByte();
        float flex=input.ReadByte()/255f;
        input.ReadByte(); // Reserved in version 2.
        float phase=input.ReadByte()*(Tau/255f);
        // Vary the occupied depth of the survey while keeping the projected ridges continuous.
        centre*=1+Mathf.Clamp(Bell()*thickness,-centre.z*.23f,centre.z*.23f)/centre.z;
        if(role==Motion.Blade && flex>.68f && R()<.003f) role=Motion.Seed;
        if(role==Motion.Leaf && R()<.0025f) role=Motion.Litter;
        grains.Add(new Grain {
            position=entry.TransformPoint(centre),
            ink=new Vector4(colour.x,colour.y,colour.z,intensity),
            behaviour=new Vector4((int)role,flex,R(),phase),
            ellipse=ellipse
        });
    }

}
}
