Shader "Hidden/Signa/RouteText"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            // Only the visible ink blends over the opaque scene. Transparent
            // texels between letters must never occlude another world object.
            ZTest LEqual
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct Interpolators
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 tint : COLOR;
                UNITY_FOG_COORDS(1)
            };

            Interpolators vert(float4 position : POSITION, float2 uv : TEXCOORD0, fixed4 color : COLOR)
            {
                Interpolators o;
                o.pos = UnityObjectToClipPos(position);
                o.uv = uv;
                o.tint = color * _Color;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            fixed4 frag(Interpolators i) : SV_Target
            {
                fixed4 ink = i.tint;
                ink.a *= tex2D(_MainTex,i.uv).a;
                UNITY_APPLY_FOG(i.fogCoord,ink);
                return ink;
            }
            ENDCG
        }
    }
    Fallback Off
}
