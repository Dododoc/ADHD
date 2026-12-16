// Shallows. The sailing rig, pressed canvas and rails are sampled in hull
// lengths. Foam is advected in the water frame, independent of the boat's roll.
float4 _Walk, _Look, _Plate, _HabitatAnswer;
float _ShoreLift, _ShoreWidth, _Gather;
struct SailDot { float4 pos:SV_POSITION; half4 ink:COLOR0; float2 disc:TEXCOORD0; };

float sailNoise(uint i)
{
    i^=i>>16; i*=0x7feb352du; i^=i>>15; i*=0x846ca68bu; i^=i>>16;
    return (i&16777215u)/16777216.;
}

float2 sailTurn(float2 v,float angle)
{
    float s,c;
    sincos(angle,s,c);
    return float2(c*v.x-s*v.y,s*v.x+c*v.y);
}

// Share the phase, water height and pitching camera of ThoughtShoreline.
float sailWater(float2 xz,float t)
{
    float x=xz.x/_ShoreWidth,z=xz.y;
    float swell=sin(.73*x+.61*z-.89*t+.44*sin(.56*x-.38*z));
    float phase=.59*x+.37*z-1.42*t+.68*sin(.40*z-.19*x);
    float weather=smoothstep(0,.5,_HabitatAnswer.x);
    float gust=smoothstep(.5,1.,_HabitatAnswer.x);
    return .018+.045*swell+.018*sin(.93*x+z*.71-t*.45)
         +(.043*weather+.13*gust)*sin(phase)+.047*gust*smoothstep(.14,.96,sin(2.05*phase+.87*swell));
}

float3 topsides(float u,float v)
{
    float sheer=.064+.051*(u-.35)*(u-.35)+.02*u*u*u;
    float beam=.127*(1-u*u)*(.67+.89*u);
    return float3(lerp(-.467+.043*(1-v),.5-.10*(1-v),u),sheer*v,
        -beam*(.77+.23*v));
}

float3 canvas(bool jib,float u,float v,float t)
{
    // v travels up a panel, u across it, from the luff to the leech.
    float wind=sin(t*.69+v*2.1);
    float belly=sin(3.141593*u)*(1-v)*(.081+.019*wind);
    float width=(1-v)*(jib?.397:.437+.060*sin(3.141593*v));
    float x=jib ? .462-.414*v-width*u : .018-.019*v-width*u;
    float y=jib ? lerp(.145+.065*u,.958,v) : lerp(.239-.012*u,1.085,v);
    float z=-belly-u*(1-v)*(jib?.017:.062);
    z+=.009*u*(1-v)*sin(1.65*t+7.2*v-1.8*u);
    return float3(x,y,z);
}

