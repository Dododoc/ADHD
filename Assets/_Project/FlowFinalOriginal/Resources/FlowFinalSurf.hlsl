// Crest lines live on two moving depth bands. Every sample is individually
// projected by the travelling lens. The bands recycle outside the frustum.
float4x4 _HabitatVP;
float4 _Lens, _Formation, _Vista, _TideEye;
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
    float front=frac((id+.49*cos(phase))/lanes-z*(roof?.025:.052));
    float d=2.25+front*(roof?12.7:10.9);
    float across=x+_TideEye.x;
    float u=.78*across+phase+(roof?.36*t:.12*cos(.19*t));
    float v=1.47*across-.42*phase-.25*sin(u)+(roof?.48*t:0);
    float stroke=sin(2.3*u+.7*sin(v)+.59*t);
    float ruffle=.08*sin(2.54*v+.51*phase)+.032*sin(4.82*v-.44*t);
    float ridge=.46*sin(u)+.23*cos(v)+.16*sin(.39*across-2*phase);
    float randOffset=(a-.5)*(.012+.56*b*b*b*b);
    float depth=d+.30*cos(u)+.21*sin(.86*v)+randOffset;
    float bed=roof ? 3.91 : -3.07;
    float h=roof? .77*ridge+ruffle : .68*ridge+.25*sin(.55*across-.32*z);
    float3 p=_TideEye.xyz+float3(x,bed+h+randOffset*.76,depth);
    if(roof) p.y=3.91+h+randOffset+.14*sin(.39*x+.8*t);
    else p.y+=.33*cos(.42*x+.28*depth+phase)+.32*smoothstep(1,6,abs(x));
    float4 clip=mul(_HabitatVP,float4(p,1));
    float fringe=.5+.5*sin(2.94*u+.49*t+1.74*cos(v));
    float sheen=.5+.5*cos(1.73*v+2.1*stroke-.61*t+.34*phase);
    float shine=pow(sheen,4);
    float range=smoothstep(0,.16,front)*(1-smoothstep(.50,.95,front));
    // Softened foreground specks leave pockets of very fine, bright light.
    float jewel=pow(c,15);
    float froth=pow(abs(cos(11*across+3.9*stroke+phase+.71*t)),6);
    float gleam=pow(fringe,5)*(.36+1.17*froth)+.92*shine;
    float sun=exp(-.09*(x-.36)*(x-.36));
    float energy=.13+.34*sheen+1.25*gleam+1.65*jewel;
    energy*=range*(.30+.70*a)*(1-.53*b)*(.45+.55*fringe);
    float3 water=roof ? float3(.039,.66,.83) : float3(.038,.51,.74);
    if(_Vista.y==1) water=float3(.07,.69,.60);
    float3 hue=lerp(water,float3(.45,1,1),smoothstep(.22,.96,gleam));
    float gold=pow(saturate(.5+.5*cos(.78*u+.14*t)),4);
    hue=lerp(hue,float3(1,.84,.59),saturate(gold*gleam*(roof?.8+.7*sun:.66)));
    float flare=step(.94,c)*(.26+.74*shine);
    float radius=(.79+1.45*c+.94*shine)*(1+.49*fringe);
    radius*=.74+1.85*(1-smoothstep(3.1,7,clip.w));
    radius+=flare*(5+8*gleam);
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
