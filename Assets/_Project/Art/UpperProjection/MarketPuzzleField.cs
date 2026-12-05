using UnityEngine;

// The rendered relief and the gaze ray share this lens and the same cell bases.
// Positions use top-left viewport coordinates. Positive depth is toward the viewer.
internal sealed class MarketPuzzleField
{
    internal const int Columns=10, Rows=6, Count=Columns*Rows, Routes=5;
    const float Lens=.47f;
    readonly Vector4[] centers=new Vector4[Count], across=new Vector4[Count], down=new Vector4[Count];
    readonly Vector4[] paths=new Vector4[Routes], clocks=new Vector4[Routes];
    readonly Vector4[] impulses=new Vector4[5];
    int waveIndex, routeIndex=-1, bridge;
    float lastTick=-1, lastWave=-10, lastMark=-10, gazeStrength;
    Vector2 eye=new(.5f,.5f), mark, lastPage, rift=new(.53f,.48f), riftGoal=new(.53f,.48f);
    bool marked, hadEye, hasRead;
    Vector2 previousRead;
    internal Vector2 Hit {get;private set;}
    internal bool HasHit {get;private set;}
    internal Vector2 Rift => riftGoal;
    internal int Bridge => bridge;

    internal MarketPuzzleField()
    {
        for(int i=0;i<impulses.Length;i++) impulses[i].z=-30;
        for(int i=0;i<Routes;i++) clocks[i].x=-30;
        Link(new Vector2(.22f,.22f),new Vector2(.67f,.57f),.80f,.67f);
        Link(new Vector2(.68f,.78f),new Vector2(.18f,.55f),1.05f,.57f);
        Pose(0,-1);
    }

    internal static int Cell(Vector2 uv) => Mathf.Clamp((int)(uv.x*Columns),0,Columns-1)
        +Columns*Mathf.Clamp((int)(uv.y*Rows),0,Rows-1);
    internal static Vector2 Center(int i) => new((i%Columns+.5f)/Columns,(i/Columns+.5f)/Rows);
    static Vector2 ScreenPoint(Vector3 p) => Vector2.one*.5f+((Vector2)p-Vector2.one*.5f)/(1-Lens*p.z);
    internal Vector2 Project(Vector2 uv)
    {
        int i=Cell(uv);
        Vector2 d=uv-Center(i);
        return ScreenPoint((Vector3)centers[i]+(Vector3)across[i]*(d.x*Columns)+(Vector3)down[i]*(d.y*Rows));
    }

    internal void Step(float time,float exit,Vector2 pointer,bool valid)
    {
        float dt=lastTick<0 ? 1f/60 : Mathf.Clamp(time-lastTick,0,.18f);
        lastTick=time;
        float inertia=1-Mathf.Exp(-dt*5);
        if(valid) eye=Vector2.Lerp(eye,pointer,inertia);
        gazeStrength=Mathf.Lerp(gazeStrength,valid?1:0,inertia);
        rift=Vector2.Lerp(rift,riftGoal,1-Mathf.Exp(-dt*3));
        Pose(time,exit);
        HasHit=valid && Unproject(pointer,out lastPage);
        if(HasHit)
        {
            Hit=lastPage;
            if(!marked) { mark=Hit; marked=true; lastMark=time; }
            if(time-lastMark>.21f && Vector2.Distance(mark,Hit)>.115f)
            {
                Link(mark,Hit,time, .85f);
                mark=Hit;
                lastMark=time;
            }
            if(!hadEye || time-lastWave>.85f)
                Pulse(Hit,time,.75f);
        }
        hadEye=HasHit;
    }

    internal void Associate(Vector2 from,Vector2 to,float time)
    {
        bridge=Link(from,to,time,1.12f);
        Pulse(from,time,1.25f);
    }
    internal void Commit(Vector2 from,Vector2 to,float time)
    {
        bridge=Link(hasRead ? previousRead : from,hasRead ? from : to,time,1.22f);
        previousRead=from; hasRead=true;
        Pulse(from,time,1.24f);
        riftGoal=from;
    }
    int Link(Vector2 from,Vector2 to,float time,float weight)
    {
        routeIndex=(routeIndex+1)%Routes;
        paths[routeIndex]=new Vector4(from.x,from.y,to.x,to.y);
        clocks[routeIndex]=new Vector4(time,weight,0,0);
        return routeIndex;
    }
    void Pulse(Vector2 at,float time,float strength)
    {
        waveIndex=(waveIndex+1)%impulses.Length;
        impulses[waveIndex]=new Vector4(at.x,at.y,time,strength);
        lastWave=time;
    }

