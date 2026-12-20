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
                    float alpha = (.035+.111*bank)*fade*smoothstep(1,5,-r.y);
                    alpha *= 1-smoothstep(42,92,length(r));
                    float shaft = pow(saturate(dot(normalize(r),normalize(float3(.26,-.33,1)))),6);
                    float3 fog = _Mist.rgb*float3(.88,.951,.996)
                               + (.022+.075*shaft)*float3(.88,.97,1);
                    return float4(fog,alpha);
                }

                float3 d = normalize(i.ray);
                float2 uv = d.xz/(.22+abs(d.y));
                uv.x += .004*_Time.y;
                float n = .65*haze(uv*1.9)+.25*haze(uv*4.8)+.10*haze(uv*12);
                float opening = smoothstep(.25,.76,n);
                float3 cloud = lerp(float3(.34,.445,.54),float3(.74,.814,.85),opening);
                cloud += .055*(n-.5);
                float3 sky = lerp(_Mist.rgb, cloud, smoothstep(.012,.32,d.y));
                sky = lerp(sky,float3(.65,.74,.78),smoothstep(.06,.69,-d.y));
                // Broad off-axis opening. The ring owns its own bright core.
                float mu = saturate(dot(d,normalize(float3(.115,.187,1))));
                float light = (.096*pow(mu,9)+.128*pow(mu,65))*(.59+.75*opening);
                return float4(saturate(sky + light*float3(1,.88,.66)),1);
            }
            ENDCG
        }
    }
}
