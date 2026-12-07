Shader "Hidden/UpperProjection/Survey Habitat Dots"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend SrcAlpha One
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../SurveyHabitatGrain.hlsl"
            StructuredBuffer<Grain> _Grains;
            Vary vert(uint index:SV_VertexID,uint instance:SV_InstanceID)
            {
                static const float2 corners[6]={float2(-1,-1),float2(-1,1),float2(1,1),float2(-1,-1),float2(1,1),float2(1,-1)};
                return ProjectGrain(_Grains[instance],corners[index]);
            }
            ENDCG
        }
    }
}
