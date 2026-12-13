// Transient white grains on the upper wall. Coordinates use the 2080 x 900
// type grid, relative to its centre, with positive Y down. No interaction targets.
namespace FlowFinalOriginal
{
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal sealed class PassingThoughts : System.IDisposable
{
    readonly Vector4[] cloud = new Vector4[8192];
    int count;
    float t, opacity, dust;
    Material material;
    ComputeBuffer points;
    RenderTexture ink;
    CommandBuffer command;
    MaterialPropertyBlock sheet;
    Texture2D mart, campsite, stride;
    static readonly int Plate = Shader.PropertyToID("_Plate");
    static readonly int Place = Shader.PropertyToID("_Place");
    static readonly int Print = Shader.PropertyToID("_Print");
    static readonly int Motion = Shader.PropertyToID("_Motion");
    static readonly int Footprint = Shader.PropertyToID("_Footprint");
    float sampleScale = 1;
    enum Form { Tin, Run, Glass, Heat, Wool, Basket, Mosquito, Tissue, Fire, Quilt, Bolt, Soap }

    internal static float MarketAge(float clock) => Repeat(clock-3.8f,12.3f);
    internal void Market(float clock)
    {
        if (clock>=3.8f) Paint(false,FloorToInt((clock-3.8f)/12.3f)%6,MarketAge(clock));
    }

    internal void Paint(bool camp,int row,float age)
    {
        float duration=camp?2.2f:3.55f;
        if(age<=0 || age>=duration)return;
        if(command==null)
        {
            var shader=Resources.Load<Shader>("FlowFinalPassingThoughts");
            if(!shader || !shader.isSupported)return;
            sheet=new MaterialPropertyBlock();
            mart=Resources.Load<Texture2D>("ThoughtDetailsMarket");
            campsite=Resources.Load<Texture2D>("ThoughtDetailsCamp");
            stride=Resources.Load<Texture2D>("ThoughtDetailsStride");
            material=new Material(shader){hideFlags=HideFlags.DontSave};
            points=new ComputeBuffer(cloud.Length,16);
            material.SetBuffer("_Sparks",points);
            ink=new RenderTexture(2496,1080,0,RenderTextureFormat.ARGB32)
                {name="돌발 생각",wrapMode=TextureWrapMode.Clamp};
            ink.Create();
            command=new CommandBuffer{name="돌발 생각 입자"};
        }
        count=0; t=age;
        opacity=S(t/(camp?.40f:.45f))*S((duration-t)/(camp?.55f:.86f));
        dust=1-opacity;
        int cue=row+(camp?6:0);
        // Place the actions in the open space between thoughts. Positions, throws
        // and wakes shrink together; grain diameter stays readable on the wall.
        (float x,float y,float scale) = cue switch {
            0 => (.46f,.478f,.32f),
            1 => (.505f,.517f,.32f),
            2 => (.458f,.503f,.36f),
            3 => (.545f,.542f,.34f),
            4 => (.487f,.501f,.34f),
            5 => (.444f,.468f,.31f),
            6 => (.45f,.604f,.36f),
            7 => (.448f,.612f,.36f),
            8 => (.451f,.59f,.37f),
            _ => (.446f,.617f,.37f)
        };
        Vector2 origin=Vector2.Scale(new Vector2(x-.5f,y-.5f),ThoughtFringe.CanvasSize);
        sampleScale=Sqrt(scale);
        material.SetVector(Footprint,new Vector4(origin.x,origin.y,scale,sampleScale));
        command.Clear();
        command.SetRenderTarget(ink);
        command.ClearRenderTarget(false,true,Color.clear);
        switch(cue)
        {
            case 0: Collapse(); break;
            case 1: Crossing(); break;
            case 2: Bulb(); break;
            case 3: Boiler(); break;
            case 4: Thread(); break;
            case 5: Search(); break;
            case 6: Swarm(); break;
            case 7: Paper(); break;
            case 8: Embers(); break;
            case 9: Latch(); break;
        }
        if(count>0)
        {
            points.SetData(cloud,0,0,count);
            command.DrawProcedural(Matrix4x4.identity,material,0,MeshTopology.Triangles,6,count);
        }
        Graphics.ExecuteCommandBuffer(command);
        Color saved=GUI.color;
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(Vector2.zero,ThoughtFringe.CanvasSize),ink);
        GUI.color=saved;
    }

