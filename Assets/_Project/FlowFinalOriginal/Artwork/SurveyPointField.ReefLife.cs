namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Each outcrop carries a branching gorgonian, a comb of flexible
    // filaments and a broken skirt of photophores. Across is measured from
    // the travelling path, so the roots meet the same bed as the caustics.
    void ReefLife(int variant,float spread)
    {
        if(variant>1) return;
        bool garden=variant==1;
        float opening=Mathf.Lerp(.74f,1.31f,spread);
        Vector3 FloorAt(float x,float z)
        {
            float y=garden ? ReefDepth(x,z,opening) : SeaBed(x,z);
            return SurveyFlightPath.At(Place.Sea,z)+new Vector3(x,y,0);
        }

        Color pink=RGB(0xff8e89), azure=RGB(0x6bbfff), cream=RGB(0xffe2ab);
        Color mineral=RGB(0x53cdea), lagoon=RGB(0x57e2d0);
        for(int bank=0;bank<11;bank++)
        for(int side=-1;side<=1;side+=2)
        {
            bool flower=(bank%2==0)==(side>0);
            float z=3.65f+7.44f*bank;
            if(bank==0) z+=side>0?1.17f:0;
            else z+=(flower?1.5f:-.4f)+Range(-1.07f,1.07f);
            float lane=bank==0?3.04f:Range(2.86f,4.32f);
            // Leave a channel between the two schools, even with a narrow reach.
            float x=side*(lane+.47f*(spread-.5f)+(garden?.52f:.21f));
            var basePoint=FloorAt(x,z);
            float room=SurveyFlightPath.At(Place.Sea,z).y-basePoint.y;
            // Keep the central swim lane clear. Nearer colonies grow lower
            // and more widely, with taller corals climbing the outer banks.
            float extent=Mathf.Min(room+.16f,flower?Range(1.17f,1.69f):Range(2.28f,2.92f));
            if(garden) extent*=.85f;
            float phase=Range(0,Tau);
            Color crown=(bank+(side>0?1:0))%3==1 ? azure:pink;
            if(garden) crown=Color.Lerp(crown,cream,.13f);
            ReefAntlers(basePoint,side,extent,phase,crown);

            float fanX=x-side*(flower?1.01f:.66f);
            float fanZ=z+(flower?-.96f:1.06f);
            float size=flower ? Range(1.06f,1.38f) : Range(.56f,.85f);
            var fan=FloorAt(fanX,fanZ);
            ReefComb(fan,size,phase+1.57f,flower?cream:lagoon,false);
            if(!flower)
                ReefComb(FloorAt(x+side*.62f,z-.67f),.49f,phase+.55f,cream,true);

            // Broken clusters of light cling to individual ripples. Keeping
            // their silhouettes low gives the brighter tips a dark surround.
            for(int blade=0;blade<10;blade++)
            {
                float u=(blade+R())*.10f;
                float px=Mathf.Lerp(x+side*.71f,fanX,u)+.31f*Bell();
                float pz=z-.93f+.41f*S(4*u+phase)+.18f*Bell();
                float r=Range(.062f,.31f);
                float turn=Range(0,Tau);
                for(int k=0;k<41;k++)
                {
                    float a=turn+(k+R())*.121f;
                    float d=r*(.95f+.095f*S(8*a)+Bell()*.09f);
                    var p=FloorAt(px+d*C(a),pz+d*S(a));
                    p.y+=d*(.37f+.23f*C(a-turn)+.08f*Bell());
                    float shine=.5f+.5f*C(a-turn);
                    VistaDot(p,Color.Lerp(mineral,Pearl,shine*.61f),
                        Range(.18f,.73f)*(.56f+.77f*shine),Range(.69f,1.24f),31,9,phase,
                        new Vector2(.044f,turn));
                }
            }
        }
    }

    // Twisted laminae. The highlight follows the outer edge through
    // each half turn. The midrib and margins share one current phase.
    void RibbonKelp(Vector3 foot,int side,float height)
    {
        float tide=Range(0,Tau);
        Color shade=RGB(0x339697), vein=RGB(0x82e2c9), tip=RGB(0xd7f6d9);
        for(int leaf=0;leaf<5;leaf++)
        {
            float a=tide+leaf*2.4f;
            float h=height*Range(.53f,1.04f), lean=.25f*C(a)+side*.065f;
            for(int i=0;i<180;i++)
            {
                float u=(i+R())/180, v=i%4==0?0:i%4==1?1:i%4==2?-1:Signed();
                float bend=.081f*S(7.3f*u+a)+.047f*C(9*u+tide);
                float roll=a+4.73f*u+.44f*S(9*u+a);
                float width=v*(.034f+.005f*S(33*u+a))*S(3.14f*u);
                Vector3 blade=new Vector3(u*(lean+bend)+width*C(roll),
                    u-.022f*u*bend+.18f*width*S(roll),
                    .18f*u*S(a)+.064f*u*S(6*u+a)+width*S(roll));
                float facing=Mathf.Clamp01(.5f+.5f*v*S(roll));
                float rim=i%4==0?.55f:.18f+.82f*facing*facing;
                float shine=.53f+.47f*S(10*u+tide);
                Color hue=Color.Lerp(shade,Color.Lerp(vein,tip,shine),rim);
                VistaDot(foot+h*blade,hue,(.26f+.53f*shine)*rim,.96f,31,9,tide,
                    new Vector2(u*u*1.36f,a));
            }
        }
    }

    // Geometric branching in a folded fan. A smaller offshoot forks
    // obliquely while the longer leader resumes growth toward the light.
    void ReefAntlers(Vector3 foot,int side,float height,float phase,Color pigment)
    {
        float yaw=Range(-.54f,.54f);
        Vector3 across=new Vector3(C(yaw),0,S(yaw));
        Vector3 normal=new Vector3(-across.z,0,across.x);
        var glow=Color.Lerp(pigment,Pearl,.61f);
        float flow=Mathf.Clamp(height*.18f,.15f,.46f);
        void Twig(Vector3 start,float angle,float turn,float length,int depth,float weight)
        {
            float bend=Range(-.21f,.21f);
            Vector3 Axis(float a,float tilt) =>
                (across*S(a)+Vector3.up*C(a)+normal*tilt).normalized;
            var axis=Axis(angle,turn);
            Vector3 end=start+axis*length;
            Vector3 bow=length*(Axis(angle+bend,turn+.13f*S(phase+depth))-axis);
            float next=flow*Mathf.Clamp01((end.y-foot.y)/height);
            int points=depth switch {0=>112,1=>78,2=>54,3=>37,4=>24,_=>15};
            float width=height*(.0084f-.00138f*depth);
            for(int i=0;i<points;i++)
            {
                float u=(i+R())/points;
                var p=Vector3.Lerp(start,end,u)+bow*(u*(1-u)*1.8f);
                float fuzz=width*(1-.45f*u);
                p+=new Vector3(Bell(),Bell(),Bell())*fuzz;
                float w=Mathf.Lerp(weight,next,u);
                float sheen=.42f+.32f*R()+.14f*C(7*u+phase)+.028f*depth;
                VistaDot(p,Color.Lerp(pigment,glow,.071f*(depth+u)),sheen,
                    Range(.81f,1.19f),31,9,phase,new Vector2(w,phase));
            }
            if(depth==5)
            {
                // Pearly pinnae follow the very last joint as it bends.
                for(int k=0;k<7;k++)
                {
                    float a=Tau*k/7;
                    Vector3 p=end+height*.0056f*(C(a)*across+S(a)*Vector3.up+.4f*Bell()*normal);
                    VistaDot(p,glow,Range(.65f,1.08f),k==0?1.54f:.88f,31,9,phase,new Vector2(next,phase));
                }
                return;
            }
            float handed=R()<.5f?-1:1;
            float facing=.73f*angle+bend;
            Twig(end,facing+handed*Range(.14f,.42f),.61f*turn+.24f*Signed(),
                length*Range(.77f,.91f),depth+1,next);
            Twig(end,facing-handed*Range(.47f,.82f),.61f*turn+.38f*Signed(),
                length*Range(.61f,.83f),depth+1,next);
        }
        Twig(foot,side*Range(-.16f,.18f),.09f*Bell(),height*.305f,0,0);
    }

    // Each crown has a deep centre and a fluted rim. Separate tip beads
    // keep their parent's phase so they never detach under the current.
    void ReefComb(Vector3 foot,float height,float phase,Color pigment,bool small)
    {
        int count=small?16:25, samples=small?17:39;
        var core=Color.Lerp(ReefGreen,pigment,.58f);
        var pearl=Color.Lerp(pigment,RGB(0xfff8dd),.66f);
        for(int k=0;k<count;k++)
        {
            float s=2*(k+R())/count-1;
            float a=s*1.27f, circle=k*2.4f+phase;
            float length=height*Range(.81f,1.06f);
            float turn=phase+.57f*s+.18f*S(circle);
            float w=small?.47f:Mathf.Min(1,height);
            Vector3 Point(float u)
            {
                float bend=a*u+.12f*S(6*u+turn);
                float x=.85f*S(bend)+.058f*C(circle);
                float y=.13f+.86f*C(.81f*a*u);
                float z=.32f*S(circle)+.21f*S(3*s+4*u+phase);
                return foot+length*u*new Vector3(x,y,z);
            }
            for(int i=0;i<samples;i++)
            {
                float u=(i+R())/samples;
                VistaDot(Point(u),Color.Lerp(core,pigment,u),Range(.44f,.81f),
                    .85f+.24f*u,31,9,phase,new Vector2(w*u*u,turn));
            }
            Vector3 top=Point(1);
            for(int i=0;i<7;i++)
            {
                Vector3 p=top+.011f*new Vector3(Bell(),Bell(),Bell());
                VistaDot(p,pearl,i==0?1.32f:.86f,i==0?1.84f:1.02f,31,9,phase,new Vector2(w,turn));
            }
        }
    }
}
}
