Shader "Signa/Overcast"
{
    Properties
    {
        [HideInInspector] _Mist ("Horizon", Color) = (.749,.820,.843,1)
        [HideInInspector] _Basin ("Lower air", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, Zero One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Mist;
            float _Basin;
            struct Sky { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            Sky vert(float4 v : POSITION)
            {
                Sky o;
                o.pos = UnityObjectToClipPos(v);
                o.ray = _Basin > .5 ? mul(unity_ObjectToWorld,v).xyz : v.xyz;
                return o;
            }
            float hashAir(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.11369,.13787));
                q += dot(q, q.yzx + 23.71);
                return frac((q.x + q.y) * q.z);
            }
            float haze(float2 p)
            {
                float2 a = floor(p), b = frac(p);
                b *= b*(3-2*b);
                return lerp(lerp(hashAir(a),hashAir(a+float2(1,0)),b.x),
                            lerp(hashAir(a+float2(0,1)),hashAir(a+1),b.x),b.y);
            }
            float4 frag(Sky i) : SV_Target
            {
                if (_Basin > .5)
                {
                    float3 p = i.ray;
                    float2 edge = abs(p.xz-float2(0,30));
                    float fade = 1-smoothstep(54,79,max(edge.x,edge.y));
                    float3 r = p - _WorldSpaceCameraPos;
                    float2 uv = p.xz*float2(.082,.128) + p.y*.17;
                    float bank = haze(uv + float2(_Time.y*.018,0));
                    float alpha = (.013+.235*smoothstep(.32,.85,bank)*bank)*fade*smoothstep(1,5,-r.y);
                    alpha *= 1-smoothstep(42,92,length(r));
                    float shaft = pow(saturate(dot(normalize(r),normalize(float3(-.22,-.33,1)))),6);
                    float3 fog = _Mist.rgb*float3(.714,.838,.949)
                               + (.022+.075*shaft)*float3(.88,.97,1);
                    return float4(fog,alpha);
                }

                float3 d = normalize(i.ray);
                // Slow upper cloud deck and a faster torn edge. Offset the
                // second octave across the first so no grid lines coincide.
                float2 uv = d.xz/(.46+abs(d.y));
                float2 wind = float2(.0031,-.0012)*_Time.y;
                float2 sheet = uv+wind;
                float broad = haze(sheet*2.76+float2(4.71,6.34));
                float2 warp = float2(.8*uv.x-.6*uv.y,.6*uv.x+.8*uv.y);
                float torn = haze(warp*8.15+wind*10+.55*broad);
                float grain = haze(sheet*23.4+1.16*torn);
                float vapour = .61*broad+.27*torn+.12*grain;
                float bank = smoothstep(.255,.686,vapour);
                float aperture = saturate(dot(d,normalize(float3(-.23,.49,1))));
                float gap = pow(aperture,22);
                float3 dark = float3(.202,.299,.408);
                float3 pearl = float3(.622,.721,.79);
                float3 cloud = lerp(dark,pearl,bank);
                float silver = 4*bank*(1-bank);
                cloud += float3(.56,.507,.417)*gap*(.88-.35*bank+.25*silver);
                cloud += float3(.052,.064,.078)*silver;
                cloud += .068*(grain-.5)+.057*(torn-.5);
                float3 sky = lerp(_Mist.rgb*float3(.88,.917,.947),cloud,smoothstep(.022,.218,d.y));
                sky = lerp(sky,float3(.524,.628,.707),smoothstep(.035,.56,-d.y));
                return float4(min(sky,float3(.947,.958,.963)),1);
            }
            ENDCG
        }
    }
}
