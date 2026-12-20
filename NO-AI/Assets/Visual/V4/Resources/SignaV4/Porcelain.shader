Shader "Signa/V4/Porcelain"
{
    Properties
    {
        [PerRendererData] _Focus ("Approach", Range(0,1)) = 0
        [PerRendererData] _Signal ("Shell signal", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            half _Focus;
            half4 _Signal;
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
                float3 localPos : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            Interpolators vert(InputV4 v)
            {
                Interpolators o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = v.tint;
                o.localPos = v.vertex.xyz;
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
                // Compress direct sun before it washes the enamel and black optics together.
                half3 sky = clamp(ShadeSH9(half4(n,1)),half3(.28,.34,.40),half3(.63,.68,.73));
                half diffuse = saturate(dot(n,l)*.75+.25);
                half3 sun = max(_LightColor0.rgb,0);
                half3 direct = sun / (1 + .68*sun);
                half fresnel = 1-saturate(dot(n,v));
                half rim = smoothstep(.55,.97,fresnel);
                half shine = pow(saturate(dot(n,normalize(l+v))),48);
                half3 albedo = i.tint.rgb;
                // Keep the optic, graphite and metal intact on the little trainer.
                half enamel = smoothstep(.67,.89,albedo.r)*(1-i.tint.a);
                albedo = lerp(albedo,half3(.19,.82,.59),enamel*_Signal.z);
                half3 surface = albedo*(sky+.77*diffuse*direct)
                              + (.025+.13*albedo)*shine*direct;
                surface = min(surface,half3(.88,.91,.93));
                surface = lerp(surface,half3(.018,.032,.048),rim*.76);

                // The sensor remains red. Only the cool lamps and the inner collar signal access.
                half cool = step(.06,albedo.b-albedo.r);
                half3 lamp = albedo * lerp(.65,.32,cool);
                lamp = lerp(lamp,half3(.48,.96,1),cool*_Focus);
                half3 paint = lerp(surface,lamp,i.tint.a);
                float radius = length(i.localPos.xz);
                // Graphite lip on the upper outer bevel, including front-facing facets.
                float lip = smoothstep(.755,.770,radius)*smoothstep(.314,.325,i.localPos.y);
                paint = lerp(paint,half3(.024,.044,.059),.84*lip);
                float collar = 1-smoothstep(.010,.016,abs(radius-.534));
                collar *= 1-smoothstep(.019,.025,abs(i.localPos.y-.262));
                paint = lerp(paint,half3(.16,.84,.98),collar*_Focus);
                // Two narrow physical lights follow the existing porcelain bevel.
                // No billboard or additional silhouette obscures the socket or wires.
                float side = smoothstep(.713,.734,radius);
                float y = i.localPos.y;
                float rail = side*(1-smoothstep(.017,.031,abs(y-.244)));
                float lower = smoothstep(.679,.707,radius)*(1-smoothstep(.217,.231,y));
                float path = max(rail,lower*.77);
                half3 ice = half3(.073,.92,1.13);
                paint = lerp(paint,ice,path*_Signal.x);
                paint = lerp(paint,half3(.25,.97,.72),path*_Signal.z*.65);
                float lockBand = max(path,collar);
                paint = lerp(paint,half3(.74,1,.96),lockBand*_Signal.y);
                // The harness receiver has one small warm window. Only the
                // non-emissive ferrule inset has a half-alpha material ID.
                half socket = 1-step(.012,abs(i.tint.a-.502));
                half3 amber = lerp(surface,half3(1.05,.414,.081),_Signal.w);
                paint = lerp(paint,amber,socket);
                half4 result = half4(paint,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
