// Lift the chopstick tips about the held ends. Apply the same transform to the
// hanging strands, with a small delay down their length and a fixed waterline.
float2 ramenGrip(float2 uv, float time)
{
    const float2 aspectRatio = float2(1.77777778, 1);
    const float2 pivot = float2((160.0 + 849.0) / 1280.0, 1.0 - 88.0 / 720.0);
    float2 arm = (uv - pivot) * aspectRatio;
    float beat = .86 * time + .15 * sin(time * .43);
    float angle = -.029 * sin(beat) - .007 * sin(1.8 * beat);
    float sn, cs;
    sincos(angle, sn, cs);
    float2 rotated = float2(cs * arm.x - sn * arm.y, sn * arm.x + cs * arm.y);
    return (rotated - arm) / aspectRatio;
}

// Winding centrelines in projection UV. Signed lateral distance from these paths
// travels with the original grain and keeps the rising sheets porous.
float ramenPlume(float h, bool fine)
{
    if (fine)
    {
        float rise = smoothstep(.16, .81, h);
        return (160.0 + 538.0 + 115.0 * rise + 13.0 * smoothstep(.71,1.0,h) - 12.0 * sin(h*6.1))/1280.0;
    }
    // Sampled at equal heights from the surface of the soup to the open sky.
    const float x[9] = {469,463,431,405,428,490,493,448,409};
    float u = saturate(h) * 8;
    int j = min(7,(int)u);
    float a=x[max(0,j-1)], b=x[j], c=x[j+1], d=x[min(8,j+2)], f=u-j;
    float xPx = .5 * ((2*b) + (-a+c)*f + (2*a-5*b+4*c-d)*f*f + (-a+3*b-3*c+d)*f*f*f);
    return (160.0 + xPx)/1280.0;
}

void softRamen(float2 home, uint rig, float4 mask, float3 seed, float t,
    inout float2 offset, inout float light)
{
    uint role = rig & 255u;
    float tauR = 6.2831853;
    float p = tauR * seed.z;
    if (role == 71u)
    {
        offset += ramenGrip(home,t);
    }
    else if (role == 72u)
    {
        float attach = smoothstep(0,1,mask.x);
        float2 root = float2((160.0+524.0)/1280,1-169.0/720);
        float lag = (1-attach)*.47;
        offset += attach*ramenGrip(root,t-lag);
        float hang = sin(attach*3.14159);
        offset.x += hang*.0028*sin(t*.92 - mask.x*4.0 + home.x*28);
        light *= 1 + hang*.04*sin(t*1.22 - home.y*36);
    }
    else if (role == 73u || role == 74u)
    {
        bool fine = role == 74u;
        float h = mask.x;
        float span = (fine ? 154.0 : 256.0)/720;
        float envelope = smoothstep(0,.14,h);
        if (seed.x < .32)
        {
            // Cooler wisps leave the rising sheet; their birth/death is local.
            float age = frac(t*(fine ? .12 : .109)*(.88+.24*seed.y) + seed.z);
            float travel = .29 * age;
            float hNext = h + travel;
            float drift = ramenPlume(hNext,fine) - ramenPlume(h,fine);
            offset += float2(drift,span*travel);
            offset.x += age*envelope*.0028*sin(4.5*age + h*13);
            light *= smoothstep(0,.14,age)*(1-smoothstep(.76,1,age))*.91;
        }
        else
        {
            float wave = sin(10*h - 1.13*t + (fine ? 1.4 : 0));
            float companion = sin(18*h - 1.45*t);
            offset.x += envelope*(fine ? .0024 : .0057)*(wave + .26*companion);
            offset.y += envelope*.0026*sin(8.5*h-.98*t);
            light *= .95 + .095*sin(17*h-1.56*t);
        }
    }
    else if (role == 75u || role == 77u)
    {
        float2 anchor = float2((rig >> 8)&255u, (rig >> 16)&255u)/255.0;
        float signature = anchor.x*15 + anchor.y*8.4;
        if (role == 75u)
        {
            float nx = .54*t + signature, ny = .66*t + 1.68*signature;
            float wrist = .066*sin(nx) + .021*sin(.64*t+2.7*signature);
            float2 arm = (home-anchor) * float2(1.7777778,1);
            offset += float2(-arm.y,arm.x)*wrist/float2(1.7777778,1);
            offset += float2(.0095*sin(nx) + .0022*sin(ny), .013*sin(ny));
            offset.y += .0018*sin(69*(home.x-anchor.x) + nx);
            light *= 1 + .045*sin(ny - 17*(home.x-anchor.x));
        }
        else
        {
            offset += float2(.0029*sin(.51*t+signature),.0054*sin(.61*t+signature));
            light *= 1+.044*sin(.79*t+signature);
        }
    }
    else if (role == 76u)
    {
        offset += float2(.002*sin(.34*t+p),.0034*sin(.43*t+p));
        light *= 1+.074*sin(.79*t+p);
    }
    else
    {
        // Keep the rim, egg, toppings and bowl planted as the rest of the scene stirs.
        light *= 1 + .017*sin(t*(.34+.36*seed.x)+p);
    }
}