// 13,312 instances. Perimeters use stratified subpixel intervals, leaving
// the faces broken into much more widely spaced pools of light.
SailDot sailGrain(uint vertex:SV_VertexID,uint i:SV_InstanceID)
{
    static const float2 quad[6]={float2(-1,-1),float2(-1,1),float2(1,1),
        float2(-1,-1),float2(1,1),float2(1,-1)};
    float2 corner=quad[vertex];
    float a=sailNoise(i+71u),b=sailNoise(i+563u),c=sailNoise(i+243u);
    float t=_HabitatAnswer.w;
    float travel=clamp(_Walk.y,0,26)+(1-exp(-max(0,_Walk.y-26)*.12))/.12;
    float eyeZ=-3+.83*travel;
    float2 root=float2(15+.082*travel,27+.66*travel);
    float sea=sailWater(root,t);
    float lift=sailWater(root+float2(2.5,.54),t);
    float heave=.64*sea+.36*lift;
    float pitch=.011*sin(1.35*t)+.17*(lift-sea);
    float heel=.073+.036*sin(.84*t+.7)+.013*sin(1.87*t);
    float heading=.221+.049*sin(t*.27);
    float3 p=0;
    float energy=1, scale=1;
    float3 pearl=float3(1,.925,.75), honey=float3(1,.68,.36), blue=float3(.44,.82,.98);
    float3 colour=pearl;
    bool shade=i<64u;
    bool foam=i>=11264u;
    if(shade)
    {
        // These connected strips only absorb background light. All visible
        // material, highlights and deck details come from the grains below.
        p=topsides((i+(.5+.5*corner.x))/64.,.5+.5*corner.y);
        corner=0;
    }
    else if(i<2048u)
    {
        float edge=(i<576u)?1:(i<1088u)?.08:-1;
        float u=edge<0?a:(((i-64u)%512u)+a)/512.;
        float v=edge<0 ? b : edge;
        p=topsides(u,v);
        p.y+=.002*(c-.5);
        colour=lerp(blue,honey,smoothstep(.12,.90,v));
        energy=edge<0 ? .09+.16*c : .31+.28*b;
        if(i>=1088u && i<1344u)
        {
            // The visible slice of the far rail, swept up at the bow.
            p=topsides(a,1); p.z=-p.z;
            energy=.28; colour=pearl;
        }
    }
    else if(i<3072u)
    {
        // Low coachroof, dark windows, bow pulpit and a slim toe rail.
        float u=((i-2048u)%256u+a)/256.;
        if(i<2560u)
        {
            float h=saturate(min(u*5,(1-u)*3.2));
            float v=i<2304u?1:b;
            p=float3(lerp(-.253,.193,u),.067+.066*h*v,-.071+.011*v);
            float window=smoothstep(.12,.19,frac(u*5))*smoothstep(.08,.16,1-frac(u*5));
            colour=lerp(blue,pearl,v);
            energy=i<2304u?.39:.44*(1-window*step(.27,v)*step(v,.79));
            // A narrow amber glint runs along the lower lip of each port.
            float port=window*(1-smoothstep(.01,.13,abs(v-.30)));
            colour=lerp(colour,honey,port);
            energy+=.68*port;
        }
        else
        {
            p=topsides(u,1);
            p.y+=.042*(i<2816u?1:b);
            if(i>=2816u) p=topsides(floor(u*9+.5)/9.,1)+float3(0,.042*b,0);
            energy=.30+.16*c;
            scale=.76;
        }
    }
    else if(i<10240u)
    {
        bool edge=i>=8192u;
        bool jib=edge ? i>=9216u : i>=6144u;
        float u=a, v=1-sqrt(1-b);
        if(edge)
        {
            uint id=(i-8192u)%1024u;
            if(id<448u){ u=0; v=(id+a)/448.; }
            else if(id<896u){ u=1; v=(id-448u+a)/448.; }
            else{ u=(id-896u+a)/128.; v=0; }
        }
        else if(c<.11)
        {
            // The broad cloth is stitched in five panels.
            v=.2*floor(b*4+1);
            v+=.044*sin(3.141593*u)*(1-v);
        }
        p=canvas(jib,u,v,t);
        p.xy+=.0028*float2(b-.5,c-.5);
        float sheen=.5+.5*sin(3.46*u+.46*v+.24*sin(.8*t));
        colour=jib ? lerp(float3(.67,.69,.82),pearl,sheen) :
                     lerp(honey,pearl,.21+.79*sheen);
        float weave=.5+.5*cos(13*u+.52*sin(8*v+.55*t));
        energy=edge ? .30+.25*c : (.16+.44*sheen*sheen)*(.32+.76*c)*(1-.80*v*v)*(.68+.48*weave);
        if(!edge && c<.11) energy=.38;
        scale=edge?.87:.97;
    }
    else if(i<11264u)
    {
        float u=((i-10240u)%256u+a)/256.;
        float3 top=float3(-.01,1.148,0);
        if(i<10496u) p=lerp(float3(.034,.075,0),top,u);
        else if(i<10752u) p=lerp(topsides(.015,1),top,u);
        else if(i<11008u) p=lerp(topsides(.99,1),top,u);
        else if(i<11190u) p=lerp(float3(.031,.223,0),float3(-.437,.21,-.066),a);
        else p=top+float3(-.117*a,-.043*(1-a)*b+.008*sin(4*t-6*a),.016*b);
        colour=i>=11190u?honey:pearl;
        energy=(i>=10496u && i<11008u) ? .27 : .61;
        scale=.76;
    }
    else
    {
        // Start two diverging crests just under the bow. The droplets spread
        // away from the transom and roll back into the darker open water.
        float run=frac(a+.116*t);
        float side=(i%2u)==0 ? 1:-1;
        p.x=.428-1.55*run;
        p.z=side*(.037+.44*run+.024*sin(11*run+.61*t)+(.02+.18*run)*b*b);
        p.y=.016*c*c*(1-run);
        colour=lerp(blue,pearl,c);
        energy=(.15+.64*c*c)*(1-smoothstep(.12,1,run))*smoothstep(0,.079,run);
    }
    if(!foam)
    {
        p.yz=sailTurn(p.yz,heel);
        p.xy=sailTurn(p.xy,pitch);
    }
    p.xz=sailTurn(p.xz,heading);
    p*=8.9;
    p.xz+=root;
    float2 head=2*(_Look.xy-.5);
    float3 eye=float3(.43*sin(eyeZ*.21)+.48*head.x,1.54+_ShoreLift+.25*head.y,eyeZ);
    if(i>=12416u)
    {
        // Reflect the mast and the narrowing canvas towards the observer
        // on short discontinuous wavelets. A fixed world-space strip
        // would slip sideways when the camera advances along the shore.
        float row=floor((i-12416u)/28.);
        float lane=(row+.38*sin(2.2*row-.73*t)+.14*b+.48)/32.;
        float gleam=.5+.5*cos(1.96*row+.91*t+.41*sin(3*lane));
        float sail=(a-.5)*(7.86-5.6*lane);
        if(i%4u==0) sail=.38*(a-.5);
        float shimmer=.31*sin(19*lane-.94*t)+.12*sin(11*lane+1.31*t);
        float2 origin=root+float2(sail+shimmer,.18*sail-1.05);
        p.xz=lerp(origin,eye.xz,.66*lane);
        colour=lerp(honey,pearl,.28+.63*gleam);
        scale=.89+.47*gleam;
        energy=(.12+.55*gleam*gleam)*(.38+.62*c)*(1-smoothstep(.27,1,lane));
    }
    p.y=foam ? sailWater(p.xz,t)+(i>=12416u?.008:p.y) : p.y+heave;
    float3 rel=p-eye;
    rel.xz=sailTurn(rel.xz,.049*head.x);
    rel.zy=sailTurn(rel.zy,.139626+.070*_ShoreLift-.034*head.y);
    float2 screen=rel.xy*(.62/.534)/(rel.z*float2(_Plate.x,1));
    float leave=smoothstep(.12,6.8,_Plate.z);
    float arrive=smoothstep(.63,1,_Gather);
    if(!shade)
    {
        float radius=scale*(.80+.84*c)*_Plate.y/1450;
        float coverage=min(1,max(.67,radius)/1.48);
        energy*=coverage*coverage;
        screen+=corner*2*max(1.48,radius)/(_Plate.y*float2(_Plate.x,1));
        screen+=leave*leave*.39*float2(a-.5,b-.5);
    }
    #if UNITY_UV_STARTS_AT_TOP
        screen.y=-screen.y;
    #endif
    #ifndef UNITY_COLORSPACE_GAMMA
        colour=GammaToLinearSpace(colour);
    #endif
    float alpha=_HabitatAnswer.z*arrive*(1-leave);
    SailDot o;
    o.pos=float4(screen,0,1);
    o.disc=corner;
    o.ink=shade?half4(0,0,0,.82*alpha):half4(colour*(alpha*energy),0);
    return o;
}

half4 sailLight(SailDot i):SV_Target
{
    return i.ink*(1-smoothstep(.055,1,dot(i.disc,i.disc)));
}
