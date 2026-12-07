using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectionHabitats
{
    // Watertight masses give the scan a visible front, back and silhouette.
    // Geometry is divided into bays so wrapping never stretches a triangle across the horizon.
    internal sealed partial class PassageHabitat
    {
        readonly System.Random random;
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> bands=new();
        readonly List<Color> pigments=new();
        readonly List<int> indices=new();
        readonly Place place;
        static readonly Color stone=new(.40f,.37f,.46f),moss=new(.35f,.37f,.27f),bark=new(.38f,.31f,.30f),
            blue=new(.32f,.37f,.46f),dust=new(.51f,.44f,.44f);
        PassageHabitat(Place place,int seed){this.place=place;random=new System.Random(13+(int)place*307+seed);}
        float R()=> (float)random.NextDouble();
        float S()=>2*R()-1;
        float Warp(float x,float z)=>Mathf.PerlinNoise(x*.17f+14,z*.23f+8)+.38f*Mathf.PerlinNoise(x*.67f+z*.17f,z*.76f);
        void Patch(int across,int longwise,Func<float,float,Vector3> sample,float anchor,int band,Color c){
            int start=vertices.Count;
            for(int j=0;j<=longwise;j++)for(int i=0;i<=across;i++){
                vertices.Add(sample((float)i/across,(float)j/longwise));bands.Add(new Vector2(anchor,band));pigments.Add(c);
                if(i==across||j==longwise)continue;
                int k=start+j*(across+1)+i,next=k+across+1;
                indices.Add(k);indices.Add(next);indices.Add(k+1);
                indices.Add(k+1);indices.Add(next);indices.Add(next+1);
            }
        }
        void Body(Vector3 centre,Vector3 radii,int band,Color tint,float tear=.13f){
            float seed=R()*21;
            Patch(band==2?15:23,band==2?10:15,(u,v)=>{
                float a=u*2*Mathf.PI,b=(v-.5f)*Mathf.PI;
                Vector3 n=new(Mathf.Cos(b)*Mathf.Cos(a),Mathf.Sin(b),Mathf.Cos(b)*Mathf.Sin(a));
                float rag=tear*(Mathf.Sin(n.x*5+n.y*2+seed)*Mathf.Cos(n.z*6+seed)+.45f*Mathf.Sin(n.y*10+n.x*4));
                return centre+Vector3.Scale(radii,n)*(1+rag);
            },centre.z,band,tint);
        }
        void Limb(Vector3 from,Vector3 to,float width,float tip,int band,Color tint){
            Vector3 line=to-from,dir=line.normalized;
            Vector3 side=Vector3.Cross(dir,Mathf.Abs(dir.y)>.8f?Vector3.forward:Vector3.up).normalized;
            Vector3 up=Vector3.Cross(dir,side);float phase=R()*6.28f;
            Patch(9,7,(u,v)=>{
                float a=u*2*Mathf.PI;float r=Mathf.Lerp(width,tip,v)*(1+.12f*Mathf.Cos(a*4+phase));
                return Vector3.Lerp(from,to,v)+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*r+side*(Mathf.Sin(v*Mathf.PI)*line.magnitude*.075f);
            },(from.z+to.z)*.5f,band,tint);
        }
        void Trunks(bool botanical=false){
            for(int i=0;i<84;i++){
                float sign=(i%2)*2-1,z=(i+.3f*R())*64/84,x=sign*(2.6f+Mathf.Pow(R(),1.25f)*7.4f);
                float h=4+5*R(),width=.10f+.27f*R();
                Vector3 foot=new(x,-.1f,z),top=foot+new Vector3(-sign*R()*1.4f,h,.8f*S());
                Limb(foot,top,width,width*.31f,1,bark);
                if(botanical)for(int root=0;root<4;root++){
                    float angle=root*Mathf.PI*.5f+R(),reach=width*(2.4f+R()*2);
                    Vector3 toe=foot+new Vector3(Mathf.Cos(angle)*reach,.11f,Mathf.Sin(angle)*reach);
                    Limb(foot+Vector3.up*(width*1.8f),toe,width*.75f,.026f,1,bark);
                }
                for(int n=0;n<3;n++){
                    var joint=Vector3.Lerp(foot,top,.37f+n*.16f);
                    var leaf=joint+new Vector3(-sign*(1.1f+1.65f*R()),1.0f+R()*1.65f,1.9f*S());
                    Limb(joint,leaf,width*.47f,.028f,1,bark);
                    if(botanical) LeafSpray(leaf,joint);
                    Body(leaf,new Vector3(.78f+R(),.49f+.46f*R(),1.35f),2,Color.Lerp(moss,bark,.18f*R()),.26f);
                }
                if(i%2==0)Body(foot+Vector3.up*.48f,new Vector3(1.53f,1.02f,1.81f),2,moss,.31f);
            }
        }
        void Sea(){
            for(int i=0;i<53;i++){
                float sign=i%2==0?-1:1,z=R()*64;
                Vector3 coast=new(sign*(5.6f+R()*8),-.8f+R()*.8f,z);
                Body(coast,new Vector3(2.1f+R()*2.8f,.75f+R()*2.1f,2.9f),3,Color.Lerp(stone,blue,R()),.25f);
            }
        }
        void Space(bool planet=true){
            for(int i=0;i<(planet?124:65);i++){
                float sign=i%2==0?-1:1,z=64*R(),r=.27f+Mathf.Pow(R(),2.2f)*3.8f;
                Vector3 centre=new(sign*(2.8f+r+12*R()),-3.6f+R()*8.6f,z);
                if(!planet){
                    // An off-axis debris stream leaves the diagonal stellar belt in open space.
                    r*=i%19==0?.74f:.38f;
                    centre.y-=1.4f+.82f*Mathf.Sin(z*.16f);
                    if(i%5==0)centre.x*=.66f;
                }
                Body(centre,new Vector3(r,r*(.5f+.30f*R()),r*1.3f),3,Color.Lerp(stone,dust,R()),.28f);
            }
            if(planet)Body(new Vector3(5.2f,2.9f,15),Vector3.one*2.09f,8,new Color(.64f,.53f,.49f),.012f);
        }
        void Ground(){
            bool ocean=place==Place.Sea;
            for(int i=0;i<16;i++){
                float from=i*4;int band=ocean?4:place==Place.City?6:0;
                Patch(52,10,(u,v)=>{
                    float x=(u-.5f)*52,z=from+v*4;
                    float pile=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.15f,6.5f,Mathf.Abs(x)));
                    float y=ocean?-.06f:place==Place.City?-.09f+.020f*Warp(x,z):
                        -.20f+.10f*Warp(x,z)+pile*(.17f+Warp(x,z)*.90f);
                    return new Vector3(x,y,z);
                },from+2,band,ocean?new Color(.25f,.40f,.44f):place==Place.Forest?Color.Lerp(bark,moss,.29f):stone);
            }
        }
        // Slivers are born on the original surface. Their distance-dependent lift is
        // evaluated in the shader, so moving the eye never reseeds the texture.
        void SampleSkin(List<SurfaceSite> sites,List<Vector4> lifts){
            int faces=indices.Count/3;
            int stride=Mathf.Max(1,faces/4200);
            for(int i=0;i<vertices.Count;i++)lifts.Add(Vector4.zero);
            for(int k=0;k<faces;k++){
                int index=indices[3*k];Vector3 a=vertices[index],b=vertices[indices[3*k+1]],c=vertices[indices[3*k+2]];
                Vector3 cross=Vector3.Cross(b-a,c-a);float area=cross.magnitude*.5f;
                if(area<.00005f)continue;
                Vector3 n=cross.normalized,mid=(a+b+c)/3;Vector2 band=bands[index];
                Vector3 facing=band.y==0||band.y==4||band.y==6?Vector3.up:new Vector3(-mid.x,.45f,-.6f);
                if(Vector3.Dot(n,facing)<0)n=-n;
                if(sites!=null && k%stride==0)sites.Add(new SurfaceSite{position=mid,normal=n,band=band,ink=pigments[index]});
                if(Mathf.Abs(mid.x)>14 || band.y==8 || ((place==Place.Sea || place==Place.Shallows) && (band.y==10 || band.y==15)))continue;
                float wanted=Mathf.Min(4,area*(band.y==4?12:8));
                int count=(int)wanted+(R()<wanted%1?1:0);
                for(int j=0;j<count;j++){
                    float u=R(),v=R();if(u+v>1){u=1-u;v=1-v;}
                    var at=a+(b-a)*u+(c-a)*v+n*.005f;
                    Vector3 grain=band.y==1||band.y==5?Vector3.up:band.y==4?new Vector3(1,0,.33f):new Vector3(.38f,.19f,1);
                    Vector3 tangent=Vector3.ProjectOnPlane(grain,n).normalized;
                    if(tangent.sqrMagnitude<.01f)tangent=(b-a).normalized;
                    Vector3 side=Vector3.Cross(n,tangent);
                    float width=.010f+.029f*R(),length=width*(1.7f+2.8f*R()),seed=R();
                    int first=vertices.Count;
                    vertices.Add(at-tangent*length-side*width);vertices.Add(at+tangent*length);vertices.Add(at+side*width);
                    var lift=new Vector4(n.x,n.y,n.z,seed);
                    var colour=pigments[index]*(.94f+.24f*seed);
                    for(int m=0;m<3;m++){bands.Add(new Vector2(band.x,band.y+16));pigments.Add(colour);lifts.Add(lift);indices.Add(first+m);}
                }
            }
        }
        void Meadow(){
            Ground();
            for(int i=0;i<6800;i++){
                float z=R()*67,x=(i%2==0?-1:1)*(1.55f+11*Mathf.Pow(R(),1.65f));
                float y=-.20f+.10f*Warp(x,z)+Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.15f,6.5f,Mathf.Abs(x)))*(.17f+.90f*Warp(x,z));
                float h=.49f+1.18f*R(), sway=.11f+.34f*R(), w=.018f+.030f*R();
                Color c=Color.Lerp(new Color(.22f,.29f,.21f),new Color(.56f,.45f,.26f),R());
                Patch(1,4,(u,v)=>new Vector3(x+w*(u-.5f)*(1-v*.83f)+sway*v*v,y+v*h,z+.18f*v*v),z,11,c);
                if(i%3!=0){
                    float head=.18f+.18f*R(), plume=.032f+.028f*R();
                    Patch(1,6,(u,v)=>new Vector3(x+sway+.16f*v+(u-.5f)*plume*Mathf.Sin(v*3.14159f),
                            y+h+head*v,z+.18f+.09f*v),z,11,new Color(.75f,.64f,.44f));
                }
            }
        }
        Mesh Finish(List<SurfaceSite> sites){
            var mesh=new Mesh{name="풍경의 표면 · "+place,indexFormat=IndexFormat.UInt32};
            var lifts=new List<Vector4>();SampleSkin(sites,lifts);
            mesh.SetVertices(vertices);mesh.SetUVs(1,bands);mesh.SetUVs(2,lifts);mesh.SetColors(pigments);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.bounds=new Bounds(new Vector3(0,2,28),Vector3.one*180);mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
