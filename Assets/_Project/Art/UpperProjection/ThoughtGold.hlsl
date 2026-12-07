#ifndef UPPER_PROJECTION_THOUGHT_GOLD_INCLUDED
#define UPPER_PROJECTION_THOUGHT_GOLD_INCLUDED

// Match the gold grain plates while keeping the value structure of eyes, fur and fine steam.
float3 ThoughtGold(float3 rgb)
{
    #ifndef UNITY_COLORSPACE_GAMMA
        rgb = LinearToGammaSpace(max(0,rgb));
    #endif
    float value = lerp(dot(rgb,float3(.25,.58,.17)),max(rgb.r,max(rgb.g,rgb.b)),.38);
    float3 tint = lerp(float3(1,.63,.43),float3(1,.80,.62),smoothstep(.10,.72,value));
    tint = lerp(tint,float3(1,.945,.84),smoothstep(.66,.99,value));
    // Ease the highlights into ivory so fine, densely drawn subjects keep their texture.
    float exposure = lerp(1.01,.84,smoothstep(.32,.97,value));
    float3 gold = saturate(value*exposure*tint);
    #ifndef UNITY_COLORSPACE_GAMMA
        gold = GammaToLinearSpace(gold);
    #endif
    return gold;
}

// Authored ink and the occlusion atlas both protect the foreground.
float3 BehindGold(float3 foreground,float3 ribbon)
{
    float intensity=max(foreground.r,max(foreground.g,foreground.b));
    return foreground+ribbon*(1-smoothstep(.01,.42,intensity));
}
#endif
