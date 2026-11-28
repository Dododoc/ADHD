#ifndef IMAGE_DOT_MOTION_INCLUDED
#define IMAGE_DOT_MOTION_INCLUDED

float2 ImageDotIdle(float clock, float seed, float phase)
{
    float tempo = .52 + 1.01*seed;
    return float2(sin(clock*tempo+phase),cos(clock*tempo*.82+phase));
}

float2 ImageDotGaze(float2 offset, float height, float clock, float phase, float2 idle)
{
    float distance = length(offset);
    float influence = 1-smoothstep(height*.022,height*.123,distance);
    float2 radial = offset/max(height*.012,distance);
    float2 tangent = float2(-radial.y,radial.x);
    float2 sweep = radial*.37 + tangent*(.42+.26*sin(phase+clock*1.2)) + idle*.13;
    return height*.0048*influence*sweep;
}

float ImageDotBrightness(float clock, float seed, float phase, float mask)
{
    float brightness = .94+.06*sin(clock*(.73+seed*1.17)+phase);
    float rareRim = step(.963,seed)*(1-smoothstep(.04,.28,mask));
    float flicker = pow(.5+.5*sin(clock*(.85+seed*.82)+phase*2.7),10);
    return brightness*(1-rareRim*.37*flicker);
}

// The short-lived cursor samples retain a local current after the pointer has moved on.
float4 _PointerWake[6];
float4 _PointerWakeDirection[6];

float ProjectionContact(float distance, float radius)
{
    return 1-smoothstep(0,radius,distance);
}

float2 ProjectionWake(float2 position, float2 metric)
{
    float2 offset = 0;
    [unroll] for (int i = 0; i < 6; i++)
    {
        float4 sample = _PointerWake[i];
        float2 direction = _PointerWakeDirection[i].xy*metric;
        float2 delta = (position-sample.xy)*metric;
        float along = saturate(-dot(delta,direction)/max(.00001,dot(direction,direction)));
        delta += direction*along;
        float distance = length(delta);
        float radius = max(.001,sample.w)*lerp(1.20,.72,sample.z);
        float weight = sample.z*sample.z*ProjectionContact(distance,radius);
        float2 curl = float2(delta.y,-delta.x);
        offset += (direction*.23+delta*.23+curl*.59)*weight;
    }
    return offset/metric;
}

// The source mask weights the rounded relief. The sparse far-side grains give it thickness.
float3 ImageDotVolume(float2 xy, float mask, float light, float seed, float clock, float2 gaze)
{
    float interior = sqrt(saturate(mask));
    float rear = step(.90,seed);
    float depth = interior*(.045+.18*interior+.038*light) - rear*(.10+.13*interior);
    float3 grain = float3(xy,depth-.075);
    grain *= 1+.016*sin(clock*1.65+xy.y*2.5)*interior;
    float2 yaw = float2(sin(.28*sin(clock*.63)+gaze.x*.19),cos(.28*sin(clock*.63)+gaze.x*.19));
    grain.xz = float2(grain.x*yaw.y+grain.z*yaw.x,grain.z*yaw.y-grain.x*yaw.x);
    float tilt = .10*sin(clock*.43+1)+gaze.y*.10;
    grain.yz = float2(grain.y*cos(tilt)+grain.z*sin(tilt),grain.z*cos(tilt)-grain.y*sin(tilt));
    grain.xy /= 1-.42*grain.z;
    return grain;
}

// Linear RGBA8 field, bilinearly sampled in the vertex stage. Both renderers
// see the same currents as the selectable thought anchors on the CPU.
#if defined(SAMPLE_TEXTURE2D_LOD)
TEXTURE2D(_ThoughtFlowField);
SAMPLER(sampler_ThoughtFlowField);
#else
sampler2D _ThoughtFlowField;
#endif
float _ThoughtFlowReady;

float4 ThoughtFlow(float2 viewportUV)
{
    if (_ThoughtFlowReady < .5) return 0;
#if defined(SAMPLE_TEXTURE2D_LOD)
    float4 packed = SAMPLE_TEXTURE2D_LOD(_ThoughtFlowField, sampler_ThoughtFlowField, saturate(viewportUV), 0);
#else
    float4 packed = tex2Dlod(_ThoughtFlowField, float4(saturate(viewportUV), 0, 0));
#endif
    float3 signedValue = (packed.rgb * 255.0 - 128.0) / 127.0;
    return float4(signedValue.xy * .14, signedValue.z, packed.a);
}

#endif
