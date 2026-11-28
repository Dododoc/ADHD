#ifndef UPPER_PROJECTION_HORIZON
#define UPPER_PROJECTION_HORIZON

// A shared horizon of moving dust bridges the last market frame and the camp sky.
float PassageDots(float2 uv, float clock)
{
    float ridge = .32+.073*sin(uv.x*5.8+clock*.16)+.031*sin(uv.x*11-clock*.23);
    float2 paper = float2(uv.x*1.77778, uv.y-ridge);
    float2 cell = paper*193+float2(-clock*1.10,clock*.19);
    float2 id = floor(cell);
    float2 seed = frac(sin(float2(dot(id,float2(17.31,53.41)),dot(id,float2(61.73,24.37))))*43758.5453);
    float radius = length(frac(cell)-(.2+.6*seed));
    float dust = (1-smoothstep(.10,.26,radius))*smoothstep(.54,.95,seed.x);
    return dust*(.022+.39*exp(-abs(paper.y)*18))*(.72+.28*sin(clock*.59+seed.y*6.28));
}

#endif
