// Shared by the moving silhouette and the surrounding scattering particles.
// Time in the preview idles below 6.7s. The animal arrives only on the walk.
float4 WhalePath(float age,float t)
{
    // A single pass to the right. Gradually trade approach for lateral
    // glide, with positive screen speed and growth through the whole pass.
    float u=saturate((age-9.1)/8.3);
    float span=.208+.596*u*(1.29-.29*u);
    float x=.159+u*(.532+.391*u);
    float y=.464+.123*u+.009*sin(.71*age+.09*t);
    return float4(x,y,span,-.009-.081*u+.018*sin(.63*age+.14*t));
}
float WhaleVisibility(float age)
{
    return smoothstep(9.26,10.94,age)*(1-smoothstep(15.66,17.36,age));
}
float WhaleBeat(float age,float t)
{
    // Avoid either freezing the animal or making it thrash on the slow
    // and fast paths. Only part of the stroke follows the survey's tide.
    return 1.19*age+.28*t;
}
float TailStroke(float u,float phase)
{
    // The driving wave originates behind the rib cage and reaches the
    // flukes last. The shoulder and attached pectoral fin stay independent.
    return smoothstep(.45,.96,u)*.076*sin(phase-3.65*(u-.43));
}
// The scattering pass and each specimen use the same centre, perspective
// and life envelope. Quiet only the grains passing directly behind a body.
float4 TurtlePath(float age,float t)
{
    float swim=saturate((age-17.3)/8.15);
    float opacity=smoothstep(17.33,18.92,age)*(1-smoothstep(23.7,25.12,age));
    return float4(.804-.886*swim,.458+.119*swim+.016*sin(t*.91),
        .16+.29*swim*(1.39-.39*swim),opacity);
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
    float d=keelDistance(p,float2(-.418,.142),float2(-.135,.036),float2(.038,.098));
    d=min(d,keelDistance(p,float2(-.135,.036),float2(.283,.018),float2(.098,.026)));
    d=min(d,keelDistance(p,float2(.277,.02),float2(.455,.058),float2(.026,.018)));
    d=min(d,keelDistance(p,float2(-.192,.019),float2(.063,-.194),float2(.058,.024)));
    return 1-smoothstep(-.012,.105,d);
}
