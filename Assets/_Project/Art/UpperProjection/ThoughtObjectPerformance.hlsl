float StoryArrival(float branch)
{
    if (branch == 2) return .32;
    if (branch == 5) return .44;
    if (branch == 7) return .40;
    return .42;
}

float2 StoryCenter(float branch)
{
    if (branch == 5) return float2(3.23,.55);
    if (branch == 7) return float2(-3.78,1.59);
    if (branch == 3 || branch == 4) return float2(-3.53,1.51);
    return float2(3.39,1.64);
}

float2 StorySource(float branch)
{
    if (branch == 5) return float2(-1.36,.68);
    if (branch == 7) return float2(-3.74,-.81);
    if (branch == 4) return float2(2.14,.22);
    if (branch == 3) return float2(1.22,-.36);
    return float2(-.85,-.15);
}

float4 PerformSurface(float branch, float3 model, float light, float group,
    float seed, float phase, float clock, float age)
{
    float arrive = StoryArrival(branch);
    if (group == 12)
    {
        float glow = .57 + .14 * sin(clock * 1.33 + model.x * .61 + model.z);
        return float4(model, light * glow);
    }
    if (group == 13)
    {
        float reveal = smoothstep(arrive-.075,arrive+.06,age);
        if (branch == 5)
        {
            float unfold = smoothstep(.32,.51,age);
            model.x = lerp(-1.36 + (model.x-3.23)*.25,model.x,unfold);
            model.y = lerp(.68 + (model.y-.58)*.24,model.y,unfold);
            model.z += .74 * sin(unfold * 3.141593);
        }
        if (branch == 7)
        {
            float height = max(0,model.y + 1.49);
            model.x += .13 * height * sin(clock*5.2-model.y*5+model.z*4);
            model.z += .17 * height * cos(clock*2.7+model.y*6);
            light *= .72 + .28 * sin(clock*6.8+model.z*7-model.y*5);
            reveal = smoothstep(.12,.30,age);
        }
        return float4(model, light * reveal);
    }
    if (branch == 0)
    {
        if (group == 2)
        {
            float flip = smoothstep(.15,.40,age);
            float3 center = float3(-.21,.05,.50);
            model.yz = center.yz + Rotate(model.yz-center.yz,flip*3.141593);
            model.y += .43 * sin(flip * 3.141593);
            model.z += .68 * sin(flip * 3.141593);
        }
        if (group == 3)
        {
            float rise = frac(seed + clock * .17);
            model.y += rise * .40;
            model.x += rise * .35 * sin(clock * 2.8 + model.y * 3.1);
            light *= .45 + .55 * sin(rise * 3.141593);
        }
        model.yz = Rotate(model.yz,-.22);
        model.xz = Rotate(model.xz,-.11);
    }
    else if (branch == 1)
    {
        float page = smoothstep(.071,.48,age);
        if (group <= 3)
        {
            float order = group - 1;
            float2 pivot = float2(-.94,-.85);
            model.xy = pivot + Rotate(model.xy-pivot, page*(order-1)*.26);
            model.z += .27 * page * (model.y+.5) * sin(order*1.6-.70);
            model.x += order * page * .25;
        }
        if (group == 4)
            model.xy += float2(-.84,-.24)*sin(page*3.141593);
    }
    else if (branch == 2)
    {
        float member = floor(frac(phase * 73.751) * 3);
        float delay = member * .046;
        float lockIn = smoothstep(.08 + delay, .23 + delay, age);
        float direction = member == 1 ? -1 : 1;
        float drop = sin(saturate((age - .20 - delay) / .09) * 3.141593);
        model.xz = Rotate(model.xz, direction * (1 - lockIn) * .43);
        model.x += (1 - lockIn) * direction * (.08 + .45 * member);
        model.y += -.82 + member * .64 + (1 - lockIn) * member * .52 - .07 * drop * member;
        model.z += (member - 1) * .038;
        model.xz = Rotate(model.xz, .28 + .058 * sin(clock * .62));
        model.yz = Rotate(model.yz, -.26);
        model *= 1.38;
        model.x -= 1.53;
        float touch = ProjectionContact(length(_MarketPointer.xy-float2(-1.53,.88)),1.7)*_MarketPointer.z;
        float lift = touch*step(1.5,member);
        model.y += lift*.46;
        model.xy = float2(-1.53,.88)+Rotate(model.xy-float2(-1.53,.88),lift*.12);
        light *= 1 + .32 * drop * step(.5, member) + lift*.24;
        float contact = exp(-abs(age-.23-delay)*36);
        light *= 1 + .33 * contact * exp(-abs(model.x + 1.52 - 13*(age-.23-delay))*2.1);
        if (group == 1 && member < 2)
            light *= 1 - smoothstep(.17 + delay, .29 + delay, age);
    }
    else if (branch == 3)
    {
        float swing = exp(-age*3.15) * sin(clock*3.5 + group*.86);
        float2 pivot = float2((group-1)*1.20-.09,1.51);
        model.xy = pivot + Rotate(model.xy-pivot,swing*(.40+.10*group));
        float3 center = float3(pivot.x,0,-.1);
        model.xz = center.xz + Rotate(model.xz-center.xz,swing*.50+group*.14);
        model.x += .73;
    }
    else if (branch == 5)
    {
        float strike = smoothstep(.015,.045,age)*(1-smoothstep(.21,.32,age));
        float pulse = sin(clock*46)*strike;
        model.xz = Rotate(model.xz,-.27 + .037*sin(clock*.74) + .044 * pulse);
        model.xy = 1.12 * Rotate(model.xy,-.105 + .032 * pulse);
        model.x += -1.65 + .098 * pulse;
        if (group == 1)
        {
            float notice = smoothstep(.05,.15,age);
            float detach = smoothstep(.29,.54,age);
            model.x += 1.50 * detach;
            model.z += .87 * sin(detach * 3.141593);
            light *= notice * (1-detach);
        }
    }
    else if (branch == 7)
    {
        if (group == 1 || group == 2)
        {
            float fabric = saturate((model.y+1.61)*.55) * (.31 + .69 * abs(model.z-1.19)*.36);
            float wind = sin(clock * 3.1 - model.z * 2.7 + model.y * 1.4);
            float2 wake = ProjectionWake(model.xy,1);
            float touch = ProjectionContact(length(_MarketPointer.xy-model.xy),1.42)*_MarketPointer.z;
            float flap = fabric*(touch+.95*length(wake));
            model.z += flap*(.22+.18*sin(clock*5.2-model.y*3));
            model.xy += wake*.86*fabric;
            light *= 1+.39*flap;
            model.x += (group == 1 ? 1 : -1) * .135 * fabric * wind;
            model.y += .08 * fabric * sin(clock*2.29-model.z*3);
            light *= .91 + .15 * wind * fabric;
        }
        if (group == 3)
        {
            float gather = smoothstep(.13,.43,age);
            float nearDoor = 1-smoothstep(.28,1.40,abs(model.x-.65));
            model.z += .23 * nearDoor * gather * sin(clock*2.72+model.y*4);
        }
        if (group == 0)
            light *= .68 + .24 * sin(clock*5.1+model.x*4.3+model.z);
        float2 tentPivot = float2(.65,0);
        model.xz = tentPivot + Rotate(model.xz-tentPivot,.32+.035*sin(clock*.81));
    }
    return float4(model, saturate(light));
}

