Shader "Hidden/UpperProjection/Survey Habitat Mesh"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend SrcAlpha One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "../SurveyHabitatGrain.hlsl"
            struct MeshGrain
            {
                float4 position:POSITION;
                float4 cornerRadius:TEXCOORD0;
                float4 ink:TEXCOORD1;
                float4 behaviour:TEXCOORD2;
                float4 ellipse:TEXCOORD3;
            };
            Vary vert(MeshGrain v)
            {
                Grain g;
                g.position=v.position.xyz; g.radius=v.cornerRadius.z;
                g.ink=v.ink; g.behaviour=v.behaviour; g.ellipse=v.ellipse;
                return ProjectGrain(g,v.cornerRadius.xy);
            }
            ENDCG
        }
    }
}
