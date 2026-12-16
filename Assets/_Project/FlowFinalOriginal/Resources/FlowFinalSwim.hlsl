// Shared by the moving silhouette and the surrounding scattering particles.
// A broadside pass begins and ends beyond the wall. The survey clock
// carries each animal across the view. The current drives its stroke.
float WhaleBeat(float age,float t)
{
    return .76*age+.48*t;
}
float4 WhalePath(float age,float t)
{
    float u=(age-8.42)/9.64;
    float turn=3.14159*u;
    float span=1.087+.057*sin(turn)+.052*u;
    float x=-.486+2.006*u+.011*sin(2*turn);
    float y=.436+.111*u+.036*sin(turn)+.005*sin(WhaleBeat(age,t)-.84);
    return float4(x,y,span,-.077+.049*cos(turn)+.009*sin(WhaleBeat(age,t)-.32));
}
float WhaleVisibility(float age)
{
    return smoothstep(8.42,8.91,age)*(1-smoothstep(17.69,18.06,age));
}
float TailStroke(float u,float phase)
{
    float along=saturate((u-.43)/.55);
    return smoothstep(0,1,along)*.074*sin(phase-1.84*along);
}
// The scattering pass and each specimen use the same centre and envelope.
float4 TurtlePath(float age,float t)
{
    float u=(age-17.86)/7.94;
    float opacity=smoothstep(17.86,18.4,age)*(1-smoothstep(25.31,25.8,age));
    float y=.394+.17*u+.034*sin(3.14159*u)+.005*sin(t*.91);
    return float4(1.162-1.37*u,y,.394+.073*u,opacity);
}
float JellyBeat(float age,float t,bool late)
{
    return 1.14*age+.82*t+(late?1.94:0);
}
float4 JellyPath(float age,float t,bool late)
{
    // Enter from beneath the reef. Approach gradually over the whole
    // traverse, never scale from a seed or stop at a point in open water.
    float u=(age-(late?18.36:5.64))/(late?10.88:15.02);
    float jet=sin(JellyBeat(age,t,late)-.74);
    float sway=cos(.43*t+.83*u);
    float x=(late?.91-.23*u:.733-.494*u)+.022*sway;
    float y=-.211+1.538*u+.062*sin(6.283185*u)+.012*jet;
    float span=(late?.267:.342)+(late?.076:.126)*smoothstep(.02,.94,u);
    float opacity=smoothstep(0,.07,u)*(1-smoothstep(.94,1,u));
    return float4(x,y,span,opacity);
}
float keelDistance(float2 p,float2 a,float2 b,float2 w)
{
    float2 edge=b-a;
    float u=saturate(dot(p-a,edge)/dot(edge,edge));
    return length(p-a-edge*u)-lerp(w.x,w.y,u);
}
float WhaleShadow(float2 v,float aspect,float4 path,float t)
{
    float2 p=(v-path.xy)*float2(aspect,1)/path.z;
    float s,c;
    sincos(path.w,s,c);
    p=float2(-p.x*c-p.y*s,-p.x*s+p.y*c);
    p.y-=TailStroke(p.x+.5,t);
    float d=keelDistance(p,float2(-.432,.139),float2(-.174,.046),float2(.031,.093));
    d=min(d,keelDistance(p,float2(-.174,.046),float2(.283,.018),float2(.096,.023)));
    d=min(d,keelDistance(p,float2(.277,.02),float2(.455,.046),float2(.026,.015)));
    d=min(d,keelDistance(p,float2(-.173,-.019),float2(.057,-.182),float2(.041,.022)));
    return 1-smoothstep(-.015,.058,d);
}
