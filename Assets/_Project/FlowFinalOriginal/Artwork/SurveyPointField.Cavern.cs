// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

internal sealed partial class SurveyPointField
{
    void Crystal(Vector3 foot,float height,float radius,float lean,bool hanging,Color tint,float group)
    {
        float faceAngle=Range(0,Tau), sign=hanging?-1:1;
        // Seat each lower crystal where the side wall meets the actual floor.
        if(!hanging) foot.y=Floor(foot.x,foot.z)-.038f;
        var axis=new Vector3(lean,sign,Range(-.20f,.16f)).normalized;
        var side=Vector3.Cross(axis,Vector3.forward).normalized;
        var across=Vector3.Cross(axis,side);
        var peak=foot+axis*height+side*(radius*.21f);
        var ring=new Vector3[6];
        var shoulder=new Vector3[6];
        for(int j=0;j<6;j++){
            float a=faceAngle+j*Tau/6;
            var normal=C(a)*side+S(a)*across;
            ring[j]=foot+normal*radius*Range(.75f,1.02f);
            if(!hanging) ring[j].y=Floor(ring[j].x,ring[j].z)-.016f;
            shoulder[j]=foot+axis*height*Range(.61f,.76f)+normal*radius*.80f;
        }
        for(int j=0;j<6;j++){
            int k=(j+1)%6;
            float face=faceAngle+(j+.5f)*Tau/6;
            float sideLight=.40f+.47f*Mathf.Max(0,C(face+.73f))+.19f*Mathf.Abs(S(face));
            int samples=Mathf.Clamp(Mathf.RoundToInt(height*42),34,240);
            for(int i=0;i<samples;i++){
                float t=(i+R())/samples;
                Dot(Vector3.Lerp(ring[j],shoulder[j],t),tint,Pearl,sideLight*(.61f+.39f*t),.94f,Motion.Facet,t*.7f,group);
                if(i%2==0)Dot(Vector3.Lerp(shoulder[j],peak,t),tint,Pearl,sideLight*1.10f,.94f,Motion.Facet,.7f+.3f*t,group);
                if(i%4==0)Dot(Vector3.Lerp(shoulder[j],shoulder[k],t),tint,Pearl,sideLight*.76f,.88f,Motion.Facet,.7f,group);
            }
            int faceCount=(int)(samples*(j%3==0?2.5f:1.1f));
            for(int i=0;i<faceCount;i++){
                float h=R(),a=R();
                var wall=Vector3.Lerp(Vector3.Lerp(ring[j],ring[k],a),Vector3.Lerp(shoulder[j],shoulder[k],a),h);
                if(i%4==0)wall=Vector3.Lerp(Vector3.Lerp(shoulder[j],shoulder[k],a),peak,1-Mathf.Sqrt(1-h));
                // Fine growth lamellae break up the glassy faces.
                float seam=Mathf.Pow(.5f+.5f*C(73*h+2.1f*a+group),9);
                Color stain=Color.Lerp(tint,Pearl,seam*.42f);
                Dot(wall,stain,Ice,sideLight*(.19f+.27f*a*a+.37f*seam),.85f,Motion.Facet,h*.85f,group);
            }
        }
    }
    void Cavern()
    {
        for(int j=0;j<19;j++){
            float z=5.8f+j*1.97f;
            for(int side=-1;side<=1;side+=2){
                float x=side*(j==0?4.8f:Range(3.8f,7.9f))+.40f*S(z*.30f);
                var foot=new Vector3(x,-2.45f+.2f*C(z),z);
                var roof=new Vector3(x*.86f,3.65f+.40f*S(z*.48f),z+.7f);
                var shade=(j+side)%3==0?Lilac:Teal;
                int n=j%2==0?3:2;
                for(int k=0;k<n;k++){
                    float h=(j==0 && k==0)?3.95f:Range(.53f,2.14f);
                    var baseP=foot+new Vector3(Signed()*.61f,0,Signed()*.47f);
                    Crystal(baseP,h,h*Range(.11f,.205f),Range(-.47f,.47f),false,shade,z+k);
                }
                if(j%2==0)Crystal(roof,Range(.86f,2.8f),Range(.12f,.34f),Range(-.19f,.19f),true,shade,z*.78f);
            }
            for(int i=0;i<900;i++){
                float theta=Range(-.31f,3.41f),depth=z+Range(-.85f,.85f);
                float radius=1+.06f*S(theta*8+depth*.32f)+.036f*S(theta*17+depth*.50f);
                var p=new Vector3(.65f*S(depth*.18f)+radius*C(theta)*(6+.85f*S(depth*.45f)),
                    -1.35f+radius*S(theta)*(5.4f+.45f*C(depth*.29f)),depth);
                Dot(p,Ice,Teal,.22f+.39f*Mathf.Pow(.5f+.5f*C(5*theta+j*.51f),5),.78f,Motion.Cave);
            }
        }
        Soil(12500,Ice,Teal,Motion.Cave,.38f);
    }
}
}
