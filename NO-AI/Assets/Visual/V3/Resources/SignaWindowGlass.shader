Shader "Hidden/Signa/WindowGlass"
{
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct WindowVertex {
                float4 pos : SV_POSITION;
                float3 ws : TEXCOORD0;
                float2 wood : TEXCOORD1;
                float3 facing : TEXCOORD2;
            };
            WindowVertex vert(float4 vertex:POSITION)
            {
                WindowVertex o;
                o.pos=UnityObjectToClipPos(vertex);
                o.ws=mul(unity_ObjectToWorld,vertex).xyz;
                o.wood=vertex.xy;
                o.facing=UnityObjectToWorldDir(float3(0,0,1));
                return o;
            }
            float4 frag(WindowVertex i):SV_Target
            {
                float3 view=normalize(i.ws-_WorldSpaceCameraPos);
                float dotView=dot(view,i.facing);
                float interior=smoothstep(.08,.63,dotView);
                float side=abs(i.facing.x);
                float sky=smoothstep(-.024,.156,view.y);
                float glow=exp(-dot(view.xy-float2(.357,.14),view.xy-float2(.357,.14))*11);
                float streak=sin(86*i.wood.x+2*sin(i.wood.y*4.7)+sin(17*i.wood.x));
                float3 light=lerp(float3(.67,.805,.866),float3(.944,.98,.986),glow);
                float edge=saturate(1-dotView*dotView);
                float scatter=.04+.444*sky+.056*glow+.006*streak+.036*edge;
                scatter=lerp(scatter,.071+.217*sky+.024*edge,side);
                // Grazing scatter through the canopy. The angle is shared
                // with the sill projection and remains in world coordinates.
                float shaft=i.ws.x-.492*i.ws.y+.184*(i.ws.z-3);
                float d=abs(shaft-.816);
                float veil=.075*exp(-d*d*18)+.059*exp(-abs(shaft-.54)*21);
                veil*=smoothstep(.683,2.299,i.ws.y)*(1-side);
                scatter+=veil;
                light+=veil*float3(.31,.24,.138);
                float alpha=lerp(.035,scatter,interior);
                #ifndef UNITY_COLORSPACE_GAMMA
                    light=GammaToLinearSpace(light);
                #endif
                return float4(light,alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
