Shader "Hidden/Capstone/ThoughtWeave" {
 Properties { _MainTex("Ink",2D)="white"{} }
 SubShader { Pass {
 Cull Off ZTest Always ZWrite Off Blend One One
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Clearances[14]; int _WordCount; float _ClearanceWeight;
 struct Ink { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float strength:TEXCOORD1; float2 paper:TEXCOORD2; };
 Ink Vert(appdata_full v) {
    Ink o;
    o.pos=float4(v.vertex.xy/float2(800,450)-1,0,1);
    #if UNITY_UV_STARTS_AT_TOP
    o.pos.y=-o.pos.y;
    #endif
    o.paper=v.vertex.xy/float2(1600,900); o.uv=v.texcoord.xy; o.strength=v.color.a; return o;
 }
 half4 Frag(Ink i):SV_Target { float room=1;
    [loop] for(int j=0;j<_WordCount;j++) {
        float2 edge=(abs(i.paper-_Clearances[j].xy)-_Clearances[j].zw)*float2(1600,900);
        room=min(room,smoothstep(-2,11,max(edge.x,edge.y)));
    }
    half v=tex2D(_MainTex,i.uv).r*i.strength*lerp(1,lerp(.13,1,room),_ClearanceWeight);return half4(v,v,v,1); }
 ENDHLSL
 } }
}
