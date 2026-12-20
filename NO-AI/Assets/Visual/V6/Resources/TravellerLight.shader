Shader "Signa/Traveller Light"
{
    Properties
    {
        _MainTex ("Fabric and complexion", 2D) = "white" {}
        _Color ("Pigment", Color) = (1,1,1,1)
        _Slot ("Material part", Float) = 0
        _Glossiness ("Finish", Range(0,1)) = 0.2
        _EmissionColor ("Beacon", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            float4 _Color;
            float _Slot;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 local : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                SHADOW_COORDS(5)
            };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.local=v.vertex.xyz;
                o.uv=v.texcoord;
                UNITY_TRANSFER_FOG(o,o.pos);
                TRANSFER_SHADOW(o)
                return o;
            }
            float bell(float f){return exp2(-f*f*1.44);}
            // Band-limited brush and thread marks. Fade at play distance.
            float thread(float x)
            {
                return sin(x) * (1-smoothstep(.65,2.95,fwidth(x)));
            }
            float3 fibre(float2 uv,float3 n,float3 v,float3 l,float s,float rim,float3 local)
            {
                float longAxis=uv.y;
                float strands=uv.x+.047*sin(longAxis*4.3+uv.x);
                float stripe=thread(strands*76+1.1*sin(strands*24.7))+thread(strands*149)*.52;
                float broad=.5+.5*thread(strands*24+.44*sin(strands*13.3));
                float light=dot(n,l);
                float3 base=lerp(float3(.066,.060,.078),float3(.162,.164,.204),s);
                float3 cool=float3(.31,.39,.5);
                float3 side=normalize(float3(.86,.5,-.24));
                float3 comb=mul((float3x3)unity_ObjectToWorld,float3(.13,.97,.15));
                float curve=dot(normalize(comb),n)+.055*stripe+.04*broad;
                float key=dot(n,side)*.5+.5;
                float reflected=bell((curve-.58)*5.28)*saturate(key*.86+.14);
                float peak=dot(n,normalize(v+float3(-.42,.9,-.13)));
                float roll=bell((peak-.705+.043*broad+.017*stripe)*6.7);
                float gloss=roll*(.073+.19*broad+.088*stripe)*(.5+.5*max(0,light));
                float sheen=bell((n.y-.59+.05*broad)*8.5)*(.09+.05*stripe);
                float edge=rim*(.45+.48*saturate(n.y+.42)+.16*broad);
                float border=smoothstep(.42,.91,rim)*(.22+.78*saturate(.45+n.y));
                float3 silk=lerp(cool,float3(.64,.75,.92),key);
                float lift=.048*(1-smoothstep(.09,.68,s));
                return (base+lift)*(.88+.112*broad+.068*stripe) + cool*(.58*gloss+.43*sheen+edge*.58)
                    + silk*(reflected*(.084+.082*broad+.046*stripe)+border*.46);
            }
            float3 eye(float2 uv)
            {
                float2 q=(uv-float2(.451,.566))*float2(5.22,2.86);
                float r=length(q);
                float rays=atan2(q.y,q.x);
                float fleck=thread(19*rays+4*r)+.46*thread(37*rays-6*r);
                float warm=saturate(.37-q.y*.76)*smoothstep(.55,.93,r);
                float iris=saturate(.29-.54*q.y+.058*fleck);
                float3 c=lerp(float3(.224,.161,.159),float3(.598,.424,.311),iris);
                c+=float3(.159,.124,.094)*warm;
                c=lerp(c,float3(.12,.087,.089),smoothstep(.75,1.02,r));
                float glimmer=bell((q.y-.16)*7)*saturate(.33+.66*abs(q.x));
                return c + glimmer*float3(.098,.13,.153);
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n=normalize(i.normal);
                float3 v=normalize(UnityWorldSpaceViewDir(i.world));
                float3 l=normalize(UnityWorldSpaceLightDir(i.world));
                float nl=dot(n,l);
                float shade=SHADOW_ATTENUATION(i);
                float s=saturate(.08+.23*saturate(.42+.58*n.y)+
                    (.38*smoothstep(-.24,.18,nl)+.32*saturate(nl))*shade);
                float rim=pow(1-saturate(dot(n,v)),3.7);
                float3 tex=tex2D(_MainTex,i.uv).rgb;
                float3 c=_Color.rgb*tex;
                float2 uv=i.uv;
                // Separate material draws keep this choice uniform across a triangle.
                if (_Slot==11)
                    c=fibre(uv,n,v,l,s,rim,i.local);
                else if (_Slot==12 || _Slot==13)
                {
                    float x=abs(i.local.x), y=i.local.y;
                    // Face shadows are tied to the eye sockets and the hair part,
                    // so the small features hold together as the camera turns.
                    float keySide=saturate(.53-.39*i.local.x/.082+.18*n.y);
                    float3 healthy=lerp(float3(.661,.466,.451),float3(.997,.843,.788),saturate(s*.64+keySide*.57-.08));
                    float blush=bell((x-.058)/.026)*bell((y-.116)/.014);
                    float socket=bell((x-.044)/.028)*bell((y-.150)/.012);
                    float nose=bell(x/.005)*bell((y-.117)/.022)+.74*bell((y-.09)/.004)*bell(x/.005);
                    float noseWing=bell((x-.011)/.006)*bell((y-.120)/.026);
                    float lower=bell((x-.043)/.024)*bell((y-.129)/.004);
                    float cheekBone=bell((x-.05)/.024)*bell((y-.121)/.0045);
                    float brow=smoothstep(.146,.174,y+.45*max(x-.031,0)-.017*bell((i.local.x+.029)/.021));
                    float3 shadeMap=_Slot==12 ? lerp(1,tex,.88) : float3(.853,.728,.712);
                    c=healthy*shadeMap;
                    c+=blush*float3(.037,-.022,-.013)-socket*float3(.114,.139,.125);
                    float fringe=smoothstep(.032,.073,x)*bell((y-.132)/.041);
                    float veil=bell((i.local.x-.039+(y-.155)*1.2)/.023)*bell((y-.155)/.025);
                    c-=fringe*float3(.074,.064,.057)+veil*float3(.064,.067,.065);
                    c*=float3(.971,.979,.995);
                    c-=brow*float3(.137,.136,.117)+noseWing*float3(.028,.032,.035);
                    c+=cheekBone*float3(.026,.023,.021)-lower*float3(.021,.029,.028);
                    c+=float3(.048,.057,.065)*nose+rim*float3(.095,.097,.135);
                }
                else if (_Slot==14) c=float3(.148,.106,.104)*(.82+.45*s);
                else if (_Slot==15) c=float3(.93,.858,.842)*tex*(.88+.18*s);
                else if (_Slot==16) c=eye(uv)*(.88+.20*s);
                else if (_Slot==17) c=float3(.121,.098,.112);
                else if (_Slot==18) c=float3(.99,.944,.849);
                else if (_Slot==19) c=float3(.542,.318,.279)*(.75+.26*s);
                else
                {
                    float stitch=thread(uv.x*372)*thread(uv.y*407);
                    float nap=thread(uv.x*167+1.7*sin(41.3*uv.y));
                    float cloth=1+.018*stitch+.010*nap;
                    if (_Slot==7)
                    {
                        c=lerp(float3(.148,.154,.185),float3(.282,.279,.309),s);
                        c*=tex*cloth;
                        c+=float3(.083,.109,.158)*rim;
                    }
                    else if (_Slot==3 || _Slot==4 || _Slot==20)
                    {
                        float a=abs(2*uv.x-1);
                        float diffuse=saturate(.58*s+.22+.2*saturate(.5-.46*i.local.x/.024));
                        float3 rose=lerp(float3(.576,.28,.265),float3(.98,.647,.625),diffuse);
                        float seam=bell((uv.y-.5)*12);
                        float edge=smoothstep(.69,.98,a);
                        float3 stain=rose-float3(.075,.074,.062)*(seam+.76*edge);
                        float gloss=bell((uv.y-.281)*13)*bell((uv.x-.536)*6.2);
                        c=stain+float3(.19,.191,.167)*gloss;
                        if (_Slot==3) c-=float3(.05,.048,.037);
                        if (_Slot==20) c=lerp(float3(.39,.188,.173),float3(.565,.311,.29),diffuse);
                    }
                    else
                    {
                        float3 natural=lerp(float3(.594,.61,.663),float3(.891,.868,.897),s);
                        float edgeLight=saturate(dot(n,normalize(float3(1,.38,-.11))));
                        float sideFold=bell((abs(i.local.x)-.139)/.032)*bell((i.local.y-.404)/.136);
                        float lightWrap=saturate(dot(n,normalize(float3(-.5,.65,-.42))));
                        c*=natural*cloth*float3(1.023,.979,.982);
                        c*=1-.154*sideFold;
                        c+=float3(.079,.089,.109)*lightWrap*(1-smoothstep(.28,.67,s));
                        c+=float3(.067,.075,.091)*pow(edgeLight,4);
                        c+=float3(.185,.195,.218)*rim*saturate(.65+n.y);
                    }
                }
                c*=lerp(float3(.93,.936,.95),float3(1,1,1),saturate(_LightColor0.rgb*.83));
                UNITY_APPLY_FOG(i.fogCoord,c);
                return float4(c,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    FallBack "Diffuse"
}
