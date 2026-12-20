Shader "Signa/RoadPaintV4"
{
    SubShader
    {
        Tags { "Queue"="Geometry+6" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct Vertex { float4 pos:POSITION; };
            struct Pixel
            {
                float4 clipPosition : SV_POSITION;
                float2 ground : TEXCOORD0;
                float2 local : TEXCOORD1;
                float2 scale : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            Pixel vert(Vertex v)
            {
                Pixel o;
                // The road is level. Collapse vertical side faces, leaving one top
                // plane just above the base of each original route paint primitive.
                float3 ws=mul(unity_ObjectToWorld,float4(v.pos.x,-.5,v.pos.z,1)).xyz;
                ws.y+=.0009;
                o.clipPosition=UnityWorldToClipPos(ws);
                o.ground=ws.xz;
                o.local=v.pos.xz;
                o.scale=float2(length(mul((float3x3)unity_ObjectToWorld,float3(1,0,0))),
                               length(mul((float3x3)unity_ObjectToWorld,float3(0,0,1))));
                UNITY_TRANSFER_FOG(o,o.clipPosition);
                return o;
            }
            float grain(float2 a)
            {
                float3 p=frac(a.xyy*float3(.117,.131,.193));
                p+=dot(p,p.zxy+29.3);
                return frac((p.x+p.z)*p.y);
            }
            float flecks(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(grain(cell),grain(cell+float2(1,0)),f.x),
                    lerp(grain(cell+float2(0,1)),grain(cell+1),f.x),f.y);
            }
            half4 frag(Pixel i):SV_Target
            {
                float2 p=i.ground;
                float2 edge=(.5-abs(i.local))*i.scale;
                float dist=min(edge.x,edge.y);
                float2 pixel=fwidth(p);
                float aa=max(.001,max(pixel.x,pixel.y));
                float large=flecks(p*3.14);
                float fine=(flecks(p*46)-.5)*(1-smoothstep(.011,.047,aa));
                float breaks=flecks(p*11.31+.41*large)+fine*.41;
                float peel=.58*large+.42*breaks;
                float patch=dist-(.005+.029*saturate(.83-breaks));
                float alpha=smoothstep(-aa*.4,aa*.5,patch);
                alpha*=smoothstep(.245,.418,peel+.175*fine-.121*(1-smoothstep(.0,.07,dist)));
                float pool=smoothstep(.59,.77,flecks(p*1.55)+fine*.25);
                float3 toLight=UnityWorldSpaceLightDir(float3(p.x,0,p.y));
                float elevation=toLight.y*rsqrt(max(dot(toLight,toLight),1e-12));
                float3 light=.31+.63*unity_AmbientSky.rgb+
                    .54*saturate(elevation)*_LightColor0.rgb;
                float3 pigment=float3(.629,.622,.558)*light*(.86+.23*large+.15*fine);
                UNITY_APPLY_FOG(i.fogCoord,pigment);
                return half4(pigment,alpha*(.81-.33*pool));
            }
            ENDCG
        }
    }
}
