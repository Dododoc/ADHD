// Orbital material moves in the planet's frame; lighting and occultation use the fixed sun and eye.
void animateOrbit(Grain g, float t, inout float3 p, inout float light)
{
    float kind=g.behaviour.x;
    float3 q=p-_RingGlobe.xyz;
    // Unit direction shared with RingSystemWorld's matte atmosphere and moon.
    const float3 sun=float3(-.7228974,.5622535,-.4016097);
    if(kind==23)
    {
        float3 east=normalize(cross(_RingPole,float3(0,0,1)));
        float3 tangent=cross(_RingPole,east);
        float eastDistance=g.behaviour.y, tangentDistance=g.behaviour.w;
        float s,c;
        sincos(.013*t,s,c);
        p+=east*((c-1)*eastDistance-s*tangentDistance)
            +tangent*(s*eastDistance+(c-1)*tangentDistance);
        return;
    }
    float distanceFromPlanet=length(q);
    float latitude=dot(q,_RingPole)/distanceFromPlanet;
    float angle;
    if(kind==19)
    {
        float radiusRatio=_RingGlobe.w/distanceFromPlanet;
        angle=.028*t*radiusRatio*sqrt(radiusRatio);
    }
    else
        angle=t*(.026-.006*latitude*latitude+.0023*sin(18*latitude));
    float s,c;
    sincos(angle,s,c);
    q+=s*cross(_RingPole,q)+(1-c)*(dot(_RingPole,q)*_RingPole-q);
    p=_RingGlobe.xyz+q;
    if(kind==19)
    {
        // The shadow remains attached to the planet while ice grains enter and leave it.
        float sunDistance=dot(q,sun);
        float clearance=length(q-min(0,sunDistance)*sun)/_RingGlobe.w;
        light*=lerp(.38,1,smoothstep(.86,1.13,clearance));
    }
    else
    {
        float3 n=q/distanceFromPlanet;
        float day=saturate(1.08*dot(n,sun)+.08);
        float3 viewToEye=normalize(_GrainEye-p);
        float rim=pow(saturate(1-abs(dot(n,viewToEye))),5.5);
        light*=.047+.44*day+.16*rim*(.28+day);
    }
}
