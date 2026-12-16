#include "UnityCG.cginc"
struct Grain { float3 position; float radius; float4 ink; float4 behaviour; float4 ellipse; };
float4x4 _HabitatVP;
float4 _RingGlobe;
float3 _RingPole, _GrainEye;
#include "SurveyHabitatOrbit.hlsl"
float4 _Lens, _Attention, _Formation, _LateralCurve;
float3 _Reach; // width offset, path origin and eased survey answer
float3 _CloudLuminary;
float _Pigment, _VolumeExposure, _SightRange, _FocalScale;
struct Vary { float4 pos:SV_POSITION; float2 corner:TEXCOORD0; half4 ink:COLOR; float optical:TEXCOORD1; };
float2 viewport(float4 clip)
{
    float2 v=clip.xy/max(.10,clip.w);
    #if UNITY_UV_STARTS_AT_TOP
        v.y=-v.y;
    #endif
    return .5+.5*v;
}
// Project each lit grain along its incoming ray onto a cloud layer. Adjacent
// rays see the same drifting gaps, including on the cloud they illuminate.
float cloudTransmission(float3 p,float t,float night)
{
    float3 ray=p-_CloudLuminary;
    float2 uv=ray.xy*min(2.0,36/max(2.0,-ray.z));
    float wind=t*lerp(.72,.46,night);
    float x=.36*(uv.x-wind), y=.30*uv.y;
    float broad=sin(x+.73*y+.66*sin(.51*x-.83*y+.18*t));
    float wisps=sin(1.53*x-.49*y+.5*sin(.65*y+.11*t));
    return smoothstep(-.76,.82,.67*broad+.33*wisps);
}
// Evaluate the same continuous flow at the viewing pose and the current time.
// This keeps the fibres registered while allowing the camera to move through them.
float3 flow(float3 p,float kind,float flex,float seed,float group,float t,float eye,float2 echo,out float light)
{
    float3 origin=p;
    light=1;
    float wave=sin(t*1.4-p.x*.18-p.z*.11+.52*group);
    if(kind==1 || kind==2){ // grass: a single gust crosses several rooted tufts
        float gust=.5+.5*sin(.85*t-.53*p.x-.30*p.z);
        p.x+=flex*(.035+.095*gust)*wave+.34*eye*flex;
        p.y-=flex*.041*abs(wave); p.z+=.082*flex*sin(t-p.x*.38);
        if(kind==2){float life=frac(seed*13+t*.19);float lift=sin(3.14159*life);
            p+=float3(.80*life,.63*lift,.19*lift)*lift;}
    }else if(kind==3 || kind==4 || kind==5){
        p.x+=flex*(.060*wave+.16*eye);p.z+=flex*.073*sin(.92*t+p.z*.72+group);
        if(kind==4){p.y+=.044*sin(2.2*t+group+p.x*1.7); light+=eye*.51;}
        if(kind==5){float life=frac(t*.14+seed+.09*group);
            p+=float3(.59*sin(life*6.28+group),-2.2*life,.27*life)*(sin(3.14159*life)+eye*.28);}
    }else if(kind==6){
        p.y+=.035*sin(.63*p.x+.24*p.z-.64*t)+.013*cos(.88*p.x-.17*p.z+.49*t);
        p.x+=.06*sin(.2*p.z-.67*t);light+=.13*pow(.5+.5*cos(p.x*.56+p.z*.63-t*1.4),4);
    }else if(kind==7 || kind==8 || kind==9 || kind==15 || kind==16){
        float tide=sin(t*.91+p.z*.53+p.y*.65);
        if(kind==7){p.x+=flex*(.23*tide+eye*.34);p.z+=.19*flex*cos(t*.73+group+p.y*.52);}
        else if(kind==8){p.x+=flex*.15*tide;}
        else if(kind==15){p.x+=.72*sin(t*.33+group*.045);p.z+=.11*sin(t*2.7+flex*4); }
        else if(kind==16){p.y+=.30*sin(t*.65+group);p.x+=.20*sin(t*.48+group)+flex*.19*sin(t*1.2+flex*4);}
        else {p+=float3(.42*sin(t*.55+group),.65*sin(t*.34+seed*6),.32*cos(t*.41+group));
            p.xy+=eye*.46*float2(-echo.y,echo.x)*5;}
        light+=.09*pow(.5+.5*sin(p.x*.55+p.z*.63-t*1.4),4)+.24*eye;
    }else if(kind==17 && flex<0){
        // Cloud breaks open and close across the cone. The source stays put;
        // changes in direction are widest where the light reaches the lower bank.
        float night=flex<-2.5 ? 1:0;
        float along=saturate(-flex-1-2*night);
        float transmission=cloudTransmission(origin,t,night);
        float sweep=t*lerp(.28,.19,night)+group*.65;
        p.x+=along*lerp(1.25,.92,night)*(sin(sweep)+.24*sin(.47*t+.8*group));
        p.y+=along*(.33*cos(sweep+.4)+.10*sin(.32*t-group));
        light*=lerp(.46,1.37,transmission)*lerp(1,.94+.06*transmission,night)+.045*eye;
    }else if(kind==10 && flex<0){
        // A bank of wisps shares its wind; loose curls at the rim move out of phase.
        float night=(flex==-2 || flex==-4) ? 1:0;
        float phase=group+.036*p.x+.018*p.z;
        float wind=.19*t+.65*phase;
        p.x+=lerp(1.34,1.75,night)*sin(wind)+.28*sin(.34*t+.91*phase);
        p.y+=.20*cos(.23*t+.77*phase)+.076*sin(.39*t+.53*p.x+group);
        p.z+=.27*cos(.17*t+phase);
        p.xy+=echo*(1.6*eye)*float2(1,.7);
        light*=.98+.085*sin(.32*t+.42*p.x+phase)-.20*eye;
        if (flex<=-3)
            light*=lerp(lerp(.71,.79,night),lerp(1.41,1.43,night),cloudTransmission(origin,t,night));
    }else if(kind==0 && flex<0){
        // Additive cloud dust cannot occult a disc: dim a narrow, slowly
        // travelling strip of the emitter without moving its edge or darkening the sky.
        float night=flex<-1.5 ? 1:0;
        float x=p.x-_CloudLuminary.x;
        float wind=t*lerp(.38,.24,night);
        float veil=p.y-group+lerp(.9,1.7,night)+.075*x;
        veil-=.72*sin(.30*x-wind)+.56*sin(.14*x+.61*wind);
        light*=1-lerp(.35,.31,night)*exp(-lerp(1.22,.62,night)*veil*veil);
    }else if(kind==17){
        float caustic=sin(t*.48+p.x*.19+group);
        p.x+=.045*caustic; light*=1+.08*caustic+.09*eye;
    }else if(kind==10 || kind==18){ // slow circulation at cloud edges, different drift per bank
        float breath=.5+.5*sin(t*.37+p.x*.43+p.z*.27+group);
        p.x+=.11*sin(t*.21+group)+flex*.063*sin(t*.33+group+p.x*.19);
        p.y+=.080*cos(t*.26+group+p.x*.38)+flex*.082*breath;
        p.xy+=echo*(1.85*eye)*float2(1,.7);light*=.91+.16*breath-.26*eye;
    }else if(kind==11 || kind==12){
        if(kind==11){
            float a=t*.24+p.x*.31+group;
            p+=float3(.18*sin(a),.11*cos(a+p.z*.18),.17*sin(t*.18+seed));
            p.xy+=eye*.62*float2(-echo.y,echo.x)*4;
            light*=.93+.17*sin(a+p.y*.37);
        }else{
            light+=.31*eye; p.xy+=.032*float2(sin(t*.41+seed*34),cos(t*.31+group));
            light*=.96+.07*sin(t*(.45+seed*.5)+group+seed*24);
        }
    }else if(kind==13){
        float glint=pow(.5+.5*cos(flex*8-1.75*t+group),13);
        light+=glint*(.19+.99*eye);
        float trace=smoothstep(.89,.99,seed)*sin(1.18*t+group+flex*4);
        p.xy+=trace*float2(.048*sin(group),.16)*(.45+.85*eye);
        p.y+=.013*sin(t*.6+seed*4)*flex;
    }
    return p-origin;
}
// A few grains lift free of their local surface. They are transported
// in world space so near and distant flecks have different parallax.
float windborne(float kind,float seed,float3 anchor,float group,float t,
    inout float3 position,inout float light)
{
    float air=kind==2 || kind==5 || kind==9 ? .12 :
        (kind==10 || kind==11 || kind==18 ? .063 :
        (kind==1 || kind==4 || kind==6 || kind==13 || kind==14 ? .023 : 0));
    // A few specks stir in the quiet answer. More are lifted together when a
    // stronger wind arrives. Feather the membership as the cursor changes answers.
    float pace = _Formation.z;
    float strength = pace < 0 ? 1 : .16 + .94*smoothstep(0,.5,pace) + 1.95*smoothstep(.5,1,pace);
    air *= strength;
    if(seed>=air) return 0;
    float participating = pace < 0 ? 1 : 1-smoothstep(.76*air,air,seed);
    float phase=frac(seed*1013.17+group*.37);
    float layer=frac(seed*569.31+group*.12);
    float f=frac(phase+t*(.113+.084*layer));
    float gust=sin(anchor.z*.27+anchor.x*.15+t*.34);
    float lift=kind==5 ? -.38 : (kind==9 ? .43 : .24);
    float3 stream=float3(.58+.18*gust,lift+.10*gust,.20*sin(group+anchor.x*.17));
    float span = pace < 0 ? 1 : lerp(.35,1.85,pace);
    float envelope = smoothstep(0,.15,f)*(1-smoothstep(.70,1,f));
    // A partly released grain returns to its surface position at the loop seam.
    float travel = pace < 0 ? 1 : envelope;
    position+=participating*travel*span*stream*(f-.5)*(.65+.75*layer);
    position.y+=participating*travel*span*.072*sin(3.4*f+anchor.x*.21+phase*3)*f;
    light*=lerp(1,envelope*(.50+.30*layer),participating);
    return participating;
}

