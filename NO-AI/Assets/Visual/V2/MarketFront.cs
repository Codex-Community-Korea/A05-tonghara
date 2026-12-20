using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    // The forest version disables CityVista.Start. MaintenanceArt is already on WorldArt.
    public sealed partial class MaintenanceArt
    {
        readonly List<MeshRenderer> marketProxies=new List<MeshRenderer>();
        readonly List<Mesh> marketMeshes=new List<Mesh>();
        GameObject marketRoot;
        // CityLight can bake all 15 marks directly into its road. This fallback
        // only shades the original renderers when they remain visible.
        Material roadFinish,waterFinish,contactFinish;
        readonly List<(MeshRenderer surface, Material original)> roadPaint =
            new List<(MeshRenderer, Material)>();
        Transform alleyWord;
        V alleyOriginal,alleyMount;

        void DressMarket(Transform street)
        {
            Transform west=street.Find("Market left block"),east=street.Find("Market right block");
            if(!west || !east) return;
            marketRoot=new GameObject("Market | lower district");
            marketRoot.transform.SetParent(transform,false);
            var ink=Resources.Load<Shader>("SignaRoadPaintV4");
            if(ink && ink.isSupported) roadFinish=new Material(ink){ name="Market | old paint" };
            var g=new VistaGeometry();
            foreach(Transform item in street)
            {
                string id=item.name;
                V p=item.position, size=item.localScale;
                bool cover=false;
                switch(id)
                {
                    // V7 R11 measures every original road marking before baking
                    // it into the road shader. Do not hide or re-skin those renderers.
                    case "Cross-street light paint": case "Intersection crossing stripe":
                        if(roadFinish && item.TryGetComponent(out MeshRenderer inkSurface))
                            roadPaint.Add((inkSurface,inkSurface.sharedMaterial));
                        break;
                    case "East-west cross street": case "East arcade":
                        // Paint directly on the named slab. No marker at the
                        // airborne handoff, and no duplicate floor or trigger.
                        g.DrillPaint(id=="East-west cross street",p.y+size.y*.5f);
                        break;
                    case "Market left block": case "Market right block":
                        g.MarketHouse(p,size,item==west,street.Find("East arcade")!=null);
                        break;
                    case "Exterior steel stair lower": case "Exterior steel stair upper":
                    case "Alley service ramp": case "Service stair upper":
                        // Recover the two top endpoints of G2's oriented collision slab.
                        V centre=p+item.up*(size.y*.5f),half=item.forward*((size.z-.04f)*.5f);
                        bool lower=id=="Exterior steel stair lower";
                        g.IronFlight(centre-half,centre+half,size.x,lower,lower || id=="Exterior steel stair upper");
                        if(lower)
                        {
                            g.MarketApproach(centre-half);
                            g.PracticePaint(false);
                        }
                        cover=true;
                        break;
                    case "Exterior stair turning landing": case "Exterior stair roof threshold":
                    case "Alley turning landing": case "Service roof threshold":
                        if(id=="Service roof threshold")g.StairMouth(p,size,CityLayout.Training,CityLayout.TrainingSize);
                        else g.IronLanding(p,size,id=="Alley turning landing");
                        if(id=="Exterior stair turning landing")
                        {
                            g.PracticePaint(true);
                            if(!street.Find("Outer landing curb")) g.TurningEdge(p,size);
                        }
                        cover=true;
                        break;
                    case "Outer landing curb": case "Service landing curb":
                        g.StairGuard(p,size,id=="Outer landing curb");
                        cover=true;
                        break;
                    case "Market apron": case "Service alley floor": case "Covered loading bay":
                        g.UnderDeck(p,size);
                        break;
                    case "Exterior stair treads": case "Market awning":
                    case "Left loading shutter": case "Right service shutter":
                    case "Shutter ribs": case "Loading pipes":
                        cover=true;
                        break;
                    case "Alley dead end loading gate":
                        g.YardFence(p,size);
                        cover=true;
                        break;
                    case "STAIRS":
                        g.SignBracket(p,true);
                        break;
                    case "SERVICE ALLEY":
                        // No overhead beam in the return camera. Anchor the original word
                        // to the shop lintel and restore its exact pose on disable.
                        alleyWord=item;
                        alleyOriginal=item.position;
                        alleyMount=VistaGeometry.AlleyMount(east.position,east.localScale);
                        if(item.TryGetComponent(out TextMesh word))
                            labels.Add((word,word.characterSize,.65f));
                        g.SignBracket(alleyMount,false);
                        break;
                }
                if(cover && item.TryGetComponent(out MeshRenderer r) && !r.forceRenderingOff && r.enabled)
                    marketProxies.Add(r);
                if(g.points.Count>22000) UploadMarket(g);
            }
            UploadMarket(g);
            foreach(Transform item in street)
                if(g.PromenadeBay(item.name,item.position,item.localScale) && g.points.Count>16000)
                    UploadMarket(g);
            UploadMarket(g);
            g.ServiceSpans(CityLayout.Training, CityLayout.FirstRoof, CityLayout.Records);
            UploadMarket(g);
            g.RoofFixings(CityLayout.Training,CityLayout.TrainingSize);
            g.RoofFixings(CityLayout.FirstRoof,CityLayout.FirstRoofSize);
            UploadMarket(g);
            var contact=Resources.Load<Shader>("SignaContactV4");
            if(contact && contact.isSupported)
            {
                contactFinish=new Material(contact){name="V4 | local bearing shadows"};
                g.SeatShadows();
                UploadMarket(g,contactFinish);
            }
            var wet=Resources.Load<Shader>("SignaPanelWaterV4");
            if(wet && wet.isSupported)
            {
                waterFinish=new Material(wet){name="Market | interrupted roof water"};
                V from=CityLayout.Training, to=CityLayout.FirstRoof;
                waterFinish.SetVector("_Takeoff",new Vector4(from.x,from.y,from.z,CityLayout.TrainingSize.x));
                waterFinish.SetVector("_Touchdown",new Vector4(to.x,to.y,to.z,CityLayout.FirstRoofSize.x));
                g.SurfaceWater(from,CityLayout.TrainingSize);
                g.SurfaceWater(to,CityLayout.FirstRoofSize);
                UploadMarket(g,waterFinish);
            }
        }

        void UploadMarket(VistaGeometry g,Material finish=null)
        {
            if(g.points.Count==0) return;
            var mesh=new Mesh { name="Market | steel and masonry" };
            if(g.points.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            var dimensions=finish?null:g.FaceDimensions();
            for(int j=0;j<g.points.Count;j++) g.points[j]=transform.InverseTransformPoint(g.points[j]);
            mesh.SetVertices(g.points);
            if(dimensions!=null) mesh.SetUVs(1,dimensions);
            mesh.SetColors(g.paint);
            if(contactFinish && finish==contactFinish)
            {
                mesh.SetUVs(0,g.shadowUV);
                g.shadowUV.Clear();
            }
            mesh.SetTriangles(g.index,0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            marketMeshes.Add(mesh);
            var part=new GameObject(mesh.name){layer=gameObject.layer};
            part.transform.SetParent(marketRoot.transform,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var surface=part.AddComponent<MeshRenderer>();
            surface.sharedMaterial=finish?finish:metal;
            if(finish)surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            g.points.Clear(); g.paint.Clear(); g.index.Clear();
        }

        void ShowMarket(bool show)
        {
            foreach(var entry in roadPaint)
                if(entry.surface && entry.surface.sharedMaterial==(show?entry.original:roadFinish))
                    entry.surface.sharedMaterial=show?roadFinish:entry.original;
            if(alleyWord) alleyWord.position=show?alleyMount:alleyOriginal;
            if(marketRoot) marketRoot.SetActive(show);
            foreach(var r in marketProxies) if(r) r.forceRenderingOff=show;
        }
        void ReleaseMarket()
        {
            if(roadFinish) Destroy(roadFinish);
            if(waterFinish) Destroy(waterFinish);
            if(contactFinish) Destroy(contactFinish);
            if(marketRoot) Destroy(marketRoot);
            foreach(var mesh in marketMeshes) if(mesh) Destroy(mesh);
        }
    }

    internal sealed partial class VistaGeometry
    {
        const int ShopBlack=0x152125, Bottle=0x385351, ShopRust=0x894e35, Bone=0xb5aa8d,
            WarmGlass=unchecked((int)0xc9f4ad61), LastLight=unchecked((int)0xfffed191),
            OldGlass=0x674b35, WeakGlass=unchecked((int)0x858d5940), Grout=0x414949, Lintel=0x747873;

        // A rectangular section between arbitrary endpoints. Depth points along the cross product.
        void MarketBeam(V a,V b,V across,float w,float h,int tint)
        {
            V u=across.normalized*w, v=V.Cross(b-a,u).normalized*h;
            V p=a-(u+v)*.5f,q=p+(b-a);
            Slab(p,q,q+u,p+u,v,tint);
        }

        // One batch of receiver-local contact patches. Clip each quad to its
        // existing walking surface so nothing extends over an open edge.
        internal List<Vector4> shadowUV;
        internal void SeatShadows()
        {
            shadowUV=new List<Vector4>(224);
            float left=0,right=0,near=0,far=0,height=0;
            void Receiver(float x0,float x1,float z0,float z1,float y)
            {
                left=x0;right=x1;near=z0;far=z1;height=y+.0027f;
            }
            void Seat(float x,float z,float width,float depth,float fade,float weight)
            {
                float w=width*.5f,d=depth*.5f;
                float x0=Mathf.Max(left,x-w-fade),x1=Mathf.Min(right,x+w+fade);
                float z0=Mathf.Max(near,z-d-fade),z1=Mathf.Min(far,z+d+fade);
                if(x1<=x0 || z1<=z0)return;
                V CornerPoint(float u,float v)
                {
                    shadowUV.Add(new Vector4(u-x,v-z,w,d));
                    return new V(u,height,v);
                }
                int mask=(int)(fade*255+.5f)<<16 | (int)(weight*255+.5f)<<8;
                Face(CornerPoint(x0,z0),CornerPoint(x0,z1),CornerPoint(x1,z1),CornerPoint(x1,z0),mask);
            }

            Receiver(.025f,3.90f,22.05f,29.42f,0);
            Seat(3.37f,22.646f,.234f,.232f,.335f,.65f);
            Seat(3.44f,25.62f,.31f,1.07f,.28f,.51f);
            for(int j=-1;j<=1;j++)
                Seat(3.70f,27.30f+2.63f*j,.532f,2.41f,.56f,.56f);
            Receiver(4.4f,16,20.61f,23.49f,.012f);
            Seat(6.17f,23.066f,4.51f,.396f,.64f,.63f);
            Seat(13.12f,23.10f,2.98f,.345f,.62f,.60f);
            Seat(10.03f,23.30f,3.18f,.81f,.95f,.43f);
            Seat(11.635f,22.95f,.247f,.245f,.418f,.69f);
            Seat(7.52f,20.58f,.244f,.262f,.34f,.69f);
            Seat(5.96f,21.55f,.282f,1.96f,.38f,.67f);
            Seat(6.68f,21.55f,1.28f,1.85f,.61f,.38f);
            Seat(8.77f,21.55f,2.84f,1.53f,.94f,.22f);
            Seat(10.91f,21.95f,1.52f,1.66f,.93f,.18f);
            Receiver(4.4f,12.09f,19.8f,20.61f,0);
            Seat(7.52f,20.58f,.244f,.262f,.34f,.69f);
            Seat(5.96f,21.55f,.282f,1.96f,.38f,.67f);
            Seat(6.68f,21.55f,1.28f,1.85f,.61f,.38f);
            Seat(8.77f,21.55f,2.84f,1.53f,.94f,.22f);
            Receiver(14.25f,17.75f,23.49f,31.2f,0);
            Seat(14.45f,27.41f,.52f,8.16f,.59f,.54f);
            Seat(17.65f,24.1f,.25f,4.15f,.46f,.46f);
            Receiver(10.11f,11.71f,20.875f,23.025f,2.8f);
            Seat(11.66f,21.79f,.12f,1.72f,.34f,.51f);
            Seat(10.86f,22.65f,1.48f,.09f,.245f,.52f);

            V t=CityLayout.Training,r=CityLayout.FirstRoof;
            Receiver(t.x-3,t.x+3,t.z-3,t.z+3,t.y);
            Seat(t.x-2.77f,t.z,.59f,1.52f,.32f,.66f);
            for(int s=-1;s<=1;s+=2)
            {
                Seat(t.x+s*1.896f,t.z+2.436f,.39f,.40f,.44f,.63f);
                for(int j=-1;j<=1;j+=2)
                    Seat(t.x+s*2.928f,t.z+j*1.77f,.18f,1.84f,.37f,.58f);
            }
            Receiver(r.x-3.5f,r.x+3.5f,r.z-3.5f,r.z+3.5f,r.y);
            for(int s=-1;s<=1;s+=2)
            {
                Seat(r.x-2.952f,r.z+s*2.38f,.391f,.39f,.50f,.64f);
                for(int j=-1;j<=1;j+=2)
                    Seat(r.x+j*2.485f,r.z+s*3.43f,1.38f,.18f,.37f,.60f);
            }
            Seat(r.x+1.20f,r.z-3.36f,1.11f,.554f,.55f,.66f);
            Seat(r.x-.40f,r.z+3.08f,1.78f,.09f,.30f,.63f);

            // The umbilicals and the landing stripes are already anchored to
            // CityLayout. Resolve the service contacts in that same frame.
            V tools=CityLayout.District(new V(-5.5f,-1,11.9f));
            V power=CityLayout.District(new V(5.4f,.8f,11.9f));
            Receiver(tools.x-2.95f,tools.x+2.95f,tools.z-1.55f,tools.z+1.55f,tools.y);
            Seat(tools.x-.20f,tools.z-.20f,.662f,.955f,.43f,.66f);
            Seat(tools.x-.10f,tools.z-1.40f,4.88f,.29f,.39f,.52f);
            Seat(tools.x-1.30f,tools.z+1.40f,1.8f,.28f,.33f,.6f);
            Receiver(power.x-2.95f,power.x+2.95f,power.z-1.60f,power.z+1.60f,power.y);
            Seat(power.x+.75f,power.z+.15f,.568f,.726f,.46f,.67f);
            Seat(power.x,power.z+1.50f,5.68f,.18f,.45f,.59f);
        }

        internal void UnderDeck(V centre,V size)
        {
            V floor=centre-Y*(size.y*.5f);
            Box(floor-Y*.17f,size.x+.012f,.35f,size.z+.012f,Grout);
            for(int s=-1;s<=1;s+=2)
            {
                V girder=floor+X*(s*(size.x*.5f-.32f));
                Box(girder-Y*.46f,.26f,.24f,size.z,Joint);
                Box(girder-Y*.61f,.41f,.07f,size.z,Iron);
                for(int k=-1;k<=1;k+=2)
                {
                    V post=girder+Z*(k*(size.z*.5f-.44f));
                    Box(post-Y*17,.48f,33.4f,.51f,Grout);
                    Box(post-Y*.93f,.74f,.62f,.94f,Slate);
                }
            }
        }

        internal void MarketHouse(V centre,V size,bool west,bool paved=false)
        {
            V p=centre-Y*(.5f*size.y);
            float w=size.x*.5f,d=size.z*.5f,h=size.y;
            // The intersection roof ends before the west facade. Leave the avenue open below it.
            Box(p-Y*.405f,size.x+.19f,.816f,size.z+.22f,Grout);
            Box(p-Y*.129f,size.x+.28f,.15f,size.z+.34f,Lintel);
            Box(p-Y*3.05f,size.x-.44f,4.55f,size.z-.38f,ShopBlack);
            Box(p-Y*5.26f,size.x+.13f,.34f,size.z+.14f,Iron);
            for(int side=-1;side<=1;side+=2)
            {
                for(int bay=-1;bay<=1;bay++)
                {
                    V foot=p+X*(side*(w-.24f))+Z*(bay*(d-.39f));
                    Box(foot-Y*18,.61f,35.3f,.69f,0x465053);
                    Box(foot-Y*1.02f,.81f,.49f,1.02f,Lintel);
                    Box(foot-Y*8+X*(side*.318f),.079f,14.8f,.27f,Joint);
                    for(int k=0;k<4;k++)
                        Box(foot-Y*(2.85f+4.28f*k),.71f,.17f,.82f,Iron);
                    if(bay!=1)
                    {
                        V a=foot-Y*1.33f;
                        MarketBeam(a,a+Z*(d-.39f)-Y*3.73f,X,.21f,.23f,Iron);
                    }
                }
                Box(p+X*(w*side)+Y*.184f,.17f,.37f,size.z+.06f,Grout);
                Box(p+Y*(h-.172f)+Z*(side*d),size.x+.35f,.22f,.23f,Iron);
            }
            Box(p+Y*h,size.x+.26f,.136f,size.z+.28f,ShopBlack);
            Box(p+Y*(h+.078f),size.x+.36f,.032f,size.z+.39f,Zinc);
            MarketReturn(p,w,d,h,west);
            V front=p-Z*d;
            V outward=west?-X:X;
            V flank=p+outward*w;
            // Three bays on the west elevation face the player's turn.
            if(west)
            {
                V ledge=flank-X*.66f;
                if (!paved) Box(ledge-Y*.17f,1.42f,.34f,2*d+.12f,Lintel);
                else Box(ledge+Z*(d-1.08f)-Y*.176f,1.42f,.34f,2.28f,Lintel);
                Box(ledge-Y*.345f,1.46f,.092f,2*d+.16f,Joint);
                for(int i=-1;i<=1;i++)
                {
                    V q=flank+Z*(i*2.63f);
                    ShopBay(q,-X,2.42f,i+2);
                    UpperWindow(q+Y*4.03f,-X,1.98f,i==0);
                    V brace=q-X*.09f-Y*.43f;
                    MarketBeam(brace-X*1.21f,brace-Y*1.14f,Z,.132f,.18f,Iron);
                }
                for(int i=0;i<=3;i++)
                {
                    V q=flank+Z*(i*2.63f-3.946f);
                    Box(q-X*.065f+Y*1.52f,.26f,3.07f,.168f,Grout);
                    Box(q-X*.087f+Y*.32f,.326f,.62f,.282f,Iron);
                    Box(q-X*.08f+Y*2.74f,.33f,.15f,.29f,Lintel);
                }
                // Recessed steel loading grate bridges the visible gap beneath the brick corner.
                // Its edge sits below the road, outside the walkable cross street.
                V corner=front-X*w;
                Box(corner-X*.39f-Z*.49f-Y*.327f,1.87f,.26f,1.13f,Grout);
                for(int i=0;i<15;i++)
                    Box(corner-X*.39f-Z*(.049f+.068f*i)-Y*.176f,1.77f,.046f,.038f,Iron);
                Box(corner-X*1.274f-Z*.48f-Y*.24f,.072f,.36f,1.15f,Zinc);
                Box(corner-X*.39f-Z*.98f-Y*.618f,1.89f,.405f,.142f,Joint);
                for(int i=0;i<2;i++)
                {
                    V a=corner-X*(i*.86f)-Z*.91f-Y*.81f;
                    MarketBeam(a,corner+X*.21f+Z*.22f-Y*2.72f,X,.17f,.18f,Iron);
                }
                // Ceramic insulators and paired drooping wires over the shutter lintels.
                for(int i=0;i<3;i++)
                {
                    V lead=flank-X*.34f+Y*3.29f+Z*(i*2.63f-3.94f);
                    Box(lead+X*.153f,.34f,.061f,.067f,Iron);
                    Tube(lead-Y*.064f,lead+Y*.088f,X,-Z,.043f,Putty);
                    for(int k=0;k<2;k++)
                    {
                        V prev=lead+Y*(k*.065f);
                        for(int j=1;j<=10;j++)
                        {
                            float t=j*.1f;
                            V next=lead+Z*(t*2.63f)+Y*(k*.065f-(.53f+.11f*k)*t*(1-t));
                            MarketBeam(prev,next,X,.016f,.016f,Tar);
                            prev=next;
                        }
                    }
                }
                StoreBlade(flank-Z*3.76f+Y*3.92f);
                Downpipe(flank-Z*3.52f-X*.284f,h);
                Downpipe(flank+Z*3.76f-X*.276f,h);
                ShopBay(front+X*.69f,-Z,2.62f,0);
                UpperWindow(front-X*.94f+Y*4.13f,-Z,1.69f,false);
                UpperWindow(front+X*1.01f+Y*4.13f,-Z,1.6f,true);
                Downpipe(front-X*1.96f-Z*.115f,h);
                MeterRack(front-X*1.03f-Z*.03f,-Z);
                Box(front-X*1.095f+Y*2.89f-Z*.182f,2.07f,.136f,.38f,Bottle);
                // Architectural ties across the party wall beside the upper flight.
                for(int i=0;i<4;i++)
                    Box(p+X*(w+.025f)+Z*(i*1.95f-3.1f)+Y*2.59f,.085f,5.15f,.099f,Grout);
            }
            else
            {
                ShopBay(front,-Z,2.38f,4);
                UpperWindow(front+Y*4.13f,-Z,2.14f,false);
                Downpipe(front+X*1.294f-Z*.127f,h);
                // The exposed western return is visible on the stair ascent.
                for(int j=0;j<3;j++)
                {
                    V q=p-X*w+Z*(j*2.1f-3.05f);
                    UpperWindow(q+Y*4.22f,-X,1.76f,j==0);
                    Box(q+Y*2.65f-X*.04f,.13f,.113f,2.1f,Joint);
                    Box(q+Y*1.26f-X*.031f,.096f,2.52f,.161f,Iron);
                }
                for(int i=0;i<4;i++)
                {
                    V q=flank+Z*(i*2.08f-3.07f);
                    UpperWindow(q+Y*4.35f,X,1.67f,i==2);
                    Box(q+Y*1.5f+X*.026f,.065f,2.92f,1.96f,i==1?Slate:Iron);
                }
                for(int j=0;j<3;j++)
                {
                    V a=flank+X*.128f+Y*(.44f+j*.22f)-Z*3.87f;
                    Tube(a,a+Z*7.42f,X,Y,.056f,j==1?ShopRust:Zinc);
                    for(int k=0;k<5;k++)
                        Tube(a+Z*(k*1.74f),a+Z*(k*1.74f+.076f),X,Y,.077f,Joint);
                }
                MeterRack(flank+Z*1.6f+X*.11f,X);
            }
        }

        void Downpipe(V p,float h)
        {
            Tube(p-Y*.24f,p+Y*(h-.01f),X,-Z,.067f,ShopRust);
            for(int j=0;j<5;j++)
                Tube(p+Y*(.38f+1.1f*j),p+Y*(.46f+1.1f*j),X,-Z,.081f,Iron);
            Tube(p+Y*(h-.26f),p+Y*h,X,-Z,.102f,Grout);
        }

        void MeterRack(V p,V n)
        {
            V u=V.Cross(Y,n);
            Panel(p+Y*1.51f+n*.057f,n,.81f,.94f,.122f,Grout);
            for(int s=-1;s<=1;s+=2)
            {
                V a=p+u*(s*.184f)+Y*1.6f+n*.148f;
                Panel(a,n,.326f,.47f,.114f,s<0?Patina:Iron);
                Panel(a+n*.069f+Y*.078f,n,.19f,.094f,.024f,Ink);
                for(int k=0;k<3;k++) Panel(a+n*.06f-Y*(.044f+k*.041f),n,.22f,.011f,.012f,ShopBlack);
                Tube(a-Y*1.61f,a-Y*.197f,X,-Z,.027f,Zinc);
            }
        }

        void UpperWindow(V p,V n,float width,bool warm)
        {
            V u=V.Cross(Y,n);
            Panel(p+n*.042f,n,width+.18f,1.34f,.09f,Grout);
            Panel(p+n*.093f,n,width,1.14f,.042f,ShopBlack);
            for(int k=0;k<4;k++)
            {
                V pane=p+u*((k-1.5f)*width*.25f)+n*.121f;
                int tint=warm?(k==1?WeakGlass:OldGlass):(k==2?0x334548:0x253741);
                Panel(pane,n,width*.25f-.036f,1.03f,.014f,tint);
                Panel(pane+Y*.36f+n*.014f,n,width*.25f-.036f,.055f,.016f,Joint);
                if(k==2 && warm)
                    for(int j=0;j<6;j++)
                        Panel(pane+Y*(.49f-.101f*j)+n*.018f,n,width*.25f-.052f,.074f,.026f,Bottle);
            }
            Panel(p-Y*.646f+n*.097f,n,width+.25f,.079f,.26f,Lintel);
            Panel(p+Y*.675f+n*.105f,n,width+.22f,.066f,.31f,ShopBlack);
            for(int j=0;j<4;j++)
                Panel(p+n*.221f-Y*.46f+u*(width*(j/3f-.5f)),n,.03f,.34f,.04f,Iron);
            Panel(p+n*.221f-Y*.304f,n,width+.096f,.041f,.052f,Zinc);
        }

        void ShopBay(V p,V n,float width,int bay)
        {
            V u=V.Cross(Y,n);
            bool side=n.x!=0;
            int enamel=bay==1 || bay==4 ? 0x2f4846:bay==2?0x784737:0x374b4c;
            Panel(p+Y*1.34f+n*.04f,n,width,2.68f,.084f,ShopBlack);
            float bottom=bay==2?.55f:.051f;
            float span=width-.136f;
            if(bay==2)
            {
                Panel(p+Y*.292f+n*.09f,n,span,.49f,.037f,OldGlass);
                for(int j=0;j<14;j++)
                {
                    V q=p+u*(j-6.5f)*.128f+n*.174f;
                    float ht=.163f+(j%3)*.039f;
                    Tube(q,q+Y*ht,X,-Z,.051f,j%3==0?Bone:Bottle);
                    Tube(q+Y*ht,q+Y*(ht+.083f),X,-Z,.024f,Patina);
                }
            }
            Panel(p+n*.099f+Y*(bottom+2.62f)*.5f,n,span,2.62f-bottom,.03f,ShopLacquer|enamel);
            for(int j=0;j<22;j++)
            {
                float height=bottom+(2.62f-bottom)*j/22;
                V a=p+Y*height+n*.122f;
                Panel(a,n,span,.018f,.027f,ShopLacquer|(j%6==0?Grout:0x253234));
                if(j%5==1) Panel(a+Y*.016f+n*.009f+u*(j%3-.9f)*.48f,n,.16f,.008f,.012f,Putty);
            }
            Panel(p+n*.15f+Y*(bottom+.034f),n,span,.074f,.05f,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                Panel(p+n*.104f+u*(s*(width*.5f-.038f))+Y*1.32f,n,.092f,2.64f,.171f,Zinc);
                V grip=p+u*(s*.49f)+Y*(bottom+.331f)+n*.15f;
                Panel(grip,n,.23f,.04f,.07f,ShopBlack);
                Panel(grip+n*.039f,n,.145f,.014f,.02f,Chrome);
            }

            // The lower flight climbs across the front. Keep its centre and landing free overhead.
            float reach=side?1.01f:bay==0?.38f:.53f;
            float eave=bay==0?3.09f:2.87f;
            V head=p+Y*eave;
            Panel(head-Y*.12f+n*.085f,n,width+.074f,.27f,.223f,Joint);
            int cloth=bay==2?ShopRust:bay==4?0x514438:0x2f4c49;
            float fall=reach*.214f;
            V tip=head+n*reach-Y*fall;
            MarketBeam(head,tip,u,width+.086f,.061f,cloth);
            for(int k=-3;k<=3;k++)
            {
                V offset=u*(k*width/6);
                MarketBeam(head+offset+Y*.035f,tip+offset+Y*.035f,u,.028f,.023f,k%3==0?Zinc:Grout);
            }
            Panel(tip-Y*.056f,n,width+.092f,.14f,.051f,cloth);
            Panel(tip-Y*.10f+n*.028f,n,width+.085f,.022f,.012f,Putty);
            for(int s=-1;s<=1;s+=2)
            {
                V delta=u*(s*(width*.5f-.069f));
                MarketBeam(head+delta-Y*.49f+n*.09f,tip+delta-Y*.042f,u,.039f,.041f,Tar);
            }
            V strip=tip-Y*.15f-n*.11f;
            Panel(strip,n,width*.69f,.081f,.113f,ShopBlack);
            for(int j=-1;j<=1;j++)
            {
                int lamp=(bay+j)%4==0?OldGlass:((j==0 && bay!=3)?LastLight:WarmGlass);
                Panel(strip+n*.031f-Y*.039f+u*(j*width*.214f),n,width*.196f,.047f,.072f,lamp);
            }
            if(side)
            {
                V sill=p+Y*.089f+n*.218f;
                Panel(sill,n,width,.158f,.54f,Grout);
                if(bay!=2) for(int i=0;i<(bay==1?2:1);i++)
                {
                    V crate=p+u*(.69f-i*.52f)+n*.43f+Y*.176f;
                    Panel(crate+Y*.147f,n,.47f,.288f,.37f,0x533d2e);
                    for(int k=0;k<3;k++)
                        Panel(crate+Y*(.048f+k*.103f)+n*.189f,n,.46f,.079f,.021f,0x887055);
                    for(int k=-1;k<=1;k+=2)
                        Panel(crate+u*(k*.195f)+Y*.15f+n*.203f,n,.044f,.31f,.023f,0x9e8566);
                    if(bay==1)
                    {
                        Panel(crate+Y*.285f,n,.432f,.021f,.312f,0x332920);
                        for(int k=0;k<9;k++)
                        {
                            V arc=Ray((k+3*i)*2.39f);
                            V root=crate+Y*.285f+u*(arc.x*.157f)+n*(arc.y*.083f);
                            V bend=root+Y*(.084f+.023f*(k%4))+u*(arc.x*.035f);
                            V tipLeaf=bend+u*(arc.x*.068f)+n*(arc.y*.042f)+Y*(.081f-.043f*(k%3));
                            MarketBeam(root,bend,u,.009f,.008f,0x715d35);
                            MarketBeam(bend,tipLeaf,n,.013f,.038f,k%3==1?0x8f7342:0x5d633d);
                        }
                    }
                }
            }
        }

        // Enamel vertical projecting sign. The two hand-built glyphs read 시장.
        void StoreBlade(V foot)
        {
            V c=foot-X*.783f;
            for(int s=-1;s<=1;s+=2)
                Box(foot-X*.408f+Y*(s*.618f),.897f,.055f,.061f,Joint);
            Box(c,.804f,1.93f,.169f,Ink);
            Box(c-Z*.089f,.753f,1.872f,.021f,0x743d2f);
            Box(c-Z*.105f,.673f,1.761f,.014f,ShopLacquer|0x213532);
            Box(c+Y*.956f-Z*.042f,.846f,.074f,.284f,ShopBlack);
            Box(c+Y*.909f-Z*.114f,.617f,.024f,.124f,WarmGlass);
            Box(c+Y*.895f-Z*.156f,.541f,.018f,.042f,LastLight);
            for(int s=-1;s<=1;s+=2)
            {
                Box(c+new V(s*.397f,0,-.038f),.032f,1.861f,.156f,Grout);
                for(int j=-2;j<=2;j++)
                    Box(c+new V(s*.315f,j*.408f,-.118f),.027f,.032f,.018f,j==0?Oxide:Iron);
            }
            for(int s=-1;s<=1;s+=2)
                Box(c+X*(s*.347f)-Z*.121f,.014f,1.779f,.016f,Bone);
            V panel=c-Z*.127f;
            void Mark(float x,float y,float a,float b)
            {
                MarketBeam(panel+new V(x,y,0),panel+new V(a,b,0),Z,.016f,.049f,Bone);
            }
            Mark(-.07f,.691f,-.111f,.457f);
            Mark(-.11f,.466f,-.25f,.257f);
            Mark(-.115f,.461f,.061f,.272f);
            Mark(.191f,.728f,.191f,.167f);
            Mark(-.248f,-.105f,.068f,-.105f);
            Mark(-.063f,-.1f,-.111f,-.23f);
            Mark(-.111f,-.23f,-.244f,-.34f);
            Mark(-.111f,-.23f,.052f,-.349f);
            Mark(.153f,-.06f,.153f,-.375f);
            Mark(.153f,-.192f,.264f,-.192f);
            for(int k=0;k<16;k++)
            {
                V a=Ray(k*Turn/16)*.132f,b=Ray((k+1)*Turn/16)*.132f;
                Mark(a.x,a.y-.563f,b.x,b.y-.563f);
            }
            for(int j=0;j<17;j++)
                Box(panel+new V((j%2==0?1:-1)*(.311f-(j%5)*.007f),.789f-j*.098f,.01f),.026f,.008f+.005f*(j%4),.014f,Oxide);
            Box(c+Y*.979f-Z*.081f,.89f,.067f,.391f,Iron);
            Box(c+Y*.938f-Z*.204f,.568f,.031f,.076f,WarmGlass);
        }

        internal static V AlleyMount(V block,V size) =>
            block+new V(-.145f,3.151f-size.y*.5f,-size.z*.5f-.361f);

        internal void SignBracket(V position,bool first)
        {
            float width=first?1.32f:1.985f;
            V p=first?position:position+X*.145f;
            Box(p+Z*.043f,width,.433f,.065f,ShopBlack);
            Box(p+Y*.215f+Z*.036f,width+.048f,.036f,.092f,Zinc);
            Box(p-Y*.192f+Z*.008f,width-.085f,.018f,.012f,first?BrassPaint:Slate);
            if(first) return;
            for(int s=-1;s<=1;s+=2)
            {
                V foot=p+X*(s*.763f);
                Box(foot+Z*.217f,.067f,.086f,.31f,Iron);
                Box(foot+Z*.353f,.119f,.306f,.044f,Joint);
                MarketBeam(foot-Y*.145f+Z*.069f,foot+Z*.34f,Y,.033f,.044f,Iron);
                MarketBeam(p+X*.908f,p+X*.809f+Y*(s*.085f),Z,.018f,.036f,Putty);
            }
            Box(p+X*.792f,.232f,.035f,.019f,Putty);
            Box(p+Y*.21f-Z*.018f,.62f,.017f,.028f,Slate);
        }

        internal void IronFlight(V low,V high,float width,bool lower,bool principal)
        {
            V run=high-low;
            V n=new V(run.x,0,run.z).normalized;
            V u=V.Cross(Y,n);
            int steps=(int)Math.Ceiling(run.y/.172f);
            V pitch=run/steps;
            float rise=pitch.y,depth=V.Dot(n,pitch);
            for(int j=0;j<steps;j++)
            {
                V mid=low+pitch*(j+.5f);
                // Shallow steel tread: half the rise is in the pan, half in the riser.
                // Keep the boot within 45 mm of the visible walking surface at each edge.
                V along=n*depth+Y*(rise*.52f);
                V toe=mid-along*.5f;
                int face=(j==3||j==steps-6)?0x596364:j%7==4?0x474b4b:0x424f54;
                MarketBeam(toe-Y*.031f,mid+along*.5f-Y*.031f,u,width,.054f,GripSteel|face);
                Panel(toe-Y*(rise*.31f)+n*.026f,n,width-.074f,rise*.58f,.031f,Ink);
                Panel(toe-Y*.009f+n*.016f,n,width,.023f,.036f,principal?0x858d89:Slate);
                // Recessed service joint, two inset side keys, and a higher contrast riser.
                Panel(mid+along*.32f,n,width-.11f,.004f,.012f,0x263636);
                for(int t=-1;t<=1;t+=2)
                    Panel(toe+u*(t*(width*.5f-.159f))-Y*.048f+n*.009f,n,.044f,.027f,.016f,Iron);
                for(int s=-1;s<=1;s+=2)
                {
                    V corner=mid+u*(s*(width*.5f-.095f));
                    MarketBeam(corner-along*.334f,corner+along*.334f,u,.103f,.008f,
                        principal && j%5==1 ? BrassPaint : Iron);
                }
            }
            if(principal) WornFlight(low,pitch,width,steps,n,u);
            if(lower) EntryStringers(low,pitch,u,steps,width);
            int intervals=(steps+4)/5;
            for(int side=-1;side<=1;side+=2)
            {
                V rim=u*(side*(width*.5f-.036f));
                MarketBeam(low+rim-Y*.18f,high+rim-Y*.18f,u,.104f,.236f,BearingSteel|Joint);
                MarketBeam(low+rim-Y*.305f,high+rim-Y*.305f,u,.132f,.027f,BearingSteel|Iron);
                // The turning path and the ground-level cut-through share the east end.
                if(lower && side<0) continue;
                // The service return runs along the north wall. A south rail would
                // emerge through the take-off deck next to the first link outline.
                if(!principal && side<0 && n.x<-.99f &&
                   low.z-width*.5f < CityLayout.Training.z+CityLayout.TrainingSize.z*.5f)
                    continue;
                if(principal && !lower && width>3)
                {
                    WallGrip(low,pitch,steps,u,side,width);
                    continue;
                }
                V a=low+rim+pitch*(lower?2:1), b=high+rim-pitch*(lower?4:1);
                for(int j=0;j<=intervals;j++)
                {
                    V q=a+(b-a)*((float)j/intervals);
                    Box(q+Y*.343f,.052f,.957f,.052f,Iron);
                    Box(q+Y*.112f,.078f,.257f,.078f,Grout);
                    Box(q+Y*.78f,.07f,.066f,.07f,principal?(j==0?WarmGlass:BrassPaint):Iron);
                }
                MarketBeam(a+Y*.815f,b+Y*.815f,u,.066f,.063f,principal?0xbb8034:0x655d50);
                MarketBeam(a+Y*.385f,b+Y*.385f,u,.029f,.031f,Iron);
            }
            // Recessed cross ties keep the space under the landing passable.
            for(int j=1;j<steps;j+=4)
                Panel(low+pitch*j-Y*.231f,n,width-.04f,.108f,.116f,Iron);
        }

        internal void IronLanding(V centre,V size,bool overVoid=false)
        {
            Box(centre,size.x,size.y,size.z,BearingSteel|Joint);
            V top=centre+Y*(size.y*.5f);
            Box(top-Y*.025f,size.x-.021f,.054f,size.z-.021f,GripSteel|0x47565b);
            int count=System.Math.Max(1,(int)(size.z/.384f));
            for(int i=0;i<count;i++)
                Box(top+new V(0,.004f,((i+.5f)/count-.5f)*size.z),size.x-.03f,.005f,.014f,Joint);
            for(int s=-1;s<=1;s+=2)
            {
                Box(centre+X*(s*size.x*.5f),.042f,size.y-.064f,size.z,Iron);
                Box(top+X*(s*(size.x*.5f-.053f)),.043f,.012f,size.z-.092f,Ochre);
            }
            // The service turn is suspended beyond the street. Its pier continues
            // to the same depth as the rooftop towers. The market turn rests on paving.
            if(overVoid)
            {
                V head=centre+X*(size.x*.5f-.261f)-Y*(size.y*.5f+.097f);
                Box(head,.51f,.214f,size.z- .063f,Joint);
                Box(head-Y*.158f,.433f,.137f,size.z-.074f,Slate);
                Box(head-Y*21.08f,.407f,41.82f,.429f,Iron);
                for(int j=0;j<7;j++)
                    Box(head-Y*(.544f+3.68f*j),.537f,.159f,.564f,Joint);
                MarketBeam(head-Y*2.07f,head-X*(size.x-.68f),Z,.159f,.198f,Grout);
                Box(centre-Y*(size.y*.5f+.073f),size.x-.086f,.146f,.206f,Iron);
            }
            else if(centre.y<4)
            {
                V corner=centre+new V(size.x*.5f-.075f,0,size.z*.5f-.075f);
                Box(corner-Y*(centre.y*.5f),.128f,centre.y,.128f,Iron);
                Box(corner-Y*(centre.y-.09f),.242f,.18f,.242f,Joint);
                TurnJoists(centre,size);
            }
        }

        internal void YardFence(V p,V size)
        {
            Box(p,size.x-.04f,size.y-.092f,size.z,Joint);
            for(int j=-2;j<=2;j++)
            {
                V a=p+Z*(j*size.z/5);
                Box(a-X*.1f,.046f,size.y-.21f,size.z*.2f-.035f,Iron);
                for(int k=0;k<7;k++)
                    Box(a-X*.137f+Y*(.49f-.14f*k),.039f,.064f,size.z*.2f-.12f,Grout);
            }
            Box(p+Y*(size.y*.5f-.043f),size.x+.048f,.086f,size.z+.06f,Zinc);
        }
    }
}
