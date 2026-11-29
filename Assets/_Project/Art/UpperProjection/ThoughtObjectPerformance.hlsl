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

// Form-space coordinates refer to the printed dots. Field samples use projection viewport UV.
float4 MarketFormField(float2 paper)
{
    float2 uv = (paper-_OpeningFrame.xy)/max(.001,_OpeningFrame.zw-_OpeningFrame.xy);
    return ThoughtFlow(uv);
}

float EllipsoidCap(float2 p,float2 center,float2 axes)
{
    float2 q = (p-center)/axes;
    return sqrt(saturate(1-dot(q,q)));
}

float3 PhotoSurface(float branch,float4 dotData,float seed,float phase,float clock,float2 gaze,float4 current)
{
    float2 uv = dotData.xy;
    float back = step(.83,seed);
    float3 p = float3(uv,0);
    float viewAngle = .19*sin(clock*.39)+.24*gaze.x;
    if (branch == 6)
    {
        // A seated cat has overlapping volumes: chest in front of the haunch, head above the bib.
        float rump = EllipsoidCap(uv,float2(.005,-.19),float2(.208,.30));
        float bib = EllipsoidCap(uv,float2(.053,.028),float2(.155,.245));
        float face = EllipsoidCap(uv,float2(.057,.300),float2(.132,.144));
        float z = max(rump*.15,max(.019*bib+.144*bib,.189*face));
        // Keep both eyes and the muzzle on the forward facial plane.
        back *= 1-.91*face;
        float chest = bib*bib;
        float breath = sin(clock*1.43+.44*sin(clock*.48));
        p.z = z*(1-1.67*back) + .010*dotData.z;
        p.x += (uv.x-.045)*chest*.065*breath;
        p.z += .019*breath*chest;
        float head = smoothstep(.14,.27,uv.y);
        float attention = clamp(gaze.x*.25+current.x*.95,-.30,.30);
        float twitch = pow(max(0,sin(clock*.81+sin(clock*.34))),14);
        float ear = smoothstep(.362,.48,uv.y);
        p.xz = float2(.052,0)+Rotate(p.xz-float2(.052,0),head*(attention+.09*sin(clock*.69)));
        p.x += ear*twitch*(uv.x>.048 ? -.020 : .009);
        p.y += ear*twitch*(uv.x>.048 ? -.012 : -.003);
        float fur = smoothstep(.78,.97,frac(seed*31.7+phase*.21));
        float crest = .5+.5*sin(uv.y*18-uv.x*7-clock*2.1);
        float lift = fur*(.006+.009*crest+.020*current.w+.19*length(current.xy));
        p.xy += lift*float2(sign(uv.x-.035)*(.51+crest*.23),.33+.21*sin(phase));
        p.z += lift*(.55+.6*sin(phase));
        viewAngle += .10;
    }
    else if (branch == 4 || branch == 0)
    {
        float bowl = EllipsoidCap(uv,float2(0,-.012),float2(.54,.40));
        p.z = .16*bowl*(1-1.65*back)-.16*uv.y;
        float vapor = smoothstep(.08,.47,uv.y)*smoothstep(.70,.93,seed);
        p.xy += vapor*float2(.012*sin(clock*1.6+uv.y*11),.027*sin(clock+phase));
        p.x += vapor*current.x*.64;
    }
    else
    {
        // Slender objects move together; a paper corner can lift around a bound edge.
        float hinge = smoothstep(-.28,.58,uv.x);
        p.z = .045*(1-back*2)+.028*dotData.z+(branch == 5 ? .01 : .14)*hinge*hinge
              *sin(clock*1.07-uv.y*3+current.w);
        if (branch == 3) p.xy = float2(0,.43)+Rotate(p.xy-float2(0,.43),
            .065*sin(clock*.86)+.19*current.x);
    }
    // Keep the facial and bowl markings on the outer skin. Other grains
    // occupy the cavity between the back surface and that skin.
    float inside = smoothstep(.33,.90,dotData.z);
    float section = frac(seed*73.41+phase*.37);
    float marrow = smoothstep(.62,.90,section)*inside;
    float eyeDistance = length((uv-gaze*.52)*float2(1,.87));
    float wave = current.z+.48*current.w*sin(eyeDistance*22-clock*2.7);
    if(branch==6)
    {
        float features = EllipsoidCap(uv,float2(.055,.29),float2(.14,.125));
        marrow *= (1-.94*features);
        float2 spine = float2(.046+.023*sin(uv.y*6),uv.y*.91);
        p.xy = lerp(p.xy,spine,marrow*(.15+.28*section));
        float refill = .5+.5*sin(clock*.88-uv.y*8+phase);
        p.z = lerp(p.z,(section-.72)*.54+.056*refill+.072*wave,marrow);
        float side = sign(uv.x-.047);
        float cheek = exp2(-115*(uv.y-.253)*(uv.y-.253))*smoothstep(.055,.16,abs(uv.x-.047));
        float coat = smoothstep(.76,.96,frac(seed*47.8));
        float ripple = sin(13*uv.y+5*uv.x-clock*1.7)+2.4*wave;
        float release = coat*pow(.5+.5*sin(clock*1.08+phase-uv.y*6),3);
        p.x += side*(release*(.016+.067*cheek)+.017*wave*(1-marrow));
        p.y += release*(.012+.018*cheek)*ripple;
        p.z += coat*(.021*ripple+.033*current.w);
        // A small set of cheek grains describes whisker roots, shafts and tips in space.
        float whisker = smoothstep(.14,.25,uv.y)*(1-smoothstep(.26,.34,uv.y))
                      *smoothstep(.065,.13,abs(uv.x-.055))*step(.81,section);
        float whiskerRow = floor(seed*4);
        float whiskerU = frac(phase*.15915+seed*4.11);
        float3 shaft = float3(.055+side*(.061+.17*whiskerU),
            .238+.007*whiskerRow+whiskerU*(whiskerRow-.9)*.024,
            .128+.028*sin(whiskerU*3.1));
        shaft.y += whiskerU*whiskerU*(.010*sin(clock*2.1+whiskerRow)+.64*current.y);
        shaft.z += whiskerU*(.015*ripple+.066*wave);
        p = lerp(p,shaft,whisker);
        viewAngle += .17*sin(clock*.28)+.12*gaze.x;
    }
    else if(branch==4 || branch==0)
    {
        float rim = 1-smoothstep(-.23,.04,uv.y);
        float layers = floor(section*5)*.25;
        p.z = lerp(p.z,(layers-.53)*.31+.085*wave,marrow);
        float heat = smoothstep(-.14,.20,uv.y)*smoothstep(.75,.95,section);
        float cycle = frac(clock*(.12+.037*section)+seed);
        float excursion = sin(cycle*3.141593);
        excursion *= excursion;
        float curl = clock*.81+phase+cycle*6.28;
        p.y += heat*excursion*(.16+.21*section);
        p.x += heat*excursion*(.09*sin(curl)+1.54*current.x);
        p.z += heat*excursion*.11*cos(curl);
        // Ripples travel across the ingredients. The ceramic rim and the cool underside stay rigid.
        float steamBed=smoothstep(-.10,.18,uv.y)*EllipsoidCap(uv,float2(0,-.012),float2(.54,.40));
        float skinWave=sin(27*length((uv-float2(.025,.11))*float2(.86,1.24))-clock*2.4);
        p.z += steamBed*(.011+.048*current.w)*skinWave;
        p.y += (1-rim)*.017*wave;
        viewAngle += .13*sin(clock*.23);
    }
    p.xz = Rotate(p.xz,viewAngle);
    float pitch=.087*sin(clock*.31)+.11*gaze.y;
    if(branch==4 || branch==0) pitch-=.13+.06*sin(clock*.20);
    p.yz = Rotate(p.yz,pitch);
    p.xy /= max(.80,1-.60*p.z);
    if(branch==4 || branch==0)
    {
        // The bright rim and ingredients share a coherent projected skin.
        // A smaller population carries the cavities and the escaping steam.
        float skin = (1-marrow)*(1-smoothstep(.73,.94,section));
        p.xy = lerp(p.xy,uv+float2(.10*sin(viewAngle)*p.z,.028*p.z),skin*.63);
    }
    return p;
}