// The survey's pace changes the physical character of the weather as well as its
// clock. A steady current leans into the landscape, stronger gusts arrive in
// patches. Nearby grains share the same front; they do not jitter independently.
void answerWeather(Grain g, float t, float pace, inout float3 p, inout float light)
{
    float kind = g.behaviour.x, flex = g.behaviour.y, group = g.behaviour.w;
    float3 anchor = g.position;
    float drift = smoothstep(0, .5, pace);
    float gust = smoothstep(.5, 1, pace);
    float phase = .47*anchor.x + .21*anchor.z - 1.36*t
                + .77*sin(.26*anchor.z - .19*anchor.y);
    float wave = sin(phase);
    float crest = smoothstep(-.32, .87, wave + .22*sin(1.71*phase + .27*anchor.y));
    float wind = drift*(.42 + .16*wave) + gust*(.14 + .97*crest);
    float glancing = .90 + drift*(.03 + .30*crest) + gust*(.79*crest - .13);

    if (kind == 1 || kind == 2 || kind == 7) {
        // Grass and kelp bend from the anchored end. Seed heads stay attached.
        float bend = saturate(flex)*wind;
        p.x += bend*(kind == 7 ? .72 : .56);
        p.y -= bend*(.08 + .15*gust);
        p.z += .13*bend*sin(phase*.56 + .22*anchor.z);
        light *= lerp(1, glancing, saturate(flex + .1));
    } else if (kind == 4 || kind == 5) {
        float tip = saturate(flex);
        p.x += tip*wind*(kind == 5 ? .72 : .23);
        p.y += tip*(.05*wind + .07*gust*wave);
        light *= glancing;
    } else if (kind == 20) {
        // Evaluate from the blade pivot, including for the fade: a whole leaf
        // enters the breeze, rather than individual points tearing off its edges.
        float3 stem = anchor - float3(g.ellipse.zw, 0);
        float leafWave = sin(.4*stem.x + .19*stem.z - 1.36*t + .35*group);
        float life = frac(t*(.076+.015*sin(2.7*group))+group*.15915494);
        float reach = drift*(.55 + .23*leafWave) + gust*(1.43 + .72*leafWave);
        p.x += reach*life;
        p.y += gust*.24*sin(life*6.28 + .55*group)*sin(3.14159*life);
        float quietLeaf = lerp(.12,.83,smoothstep(.40,.79,frac(3.71*group)));
        light *= lerp(quietLeaf, 1+.40*gust, drift);
    } else if (kind == 6 || kind == 21 || kind == 9 || kind == 8) {
        // Underwater currents cross suspended flecks and caustics arrive on the reef;
        // the small horizontal displacement is limited to the water and its glints.
        if (kind == 9)
            p += float3(wind*.79, wind*.15, .21*wind*wave);
        else if (kind != 8) {
            p.y += (.034*drift + .13*gust)*wave;
            p.x += .25*wind;
        }
        light *= kind == 8 ? lerp(1,glancing,.52) : glancing;
    } else if (kind == 15 || kind == 16) {
        // All points in a fish or bell use its group, so the shoal changes course
        // together and the animal's outline remains intact.
        float stroke = .5+.5*sin(.85*t + .72*group);
        p.x += drift*(.18+.21*stroke) + gust*(.24+.62*stroke);
        p.y += (kind == 16 ? .24 : .08)*(drift + gust*stroke);
    } else if (kind == 10 || kind == 18 || kind == 17) {
        // A rolling bank keeps its body, while wind catches its exposed rim.
        // A beam can swing at its foot but stays attached to the sun or moon.
        float weight = kind == 18 ? .30 : 1;
        if (kind == 17 && flex < 0)
            weight = saturate(-flex - (flex < -2.5 ? 3 : 1));
        float scale = kind == 17 ? .54 : 1.12;
        p.x += scale*wind*weight;
        p.y += weight*(.13*drift + .33*gust)*wave;
        light *= lerp(1, glancing, .75*weight);
    } else if (kind == 11 || kind == 12) {
        if (kind == 11) {
            p.x += .52*wind;
            p.y += (.10*drift + .23*gust)*wave;
        }
        // Groups of neighbouring stars emerge through the shifting dust.
        // Keep field stars still; let the light travel through the cluster.
        light *= lerp(.91, glancing, kind == 11 ? 1 : .72);
    } else if (kind == 13 || kind == 14 || kind == 19 || kind == 22) {
        // Hard surfaces keep their silhouettes. The glint runs across a mineral
        // face or along the ice grains' orbital angle, following material coordinates.
        float shear = kind == 19 ? 2*group + .16*length(anchor-_RingGlobe.xyz) :
                      kind == 22 ? 5*flex + .9*group : phase + .36*anchor.y + .18*group;
        if (kind == 19 || kind == 22) shear -= .75*t;
        float shine = smoothstep(.25,.97,cos(shear + .32*sin(.71*shear)));
        light *= .91 + drift*(.06+.46*shine) + gust*(.92*shine-.10);
    }
}

