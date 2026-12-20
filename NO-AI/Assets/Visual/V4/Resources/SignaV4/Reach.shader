Shader "Signa/V4/Reach"
{
    Properties { _Circle ("Center XZ, radius and state", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float4 _Circle;
            struct Varyings {
                float4 pos : SV_POSITION;
                float2 p : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(vertex);
                o.p = mul(unity_ObjectToWorld,vertex).xz - _Circle.xy;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float bar(float2 p, float2 extent)
            {
                float2 d = abs(p)-extent;
                return max(d.x,d.y);
            }
            float keyUp(float2 p)
            {
                // Small E and up arrow, aligned with the shared +Z approach.
                float e = bar(p+float2(.104,0),float2(.011,.082));
                e = min(e,bar(float2(p.x+.065,abs(p.y)-.071),float2(.05,.011)));
                e = min(e,bar(p+float2(.074,0),float2(.04,.011)));
                p.x -= .067;
                float stem = bar(p,float2(.011,.08));
                float tip = max(abs(p.y+abs(p.x)-.078)-.014,abs(p.x)-.062);
                return min(e,min(stem,tip));
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.p;
                float r = _Circle.z;
                float d = length(p)-r;
                float aa = max(.001, .6*fwidth(d));
                bool openKey = _Circle.w > 1.5;
                bool available = _Circle.w > .5 && !openKey;
                float phase = atan2(p.x,-p.y+1e-7)*6.36619772;
                float gap = (abs(frac(phase+.5)-.5)-.292)*r*.15707963;
                float stroke = abs(d)-.019;
                if (openKey)
                {
                    stroke = max(abs(abs(d)-.027)-.010, gap);
                    stroke = min(stroke,keyUp(p-float2(.46,-.21-r)));
                }
                else if (!available) stroke = max(stroke,gap);
                float opacity = 1-smoothstep(-aa,aa,stroke);
                clip(opacity-.005);
                half grey = available ? .94 : (openKey ? .69 : .59);
                #ifndef UNITY_COLORSPACE_GAMMA
                    grey = GammaToLinearSpace(half3(grey,grey,grey)).r;
                #endif
                half4 result = half4(grey,grey,grey,opacity*(available ? .98 : .85));
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
