using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        internal void StairMouth(V centre,V size,V roof,V extent)
        {
            // Only the exposed part of the upper landing needs new grooves. Drawing
            // the whole slab would put two sets of grates through the existing roof.
            float end=centre.z+.5f*size.z, edge=roof.z+.5f*extent.z;
            float start=System.Math.Max(centre.z-.5f*size.z,edge+.009f);
            if(end-start<.09f)return;
            centre.z=(start+end)*.5f;
            size.z=end-start;
            IronLanding(centre,size);
        }

        internal void RoofFixings(V centre,V size)
        {
            // Four panels across both existing V7 decks. Narrow bevels and recessed
            // washers sit just proud of the surface, below the live interaction cues.
            float dx=size.x*.25f,dz=size.z*.25f;
            for(int i=0;i<4;i++) for(int j=0;j<4;j++)
            {
                V q=centre+new V((i-1.5f)*dx,0,(j-1.5f)*dz);
                float rise=.0018f+.0004f*((i+2*j)%3);
                if(i!=3)Box(q+new V(dx*.5f-.012f,rise,0),.011f,.0016f,dz-.096f,WetSteel|0x69716f);
                if(j!=3)Box(q+new V(0,rise,dz*.5f-.012f),dx-.096f,.0016f,.012f,WetSteel|0x5f6b6c);
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                {
                    if(i==0&&x<0 || i==3&&x>0 || j==0&&z<0 || j==3&&z>0)continue;
                    V lug=q+new V(x*(.5f*dx-.054f),.0031f,z*(.5f*dz-.054f));
                    Box(lug,.033f,.004f,.033f,0x313d40);
                    Box(lug+Y*.0024f,.021f,.003f,.021f,WetSteel|0x827f74);
                }
            }
        }

        internal void SurfaceWater(V p,V size)
        {
            // One horizontal steel panel per patch, inset on all sides. V7 retains
            // the dry deck, seams, contact shading and the curb under these patches.
            V pitch=new V(size.x/4,0,size.z/4);
            for(int i=0;i<4;i++)for(int j=0;j<4;j++)
            {
                V c=p+new V((i-1.5f)*pitch.x,.0014f,(j-1.5f)*pitch.z);
                V a=X*(pitch.x*.5f-.023f), b=Z*(pitch.z*.5f-.023f);
                Face(c-a-b,c-a+b,c+a+b,c+a-b,0xffffff);
            }
        }

        // Roof coordinates, before the Forest X/Z exchange.
        void RailFooting(V start,int sx,int sz,float length,float height,int accent)
        {
            V run=-Z*sz,outer=X*sx;
            V centre=start+run*(length*.5f);
            Box(centre+Y*.043f,.132f,.083f,length+.19f,Grout);
            Box(centre+Y*.092f,.149f,.021f,length+.212f,Iron);
            Box(centre+outer*.067f+Y*.066f,.009f,.023f,length+.11f,accent);
            for(int j=0;j<3;j++)
            {
                V q=start+run*(length*j*.5f);
                Box(q+Y*(height*.5f),.058f,height,.058f,Joint);
                Box(q+Y*.114f,.197f,.033f,.178f,Slate);
                Box(q+Y*.16f,.086f,.074f,.082f,Iron);
                for(int s=-1;s<=1;s+=2) Box(q+new V(.062f*s,.14f,-.045f*s),.025f,.018f,.024f,Chrome);
                if(j==1) continue;
                V knee=q+outer*.159f;
                Box(knee-Y*.236f,.078f,.488f,.109f,Joint);
                Box(knee+outer*.034f-Y*.183f,.033f,.22f,.164f,Iron);
                Box(knee+outer*.055f-Y*.131f,.02f,.041f,.05f,Oxide);
                MarketBeam(knee-Y*.45f,q-outer*.117f-Y*.83f,Z,.08f,.085f,Iron);
            }
        }

        void RelayHousing(V q)
        {
            Box(q+Y*.713f,.497f,.042f,.974f,Iron);
            Box(q+Y*.742f,.466f,.018f,.941f,Enamel);
            for(int s=-1;s<=1;s+=2)
            {
                V port=q-X*.237f+Z*(s*.221f);
                Box(port+Y*.358f,.027f,.559f,.404f,Enamel);
                Box(port+Y*.395f-X*.019f,.016f,.351f,.329f,Ink);
                for(int j=0;j<6;j++)
                    Box(port+Y*(.249f+j*.056f)-X*.038f,.041f,.023f,.309f,j==4?0x795743:Slate);
                Box(port-X*.021f+Y*.14f,.016f,.047f,.166f,s==1?Bone:Ochre);
                V socket=q+Z*(s*.34f);
                Tube(socket+Y*.73f,socket+Y*.802f,X,-Z,.067f,Joint);
                Tube(socket+Y*.80f,socket+Y*.84f,X,-Z,.044f,Oxide);
                Box(socket+X*.26f+Y*.22f-Z*(s*.05f),.036f,.092f,.038f,Chrome);
            }
            Tube(q+Y*.75f,q+Y*1.84f,X,-Z,.031f,Slate);
            Tube(q+Y*.75f,q+Y*.952f,X,-Z,.064f,Joint);
            for(int j=0;j<3;j++)
                Tube(q+Y*(1.06f+.24f*j),q+Y*(1.102f+.24f*j),X,-Z,.044f,j==0?Ochre:Iron);
            Tube(q+Y*1.75f,q+Y*1.824f,X,-Z,.059f,Joint);
            Tube(q+Y*1.824f,q+Y*1.878f,X,-Z,.049f,0xb96929);
            Tube(q+Y*1.842f,q+Y*1.86f,X,-Z,.051f,WarmGlass);
            Tube(q+Y*1.878f,q+Y*1.901f,X,-Z,.064f,WetSteel|0x4c5759);
            for(int j=0;j<6;j++)
            {
                V axis=Ray(Turn*j/6);
                Box(q+new V(.051f*axis.x,1.851f,.051f*axis.y),.006f,.057f,.006f,Joint);
            }
        }

        // The stripe sits 0.28 m inside the south roof edge. Only the two
        // 1.8 m stair openings are marked. Do not extend paint into the void.
        internal void RelayEntries()
        {
            for(int end=-1;end<=1;end+=2)
            {
                V centre=-X*.4f+Z*(end<0?.154f:5.984f);
                for(int k=-1;k<=1;k+=2)
                {
                    V cheek=centre+X*(k*.693f);
                    Box(cheek,.079f,.004f,.389f,Scuffed|0xc2964b);
                    Box(cheek-X*(k*.159f)-Z*(end*.159f),.234f,.004f,.068f,Scuffed|0xb79053);
                }
            }
        }

        // A worn elbow from the last tread to the near edge of the equipment
        // mat. Local axes are exchanged by MaintenanceArt after generation.
        internal void ServiceTurn(V deck,bool west)
        {
            V elbow=deck+X*(west?-.20f:.15f)-Z*1.28f;
            V side=X*(west?1:-1);
            V end=elbow+Z*(west?.48f:1.424f);
            const int tint=Scuffed|0xb38848;
            MarketBeam(elbow+side*.113f,elbow+side*(west?.796f:.91f),Y,.004f,.09f,tint);
            MarketBeam(elbow+side*.124f,elbow+Z*.152f,Y,.004f,.087f,tint);
            if(!west)
                MarketBeam(elbow+Z*.155f,elbow+Z*.764f,Y,.004f,.087f,tint);
            MarketBeam(elbow+Z*(west?.153f:.811f),end,Y,.004f,.087f,tint);
            Box(end+Z*.029f,.263f,.004f,.048f,Scuffed|0xbeac83);
        }

        // V4 skins the passive, fixed 0.95 grey strip only. The timed link lines stay live.
        // Local zero is 18 mm above the roof. Keep every coat below the link indicator.
        void ThresholdPaint(float width,bool records)
        {
            const int amber=Scuffed|0xb78140, chalk=Scuffed|0xc2b28f;
            float half=.5f*width;
            if(!records)RelayEntries();
            Box(-Y*.004f,width,.004f,.169f,0x374244);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<7;i++)
                {
                    float pitch=half/7;
                    V q=X*(s*(i+.5f)*pitch);
                    if(!records && q.x>=-1.31f && q.x<=.51f)continue;
                    float gap=(i*11+s+2)%4*.017f+.018f;
                    Box(q,pitch-gap,.003f,.092f,i==0||i==6?chalk:amber);
                    Box(q+Z*.059f-X*(s*.042f),pitch-.123f,.003f,.013f,i%3==0?Bone:0x956339);
                    Box(q+Y*.002f+X*(s*(.06f-.027f*i)),.034f,.002f,.046f,0x555b51);
                }
                // Recessed alignment corners at the sides of the approach.
                V edge=X*(s*2.43f);
                Box(edge+Z*.58f,.077f,.003f,.942f,amber);
                Box(edge+Z*1.249f,.075f,.003f,.312f,amber);
                Box(edge+Z*1.39f-X*(s*.27f),.452f,.003f,.061f,chalk);
                for(int i=0;i<4;i++)
                    Box(edge+X*(s*.139f)+Z*(.29f+i*.244f),.126f,.003f,.032f,0xa89570);
            }
            // Inset drains at the flanks leave the centre of the roof free for stop lines.
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<2;j++)
                {
                    V tray=X*(s*3.014f)+Z*(1.85f+j*1.38f)-Y*.004f;
                    Box(tray,.171f,.004f,1.177f,Joint);
                    for(int k=-6;k<=6;k++)
                        Box(tray+Y*.003f+Z*(k*.088f),.149f,.003f,.022f,k==3?Rust:Slate);
                    for(int k=-1;k<=1;k+=2)
                    {
                        Box(tray+X*(k*.094f),.017f,.006f,1.175f,Iron);
                        Box(tray+X*(k*.094f)+Y*.003f,.008f,.002f,1.153f,WetSteel|0x7b807b);
                        for(int m=-1;m<=1;m+=2)
                            Box(tray+new V(k*.095f,.006f,m*.561f),.017f,.005f,.021f,Joint);
                    }
                }
            }
            // Split stencil numerals 01 and 02, read from the approach.
            V mark=-X*1.94f+Z*.679f;
            for(int s=-1;s<=1;s+=2)
            {
                Box(mark+X*(s*.119f),.057f,.003f,.452f,chalk);
                Box(mark+Z*(s*.202f),.153f,.003f,.049f,chalk);
            }
            mark+=X*.359f;
            if(records)
            {
                for(int i=-1;i<=1;i++) Box(mark+Z*(i*.202f),.271f,.003f,.048f,chalk);
                for(int s=-1;s<=1;s+=2) Box(mark+X*(s*.108f)+Z*(s*.102f),.055f,.003f,.124f,chalk);
            }
            else
            {
                Box(mark,.064f,.003f,.452f,chalk);
                Box(mark-X*.079f+Z*.148f,.069f,.003f,.058f,chalk);
                Box(mark-Z*.208f,.228f,.004f,.042f,chalk);
            }
        }

        // Deck axes are still in MaintenanceDistrict coordinates. X is across the alley,
        // Z points from the entrance to the return stairs. Only the existing pipe rises above it.
        void FeedValve(float length)
        {
            for(int s=-1;s<=1;s+=2)
            {
                V end=Z*(s*(length*.5f-.06f));
                Tube(end-Z*.051f,end+Z*.051f,X,Y,.163f,Joint);
                Tube(end-Z*.014f,end+Z*.014f,X,Y,.166f,Oxide);
                for(int j=0;j<6;j++)
                {
                    V bolt=end+Ray(j*Turn/6)*.143f;
                    Tube(bolt-Z*.064f,bolt+Z*.064f,X,Y,.012f,Slate);
                }
            }
            // Cast tee with an overhead five-spoke stop wheel.
            V valve=Z*1.48f;
            Tube(valve-Z*.151f,valve+Z*.151f,X,Y,.154f,0x75432e);
            Tube(valve+Y*.08f,valve+Y*.212f,X,-Z,.082f,Oxide);
            Tube(valve+Y*.205f,valve+Y*.255f,X,-Z,.106f,Joint);
            Tube(valve+Y*.248f,valve+Y*.381f,X,-Z,.034f,Iron);
            V c=valve+Y*.349f;
            for(int j=0;j<20;j++)
            {
                V a=Ray(Turn*j/20),b=Ray(Turn*(j+1)/20);
                V r=c+new V(a.x,0,a.y)*.176f,t=c+new V(b.x,0,b.y)*.176f;
                MarketBeam(r,t,Y,.026f,.027f,j%7==0?0xab7548:0x843928);
                if(j%4==0) MarketBeam(c,r,Y,.021f,.022f,0x993f28);
            }
            for(int j=0;j<7;j++)
            {
                float z=-1.78f+j*.493f;
                Tube(Z*z,Z*(z+.062f+.017f*(j%3)),X,Y,.124f,j==1?Ochre:0x855036);
            }
        }

        void ServiceApron(float w,float h,float d,bool west)
        {
            float side=west?-1:1;
            V deck=Y*(h*.5f+.006f);
            V edge=deck+X*(side*(w*.5f-.4f));
            // Drip tray along the pipe / perimeter rail, with a ribbed steel grating.
            Box(edge,.258f,.006f,d-.4f,ShopBlack);
            for(int j=-23;j<=23;j++)
                Box(edge+Y*.004f+Z*(j*.115f),.234f,.004f,.033f,j%7==0?Oxide:Iron);
            for(int s=-1;s<=1;s+=2)
            {
                Box(edge+X*(s*.139f),.021f,.009f,d-.388f,Slate);
                V rail=X*(s*(w*.5f-.252f));
                V shoe=rail-Y*2.298f;
                Box(shoe,.511f,.279f,.625f,Iron);
                Box(shoe+Y*.117f,.534f,.041f,.652f,Slate);
                for(int k=-1;k<=1;k+=2)
                {
                    V end=rail+Z*(k*(d*.5f-.324f));
                    MarketBeam(shoe+Z*(k*.213f),end-Y*.387f,X,.167f,.175f,BearingSteel|Iron);
                    MarketBeam(shoe+Z*(k*.272f)-Y*.092f,end-Y*.514f,X,.223f,.034f,BearingSteel|Slate);
                    Box(end-Y*.415f,.361f,.136f,.416f,Grout);
                    Box(end-Y*.236f,.346f,.442f,.116f,Joint);
                    Box(end-Y*.219f+X*(s*.182f),.033f,.195f,.126f,Oxide);
                }
                // Open frame under the deck instead of a solid skirt.
                for(int j=0;j<3;j++)
                {
                    V top=rail-Y*(2.42f+j*4.24f);
                    V low=-rail-Y*(6.48f+j*4.24f);
                    MarketBeam(top+Z*(s*.19f),low+Z*(s*.19f),Z,.065f,.119f,BearingSteel|Iron);
                    // Riveted cleats wrap the existing brace ends. Preserve the
                    // open space through the trestle and its original centreline.
                    V cap=top+Z*(s*.19f);
                    Box(cap,.292f,.372f,.092f,BearingSteel|0x38454b);
                    for(int bolt=-1;bolt<=1;bolt+=2)
                        Box(cap+Y*(bolt*.095f)+Z*(s*.054f),.056f,.052f,.019f,Zinc);
                }
                V fascia=new V(s*(w*.5f-.003f),-.023f,0);
                Box(fascia,.037f,.132f,d-.014f,BearingSteel|Slate);
                Box(fascia+Y*.083f,.058f,.023f,d-.009f,BearingSteel|0x7c8888);
                Box(fascia-Y*.088f,.054f,.036f,d-.011f,BearingSteel|0x27323a);
                for(int j=-3;j<=3;j++)
                {
                    V q=fascia+X*(s*.024f)+Z*(j*.765f);
                    Box(q,.026f,.112f,.116f,Joint);
                    Box(q+X*(s*.019f),.018f,.049f,.055f,Chrome);
                }
            }
            ServiceTurn(deck,west);
            // Sun-faded service bay marking follows the equipment, never the link radius.
            V pad=deck+X*(west?-.2f:.15f)+Z*(west?-.2f:.75f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(pad+X*(s*.641f),.061f,.004f,1.08f,0xb18149);
                for(int k=-1;k<=1;k+=2)
                    Box(pad+X*(s*.401f)+Z*(k*.51f),.401f,.004f,.06f,Bone);
            }
            for(int j=0;j<6;j++)
            {
                V a=edge-X*(side*.211f)+Z*(-2.55f+.18f*j);
                MarketBeam(a,a-X*(side*.172f)+Z*.078f,Y,.004f,.071f,Ochre);
            }
            // Keep only the two corner returns; no through line past the tools.
            for(int k=-1;k<=1;k+=2)
                Box(deck-X*(side*.804f)+Z*(k*2.326f),.047f,.004f,.362f,Scuffed|0xad976d);
        }

        // Narrow reveals sit behind the offset grips on the widened upper flight.
        void MarketReturn(V p,float w,float d,float h,bool west)
        {
            V n=west?X:-X, wall=p+n*w;
            Box(wall+n*.035f+Y*(h-.187f),.147f,.239f,2*d-.088f,Enamel);
            Box(wall+n*.087f+Y*(h-.32f),.074f,.037f,2*d-.09f,Iron);
            for(int i=0;i<4;i++)
            {
                V q=wall+Z*(-3.1f+i*1.95f);
                if(west && i<3)
                {
                    V bay=q+Z*.966f;
                    UpperWindow(bay+Y*4.13f,X,1.394f,i==0);
                    Panel(bay+Y*2.87f+n*.046f,n,1.81f,.174f,.097f,Iron);
                    Panel(bay+Y*2.31f+n*.021f,n,1.22f,.67f,.067f,Joint);
                    for(int k=0;k<7;k++)
                        Panel(bay+Y*(2.07f+k*.077f)+n*.086f,n,1.12f,.043f,.087f,k==3?Rust:Slate);
                    for(int k=0;k<4;k++)
                    {
                        float ht=.32f+((k*5+i*2)%7)*.101f;
                        Panel(bay+Z*(k*.104f-.44f)+Y*(1.96f-.5f*ht)+n*.009f,n,.046f,ht,.025f,0x514039);
                    }
                }
                V socket=q+Y*(h-.411f)+n*.156f;
                Box(socket-n*.056f,.144f,.066f,.091f,Iron);
                Tube(socket-Y*.06f,socket+Y*.08f,X,-Z,.039f,Putty);
                if(i<3) Messenger(socket,socket+Z*1.95f,.147f+.068f*(i%2),.018f);
            }
            if(!west) LoadingWall(p+X*w);
            V drain=wall+Z*(west?-3.84f:-4.09f)+n*.098f;
            Downpipe(drain,h);
            for(int j=0;j<4;j++)
                Box(drain+Y*(.42f+j*1.1f)-n*.071f,.091f,.121f,.17f,Joint);
            V rear=p+Z*d;
            // Close the foundation seam on the exposed side of the rear flight.
            Box(rear+Z*.05f-Y*.42f,2*w+.146f,.79f,.18f,Grout);
            Box(rear+Z*.109f-Y*.217f,2*w+.204f,.061f,.128f,Slate);
            V pipe=rear+Z*.131f-X*(w-.312f);
            Downpipe(pipe,h);
            Tube(pipe-Y*4.73f,pipe-Y*.18f,X,-Z,.069f,0x715344);
            for(int k=0;k<4;k++)
                Box(pipe-Y*(1.28f+k*1.08f)-Z*.166f,.17f,.071f,.47f,Iron);
            if(west)
            {
                UpperWindow(rear+X*.63f+Y*4.02f,Z,1.95f,false);
                MeterRack(rear-X*.828f+Y*.19f,Z);
            }
        }

        // Alley side panels are at x = 14.595. Keep all fittings behind
        // the existing meter box and outside the 1.6 m turnaround corridor.
        void LoadingWall(V basePoint)
        {
            for(int i=0;i<2;i++)
            {
                V bay=basePoint+Z*(-3.07f+i*2.08f);
                V hatch=bay+X*.085f+Y*1.828f;
                Panel(hatch,X,1.55f,1.413f,.062f,i==1?Grout:Patina);
                Panel(hatch+X*.045f+Y*.202f,X,1.235f,.591f,.039f,ShopBlack);
                for(int k=0;k<8;k++)
                    Panel(hatch+X*.088f+Y*(.434f-k*.068f),X,1.151f,.034f,.075f,k%4==i?0x795544:Slate);
                Panel(hatch+X*.057f-Y*.326f,X,.609f,.192f,.033f,Joint);
                for(int k=0;k<3;k++)
                    Panel(hatch+X*.077f-Y*(.278f+k*.047f)+Z*(k*.026f),X,.404f-.046f*k,.019f,.009f,k==0?Bone:Ochre);
                for(int k=-1;k<=1;k+=2)
                {
                    V b=bay+Z*(k*.802f)+Y*1.845f;
                    Panel(b+X*.083f,X,.043f,1.5f,.092f,Iron);
                    for(int j=-1;j<=1;j++)Panel(b+X*.135f+Y*(.622f*j),X,.062f,.062f,.019f,Oxide);
                }
                V hood=bay+Y*2.634f;
                Panel(hood+X*.127f,X,1.783f,.082f,.225f,Joint);
                Panel(hood+X*.229f-Y*.041f,X,1.74f,.068f,.041f,Iron);
                if(i==1)Panel(hood+X*.171f-Y*.066f,X,.536f,.041f,.059f,WarmGlass);
            }
            // Drain riser at the far pier, staggered clamps over the horizontal pipes.
            V riser=basePoint+Z*3.797f+X*.109f;
            Downpipe(riser,5.4f);
            for(int j=0;j<4;j++)
                Box(riser-X*.058f+Y*(.41f+1.11f*j),.16f,.063f,.238f,Iron);
        }

        // Sag in metres. Rectangular strands retain their silhouette at a distance.
        void Messenger(V a,V b,float sag,float gauge)
        {
            V side=V.Cross(Y,b-a).normalized,prev=a;
            int steps=sag>.5f?20:8;
            for(int k=1;k<=steps;k++)
            {
                float t=(float)k/steps;
                V q=a+(b-a)*t-Y*(4*sag*t*(1-t));
                MarketBeam(prev,q,side,gauge,gauge,ShopBlack);
                prev=q;
            }
        }

        void Feeder(V a,V b,V normalA,V normalB,float sag)
        {
            void Saddle(V p,V n)
            {
                Panel(p+n*.067f,n,.461f,.544f,.14f,Joint);
                Panel(p+n*.15f,n,.373f,.191f,.11f,Oxide);
                Panel(p+n*.262f,n,.176f,.447f,.155f,Iron);
                for(int s=-1;s<=1;s+=2)
                {
                    V socket=p+n*.352f+Y*(s*.151f);
                    Panel(socket,n,.162f,.135f,.078f,Putty);
                    Panel(socket+n*.037f,n,.131f,.089f,.061f,Ink);
                }
            }
            Saddle(a,normalA);Saddle(b,normalB);
            a+=normalA*.402f;
            b+=normalB*.402f;
            Messenger(a+Y*.151f,b+Y*.151f,sag,.044f);
            Messenger(a-Y*.151f,b-Y*.151f,sag*1.216f,.029f);
            for(int k=1;k<4;k++)
            {
                float t=k*.25f,bend=4*sag*t*(1-t);
                V u=a+(b-a)*t-Y*bend+Y*.151f;
                V v=u-Y*(.302f+.216f*bend);
                Box((u+v)*.5f,.018f,u.y-v.y,.018f,Iron);
                Box(u,.096f,.081f,.094f,0x604637);
            }
        }

        internal void ServiceSpans(V training,V relay,V records)
        {
            // Work in world space. Terminate under the coping, below the crossed routes.
            Feeder(training+new V(-1.83f,-1.26f,3),relay+new V(-3.5f,-1.13f,1.93f),Z,-X,2.91f);
            // Pass the second saddle below the sloping return stair (z 33.375–35.425).
            Feeder(training+new V(2.59f,-4.45f,3),relay+new V(-3.5f,-1.01f,-2.31f),Z,-X,1.93f);
            Feeder(relay+new V(3.5f,-1.16f,2.49f),records+new V(-3.5f,-1.18f,1.36f),X,-X,2.83f);
            Feeder(relay+new V(3.5f,-1.14f,-2.41f),records+new V(-3.5f,-1.08f,-1.91f),X,-X,3.77f);
        }
    }
}