Vary ProjectGrain(Grain g,float2 corner)
{
    // ReachLayer matches SurveyPointField. All grains of a branch share its
    // fade, while the spine remains present as a single path grows side paths.
    float layer = floor(g.behaviour.x / 32);
    g.behaviour.x -= 32 * layer;
    float connected = smoothstep(0, .5, _Reach.z);
    float visibility = layer == 1 ? 1 - connected :
                       layer == 2 ? smoothstep(.5, 1, _Reach.z) :
                       layer == 3 ? connected : 1;
    if (_Reach.x!=0)
    {
        float2 phase=(g.position.z-_Reach.y)*_LateralCurve.yw;
        float centre=dot(_LateralCurve.xz,sin(phase));
        g.position.x+=(g.position.x-centre)*_Reach.x;
    }
    float3 p=g.position;
    float kind=g.behaviour.x, flex=g.behaviour.y, seed=g.behaviour.z, group=g.behaviour.w;
    float t=_Lens.z;
    float4 rest=mul(_HabitatVP,float4(p,1));
    // An entire grain past the lens no longer needs flow evaluation.
    if(visibility <= 0 || rest.w < -3 || rest.w > 224) {
        Vary absent=(Vary)0; absent.pos=float4(2,2,2,1); return absent;
    }
    float2 uv=viewport(rest);
    float2 ratio=float2(_Lens.x,1);
    float2 dist=(uv-_Attention.xy)*ratio, echo=(uv-_Attention.zw)*ratio;
    float attended=exp(-dot(dist,dist)*76);
    float neighbor=exp(-dot(echo,echo)*34);
    float ripple=.5+.5*cos(4*t-24*length(echo));
    float eye=_Formation.y*(.72*attended+.28*neighbor*ripple);
    float light;
    float3 motion=flow(p,kind,flex,seed,group,t,eye,echo,light);
    bool optical=g.ellipse.x>0;
    if(optical){
        float referenceLight;
        motion-=flow(p,kind,flex,seed,group,7.2,0,0,referenceLight);
        if (!((kind==17 || kind==0) && flex<0) && !(kind==10 && flex<=-3))
            light/=max(.3,referenceLight);
    }
    p+=motion;
    if (_Formation.z >= 0) answerWeather(g,t,_Formation.z,p,light);
    float dust=windborne(kind,seed,g.position,group,t,p,light);
    if (kind==20)
    {
        // The full blade shares a phase and a pivot. Individual flecks keep
        // their veins together through the roll, then fade just above the soil.
        float speed=.076+.015*sin(2.7*group);
        float life=frac(t*speed+group*.15915494);
        float swing=life*10.3+group;
        float turn=.7*sin(swing)+.35*cos(1.63*swing);
        float st,ct;
        sincos(turn,st,ct);
        float2 local=g.ellipse.zw;
        float tilt=.5+.5*cos(1.37*swing);
        float2 blade=float2(local.x*lerp(.38,1,tilt),local.y);
        p.xy+=float2(ct*blade.x-st*blade.y,st*blade.x+ct*blade.y)-local;
        p+=float3(.82*life+.50*sin(swing)-.50*sin(group),
                  -flex*life+.13*sin(1.7*swing),
                  .32*life+.34*cos(swing-.8)+local.x*.64*sin(1.37*swing));
        light*=smoothstep(0,.07,life)*(1-smoothstep(.90,1,life))*(.72+.35*tilt);
    }
    else if (kind==21)
    {
        // A glint forms upstream of a rock, crosses the step and dissolves.
        float life=frac(seed*5.13+t*(.44+.15*seed));
        float2 current=float2(sin(group),cos(group));
        p.xz+=(life-.38)*(.62+.28*seed)*current;
        p.y-=flex*life;
        light*=smoothstep(0,.23,life)*(1-smoothstep(.65,1,life));
    }
    else if (kind==19 || kind==22 || kind==23)
        animateOrbit(g,t,p,light);
    // Grains travel in from the surrounding volume; one fracture opens before the next.
    float formed=smoothstep(seed*.49,.46+.52*seed,_Formation.x);
    // A sparse set stays on the surface while the surrounding grains gather.
    // This gives the emerging cloud rim, canopy or reef a continuous outline.
    float rooted=smoothstep(.79,.98,frac(seed*37.19+group*.17));
    formed=max(formed,.95*rooted*smoothstep(0,.72,t));
    float3 drift=float3(sin(seed*92+group),cos(seed*51+group*.6),sin(seed*37));
    p+=(1-formed)*(1-formed)*(2.35+.067*max(0,rest.w))*drift;
    float leave=smoothstep(.26+seed*1.45,5.8+seed*1.16,_Lens.w);
    p+=leave*(drift*(1.6+.10*max(0,rest.w))+float3(.75*sin(group+t*.54),.91,1.75));
    if (_RingGlobe.w>0)
    {
        // Test the finite eye-to-grain segment. Only material behind the limb is hidden.
        float3 ray=p-_GrainEye;
        float closest=saturate(dot(_RingGlobe.xyz-_GrainEye,ray)/max(.001,dot(ray,ray)));
        float miss=length(_GrainEye+closest*ray-_RingGlobe.xyz);
        float visible=smoothstep(_RingGlobe.w-.16,_RingGlobe.w-.045,miss);
        light*=lerp(1,visible,formed*(1-leave));
    }
    float4 clip=mul(_HabitatVP,float4(p,1));
    float z=clip.w;
    float size=clamp(g.radius*(.66+1.68*rsqrt(max(1,z))),.57,2.46)*_Lens.y/720;
    size=max(.54,size)*(1+.12*eye)*lerp(1,.79,dust);
    float fade=smoothstep(.30,1.75,z);
    // Keep suspended dust in the sunbeams fine as the observer crosses them.
    if (kind==17 && flex<0) fade*=smoothstep(7,27,z);
    if(g.radius<0){
        // World-space distance to the next glade, reef or chamber.
        // The particles already exist even when only their faint outline is visible.
        float transmission=1-smoothstep(8,_SightRange,z);
        fade*=.015+.985*transmission*transmission;
    }
    if(kind==11 || kind==12)
        fade*=lerp(.18,1,smoothstep(2.8,13,z));
    float3 col=g.ink.rgb;
    if(optical){
        // Each ellipsoid has a fitted tangent and two physical radii.
        // Integrate subpixel grains over the projection pixel as it recedes.
        float pixelsPerMetre=.960491*_FocalScale*_Lens.y/max(.3,z);
        float2 sigma=g.ellipse.xy*pixelsPerMetre;
        // A pinprick on wet stone or a seed head has a tighter core than mist.
        float radiance=max(col.r,max(col.g,col.b));
        float pin=(1-smoothstep(.75,2.35,sigma.y*720/_Lens.y))*smoothstep(.14,.52,radiance);
        float2 core=lerp(float2(1,1),float2(.88,.71),pin);
        float2 footprint=sqrt(sigma*sigma*core*core+lerp(.108,.042,pin));
        #if defined(FLOWFINAL_FILTER_GRAINS)
            // Integrate a narrow highlight across adjacent pixels as it moves.
            // The area correction below preserves its total emitted light.
            footprint=max(footprint,.52);
        #endif
        light*=sigma.x*sigma.y/(footprint.x*footprint.y);
        float2 axis=kind==20 ? float2(1,0) : g.ellipse.zw;
        float2 normal=float2(-axis.y,axis.x);
        // Resolve a close grain into a soft, finite footprint as the lens passes it.
        float2 limit=(kind==10 || kind==18 ? 12 : 5.5)*_Lens.y/720;
        // Suspended light has a fine grain even as the lens crosses a beam.
        if (kind==17 && flex<0) limit=1.85*_Lens.y/720;
        footprint=min(footprint,limit);
        // A loose fleck has a fine core even when its source was a mist bank.
        footprint=lerp(footprint,min(footprint,1.35*_Lens.y/720),dust);
        float2 offset=2.95*(corner.x*footprint.x*axis+corner.y*footprint.y*normal);
        #if UNITY_UV_STARTS_AT_TOP
            offset.y=-offset.y;
        #endif
        clip.xy+=2*offset/(_Lens.y*ratio)*clip.w;
        // Gaze glints locally even on static stone and compact stars.
        light*=1+.12*eye;
    }else{
        #if defined(FLOWFINAL_FILTER_GRAINS)
            // Vista scales the unit quad before projection. Filter in actual
            // render pixels so the smaller moving wall stays stable as well.
            float resolved=max(size,1.48/abs(corner.x));
            float coverage=size/resolved;
            light*=coverage*coverage;
            size=resolved;
        #endif
        clip.xy+=corner*(2*size)/(_Lens.y*ratio)*clip.w;
        col*=_Pigment;
        fade*=lerp(1,.47,smoothstep(17,53,z));
    }
    #ifndef UNITY_COLORSPACE_GAMMA
        col=optical ? float3(GammaToLinearSpaceExact(col.r),GammaToLinearSpaceExact(col.g),GammaToLinearSpaceExact(col.b))
            : GammaToLinearSpace(col);
    #endif
    if(optical) col*=_VolumeExposure;
    float opacity=visibility*_Formation.w*g.ink.w*light*fade*smoothstep(.015,.54,formed)*(1-smoothstep(.6,7.9,_Lens.w));
    Vary o;o.pos=clip;o.corner=corner;o.optical=optical?1:0;o.ink=half4(col,opacity);return o;
}
half4 frag(Vary i):SV_Target
{
    float r=dot(i.corner,i.corner);
    half coverage=i.optical>0 ? exp2(-6.277*r) : 1-smoothstep(.055,1,r);
    return half4(i.ink.rgb,i.ink.a*coverage);
}
