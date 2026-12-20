Shader "Signa/SoleV2"
{
    SubShader
    {
        Tags { "Queue"="Transparent-55" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SignaStrideV2.cginc"
            float _Unveil;
            float4 _NorthSeam;
            struct Shoe {
                float4 pos:SV_POSITION;
                float4 profile:TEXCOORD0;
                float2 floor:TEXCOORD1;
            };
            Shoe vert(float4 vertex:POSITION,float4 gait:TEXCOORD0,float2 uv:TEXCOORD1)
            {
                Shoe o;
                float3 p=mul(unity_ObjectToWorld,vertex).xyz;
                NorthStep stepper=northStep(gait.x,gait.y,gait.z);
                p.z+=stepper.z-gait.x;
                float weight=stepper.visibility*smoothstep(14.9,18.8,_Unveil);
                if(abs(gait.z)>.5)
                {
                    p.z+=stepper.reach;
                    weight*=.74-.63*stepper.lift;
                }
                else weight*=.38;
                o.profile=float4(uv,weight,abs(gait.z));
                o.floor=p.xz-_NorthSeam.xz;
                o.pos=UnityWorldToClipPos(p);
                return o;
            }
            half4 frag(Shoe i):SV_Target
            {
                float2 q=i.profile.xy;
                float r2=dot(q,q);
                float shade=exp2(-3.9*r2)*(1-smoothstep(.6,1,r2));
                // Broken reflection on the long rear penumbra, solid just under the sole.
                float ripple=.78+.22*sin(i.floor.y*46+sin(i.floor.x*21));
                float weight=i.profile.z*lerp(ripple,1,i.profile.w);
                weight*=smoothstep(.002,.068,i.floor.y)*(1-smoothstep(26,51,i.floor.y));
                return half4(.034,.054,.065,shade*weight);
            }
            ENDCG
        }
    }
}