float SceneGrain(float2 p)
{
    float2 cell = floor(p);
    float2 grainOffset = .44 * (frac(sin(float2(dot(cell,float2(98.41,24.01)),
        dot(cell,float2(43.31,63.17)))) * 4294.73) - .5);
    float size = .11 + .10 * frac(sin(dot(cell,float2(29.17,41.23)))*3419.17);
    return (1 - smoothstep(size*.64,size+.08,length(frac(p)-.5-grainOffset)));
}

float SceneContour(float value, float width)
{
    return 1 - smoothstep(width*.25,width,abs(value));
}

float SceneBackdrop(float2 p, float branch, float age, float clock)
{
    float2 lightCenter = StorySource(branch);
    float2 delta = p - lightCenter;
    float vignette = 1 - .57*smoothstep(5.3,9.0,length(p * float2(1,.68)));
    float terrain = SceneGrain(p*31 + .11*sin(p.yx*4));
    float haze = SceneGrain(p*20 + float2(.06*sin(clock),.17*cos(clock*.37)));
    float groundY = p.y + 2.19 - .027 * p.x*p.x;
    float form = (.07*terrain+.15*haze) * exp(-abs(groundY)*2.1) * vignette;

    if (branch == 0)
    {
        float rise = smoothstep(-.49,.83,delta.y) * (1-smoothstep(2.4,4.7,delta.y));
        float bends = delta.x + .55*sin(delta.y*2.4-clock*1.65);
        float steam = exp(-abs(bends)*1.03)*rise;
        form += haze * steam * (.12+.12*sin(delta.y*7-clock*4.6));
        float heat = SceneContour(frac((delta.x + .29*sin(delta.y*4-clock*1.6))*.84)-.5,.18);
        form += terrain * heat * exp(-abs(delta.y+1.05)*1.73) * .23;
    }
    else if (branch == 1 || branch == 3)
    {
        float shelves = SceneContour(frac((p.y+.19*p.x) * (branch == 1 ? 1.09 : .42))-.5,.045);
        float reach = exp(-abs(p.x-(branch == 1 ? -3.4 : 3.4))*.34);
        form += terrain * shelves * reach * (.18+.09*sin(p.x*2.6-age*28));
    }
    else if (branch == 2)
    {
        float distance = length((p-float2(-1.53,-1.94))*float2(1,2.37));
        [unroll] for (int i = 0; i < 3; i++)
        {
            float hit = age - (.21+.046*i);
            form += haze * .24*step(0,hit) * SceneContour(distance-hit*28,.26) * exp(-hit*5);
        }
        float seams = SceneContour(frac(p.x*.61+(p.y+2.5)*.28)-.5,.053);
        form += .155*terrain*seams*exp(-abs(p.y+2.38)*1.32);
    }
    else if (branch == 5)
    {
        float range = length((p-float2(-1.62,.14))*float2(1,1.29));
        float signal = smoothstep(.022,.073,age)*(1-smoothstep(.39,.68,age));
        float bands = SceneContour(frac(range*.41-clock*.86)-.5,.063);
        form += haze * signal * bands * exp(-range*.162) * .37;
        float transfer = smoothstep(.30,.46,age) * (1-smoothstep(.52,.66,age));
        form += terrain * transfer * exp(-abs(p.y-.47+.14*sin(p.x*2))*4.8) * .23;
    }
    else if (branch == 7)
    {
        float ridge = -.92+.33*sin(p.x*.73+.48)+.21*cos(p.x*1.52);
        form += terrain * SceneContour(p.y-ridge,.23) * .18;
        float2 ember = p-float2(-3.74,-1.28);
        float column = ember.x + .43*sin(ember.y*1.35-clock*1.59);
        float spark = exp(-abs(column)*1.77) * smoothstep(-.40,.37,ember.y) *
            (1-smoothstep(1.71,4.40,ember.y));
        form += SceneGrain(p*18+float2(sin(clock*.51),-clock*8.6)) *
            spark * .28 * smoothstep(.12,.31,age);
    }
    return saturate(form);
}
