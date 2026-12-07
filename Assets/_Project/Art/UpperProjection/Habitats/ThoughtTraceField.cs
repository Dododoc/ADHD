using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectionHabitats
{
    // Optical marks in metres. The same drawing can be walked by a scene camera or a projection plate.
    internal sealed class ThoughtTraceField
    {
        const float Tau = 2f * Mathf.PI;
        const int Grain = 0, Thread = 1, Chip = 2, Mist = 3, Distant = 4;
        readonly System.Random random;
        readonly Place place;
        readonly List<Vector3> positions = new(), axes = new();
        readonly List<Vector2> corners = new();
        readonly List<Vector4> attributes = new();
        readonly List<Color32> colours = new();
        readonly List<int> indices = new();
        readonly List<SurfaceSite> sites;
        static readonly Vector2[] quad = { new(-1,-1),new(1,-1),new(1,1),new(-1,1) };
        static readonly Color pearl = new(.87f,.87f,.79f), cool = new(.47f,.65f,.70f),
            kelp = new(.40f,.62f,.46f), ember = new(.81f,.63f,.45f), lilac = new(.70f,.65f,.80f);
        ThoughtTraceField(Place place,int seed,List<SurfaceSite> sites){this.place=place;random=new System.Random(seed);this.sites=sites;}
        float U() => (float)random.NextDouble();
        float S() => U()*2-1;
        Vector3 Jitter(float radius) => new Vector3(S(),S(),S())*radius;
        static float Sin(float x)=>Mathf.Sin(x);
        static float Cos(float x)=>Mathf.Cos(x);
        static Color Ink(Color low,Color high,float amount)=>Color.Lerp(low,high,amount);
        void Mark(Vector3 p,Color ink,float size,int kind=Grain,Vector3 axis=default)
        {
            int k=positions.Count;
            float seed=U();
            Vector4 data=new(size,seed,kind,U());
            Color32 tone=ink;
            foreach(var q in quad){positions.Add(p);axes.Add(axis);corners.Add(q);colours.Add(tone);attributes.Add(data);}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            if(sites!=null && kind!=Mist && k%292==0)
                sites.Add(new SurfaceSite{traced=true,environment=place,grainSeed=seed,position=p,normal=axis.sqrMagnitude>0?axis.normalized:Vector3.up,ink=ink,band=new Vector2(p.z,kind==Distant?8:0)});
        }

        // Broken fibres alternate longitudinal marks and grains along a continuous centreline.
        void Fibre(Func<float,Vector3> path,int steps,Color ink,float radius,float scatter=.014f)
        {
            Vector3 a=path(0);float phase=U()*Tau;
            for(int j=1;j<=steps;j++){
                float t=(float)j/steps;
                Vector3 b=path(t),delta=b-a;
                float envelope=.58f+.32f*Sin(phase+4*t)+.10f*U();
                if(U()>.26f)Mark((a+b)*.5f,ink*envelope,radius,Thread,delta*(.30f+.22f*U()));
                if(U()>.19f)Mark(a+U()*delta+Jitter(scatter),ink*(.46f+.54f*U()),radius*(.85f+.6f*U()));
                a=b;
            }
        }
        void SurfaceDust(List<SurfaceSite> anchors)
        {
            foreach(var site in anchors){
                int band=(int)site.band.y;
                Color ink=site.ink;
                if(place==Place.Sea){
                    if(band==10)ink=new Color(.62f,.88f,.93f);
                    if(band==13)ink=new Color(.88f,.49f,.50f);
                    if(band==14)ink=new Color(.37f,.76f,.60f);
                }else if(place==Place.Forest){
                    if(band==1)ink=new Color(.73f,.57f,.40f);
                    if(band==2||band==7)ink=new Color(.52f,.70f,.37f);
                }else if(band==9)ink=Ink(new Color(.61f,.46f,.83f),pearl,U());
                float lit=.40f+.57f*Mathf.Max(0,Vector3.Dot(site.normal,new Vector3(-.46f,.78f,-.42f)));
                Vector3 tangent=Vector3.Cross(site.normal,Mathf.Abs(site.normal.y)>.85f?Vector3.forward:Vector3.up).normalized;
                Vector3 up=Vector3.Cross(site.normal,tangent);
                int grains=band==13||band==9?11:5;
                for(int j=0;j<grains;j++){
                    float spread=band==13||band==14?.034f:.12f;
                    Vector3 pt=site.position+site.normal*(.014f+.025f*U())+(S()*tangent+S()*up)*spread;
                    Mark(pt,ink*lit*(.66f+.52f*U()),.70f+1.10f*U(),band==8?Distant:Grain);
                }
            }
        }

        void WaterColumn()
        {
            for(int lane=0;lane<19;lane++){
                Vector3 surface=new Vector3(4*S()-1.8f,5.25f,64*U());
                float width=.15f+.42f*U();
                for(int j=0;j<132;j++){
                    float u=U();Vector3 p=surface+new Vector3(2.3f,-5.1f,.96f)*u+Jitter(width*(.3f+1.45f*u));
                    Mark(p,Ink(cool,pearl,.6f)*(.54f+.25f*(1-u)),.58f+U(),j%17==0?Mist:Grain);
                }
            }
        }

        void Vapour()
        {
            // The vertex material tests these grains against the same density field as the ray-marched banks.
            for(int i=0;i<54000;i++){
                float z=64*U(),x=19*S(),y=-4.8f+12.4f*U();
                var p=new Vector3(x,y,z);
                Mark(p,Ink(cool,pearl,.43f+.54f*U()),.64f+1.03f*U(),i%37==0?Mist:Grain);
            }
        }

        void Sidereal()
        {
            for(int i=0;i<11000;i++){
                Vector3 p=new(39*S(),22*S()+1.5f,1+70*U());
                Mark(p,Ink(cool,pearl,U())*(.31f+.67f*U()),.49f+1.42f*Mathf.Pow(U(),6),i%6==0?Grain:Distant);
            }
            // Tangled threads occupy only patches of the dust lane; the gaps give the sky scale.
            for(int i=0;i<78;i++){
                float cx=34*S(),cz=36+22*U(),phase=Tau*U(),length=1+5.2f*U();
                float cy=3.7f+.22f*cx+Sin(.15f*cx+.057f*cz)+S()*1.25f;
                for(int j=0;j<85;j++){
                    float u=U(),x=cx+u*length;
                    Mark(new Vector3(x,cy+.24f*u*length+.33f*Sin(phase+u*4)+.08f*S(),cz+.48f*Sin(u*4+phase)),
                        Ink(lilac,pearl,U()*.67f)*(.43f+.45f*U()),.54f+.52f*U(),Distant);
                }
            }
            for(int i=0;i<82;i++){
                float z=30+U()*32,phase=U()*Tau, offset=(U()+U()+U()-1.5f)*3.0f;
                float drift=.45f+U()*1.1f;
                for(int j=0;j<210;j++){
                    float x=36*S(), wave=Sin(.15f*x+.057f*z+phase*.24f)+.29f*Sin(.5f*x+phase);
                    float y=3.7f+.22f*x+offset+drift*wave+.13f*S();
                    if(Sin(x*.28f+z*.21f)+.7f*Cos(y*.8f)<-.73f)continue;
                    Mark(new Vector3(x,y,z),Ink(lilac,ember,.47f*U())*(.37f+.55f*U()),.55f+.54f*U(),Distant);
                }
            }
        }

        void Reeds()
        {
            for(int i=0;i<2700;i++){
                float x=(i%2==0?-1:1)*(1.6f+13*Mathf.Pow(U(),1.5f)),z=64*U();
                Vector3 root=new(x,-.22f+.2f*Sin(x*.55f+z*.44f),z);
                float height=.55f+1.45f*U(),bend=.12f+.59f*U();
                Vector3 head=root+new Vector3(bend,height,.12f);
                Fibre(t=>root+new Vector3(bend*t*t,height*t,.12f*t),9,Ink(kelp,ember,U())*.71f,.62f);
                for(int n=0;n<9;n++){
                    float t=U();Mark(head+new Vector3(.13f*t+.083f*S()*Sin(t*Mathf.PI),.30f*t,.055f*S()),
                        Ink(ember,pearl,U()),.68f+.52f*U());
                }
            }
        }

        internal static bool Supports(Place place)=>place==Place.Forest || place==Place.Sky || place==Place.Sea ||
            place==Place.Cosmos || place==Place.Grotto || place==Place.Marsh || place==Place.Shallows;

        internal static Mesh Build(Place place,int seed,List<SurfaceSite> sites=null,List<SurfaceSite> anchors=null)
        {
            if(anchors==null)sites?.Clear();
            var f=new ThoughtTraceField(place,unchecked(seed+181*(int)place),anchors==null?sites:null);
            if(anchors!=null)f.SurfaceDust(anchors);
            switch(place){
                case Place.Forest:case Place.Grotto:case Place.Shallows:break;
                case Place.Sky:f.Vapour();break;
                case Place.Sea:f.WaterColumn();break;
                case Place.Cosmos:f.Sidereal();break;
                case Place.Marsh:f.Reeds();break;
                default:throw new ArgumentOutOfRangeException(nameof(place));
            }
            for(int i=0;i<2100;i++){
                var p=new Vector3(14*f.S(),1.5f+6*f.S(),64*f.U());
                f.Mark(p,Ink(cool,pearl,f.U())*.65f,.62f+.88f*f.U(),i%12==0?Mist:Grain);
            }
            var mesh=new Mesh{name="생각의 결 · "+place,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(f.positions);mesh.SetUVs(0,f.corners);mesh.SetUVs(1,f.attributes);
            mesh.SetUVs(2,f.axes);mesh.SetColors(f.colours);mesh.SetTriangles(f.indices,0,false);
            mesh.bounds=new Bounds(new Vector3(0,2,24),Vector3.one*195);mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

