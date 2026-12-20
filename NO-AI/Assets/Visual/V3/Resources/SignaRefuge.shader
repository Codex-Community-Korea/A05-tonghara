Shader "Hidden/Signa/Refuge"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Clock, _Wave, _Locked, _Receive;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 color:TEXCOORD0;
                float3 world:TEXCOORD1;
                float kind:TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            v2f vert(float4 vertex:POSITION,float4 color:COLOR)
            {
                v2f o;

                float k=floor(color.a*255+.5);
                if(k>=5 && k<=15){
                    float strength=.13+.87*abs(sin(_Clock*6.2+k*.22))*(.76+.24*cos(k*2.3+_Clock*8));
                    vertex.y=.259+(vertex.y-.259)*strength;
                }
                float3 p=mul(unity_ObjectToWorld,vertex).xyz;
                float sway=sin(1.67*_Clock+p.z*1.75+p.x+sin(_Clock*.7+p.x*2.6));
                if(k==1){
                    p.x+=.036*sway*saturate((p.y-2)*2.4);
                    p.z+=.016*cos(_Clock*1.34+p.x*2.1);
                }
                if(k==4) p.xy+=.135*float2(sin(p.x*5+_Clock),cos(p.z*5+_Clock));
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.world=p;
                o.color=color.rgb;
                o.kind=k;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 p=i.world, c=i.color;
                // The R2 interior beam and R4 gable can cross the camera boom.
                // Fade just the overhead boards, retaining jambs and collision geometry.
                if (p.y>4.49 && p.z>-19.47 && p.z<-18.27 && abs(p.x)<1.94)
                {
                    float nearBeam = 1-smoothstep(2.05,2.65,abs(_WorldSpaceCameraPos.z+18.95));
                    float highEye = smoothstep(3.98,4.34,_WorldSpaceCameraPos.y);
                    float trim = 1-smoothstep(1.48,1.94,abs(p.x));
                    float noise = frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837))));
                    clip(1.0-nearBeam*highEye*trim-(.001+.999*noise));
                }
                float garden=1-smoothstep(-15,-8.8,p.z);
                float shade=sin(p.z*4.5-p.x*3.3+sin(p.z*3.8+p.x*4.3+_Clock*.43));
                float sun=smoothstep(-.25,.27,shade+sin(1.65*p.x+p.z*3.5));
                float pool=smoothstep(-22,-19,p.z)*(1-smoothstep(-15,-9,p.z));
                float warmth=pool*(.28+.72*sun);
                float ground=1-smoothstep(2.05,2.4,p.y);
                float edge=smoothstep(1.04,1.65,abs(p.x));
                c*=1-ground*edge*.26;
                c*=lerp(float3(.87,.96,1),float3(1,.98,.89),garden);
                c+=c*float3(.36,.28,.12)*warmth;
                float inside=1-smoothstep(-19.85,-18.81,p.z);
                c*=lerp(float3(1,1,1),float3(.73,.83,.87),inside*.88);
                float wave=_Wave*46-(26-p.z);
                if(p.z<0){
                    c+=float3(1,.49,.12)*exp(-wave*wave*.35);
                    float gray=dot(c,float3(.23,.66,.11));
                    c=lerp(c,gray*float3(.55,.78,.92),.78*max(_Locked,smoothstep(0,1,wave)));
                }
                if(abs(i.kind-2)<.4)c=i.color*(.82+.44*pow(abs(cos(_Clock*3.927)),6));
                if(_Locked>.5 && p.x>5.17 && abs(p.y-3.8)<.18 && abs(p.z+15)<.35)c=i.color;
                if(i.kind>=5)c=lerp(float3(.79,.90,.92),float3(1,.61,.18),_Receive);
                if(i.kind>15.5)c=lerp(float3(.8,.93,.95),float3(1,.79,.37),_Receive);
                float3 d=p-float3(1.125,3.21,-19.968);
                if(i.kind<5)c+=_Receive*float3(.72,.24,.035)*exp(-dot(d,d)*690);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                float4 result=float4(c,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
