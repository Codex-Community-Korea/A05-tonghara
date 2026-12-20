Shader "Signa/BootContact"
{
    SubShader
    {
        Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZTest LEqual ZWrite Off Cull Off
            Blend DstColor Zero
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V { float4 pos:POSITION; float2 sole:TEXCOORD0; float2 ray:TEXCOORD1; float4 load:COLOR; };
            struct F { float4 pos:SV_POSITION; float2 sole:TEXCOORD0; float2 ray:TEXCOORD1; half4 load:COLOR; };
            F vert(V v)
            {
                F o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.sole=v.sole; o.ray=v.ray; o.load=v.load;
                return o;
            }
            half4 frag(F i):SV_Target
            {
                float2 p=i.sole;
                float w=lerp(i.load.x,i.load.y,smoothstep(-.067,.067,p.y));
                float2 d=float2(p.x,max(abs(p.y)-.062,0));
                float r=dot(d,d);
                float contact=w*(.46*exp2(-305*r)+.19*exp2(-128*r));
                float span=max(.001,i.load.w);
                float t=saturate(i.ray.y/span);
                float width=.061+.065*t;
                float cast=exp2(-1.45*i.ray.x*i.ray.x/(width*width))*
                    smoothstep(-.072,.022,i.ray.y)*(1-smoothstep(.24,1,t))*saturate(span*12);
                float shade=contact*lerp(.82,1,i.load.z)+
                    .28*cast*i.load.z*(.65*i.load.x+.35*i.load.y);
                return half4(1-min(.72,shade)*half3(1,.965,.90),1);
            }
            ENDCG
        }
    }
}
