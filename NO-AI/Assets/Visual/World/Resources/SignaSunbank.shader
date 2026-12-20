Shader "Signa/Sunbank"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct Vary {
                float4 pos:SV_POSITION;
                float3 worldPos:TEXCOORD0;
                float4 color:COLOR;
                UNITY_FOG_COORDS(1)
            };
            Vary vert(float4 vertex:POSITION, float4 color:COLOR)
            {
                Vary o;
                float3 p = mul(unity_ObjectToWorld,vertex).xyz;
                p.x += color.a * .042 * sin(2.5*p.x + 1.9*p.z + 1.5*_Time.y);
                o.worldPos=p;
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.color=color;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Vary i):SV_Target
            {
                float3 p=i.worldPos;
                if(p.z < -11 && p.y>4.20){
                    float fade=smoothstep(1.65,3.25,distance(p,_WorldSpaceCameraPos.xyz));
                    clip(fade-.001-.998*frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837)))));
                }
                float3 normal=normalize(cross(ddy(p),ddx(p)));
                float3 light=normalize(UnityWorldSpaceLightDir(p));
                float sun=saturate(dot(light,normal));
                float2 q=p.xz+p.y*float2(.46,-.31);
                float shadePattern=sin(4*q.x+sin(3*q.y+.26*_Time.y))+sin(4.1*q.y+q.x);
                float canopy=lerp(.45,1,smoothstep(-.7,.5,shadePattern));
                float3 indirect=lerp(float3(.38,.48,.52),float3(.68,.77,.81),normal.y*.5+.5);
                float3 c=i.color.rgb*(indirect+_LightColor0.rgb*(.12+.54*sun)*canopy);
                c*=.78+.22*smoothstep(2,2.75,p.y);
                c+=i.color.a*canopy*float3(.058,.055,.025);
                if(p.z>25.0){
                    float sheen=smoothstep(.32,.87,shadePattern*.34+.5);
                    c+=float3(.15,.20,.22)*sheen*saturate(normal.y)*smoothstep(.26,.29,i.color.g);
                    c=lerp(c,float3(.61,.68,.72),.12+.36*smoothstep(26,67,p.z));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                UNITY_APPLY_FOG(i.fogCoord,c);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
