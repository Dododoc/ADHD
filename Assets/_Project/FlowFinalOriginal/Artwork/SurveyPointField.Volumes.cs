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
    // Blend the edges of an authored volume into the procedural terrain.
    // Extending by reflection produced a second ceiling and an inverted floor.
    void BlendEntrance(Transform entry,int first,int end,Place place)
    {
        Matrix4x4 view=entry.worldToLocalMatrix;
        const float halfHeight=.520567f, halfWidth=halfHeight*16f/9f;
        for(int i=first;i<end;i++)
        {
            Grain g=grains[i];
            Vector3 p=view.MultiplyPoint3x4(g.position);
            if(p.z<=0) continue;
            float x=Mathf.Abs(p.x)/(halfWidth*p.z), y=p.y/(halfHeight*p.z);
            float edge=Mathf.Max(x,Mathf.Abs(y));
            float dissolve=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.81f,1.01f,edge));
            g.ink.w*=1-dissolve;
            // Replace the projected strip of surface glitter with an actual
            // overhead wave field, leaving the descending shafts intact.
            if(place==Place.Sea && y>.48f && (int)g.behaviour.x!=(int)Motion.Shaft)
                g.ink.w*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,.74f,y));
            if(place!=Place.Sky && place!=Place.Cosmos)
            {
                // The depth-painted opening can extend many metres below the
                // trail. Reproject its ground pigment along the original rays
                // onto the same surface used by the moving camera and actors.
                float floor=PassageFloor(place,g.position.x,g.position.z);
                if((int)g.behaviour.x==(int)Motion.Ground)
                {
                    Vector3 eye=entry.position, ray=g.position-eye;
                    float scale=Mathf.Clamp((eye.y-floor)/Mathf.Max(.15f,-ray.y),.16f,1);
                    g.position=eye+ray*scale;
                    g.position.y=PassageFloor(place,g.position.x,g.position.z)+.036f*(g.behaviour.z-.5f);
                    g.ellipse.x*=scale;
                    g.ellipse.y*=scale;
                    g.ink.w*=.46f;
                }
                else if(g.position.y<0)
                {
                    // Compress the submerged base of the canopy, grasses and
                    // reef without laying a second bright sheet under the floor.
                    float reach=place==Place.Marsh ? 5.92f : place==Place.Sea ? 6.66f :
                        place==Place.Forest ? 7.65f : 5.78f;
                    float u=-g.position.y/reach;
                    float depth=Mathf.Clamp01(-floor/reach);
                    g.position.y=floor*(u+(1-depth)*u*(1-u)*(1-u));
                    g.ink.w*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.87f,1.06f,u));
                    g.ellipse.y*=Mathf.Lerp(1,.60f,Mathf.Clamp01(u*2));
                }
            }
            grains[i]=g;
        }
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
