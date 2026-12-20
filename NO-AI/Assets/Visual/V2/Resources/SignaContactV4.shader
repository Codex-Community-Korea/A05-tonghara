Shader "Signa/ContactV4"
{
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            Blend Zero SrcColor
            ColorMask RGB
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct Input {
                float4 pos:POSITION;
                float4 patchUV:TEXCOORD0;
                float4 tint:COLOR;
            };
            struct Pixel {
                float4 clipPosition:SV_POSITION;
                float4 patchUV:TEXCOORD0;
                half2 falloff:TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            Pixel vert(Input v)
            {
                Pixel o;
                o.clipPosition=UnityObjectToClipPos(v.pos);
                o.patchUV=v.patchUV;
                o.falloff=v.tint.rg;
                UNITY_TRANSFER_FOG(o,o.clipPosition);
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                float2 edge=max(abs(i.patchUV.xy)-i.patchUV.zw,0);
                float t=saturate(length(edge)/max(.01,i.falloff.x));
                // A tight occlusion at the bearing and a much softer outer falloff.
                half penumbra=(1-t)*(1-t);
                half ao=i.falloff.y*penumbra*(.48+.52*penumbra*penumbra);
                half4 transmission=half4(1-ao*half3(1,.955,.894),1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord,transmission,half4(1,1,1,1));
                return transmission;
            }
            ENDCG
        }
    }
}
