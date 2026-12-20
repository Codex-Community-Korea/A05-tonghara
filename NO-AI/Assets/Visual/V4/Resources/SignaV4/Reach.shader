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
                float3 world = mul(unity_ObjectToWorld,vertex).xyz;
                o.p = world.xz - _Circle.xy;
                // Clear deck trim and stop paint without raising the projected footprint.
                float3 ray = _WorldSpaceCameraPos.xyz - world;
                float bias = min(.08, .034 / max(.001, ray.y));
                float3 towardEye = lerp(ray*bias, float3(0,0,0), unity_OrthoParams.w);
                o.pos = UnityWorldToClipPos(world + towardEye);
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
                float aa = clamp(.58*fwidth(d),.001,.022);
                bool openKey = _Circle.w > 1.5;
                bool available = _Circle.w > .5 && !openKey;
                float phase = atan2(p.x,-p.y+1e-7)*6.36619772;
                float gap = (abs(frac(phase+.5)-.5)-.326)*r*.15707963;
                // Center every state on the same physical boundary.
                float stroke = abs(d) - max(.024, 1.18*aa);
                if (openKey)
                {
                    stroke = max(abs(abs(d)-.035)-max(.014,aa), gap);
                    // Both labels stay inside the arc, clear of the center and stop line.
                    float2 q = p - float2(p.x < 0 ? -.75*r : .75*r, -.17*r);
                    stroke = min(stroke,1.32*keyUp(q/1.32));
                }
                else if (!available) stroke = max(stroke,gap);
                float edge = max(.019,2.1*aa);
                float coverage = 1-smoothstep(-aa,aa,stroke-edge);
                float core = 1-smoothstep(-aa,aa,stroke);
                clip(coverage-.005);
                half grey = available ? .98 : (openKey ? .85 : .80);
                half rim = .075;
                #ifndef UNITY_COLORSPACE_GAMMA
                    grey = GammaToLinearSpace(half3(grey,grey,grey)).r;
                    rim = GammaToLinearSpace(half3(rim,rim,rim)).r;
                #endif
                half intensity = lerp(rim,grey,core);
                half4 result = half4(intensity,intensity,intensity,coverage*lerp(.97,.99,core));
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
