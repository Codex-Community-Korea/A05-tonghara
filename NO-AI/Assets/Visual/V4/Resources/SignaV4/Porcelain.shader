Shader "Signa/V4/Porcelain"
{
    Properties { _Focus ("Approach", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            half _Focus;
            struct InputV4 {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tint : COLOR;
            };
            struct Interpolators {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tint : COLOR0;
                UNITY_FOG_COORDS(2)
            };
            Interpolators vert(InputV4 v)
            {
                Interpolators o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = v.tint;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.tint.rgb = GammaToLinearSpace(o.tint.rgb);
                #endif
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Interpolators i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(UnityWorldSpaceViewDir(i.world));
                half3 l = normalize(UnityWorldSpaceLightDir(i.world));
                half3 sky = max(ShadeSH9(half4(n,1)),half3(.26,.32,.38));
                half diffuse = saturate(dot(n,l)*.75+.25);
                half rim = pow(1-saturate(dot(n,v)),4);
                half shine = pow(saturate(dot(n,normalize(l+v))),64);
                half3 surface = i.tint.rgb*(sky+.68*diffuse*_LightColor0.rgb)
                              + .32*shine*_LightColor0.rgb + rim*half3(.11,.16,.19);
                half4 result = half4(lerp(surface,(1.05+.9*_Focus)*i.tint.rgb,i.tint.a),1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
