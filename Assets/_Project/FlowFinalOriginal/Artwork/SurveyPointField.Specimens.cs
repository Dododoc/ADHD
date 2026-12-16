namespace FlowFinalOriginal
{
using System.IO;
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Root-relative point volumes from Tools/bake_vista_botany.py.
    enum Plant { Oak, Birch, Cosmos, Fern }
    readonly struct PlantPoint
    {
        internal readonly Vector3 pos;
        internal readonly Color32 colour;
        internal PlantPoint(BinaryReader r)
        {
            pos=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            colour=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
        }
    }

    static PlantPoint[][] specimens;
    static PlantPoint[][] ReadSpecimens()
    {
        var data=Resources.Load<TextAsset>("FlowFinalBotany");
        if(!data) return null;
        using var reader=new BinaryReader(new MemoryStream(data.bytes,false));
        var shapes=new PlantPoint[4][];
        if(reader.ReadUInt32()!=0x31544F42) throw new InvalidDataException("Expected BOT1");
        for(int j=0;j<shapes.Length;j++)
        {
            var dots=new PlantPoint[reader.ReadInt32()];
            for(int i=0;i<dots.Length;i++) dots[i]=new PlantPoint(reader);
            shapes[j]=dots;
        }
        return shapes;
    }

    void PlantStudies(Place place,int variant,float spread,float end)
    {
        specimens ??= ReadSpecimens();
        if(specimens==null) return;
        bool forest=place==Place.Forest;
        float Ground(float x,float z)=>forest?ForestAnswerFloor(variant,spread,x,z):
            variant==2?FlowerSlope(x,z):variant==1?-1.72f:Floor(x,z);
        float Edge(float z,int side,float gap)
        {
            float centre=SurveyFlightPath.At(place,z).x;
            if(variant!=1) return centre+side*gap;
            float stream=forest?CreekPath(z):WaterCourse(z);
            float width=forest?CreekWidth(z,spread):1.2f+1.25f*spread;
            return centre+side*Mathf.Max(gap,side*(stream-centre)+width+.37f*gap);
        }
        void PlantAt(Plant plant,float x,float z,float height,int hand,float yaw,float density,float exposure)
        {
            var dots=specimens[(int)plant];
            bool tree=plant==Plant.Oak || plant==Plant.Birch;
            bool flower=plant==Plant.Cosmos;
            float baseY=Ground(x,z);
            float width=height*(tree?Range(.77f,1.03f):Range(.81f,1.13f));
            float phase=Range(0,Tau), twist=Range(-.32f,.32f);
            Color leafTint=Color.Lerp(RGB(0x8ad6ca),RGB(0xffe498),.5f+.48f*C(phase));
            Color petalTint=Color.Lerp(RGB(0xecafdc),RGB(0xffefcb),.5f+.45f*S(phase));
            int count=Mathf.RoundToInt(dots.Length*density);
            int start=(int)(R()*dots.Length);
            float size=(tree?.0021f:flower?.00472f:.0067f)*height;
            float intensity=exposure/Mathf.Sqrt(density);
            for(int i=0;i<count;i++)
            {
                var sample=dots[(i+start)%dots.Length];
                Vector3 local=sample.pos;
                bool leaf=sample.colour.a>=128;
                float h=Mathf.Clamp01(local.y);
                float lateral=hand*width*local.x;
                float angle=yaw+twist*h;
                float dx=C(angle)*lateral+S(angle)*local.z*height;
                float dz=C(angle)*local.z*height-S(angle)*lateral;
                // Follow the bank only at the roots. Preserve the trunk's
                // cross section and the silhouette of the crown on a slope.
                float seated=1-Mathf.SmoothStep(0,1,h*6);
                float y=baseY+height*local.y;
                if(seated>0) y+=seated*(Ground(x+dx,z+dz)-baseY-.013f);
                Color colour=sample.colour;
                if(leaf) colour=Color.Lerp(colour,leafTint,tree?.42f:.29f);
                else if(flower) colour=Color.Lerp(colour,petalTint,colour.b<.34f?.04f:.32f);
                float light=(sample.colour.a & 127)/127f*intensity;
                float radius=size*(.68f+.42f*R());
                var motion=tree ? (leaf?Motion.Leaf:Motion.Wood) : Motion.Blade;
                // A bloom follows its stem as a whole. Bark stays fixed.
                float flex=tree?(leaf?.45f*h:0):flower?.69f*Mathf.Min(1,h*1.66f):.38f*h;
                grains.Add(new Grain {
                    position=new Vector3(x+dx,y,z+dz), radius=-1,
                    ink=new Vector4(colour.r,colour.g,colour.b,light),
                    behaviour=new Vector4((int)motion,flex,R(),phase),
                    ellipse=new Vector4(radius,radius,1,0)
                });
            }
        }

        // Stage after the seeded journey to leave its original landmarks
        // undisturbed. Frame the central route from alternating banks.
        if(forest)
        {
            int station=0;
            for(float z=7.2f;z<end+5;z+=Range(8.2f,12.6f),station++)
            {
                int side=(station+variant)%2==0?-1:1;
                float gap=variant==2?Range(5.4f,6.7f):Range(4f,5.2f);
                bool old=(station+2*variant)%5<3;
                PlantAt(old?Plant.Oak:Plant.Birch,Edge(z,side,gap),z,
                    Range(6.3f,8.6f),-side,side*Range(.11f,.52f),.83f,old?.59f:.50f);
                float depth=z+Range(3,6);
                PlantAt(Plant.Birch,Edge(depth,-side,gap+2.1f),depth,
                    Range(7.4f,10.2f),side,-side*Range(.34f,.89f),.36f,.24f);
            }
        }
        int index=0;
        for(float z=3.9f;z<end;z+=Range(3.3f,5.5f),index++)
        {
            int side=index%2==0?1:-1;
            float gap=forest?Range(1.5f,3.8f):Range(1.25f,3.2f);
            float x=Edge(z,side,gap);
            if(forest || variant==1)
                PlantAt(Plant.Fern,x,z,Range(.57f,.98f),side,Range(-.68f,.68f),.56f,.38f);
            else
            {
                float height=variant==2?Range(1.04f,1.54f):Range(.75f,1.14f);
                PlantAt(Plant.Cosmos,x,z,height,-side,side*Range(.17f,.82f),.77f,.90f);
                if(variant==2 && index%3!=1)
                    PlantAt(Plant.Cosmos,x+side*height,z+.57f,.63f*height,side,-side*.49f,.38f,.49f);
            }
        }
    }
}
}
