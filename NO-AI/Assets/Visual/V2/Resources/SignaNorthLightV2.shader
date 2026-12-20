Shader "Signa/NorthLightV2"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite Off ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Unveil;
            struct LightSample { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float3 world:TEXCOORD1; };
            LightSample vert(float4 vertex:POSITION,float3 uv:TEXCOORD0)
            {
                LightSample o;
                o.pos=UnityObjectToClipPos(vertex);
                o.world=mul(unity_ObjectToWorld,vertex).xyz;
                o.uv=uv;
                return o;
            }
            half4 frag(LightSample i):SV_Target
            {
                float2 q=i.uv.xy;
                float r=dot(q,q);
                float profile=i.uv.z;
                float range=smoothstep(2,11,i.world.z-_WorldSpaceCameraPos.z);
                float edge=1-smoothstep(.57,1,r);
                float flight=smoothstep(3.45,7.3,_WorldSpaceCameraPos.y);
                float3 light=float3(.96,.984,.945);
                float alpha;
                if(profile>6.5)
                {
                    float drift=sin(i.world.x*.39+i.world.z*.172+_Time.y*.117);
                    float fingers=sin(i.world.z*1.37-i.world.x*.174+drift*.79-_Time.y*.156);
                    float mist=saturate(.66+.22*drift+.12*fingers)*edge;
                    float density=profile>7.5?.34:.215;
                    float soft=smoothstep(3,11,_WorldSpaceCameraPos.y-i.world.y);
                    return half4(.514,.638,.691,mist*density*soft*smoothstep(15,19,_Unveil));
                }
                if(profile>5.5)
                {
                    float pool=exp2(-1.91*r)*edge;
                    float gleam=exp2(-14*q.y*q.y-2.1*q.x*q.x)*edge;
                    float spill=(.172*pool+.079*gleam)*smoothstep(15.1,19,_Unveil);
                    return half4(.968,.657,.314,spill);
                }
                if(profile<.5)
                {
                    // Backlight is *behind* the moving view of the suspended vanes.
                    float opening=exp2(-5.64*r);
                    alpha=.408*exp2(-1.85*r)+.354*opening;
                    light=lerp(float3(.771,.845,.888),float3(1,.989,.911),opening);
                }
                else if(profile<1.5)
                {
                    light=float3(1,.988,.828);
                    float warm=exp2(-7.3*r);
                    float core=exp2(-92*r);
                    float filament=exp2(-1000*q.x*q.x-103*q.y*q.y);
                    // The slats split the light close to the source. Keep the
                    // envelope continuous and attenuate it beyond the metal.
                    float flute=.5+.5*cos(q.x*126);
                    float veil=exp2(-12*q.x*q.x-7*q.y*q.y);
                    alpha=.144*warm+.176*exp2(-30*r)+.48*filament+veil*(.046+.075*flute);
                    alpha+=flight*(.177*warm+.52*core+.31*exp2(-345*r));
                }
                else
                {
                    // In the air the bridge needs a crisp side silhouette.
                    float gust=.094*sin(i.world.x*.91+i.world.z*.29+_Time.y*.24)
                              +.042*sin(i.world.x*2.27-_Time.y*.19);
                    float height=q.y+gust;
                    float density=exp2(-3.3*q.x*q.x-5.4*height*height);
                    float strength=profile<2.5?.52:profile<3.5?.34:profile<4.5?.191:.126;
                    float bank=smoothstep(.17,.79,abs(q.x));
                    alpha=density*strength*(1-.74*flight)*(.88+.49*bank);
                    light=lerp(float3(.858,.922,.93),float3(.62,.717,.742),smoothstep(2,5,profile));
                }
                return half4(light,saturate(alpha)*edge*range*smoothstep(14,19,_Unveil));
            }
            ENDCG
        }
    }
}
