Shader "Signa/TwinTether"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        ZWrite On ZTest LEqual Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct Vertex { float4 pos : POSITION; float4 color : COLOR; };
            struct Pixel { float4 pos : SV_POSITION; float4 color : COLOR; float eye : TEXCOORD0; UNITY_FOG_COORDS(1) };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.eye=-UnityObjectToViewPos(v.pos.xyz).z;
                o.color=v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb=GammaToLinearSpace(o.color.rgb);
                #endif
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(Pixel i) : SV_Target
            {
                clip(i.eye-.42);
                fixed4 c=i.color;
                UNITY_APPLY_FOG(i.fogCoord,c);
                // Preserve the black core and amber catch inside the follow boom.
                return lerp(i.color,c,smoothstep(4.0,14.0,i.eye));
            }
            ENDCG
        }
    }
}
