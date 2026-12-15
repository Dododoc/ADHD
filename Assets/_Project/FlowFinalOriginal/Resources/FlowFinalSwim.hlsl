// Shared by the moving silhouette and the surrounding scattering particles.
// Time in the preview idles below 6.7s. The animal arrives only on the walk.
float4 WhalePath(float age,float t)
{
    // A close broadside crossing. The snout enters from outside the wall;
    // the camera passes the shoulder at 12.4s and then follows the tail.
    // Camera advance changes projected length only slightly during the pass.
    float u=saturate((age-9.0)/8.4);
    float span=1.025+.147*u;
    float x=-.421+1.902*u;
    float y=.478+.042*u+.009*sin(.54*age+.11*t);
    return float4(x,y,span,-.128+.019*sin(.44*age+.07*t));
}
float WhaleVisibility(float age)
{
    return smoothstep(9.0,9.42,age)*(1-smoothstep(16.98,17.39,age));
}
float WhaleBeat(float age,float t)
{
    // Avoid either freezing the animal or making it thrash on the slow
    // and fast paths. Only part of the stroke follows the survey's tide.
    return .83*age+.21*t;
}
float TailStroke(float u,float phase)
{
    // The driving wave originates behind the rib cage and reaches the
    // flukes last. The shoulder and attached pectoral fin stay independent.
    return smoothstep(.42,.985,u)*.064*sin(phase-3.25*(u-.43));
}
// The scattering pass and each specimen use the same centre, perspective
// and life envelope. Quiet only the grains passing directly behind a body.
float4 TurtlePath(float age,float t)
{
    float swim=saturate((age-17.3)/7.9);
    float opacity=smoothstep(17.36,18.09,age)*(1-smoothstep(24.6,25.16,age));
    return float4(1.096-1.283*swim,.428+.111*swim+.008*sin(t*.91),
        .355+.119*swim,opacity);
}
float4 JellyPath(float age,float t,bool late)
{
    float a=age-(late?19.5:7.25);
    float rise=smoothstep(0,late?6:13,a);
    float2 centre=late?float2(.81-.071*rise,.51+.2*rise):float2(.54-.207*rise,.443+.226*rise);
    centre+=float2(.021*cos(.54*t),.012*sin(.66*t));
    float span=(late?.33:.508)/lerp(2.74,1,smoothstep(0,late?4:7,a));
    float opacity=smoothstep(0,1.51,a)*(1-smoothstep(10.8,12.95,a));
    return float4(centre,span,opacity);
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
