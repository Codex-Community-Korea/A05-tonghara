Shader "Signa/Relay"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        float _RelayActive;
        struct Input { float3 worldPos; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 p = mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
            float2 d = abs(p.xz);
            float edge = min(d.x,d.y);
            float3 steel = float3(.085,.15,.18);
            float3 china = float3(.72,.81,.82);
            float3 paint = lerp(china,steel,step(.425,edge));
            float top = step(.499,abs(p.y));
            float radius = length(p.xz);
            float band = step(.15,p.y)*step(p.y,.36);
            float vent = step(p.y,-.13)*step(-.32,p.y)*step(edge,.31)*step(.48,frac(p.y*27));
            paint = lerp(paint,steel,saturate(band+vent+step(.40,abs(p.y))));
            paint = lerp(paint,lerp(china,steel,step(.35,radius)),top);
            float lamp = lerp(step(abs(p.y-.258),.027)*step(edge,.39),
                step(abs(radius-.255),.026)+step(radius,.105),top);
            o.Emission = lamp * lerp(float3(1,.51,.09),float3(.28,1,.8),_RelayActive);
            o.Albedo = paint*(1-lamp);
            o.Smoothness = .25;
        }
        ENDCG
    }
}
