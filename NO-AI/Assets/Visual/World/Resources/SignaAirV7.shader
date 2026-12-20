Shader "Signa/HighAirV7"
{
    Properties
    {
        [HideInInspector] _Wood ("Woodland", Float) = 0
        _Density ("Extinction per metre",Float) = .013
        _Horizon ("Air",Color) = (.76,.82,.85,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "DisableBatching"="True" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite Off ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Density, _Wood;
            float4 _Horizon;
            struct Air { float4 pos : SV_POSITION; half4 tint : TEXCOORD0; };
            // Direct depth tests work for opaque geometry without a ShadowCaster
            // pass. The interpolated air colour needs no screen or depth copies.
            Air vert(float4 vertex : POSITION, float2 layer : TEXCOORD0)
            {
                Air o;
                float3 eye = float3(vertex.xy / float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11),-1);
                float3 ray = mul((float3x3)UNITY_MATRIX_I_V,eye);
                float3 d = normalize(ray);
                float distanceEye = layer.x;
                float3 p = _WorldSpaceCameraPos + ray*distanceEye;
                float drift = sin(dot(p.xz,float2(.224,.126))+.034*_Time.y)
                            + .51*sin(dot(p.xz,float2(-.153,.407))-.041*_Time.y);
                float ground = exp2(-.34*abs(p.y-.52+.38*drift));
                float canyon = smoothstep(1,13,-p.y+1.6*drift);
                float lens = pow(saturate(dot(d,normalize(float3(-.22,.22,1)))),18);
                float up = smoothstep(.08,.65,d.y);
                float3 air = lerp(_Horizon.rgb,float3(.433,.551,.648),up);
                air += float3(.045,.044,.034)*lens + float3(.035,.045,.042)*ground;
                // Cool the lower air, keeping the opening above the procession warm.
                air += float3(-.144,-.081,-.026)*canyon;
                air -= float3(.062,.038,.012)*(1-lens)*(1-up)*(1-canyon);
                float coefficient = (.89+1.03*ground+.54*canyon)*(1-.38*up);
                // Keep the near field clear and concentrate cool mist below the spans.
                coefficient *= lerp(.48,1.12,smoothstep(8,43,distanceEye))
                             + canyon*(.26+.21*drift);
                coefficient *= 1-.23*lens*smoothstep(.04,.18,d.y);
                // In the upper sky, reduce extinction only beyond the foreground
                // skyline. Nearer building edges keep the same depth response.
                float high = smoothstep(.06,.35,d.y)*smoothstep(28,74,distanceEye);
                coefficient *= 1-.60*high;
                air -= float3(.057,.066,.067)*lens*smoothstep(.02,.21,d.y);
                // Fade distant skyline detail beyond the first trees. No extra air layers.
                float veil = _Wood*smoothstep(10,32,distanceEye)*(1-smoothstep(.28,.75,d.y));
                coefficient *= 1+veil*(.83+.10*drift);
                air = lerp(air,float3(.714,.79,.738)+.043*ground,veil*.68);
                float tau = _Density*layer.y*coefficient*min(1.24,length(ray));
                o.pos = mul(UNITY_MATRIX_P,float4(eye*distanceEye,1));
                o.tint = half4(air,1-exp2(-1.442695*tau));
                return o;
            }
            half4 frag(Air i) : SV_Target { return i.tint; }
            ENDCG
        }
    }
}
