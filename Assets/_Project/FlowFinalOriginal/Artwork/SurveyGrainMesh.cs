// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;

// The mesh backend uses the same world samples and shader on devices without structured buffers.
internal static class SurveyGrainMesh
{
    const int SamplesPerMesh = 12000;
    const int SampleBudget = 96000;
    static readonly Vector2[] Corners = { new(-1,-1),new(-1,1),new(1,1),new(1,-1) };

    internal static Mesh[] Build(SurveyPointField.Grain[] field)
    {
        int count = Mathf.Min(SampleBudget,field.Length);
        var result = new Mesh[(count+SamplesPerMesh-1)/SamplesPerMesh];
        for (int start=0; start<count; start+=SamplesPerMesh)
        {
            int n=Mathf.Min(SamplesPerMesh,count-start);
            var positions=new Vector3[n*4];
            var cornerRadius=new List<Vector4>(n*4);
            var pigment=new List<Vector4>(n*4);
            var behaviour=new List<Vector4>(n*4);
            var ellipses=new List<Vector4>(n*4);
            var indices=new int[n*6];
            for (int i=0; i<n; i++)
            {
                int source=(int)((long)(start+i)*field.Length/count);
                var grain=field[source];
                for(int corner=0; corner<4; corner++)
                {
                    positions[i*4+corner]=grain.position;
                    cornerRadius.Add(new Vector4(Corners[corner].x,Corners[corner].y,grain.radius,0));
                    var ink=grain.ink;
                    ink.w*=Mathf.Min(1.75f,Mathf.Sqrt((float)field.Length/count));
                    pigment.Add(ink);behaviour.Add(grain.behaviour);ellipses.Add(grain.ellipse);
                }
                int v=4*i, t=6*i;
                indices[t]=v;indices[t+1]=v+1;indices[t+2]=v+2;
                indices[t+3]=v;indices[t+4]=v+2;indices[t+5]=v+3;
            }
            var mesh=new Mesh {name="Thought landscape grains",hideFlags=HideFlags.DontSave};
            mesh.vertices=positions;
            mesh.SetUVs(0,cornerRadius);mesh.SetUVs(1,pigment);
            mesh.SetUVs(2,behaviour);mesh.SetUVs(3,ellipses);
            mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
            result[start/SamplesPerMesh]=mesh;
        }
        return result;
    }
}
}