float3 StructuralPath(float branch,float3 source,float3 destination,float3 unposed,
                     float group,float phase,float seed,float t,float departing)
{
    if (t >= 1) return destination;
    if (t <= 0) return source;
    float4 current = MarketFormField(lerp(source.xy,destination.xy,t));
    float free = sin(t*3.141593);
    float3 p;
    if (branch == 2 && group < 12)
    {
        float brick = floor(frac(phase*73.751)*3);
        // Small groups find a common suspended block, align along a stud, then seat vertically.
        float order = lerp(brick,2-brick,departing);
        float acquire = smoothstep(.04+.055*order,.51+.063*order,t);
        float seat = smoothstep(.52+.078*order,.75+.083*order,t);
        float signX = brick == 1 ? -1 : 1;
        float3 offset = float3(signX*(1.3+.58*brick),1.2+.38*brick,(brick-1)*1.49);
        float3 held = destination+offset;
        p = lerp(source,held,acquire);
        p += free*(1-acquire)*float3(-.47*signX,.27,1.25);
        float slide = smoothstep(0,.67,seat);
        p.xz -= offset.xz*slide;
        p.y -= offset.y*smoothstep(.39,1,seat);
        p.y += .10*sin(seat*3.141593)*sin(seat*6.283185);
        // Blocks part along their own sockets, maintaining their spacing
        // until late in the reverse journey when the letters take over.
        float unlock = free*departing;
        p += unlock*float3(signX*(.86+brick*.43),.48+brick*.32,-signX*(.72+.33*brick));
        p.xy += current.xy*free*(3.1-2.5*acquire);
    }
    else if (branch == 7 && group < 12)
    {
        // The ridgeline pitches first, canvas pays out from it, and the guy lines pull taut last.
        float crossPanel = saturate(abs(unposed.x-.65)*.46);
        float along = saturate((1.2-unposed.z)/2.70);
        float order = group == 4 ? .78 : (.18+.48*crossPanel+.24*along);
        float pitch = smoothstep(.08+.16*along,.52+.12*along,t);
        float taut = smoothstep(.38+.22*order,.69+.26*order,t);
        float3 gathered = float3(.65+.12*(unposed.x-.65),1.62-.17*along,unposed.z);
        p = lerp(lerp(source,gathered,pitch),destination,taut);
        float fold = sin(taut*3.141593);
        p += fold*float3(.33*sin(along*8+crossPanel*4),
              -.74*crossPanel-.19*cos(along*7), .61*sin(crossPanel*5-along*9));
        p.xy += current.xy*(2.1*free+fold);
        p.y -= departing*free*(.33+.98*crossPanel);
        p.z += departing*free*.84*sin(along*4);
    }
    else
    {
        float drift = smoothstep(.12+.08*seed,.68+.21*seed,t);
        p = lerp(source,destination,drift);
        p += free*float3(.74*sin(unposed.y*1.1+phase*.11),
            group == 13 ? -.82 : .36,1.22*sin(unposed.x*.73+group));
        p.xy += current.xy*free*2.5;
    }
    // Structural pieces traverse the depth sheets before locking. Preserve the shared
    // landing position of each stud and the rigging points at the ends of the canvas.
    if (branch==2 || branch==7)
    {
        float u=frac(phase*.159155);
        float2 sheet=BirthSheet(seed,u,branch,_Time.y,0,departing);
        float lifted=smoothstep(0,.25,t)*(1-smoothstep(.25,.58,t));
        float3 bank=float3(sheet*6,(frac(seed*29.73+u*.47)-.5)*5);
        p=lerp(p,bank,lifted*.80);
    }
    return p;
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
            float height = saturate((model.y+1.48)*.65);
            float4 air = MarketFormField(model.xy);
            float plume = clock*2.6-height*6.7+.72*sin(clock*1.13+model.z*4);
            float ember = step(.86,seed);
            float life = frac(clock*(.24+.13*seed)+phase*.159155);
            model.x += height*(.21*sin(plume)+1.7*air.x)+ember*life*(.31*sin(phase)+2.1*air.x);
            model.z += height*.25*cos(plume*.74+model.z*5)+ember*.46*life*cos(phase);
            model.y += ember*life*(1.13+.78*seed);
            light *= (.74+.25*sin(plume+model.z*4))*lerp(1,sin(life*3.141593),ember);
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
        float2 joint = float2(-1.53,-1.14+.86*member);
        float4 field = MarketFormField(joint);
        float touch = ProjectionContact(length(_MarketPointer.xy-joint),1.55)*_MarketPointer.z;
        float seating = smoothstep(.24,.79,.5+.5*sin(clock*.73-member*2.5));
        float lift = (touch*.58+field.w*.52+.24*seating)*smoothstep(.2,1.6,member);
        model.z += lift*(.39+.18*member);
        model.xz = float2(joint.x,0)+Rotate(model.xz-float2(joint.x,0),lift*(member-1)*.32);
        model.xy += float2(field.x*(.55+.31*member),lift*.58+field.z*.12*member);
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
            float u = saturate(abs(model.x-.65)/(2.28-.46*saturate((1.19-model.z)/2.68)));
            float v = saturate((1.19-model.z)/2.68);
            float panel = sin(3.141593*u)*(.45+.55*sin(3.141593*v));
            // Seams transmit a wave along the sheet. Ridge, pegs and hem remain load-bearing.
            float4 field = MarketFormField(model.xy);
            float side = group == 1 ? 1 : -1;
            float forcing = clock*2.10-v*6.8-u*3.2+.73*sin(clock*.76-v*4);
            float flutter = sin(forcing)+.32*sin(forcing*1.72+u*4);
            float grip = ProjectionContact(length(model.xy-_MarketPointer.xy),1.7)*_MarketPointer.z;
        float tentWave = .34*field.z+.12*field.w*sin(8*u+5*v-clock*2.2)-.28*grip;
        model.z += panel*tentWave;
        float displacement = panel*(.14*flutter+1.81*field.x+.42*field.z+.19*field.w*sin(forcing+u*7));
            model += float3(side*.68,.38,.58)*displacement;
            light *= .92+.16*panel*cos(forcing)+.19*abs(displacement);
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
