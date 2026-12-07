using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectionHabitats
{
    // One set of optical layers for both the walk-in camera and the composited upper projection.
    internal sealed class HabitatLayers : IDisposable
    {
        internal readonly Material Air, Surface;
        internal readonly Mesh Relief;
        internal readonly List<SurfaceSite> Anchors;
        readonly Texture3D noise;
        

        internal HabitatLayers(Place place,int seed,List<SurfaceSite> anchors=null)
        {
            Air=new Material(Resources.Load<Shader>("PassageAir")){hideFlags=HideFlags.DontSave};
            Air.SetFloat("_Place",(int)place);
            if(place==Place.Sky || place==Place.Cosmos || place==Place.Sea){
                var bytes=Resources.Load<TextAsset>("PassageVapor");
                noise=new Texture3D(64,64,64,TextureFormat.R8,false){
                    wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,hideFlags=HideFlags.DontSave};
                noise.SetPixelData(bytes.bytes,0);noise.Apply(false,true);Air.SetTexture("_Vapor",noise);
            }
            if(place==Place.Sea || place==Place.Forest || place==Place.Grotto || place==Place.Cosmos || place==Place.Shallows){
                // Opened triangle faces and surface-bound stippling use the same positions as the chapter anchors.
                Anchors=anchors??new List<SurfaceSite>();
                Relief=PassageHabitat.BuildWalk(place,seed,Anchors);
                Surface=new Material(Resources.Load<Shader>("PassageSurface")){hideFlags=HideFlags.DontSave};
                Surface.SetFloat("_Place",(int)place);
            }
        }

        internal void BindGrains(Material grains){
            if(noise)grains.SetTexture("_Vapor",noise);
        }

        internal void Update(Vector4 walk,Vector4 space,Vector4 eye,float gather,Vector4 atmosphere,
            Matrix4x4 toLocal,Vector3 eyeOffset,Vector4 plate,bool reading)
        {
            Air.SetVector("_Flight",new Vector4(walk.x,walk.y,space.x+.36f,gather));
            Air.SetMatrix("_ToHabitat",toLocal);Air.SetVector("_EyeOffset",eyeOffset);
            Air.SetFloat("_Shafts",space.w*2);Air.SetVector("_Look",eye);Air.SetVector("_Plate",plate);
            Air.SetFloat("_Evening",atmosphere.x);Air.SetFloat("_Reading",reading?1:0);
            if(!Surface)return;
            Surface.SetVector("_Walk",walk);Surface.SetVector("_Space",space);Surface.SetVector("_Look",eye);
            Surface.SetFloat("_Gather",gather);Surface.SetVector("_Atmosphere",atmosphere);
            Surface.SetVector("_Plate",plate);Surface.SetFloat("_Reading",reading?1:0);
        }
        internal void Draw(CommandBuffer buffer){
            buffer.DrawProcedural(Matrix4x4.identity,Air,1,MeshTopology.Triangles,3);
            if(Relief)buffer.DrawMesh(Relief,Matrix4x4.identity,Surface,0,0);
        }
        public void Dispose(){
            if(Relief)UnityEngine.Object.Destroy(Relief);
            if(Surface)UnityEngine.Object.Destroy(Surface);
            UnityEngine.Object.Destroy(Air);
            if(noise)UnityEngine.Object.Destroy(noise);
        }
    }
}