    Vector3 Surface(Vector2 p,float t)
    {
        float crest=Mathf.Sin(5.7f*p.x-2.7f*p.y-.53f*t);
        float counter=Mathf.Sin(8.2f*p.x+4.2f*p.y+.37f*t);
        float relief=.172f*crest+.071f*counter+.13f*(p.y-.5f);
        for(int j=0;j<impulses.Length;j++)
        {
            Vector4 pulse=impulses[j];
            float age=t-pulse.z;
            if(age<0 || age>2.5f) continue;
            Vector2 d=p-new Vector2(pulse.x,pulse.y);
            float radius=Mathf.Sqrt(1.8f*d.x*d.x+d.y*d.y);
            float front=(radius-.40f*age)*8;
            relief+=pulse.w*.145f*Mathf.Exp(-front*front-1.25f*age)*Mathf.Clamp01(age*8);
        }
        Vector2 camera=(eye-new Vector2(.5f,.5f))*gazeStrength;
        return new Vector3(.5f+(p.x-.5f)*.875f+.022f*Mathf.Sin(5*p.y+t*.29f)-camera.x*relief*.075f,
            .51f+(p.y-.5f)*.735f-.069f*(p.x-.5f)+.20f*relief+.028f*counter-camera.y*relief*.082f,
            relief);
    }

    void Pose(float time,float exit)
    {
        for(int i=0;i<Count;i++)
        {
            Vector2 uv=Center(i);
            float seed=Mathf.Repeat(i*.618034f+.21f,1);
            float dist=Vector2.Distance(uv,rift);
            float born=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f+.72f*uv.x+.28f*seed,1.35f+.72f*uv.x+.28f*seed,time));
            float tear=exit<0 ? 0 : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.86f*dist+.16f*seed,1.42f+.86f*dist,exit));
            Vector3 c=Surface(uv,time);
            Vector3 u=Surface(uv+new Vector2(.05f,0),time)-Surface(uv-new Vector2(.05f,0),time);
            Vector3 v=Surface(uv+new Vector2(0,.5f/Rows),time)-Surface(uv-new Vector2(0,.5f/Rows),time);
            float cleft=Mathf.Exp(-dist*dist*24);
            float flutter=Mathf.Sin(i*.85f+time*.77f);
            c.z+=cleft*(.087f+.08f*flutter)-.04f*seed;
            c.y+=(i/Columns<3 ? -.016f : .016f)*(1+cleft);
            c.y-=(1-born)*.13f+tear*(.11f+.22f*seed);
            c.x+=tear*(uv.x-rift.x)*.37f;
            c.z+=(1-born)*(.25f+seed*.1f)+tear*(.38f+.24f*seed);
            float hinge=(1-born)*65+tear*(58+seed*64);
            var rotation=Quaternion.Euler((seed-.5f)*6+cleft*(12+flutter*13)+hinge,
                (seed-.5f)*(5+28*cleft)+hinge*(seed-.4f),cleft*4*flutter+tear*(seed-.5f)*39);
            u=rotation*u; v=rotation*v;
            float gap=.982f-.15f*cleft-.25f*tear;
            centers[i]=new Vector4(c.x,c.y,c.z,seed);
            across[i]=new Vector4(u.x*gap,u.y*gap,u.z*gap,born);
            down[i]=new Vector4(v.x*gap,v.y*gap,v.z*gap,tear);
        }
    }

    bool Unproject(Vector2 screen,out Vector2 uv)
    {
        uv=default;
        if(screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1) return false;
        Vector3 ray=new(-Lens*(screen.x-.5f),-Lens*(screen.y-.5f),1);
        float best=float.NegativeInfinity;
        for(int i=0;i<Count;i++)
        {
            Vector3 u=across[i],v=down[i],c=centers[i],n=Vector3.Cross(u,v);
            float denominator=Vector3.Dot(n,ray);
            if(Mathf.Abs(denominator)<.00001f) continue;
            float z=Vector3.Dot(n,c-(Vector3)screen)/denominator;
            if(z<=best) continue;
            Vector3 local=(Vector3)screen+ray*z-c;
            float x=Vector3.Dot(Vector3.Cross(local,v),n)/n.sqrMagnitude;
            float y=Vector3.Dot(Vector3.Cross(u,local),n)/n.sqrMagnitude;
            if(Mathf.Abs(x)>.57f || Mathf.Abs(y)>.57f) continue;
            best=z; uv=Center(i)+new Vector2(x/Columns,y/Rows);
        }
        return best>float.NegativeInfinity;
    }

    internal void Bind(Material m)
    {
        m.SetVectorArray("_Centers",centers); m.SetVectorArray("_Across",across); m.SetVectorArray("_Down",down);
        m.SetVectorArray("_Paths",paths); m.SetVectorArray("_Clocks",clocks);
        m.SetVector("_Eye",new Vector4(eye.x,eye.y,gazeStrength,bridge));
        m.SetVector("_Gap",rift);
    }
}
