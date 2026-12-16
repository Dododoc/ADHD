// Superpose travelling waves on one ceiling. The two light fields share
// phases, with a refracted, displaced caustic on the sand below.
void PelagicMotion(Grain g,float t,float eye,inout float3 p,inout float light)
{
    float mode=g.behaviour.y,phase=g.behaviour.w;
    if(mode==9)
    {
        float tip=g.ellipse.z;
        float bend=sin(.86*t+.67*p.z+.33*phase);
        float twist=cos(1.15*t+.4*phase+1.7*tip+.27*g.ellipse.w);
        p.x+=tip*(.27*bend+.046*twist);
        p.y-=tip*.034*bend*bend;
        p.z+=.11*tip*twist;
        float ribbon=sin(.53*p.z+.38*p.x+.61*t+.4*phase);
        light*=.86+.26*eye+.22*ribbon+.61*tip*pow(saturate(.5+.5*cos(.84*t+phase+tip*4)),4);
    }
    else if(mode<=6)
    {
        float a=.74*p.x+.58*p.z-.92*t;
        float b=1.31*p.z-.47*p.x-.79*t+.32*sin(.42*p.x+.78*p.z);
        float c=2.12*p.x+1.38*p.z-1.64*t+.78*sin(b);
        float glint=.5+.5*cos(c+.97*sin(2*b+sin(a)));
        if(mode==5)
        {
            p+=float3(.112*cos(a)-.066*cos(b),.228*sin(a)+.135*sin(b)+.044*sin(c),.12*cos(a)+.064*cos(b));
            float facet=.5+.5*cos(b-.96*cos(a)+.73*cos(c));
            float edge=1-smoothstep(.01,.22,abs(sin(.73*c+.39*sin(b)+.23*a)));
            light*=(.43+1.58*facet*facet+.82*pow(glint,6)+1.23*edge+.47*eye);
        }
        else
        {
            float ridge=abs(sin(1.21*a+sin(b)+.35*cos(c)));
            float lens=abs(cos(b+.46*sin(c)+.74*cos(a)));
            float filigree=1-smoothstep(0,.22,min(ridge,lens));
            float pool=.5+.5*cos(.58*p.x+.36*p.z+.42*sin(.84*p.z-.36*t));
            light*=(.45+.46*glint+1.12*filigree+.34*eye)*(.64+.55*pool);
        }
    }
    else if(mode==7)
    {
        p+=float3(.41*sin(.56*t+.33*p.y+phase),.26*cos(.79*t+.81*p.x+phase),.22*sin(.84*t+phase));
        light*=.70+.34*sin(phase+.83*t)+.68*eye;
    }
    else
    {
        float s=sign(phase);
        float turn=abs(phase)-4+.76*t;
        float2 local=g.ellipse.zw;
        float bank=.71*sin(turn+.47);
        float flick=sin(10*t+turn*3.4-local.x*19);
        float side=cos(turn);
        p+=float3(s*(1.62*sin(turn)+side*local.x),.62*cos(turn)+local.y+bank*local.x,
            .93*side+.52*flick*min(0,local.x)-sin(turn)*local.x);
        light*=.42+1.31*pow(abs(side),6)+.73*eye;
    }
    float z=mul(_HabitatVP,float4(p,1)).w;
    light*=smoothstep(1.08,3.11,z)*(1-smoothstep(mode==5?8:11,mode==5?21:26,z));
}
