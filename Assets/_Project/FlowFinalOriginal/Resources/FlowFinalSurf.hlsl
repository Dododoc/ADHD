// Crest lines live on two moving depth bands. Every sample is individually
// projected by the travelling lens. The bands recycle outside the frustum.
float4x4 _HabitatVP;
float4 _Lens, _Formation, _Vista, _TideEye;
float3 _Reach;

// Match SurveyFlightPath.At(Sea), SeaBed and ReefDepth in metres. A
// projected ripple needs to follow the same shelf as the anchored flora.
float sandLevel(float across,float z)
{
    float d=z-_Reach.y;
    float axis=1.48*sin(.092*d);
    float y=-1.10+.99*cos(.123*d)+.35*sin(.204*d);
    float x=across-axis;
    if(_Vista.y==1)
    {
        float width=lerp(.74,1.31,_Reach.z);
        float shelf=smoothstep(1,4.4*width,abs(x));
        return y-2.85+shelf*(1+.42*sin(.76*x+.18*z)+.25*cos(.4*x-.72*z));
    }
    x/=lerp(.95,1.08,_Reach.z);
    float bank=smoothstep(1.45,6.9,abs(x));
    float fold=sin(.46*x+.24*z+1.44*sin(.16*x-.13*z));
    return y-3.02+.24*fold+.23*cos(.17*z-.5*x)+bank*(.38+.41*sin(.55*x+.3*z));
}
struct Pearl {float4 vertex:SV_POSITION; float2 disc:TEXCOORD0; half4 pigment:COLOR; float halo:TEXCOORD1;};
float salt(uint i)
{
    i^=i>>16; i*=0x7feb352du; i^=i>>15; i*=0x846ca68bu; i^=i>>16;
    return (i&16777215u)/16777216.;
}
Pearl crest(uint k:SV_VertexID,uint i:SV_InstanceID)
{
    static const float2 corner[3]={float2(-1,-1),float2(3,-1),float2(-1,3)};
    const uint lanes=24, n=2048;
    bool roof=i<lanes*n;
    uint id=(i/n)%lanes;
    float a=salt(i+93), b=salt(i+191), c=salt(i+852);
    float phase=salt(id+241)*6.283185;
    float t=_Lens.z;
    float x=(((i%n)+a)/n-.5)*26;
    float z=_TideEye.z;
    float reach=roof ? 13.8 : 11.32;
    float front=frac((id+.42*cos(phase))/lanes-z/reach);
    float d=2.25+front*reach;
    float across=x+_TideEye.x;
    float u=.78*across+phase+(roof?.36*t:.12*cos(.19*t));
    float v=1.47*across-.42*phase-.25*sin(u)+(roof?.48*t:0);
    float stroke=sin(2.3*u+.7*sin(v)+.59*t);
    // Split the crest into two fine rims where a wave folds. At grazing
    // incidence they converge into a fine broken line of silvery light.
    float forkMask=smoothstep(.19,.92,sin(.93*u+.49*cos(v)));
    float twin=step(.61,b)*forkMask*(.14+.06*sin(2.3*v));
    float randOffset=(a-.5)*(.017+.32*b*b*b*b);
    float depth=d+.42*cos(u)+.26*sin(.86*v)+randOffset+twin;
    float3 p=float3(across,0,z+depth);
    if(roof)
    {
        // The crest and the less dense PelagicMotion samples belong to
        // one moving surface. A few fine drops catch the high points.
        float m=.74*p.x+.58*p.z-.92*t;
        float secondWave=1.31*p.z-.47*p.x-.79*t+.32*sin(.42*p.x+.78*p.z);
        float wave=2.12*p.x+1.38*p.z-1.64*t+.78*sin(secondWave);
        p.y=3.91+.228*sin(m)+.135*sin(secondWave)+.044*sin(wave)+randOffset+.23*twin;
        p.xz+=float2(.112*cos(m)-.066*cos(secondWave),.12*cos(m)+.064*cos(secondWave));
    }
    else p.y=sandLevel(p.x,p.z)+.022+randOffset*.49;
    float4 clip=mul(_HabitatVP,float4(p,1));
    float fringe=.5+.5*sin(2.94*u+.49*t+1.74*cos(v));
    float sheen=.5+.5*cos(1.73*v+2.1*stroke-.61*t+.34*phase);
    float shine=pow(sheen,4);
    float range=smoothstep(0,.16,front)*(1-smoothstep(.55,.95,front));
    // Caustic patches alternate with unlit sand. Keep dark lanes in
    // front of the coral stands to set off the antlers and their tips.
    float pool=.5+.5*cos(.58*p.x+.36*p.z+.42*sin(.84*p.z-.36*t));
    // Softened foreground specks leave pockets of very fine, bright light.
    float jewel=pow(c,15);
    float froth=pow(abs(cos(11*across+3.9*stroke+phase+.71*t)),6);
    float gleam=pow(fringe,5)*(.36+1.17*froth)+.92*shine;
    float sun=exp(-.09*(x-.36)*(x-.36));
    float energy=.15+.38*sheen+1.29*gleam+1.18*jewel;
    energy*=roof ? 1+.36*forkMask+.21*sun : .42+.68*pool;
    energy*=range*(.30+.70*a)*(1-.53*b)*(.45+.55*fringe);
    float3 water=roof ? float3(.039,.66,.83) : float3(.038,.51,.74);
    if(_Vista.y==1) water=float3(.07,.69,.60);
    float3 hue=lerp(water,float3(.64,.97,1),smoothstep(.17,.96,gleam));
    float gold=pow(saturate(.5+.5*cos(.78*u+.14*t)),4);
    hue=lerp(hue,float3(1,.84,.59),saturate(gold*gleam*(roof?.8+.7*sun:.66)));
    float flare=step(.965,c)*(.19+.64*shine);
    float radius=(.79+1.45*c+.94*shine)*(1+.49*fringe);
    radius*=.74+1.85*(1-smoothstep(3.1,7,clip.w));
    radius+=flare*(4+5*gleam);
    float pixelRadius=(_Lens.y/1760)*radius;
    float coverage=min(1,pixelRadius/1.27);
    energy*=coverage*coverage;
    float2 offset=corner[k]*max(1.27,pixelRadius);
    clip.xy+=2*offset*clip.w/(_Lens.y*float2(_Lens.x,1));
    float opacity=_Formation.w*smoothstep(.16,.98,_Formation.x)*(1-smoothstep(.11,6,_Lens.w));
    #ifndef UNITY_COLORSPACE_GAMMA
        hue=GammaToLinearSpace(hue);
    #endif
    Pearl o;
    o.vertex=clip;
    o.disc=corner[k];
    o.halo=flare;
    o.pigment=half4(hue,energy*opacity*(roof?.88:.67));
    return o;
}
half4 refractPoint(Pearl i):SV_Target
{
    float r=dot(i.disc,i.disc);
    float core=exp2(-r*(3.9+39*i.halo));
    return half4(i.pigment.rgb,i.pigment.a*(core+.134*i.halo*exp2(-5.4*r)));
}
