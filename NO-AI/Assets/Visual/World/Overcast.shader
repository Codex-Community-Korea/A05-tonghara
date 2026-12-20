Shader "Signa/Overcast"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Sky { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            Sky vert(float4 v : POSITION)
            {
                Sky o;
                o.pos = UnityObjectToClipPos(v);
                o.ray = v.xyz;
                return o;
            }
            float4 _Mist;
            float4 frag(Sky i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float3 c = lerp(_Mist.rgb, float3(.37,.61,.78), smoothstep(0,.72,d.y));
                c = lerp(c, float3(.24,.35,.42), smoothstep(0,.84,-d.y));
                float glow = pow(saturate(dot(d,normalize(float3(.66,.36,1)))),9);
                return float4(c + glow * float3(.22,.17,.095),1);
            }
            ENDCG
        }
    }
}