    // A draw call lays down individual grains in 3D. Tile coordinates never
    // change with the destination, so grains follow their object frame to frame.
    void Body(Form form,Vector2 at,float size,float angle=0,float light=1,float action=0,float fray=0,float flip=1)
    {
        if(light<=.01f)return;
        // Keep open space between grains at the 2496 px projection width.
        // Thin glass, handles and legs need more samples than broad cloth.
        int id=(int)form;
        float density=form switch {
            Form.Mosquito => .395f,
            Form.Basket or Form.Glass or Form.Bolt => .38f,
            Form.Tin => .41f,
            Form.Tissue or Form.Wool => .306f,
            Form.Run => .326f,
            _ => .347f
        };
        int grid=Clamp(RoundToInt(size*density*sampleScale),40,240);
        sheet.SetTexture(Plate,form==Form.Run?stride:id<6?mart:campsite);
        sheet.SetVector(Place,new Vector4(at.x,at.y,size,angle));
        sheet.SetVector(Print,new Vector4(id,grid,light*opacity,flip));
        sheet.SetVector(Motion,new Vector4(t,action,fray,dust));
        command.DrawProcedural(Matrix4x4.identity,material,1,MeshTopology.Triangles,6,grid*grid,sheet);
    }
    public void Dispose()
    {
        command?.Release(); command=null;
        points?.Release(); points=null;
        if(ink){ink.Release();Object.Destroy(ink);}
        if(material)Object.Destroy(material);
        sheet=null; mart=null; campsite=null;stride=null;
    }
    static float H(int i)
    {
        uint n=unchecked((uint)i*0x9e3779b9u+0x193a4427u);
        n=unchecked((n^(n>>16))*0x7feb352du);
        return ((n^(n>>15))&65535u)/65535f;
    }
    static float S(float x)=>SmoothStep(0,1,x);
    static Vector2 Arc(float a)=>new(Cos(a),Sin(a));
    void Dot(Vector2 p,float r,float a)
    {
        if(count==cloud.Length)return;
        float h=H(count), g=H(count+7253);
        p+=new Vector2(h-.5f,g-.5f)*(3.4f+dust*(28+92*h));
        cloud[count++]=new Vector4(p.x,p.y,r*(.84f+.96f*g),opacity*a*(.74f+.26f*h));
    }
    void Spray(Vector2 origin,float age,float speed,int seed,int n,float gravity=350)
    {
        if(age<=0||age>=1.2f)return;
        for(int j=0;j<n;j++){
            float a=age-.10f*H(j+seed),r=H(247+j+seed);
            Vector2 d=Arc(PI*(1+H(171+j+seed)))*speed*(.09f+r*r);
            Dot(origin+d*a+Vector2.up*(a*a*gravity),1.1f+r,S(a/.05f)*S(1.4f-age*1.4f));
        }
    }
    void Collapse()
    {
        // The stack tips in sequence. Follow through each strike with a shorter rebound.
        for(int i=0;i<6;i++){
            int level=i<3?0:i<5?1:2;
            float x=-573+(i<3?i-1:i<5?i-3.5f:0)*150;
            float a=t-.31f-i*.094f;
            float sign=(i==0||i==3)?-1:1;
            float fall=.55f+.155f*level, u=Clamp01(a/fall), post=Max(0,a-fall);
            float move=i switch {0=>-101,1=>-37,2=>45,3=>-25,4=>137,_=>523};
            float ground=240+16*Sin(i*3.7f);
            float y=Lerp(109-level*192,ground,u*u)-42*Sin(u*PI)-Abs(Sin(10*post))*104*Exp(-3.8f*post);
            float turn=sign*(.85f+.82f*H(23+i))*(S(u)+.22f*Sin(10*post)*Exp(-3*post));
            float land=x+move;
            float dissolve=S((post-(level==0?.16f:.55f))/(level==0?.43f:.77f));
            Body(Form.Tin,new Vector2(land+move*(u-1)+sign*36*(1-Exp(-3*post)),y),
                 247,turn,1-.88f*dissolve,0,dissolve*.83f);
            Spray(new(land,327),post,358,43*i,370);
        }
    }
    void Crossing()
    {
        // Successive particle impressions linger behind the instant of surprise.
        for(int j=0;j<6;j++){
            float age=t-.12f-.292f*j;
            float run=j/5f;
            float x=Lerp(-791,561,run)+91*Clamp01(age*1.3f);
            float y=55+88*run*run+(j==3||j==5?-12:0);
            float fray=S((age-(j==5?.52f:.21f))/(j==5?1.14f:.93f));
            float light=S(age/.16f)*(1-Sqrt(fray)*.97f);
            Body(Form.Run,new(x,y),371+224*run,0,light,j,fray);
        }
        Spray(new(256,270),t-1.41f,367,26,610);
    }
    void Bulb()
    {
        float turn=.23f*Sin(4*t-.68f)*Exp(-.66f*t);
        Vector2 axis=Arc(PI*.5f+turn), top=new(-535,-454);
        Vector2 at=top+axis*422;
        float glow=1-S((t-1.15f)/.13f)+.83f*S((t-1.65f)/.14f)-.83f*S((t-2.49f)/.16f);
        for(int i=0;i<42;i++)Dot(top+axis*(i*2.8f),1.94f,.63f);
        Body(Form.Glass,at,620,turn,.88f,glow);
        for(int i=0;i<1900;i++){
            float h=H(i);
            Dot(at+axis*104+Arc(6.28f*H(i+41)+t*.14f)*(166+160*h),1.3f,(1-h)*glow*.39f);
        }
    }
    void Boiler()
    {
        Body(Form.Heat,new(664,8),632,.022f*Sin(t*2),1,t);
        for(int i=0;i<8;i++)for(int j=0;j<154;j++){
            float u=Repeat(j/154f+t*.41f,1);
            float x=754-424*S(1.61f*u)+(i-4)*18+Sin(8*u-4*t+i*.45f)*(17+53*u);
            float y=309-630*u+21*Sin(u*12+i);
            Dot(new(x,y),1.60f,Sin(PI*u)*(.29f+H(14*j+i)*.49f));
        }
    }
    void Thread()
    {
        float pull=S((t-.32f)/2.15f);
        Vector2 at=new(-597-38*pull,6+6*Sin(4*t));
        Body(Form.Wool,at,628,0,.96f,pull);
        Vector2 start=at+new Vector2(229,233);
        for(int j=0;j<1270;j++){
            float u=j/1270f,k=u*(.23f+.77f*pull);
            float theta=17*k+.88f*Sin(3*t+k);
            float x=k*1210+Sin(theta)*111*Sin(PI*u);
            float y=Sin(k*9+3*t)*42*u+(Cos(theta)-1)*63*Sin(PI*u)+45*u;
            float fibre=Sin(176*u)*1.2f+(H(j)-.5f)*(4+53*Pow(H(j+3),7));
            Dot(start+new Vector2(x,y+fibre),1.88f,(1-.48f*u)*(.64f+.35f*Sin(71*u)));
        }
    }
    void Search()
    {
        Vector2 at=new(-624+34*Sin(t*2),138);
        Body(Form.Basket,at,503,.078f*Sin(2*t));
        for(int j=0;j<3;j++){
            float u=Clamp01((t-.46f*j)/1.56f);
            Vector2 p=Vector2.Lerp(new(-840+j*199,-339),at,u*u);
            p.x+=Sin(u*PI)*(j==0?86:-53);
            Body(j==1?Form.Tin:Form.Soap,p,166,Sin(4*u+j*3)*.49f,
                S(u*4)*S((1-u)*4),0,S((u-.56f)/.45f));
        }
    }
    void Swarm()
    {
        for(int i=0;i<4;i++){
            Vector2 Path(float a){
                if(i==0)return new(-543+103*Cos(3.7f*a)-90*Max(0,a-1.15f),-4+61*Sin(5*a)-121*S((a-1.5f)*2));
                return new(277+388*Cos(i*4+3*a), (i==2?1:-1)*(262+49*Sin(a*5+i*2)));
            }
            for(int j=0;j<620;j++){
                float u=j/620f;
                Dot(Path(t-u*.87f)+Arc(j*1.8f)*(6+26*u)*H(j),1.5f,.44f*(1-u));
            }
            Body(Form.Mosquito,Path(t),i==0?535:121+i*20,.25f*Sin(t*5+i),i==0?1:.79f,t+i,0,i%2==0?-1:1);
        }
    }
    static Vector2 Wind(float a)=>new(720-181*S(a/.82f)+146*S((a-1.26f)*1.52f),
            128-251*S((a-.08f)/2.1f)+36*Sin(6*a));
    void Paper()
    {
        for(int i=0;i<5;i++)for(int j=0;j<423;j++){
            float u=j/423f;
            Vector2 p=Wind(t-.79f*u);
            p.x-=u*1620;
            p.y=Lerp(p.y,241+78*Sin(7*u+3*t),S(3.2f*u))+(i-2)*(11+19*Sin(6*u+t))+(H(j+i)-.5f)*32;
            Dot(p,1.35f,(1-u)*(.25f+.53f*H(i+j)));
        }
        Body(Form.Tissue,Wind(t),489,.44f*Sin(t*4.4f)+1.73f*(t-1),1,t);
    }
    void Embers()
    {
        Vector2 sleeve=new(649,48);
        Vector2 target=sleeve+new Vector2(20,-31);
        Body(Form.Fire,new(-644,91),523,0,1,t);
        Body(Form.Quilt,sleeve,558,0,.9f,S((t-.89f)/.2f));
        for(int i=0;i<225;i++){
            float side=H(i+91)*2-1;
            for(int j=0;j<11;j++){
                float u=(t-.10f-.61f*H(i+11)-j*.0058f)/.91f;
                Vector2 start=new(-640+87*side,74);
                Vector2 p=Vector2.Lerp(start,target,Clamp01(u));
                p.y+=Sin(PI*u)*(153+82*side)+27*Sin(11*u+side*7)*Sin(PI*u);
                if(i%4==0)p=new(-647+side*176*u,146-u*624+100*u*u);
                else if(i%3!=0)p+=new Vector2(-329*H(i)*u*u,81*side*u*u);
                Dot(p,2.7f-j*.14f,(1-j/11f)*S(u*6)*S((1-u)*8));
            }
        }
        Spray(target,t-.99f,265,22,790,125);
        for(int i=0;i<810;i++){
            float life=(t-.96f-.41f*H(i))/.75f;
            float flicker=S(life*7)*S((1-life)*2);
            float x=21*Sin(9*life+t*5)+(H(i+67)-.5f)*(24+76*life);
            Dot(target+new Vector2(x,-154*life),1.31f,.54f*flicker);
        }
    }
    void Latch()
    {
        float hit=Max(0,t-1.04f);
        float turn=S((t-.54f)/.50f)+.055f*Exp(-8*hit)*Sin(37*hit);
        Body(Form.Bolt,new(552+Exp(-13*hit)*Sin(42*hit)*9,0),588,0,1,turn);
        Spray(new(793,0),hit,182,2241,398,255);
    }
}
}

