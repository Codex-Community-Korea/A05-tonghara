using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    // V1 installs one instance on WorldArt. All route objects are created by G2 in Awake.
    [DisallowMultipleComponent]
    public sealed partial class MaintenanceArt : MonoBehaviour
    {
        sealed class Part
        {
            internal MeshRenderer source, skin;
            internal Mesh idle, active;
            internal V size;
            internal bool wasActive;
        }
        readonly List<Part> parts = new List<Part>();
        readonly List<(TextMesh text,float size,float factor)> labels = new List<(TextMesh,float,float)>();
        readonly List<MeshRenderer> plates = new List<MeshRenderer>();
        readonly List<Mesh> plateMeshes = new List<Mesh>();
        Material metal;
        GrayboxRoute route;
        bool forestLayout;

        void Start()
        {
            route = GetComponentInParent<GrayboxRoute>();
            if (!route) return;
            Transform service = route.transform.Find("Maintenance District");
            Shader shader = Resources.Load<Shader>("SignaVistaV2");
            if (!service || !shader || !shader.isSupported) return;
            var forest = route.transform.Find("Forest and Market Street");
            forestLayout = forest != null;
            if (forestLayout && TryGetComponent(out CityVista vista))
                vista.BindForest(forest,shader);
            // This material is private to the V4 meshes. CityVista and the two
            // interactive landing floors retain their existing materials.
            var weather = Resources.Load<Shader>("SignaMarketV4");
            metal = new Material(weather && weather.isSupported ? weather : shader)
                { name = "Service | wet steel and enamel" };
            if (forestLayout) DressMarket(forest);
            foreach (Transform obj in service)
            {
                Bind(obj);
                if (obj.TryGetComponent(out TextMesh label))
                {
                    float factor=obj.name=="SERVICE  /  FAN" ? .26f : .58f;
                    labels.Add((label,label.characterSize,factor));
                    if (obj.name=="TOOLS" || obj.name=="POWER")
                    {
                        var plate=new GameObject("V4 | stamped nameplate") {layer=obj.gameObject.layer};
                        plate.transform.SetParent(obj,false);
                        var mesh=Make("Equipment label",V.one,false);
                        plateMeshes.Add(mesh);
                        plate.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var r=plate.AddComponent<MeshRenderer>();
                        r.sharedMaterial=metal;
                        plates.Add(r);
                    }
                }
            }
            foreach (string site in new[]{"Relay","Records"})
            {
                var tower=route.transform.Find("Graybox Rooftops/"+site+" Building");
                if (!tower) continue;
                Bind(tower.Find(site+" Sign Back"));
                if (forestLayout) Bind(tower.Find(site+" Landing Stripe"));
                var word=tower.Find(site+" Roof Label");
                if (word && word.TryGetComponent(out TextMesh label))
                    labels.Add((label,label.characterSize,.58f));
            }
            Display(true);
        }

        Mesh Make(string id,V size,bool active)
        {
            var g = new VistaGeometry();
            bool district = forestLayout && id!="Equipment label" &&
                !id.EndsWith(" Sign Back",StringComparison.Ordinal) &&
                !id.EndsWith(" Landing Stripe",StringComparison.Ordinal);
            if (!g.Service(id,district ? CityLayout.DistrictSize(size) : size,active)) return null;
            if (district) g.SwapDistrictAxes();
            var m = new Mesh { name = "Service | "+id };
            m.SetVertices(g.points);
            m.SetUVs(1,g.FaceDimensions());
            m.SetColors(g.paint);
            m.SetTriangles(g.index,0);
            m.RecalculateNormals();
            m.UploadMeshData(true);
            return m;
        }

        void Bind(Transform obj)
        {
            if (!obj || !obj.TryGetComponent(out MeshRenderer source) || source.forceRenderingOff) return;
            // Retain the live CC0 cabinet when G2 has already replaced the proxy.
            if (!source.enabled) return;
            string id=obj.name;
            V size=obj.localScale;
            if (id=="Tool locker") size.y=.88f;
            if (id=="Manual power panel") size.y=.86f;
            if (id=="Manual latch") size.y=.9f;
            if (id=="Relay 2" || id=="Relay 3" || id=="Relay 4") size.y=.72f;
            Mesh mesh=Make(id,size,false);
            if (!mesh) return;
            var skin=new GameObject("V4 | "+id) {layer=obj.gameObject.layer};
            skin.transform.SetParent(obj,false);
            skin.transform.localScale=new V(1/size.x,1/size.y,1/size.z);
            skin.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=skin.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=metal;
            var part=new Part{source=source,skin=renderer,idle=mesh,size=size};
            if (id=="Tool locker" || id=="Manual power panel" || id=="Manual latch" ||
                id=="Relay 2" || id=="Relay 3" || id=="Relay 4")
                part.active=Make(id,size,true);
            parts.Add(part);
        }

        void LateUpdate()
        {
            if (!route) return;
            foreach (Part item in parts)
            {
                if (!item.active || !item.source || !item.skin) continue;
                Transform t=item.source.transform;
                bool active=t.localScale.y < item.size.y-.01f;
                if (item.wasActive==active) continue;
                item.wasActive=active;
                if (forestLayout)
                    item.skin.transform.localScale=new V(1/t.localScale.x,1/item.size.y,1/t.localScale.z);
                item.skin.GetComponent<MeshFilter>().sharedMesh=active?item.active:item.idle;
                // G2 shortens activated boxes about their centres. Seat the new casing on the deck.
                item.skin.transform.localPosition=V.up*((t.localScale.y-item.size.y)*.5f/t.localScale.y);
            }
        }

        void Display(bool show)
        {
            ShowMarket(show);
            foreach (Part p in parts)
            {
                if (p.source) p.source.forceRenderingOff=show;
                if (p.skin) p.skin.enabled=show;
            }
            foreach (var plate in plates) if (plate) plate.enabled=show;
            foreach (var entry in labels)
                if (entry.text) entry.text.characterSize=entry.size*(show?entry.factor:1f);
        }
        void OnEnable() => Display(true);
        void OnDisable() => Display(false);
        void OnDestroy()
        {
            Display(false);
            foreach (Part p in parts)
            {
                if (p.skin) Destroy(p.skin.gameObject);
                if (p.idle) Destroy(p.idle);
                if (p.active) Destroy(p.active);
            }
            foreach (var plate in plates) if (plate) Destroy(plate.gameObject);
            foreach (var mesh in plateMeshes) if (mesh) Destroy(mesh);
            ReleaseMarket();
            if (metal) Destroy(metal);
        }
    }

    internal sealed partial class VistaGeometry
    {
        // Vertex alpha 2..6 identifies a finish on opaque surfaces. Keep lamp codes intact.
        const int WetSteel=0x02000000, ShopLacquer=0x03000000, Scuffed=0x04000000, GripSteel=0x05000000,
            BearingSteel=0x06000000;

        // One metric frame per existing face. No splits, tangent buffer, extra
        // material or texture atlas. Small tube caps intentionally get no bevel.
        internal List<Vector4> FaceDimensions()
        {
            var uv=new List<Vector4>(points.Count);
            for(int j=0;j<points.Count;j+=4)
            {
                V a=points[j], u=points[j+1]-a, v=points[j+3]-a;
                float x=u.magnitude*.5f,y=v.magnitude*.5f;
                if((points[j+2]-a-u-v).sqrMagnitude>.000001f || Mathf.Abs(V.Dot(u,v))>.01f*x*y)
                    x=y=0;
                uv.Add(new Vector4(-x,-y,x,y)); uv.Add(new Vector4(x,-y,x,y));
                uv.Add(new Vector4(x,y,x,y)); uv.Add(new Vector4(-x,y,x,y));
            }
            return uv;
        }
        const int ServiceGreen=unchecked((int)0xff55ecc3), Enamel=0x496262, Oxide=0x97603b;
        internal bool Service(string id,V size,bool active)
        {
            int lamp=active?ServiceGreen:BeaconAmber;
            float w=size.x,h=size.y,d=size.z;
            V o=V.zero;
            switch(id)
            {
                case "Equipment label":
                    Box(Z*.025f,.595f,.177f,.03f,Ink);
                    Box(Y*.088f+Z*.024f,.614f,.013f,.041f,Zinc);
                    for(int s=-1;s<=1;s+=2)
                        Box(new V(.218f*s,-.332f,.061f),.023f,.595f,.026f,Joint);
                    break;
                case "Stopped fan":
                    Box(o,2.4f,1.1f,.29f,Joint);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(new V(0,s*.514f,0),2.44f,.064f,.36f,Zinc);
                        Box(new V(s*1.145f,-1.32f,0),.092f,1.76f,.15f,Iron);
                        Box(new V(s*1.145f,-2.135f,0),.221f,.13f,.27f,Joint);
                        Box(new V(s*1.145f,-1.46f,-.08f),.054f,1.23f,.025f,Oxide);
                        Box(new V(s*1.145f,-.67f,-.08f),.062f,.116f,.014f,Ochre);
                        Extractor(new V(s*.637f,0,-.15f));
                    }
                    Box(new V(0,.05f,-.208f),.62f,.178f,.025f,Ink);
                    for(int j=0;j<6;j++) Box(new V(0,-.14f-j*.045f,-.153f),.26f,.018f,.046f,Slate);
                    break;
                case "Tool locker":
                    Cabinet(size,lamp,true,false);
                    break;
                case "Manual power panel":
                case "Manual latch":
                case "Relay 2": case "Relay 3": case "Relay 4":
                    Cabinet(size,lamp,false,id=="Manual latch");
                    break;
                case "Relay Landing Stripe": case "Records Landing Stripe":
                    ThresholdPaint(w,id=="Records Landing Stripe");
                    break;
                case "West alley pipe":
                    FeedValve(d);
                    Tube(-Z*d*.5f,Z*d*.5f,X,Y,.122f,Oxide);
                    for(int i=-2;i<=2;i++)
                    {
                        Tube(Z*(i-.037f),Z*(i+.037f),X,Y,.142f,Zinc);
                        Box(Z*i-Y*.286f,.18f,.306f,.082f,Joint);
                    }
                    break;
                case "Return ventilation tower":
                    Box(o,w-.03f,h,d-.03f,Iron);
                    for(int j=0;j<14;j++)
                        Box(Y*(1.1f-.084f*j),w+.016f,.037f,d+.016f,j%3==0?Zinc:Slate);
                    Box(Y*1.24f,.72f,.068f,.72f,Joint);
                    Fan(Y*1.28f,.282f);
                    break;
                case "Alley lamp":
                    Tube(-Y*1.35f,Y*1.30f,X,-Z,.055f,Joint);
                    Box(Y*1.30f-X*.24f,.59f,.08f,.15f,Iron);
                    Box(Y*1.245f-X*.39f,.24f,.055f,.132f,BeaconCore);
                    Box(-Y*1.24f,.22f,.22f,.22f,Iron);
                    break;
                case "Relay Sign Back": case "Records Sign Back":
                    Box(o,1.56f,.347f,.15f,Joint);
                    Box(-Z*.079f,1.49f,.292f,.009f,0x223236);
                    Box(Y*.166f,1.61f,.025f,.192f,Zinc);
                    Box(-Y*.143f-Z*.081f,.41f,.017f,.011f,BeaconAmber);
                    // Join the plaque to the existing ForestRoof mast.
                    Box(-Y*.206f,.127f,.114f,.117f,Iron);
                    Box(-Y*1.587f,.243f,.126f,.219f,Joint);
                    for(int s=-1;s<=1;s+=2)
                        MarketBeam(-Y*.44f+Z*.01f,X*(s*.43f)-Y*.14f+Z*.056f,Z,.041f,.036f,Iron);
                    break;
                case "Relay shortcut gate": case "Left latch shelf guard": case "Right latch shelf guard":
                case "Relay alcove screen": case "Relay alcove east wall":
                case "Relay alcove west wall": case "Relay alcove end wall": case "East rail":
                    Wall(w,h,d,id=="Relay shortcut gate");
                    break;
                case "West entrance stairs": case "East entrance stairs":
                case "West return stairs": case "East return stairs":
                case "Records service stairs": case "Short return stairs": case "Street-end return stairs":
                    Tread(w,h,d,id=="West return stairs"?1:id=="East return stairs"?-1:0);
                    break;
                case "Tool deck sill": case "Power deck sill": case "Records access deck":
                case "Records drain cover": case "Records middle cover":
                    ServiceGrate(w,h,d);
                    break;
                case "West service alley": case "East maintenance deck": case "Maintenance junction":
                case "Latch shelf": case "Relay return bridge": case "Relay alcove floor":
                case "Records gallery": case "Records top landing": case "Records alley": case "Return rooftop landing":
                    DeckBay(w,h,d);
                    if(id=="West service alley" || id=="East maintenance deck")
                        ServiceApron(w,h,d,id=="West service alley");
                    if (id=="West service alley" || id=="East maintenance deck" ||
                        id=="Records gallery" || id=="Records alley" || id=="Relay alcove floor" || id=="Maintenance junction")
                    {
                        for(int s=-1;s<=1;s+=2)
                        {
                            V post=new V(s*(w*.5f-.245f),-8,0);
                            Box(post,.34f,15.67f,.4f,BearingSteel|Joint);
                            // Wrap the existing pier head. Its edge projects past
                            // the web by 34 mm, all below the underside of the slab.
                            V seat=post+Y*7.647f;
                            Box(seat,.408f,.198f,.47f,BearingSteel|0x364046);
                            Box(seat+Y*.102f,.464f,.039f,.531f,BearingSteel|0x687578);
                            Box(seat-Y*.114f,.43f,.037f,.49f,BearingSteel|0x526268);
                            Box(post+X*(s*.161f),.067f,15.65f,.46f,BearingSteel|Iron);
                            for(int j=0;j<4;j++)
                                Box(post+Y*(6.94f-3.2f*j),.425f,.136f,.506f,Zinc);
                            Box(new V(s*(w*.5f-.228f),-.322f,0),.29f,.196f,d-.069f,Iron);
                        }
                        Box(-Y*.456f,w-.19f,.174f,.31f,Tar);
                    }
                    break;
                default: return false;
            }
            return true;
        }

        void Extractor(V c)
        {
            Tube(c-Z*.012f,c+Z*.012f,X,Y,.461f,Ink);
            for(int j=0;j<9;j++)
            {
                V u=Ray(j*Turn/9),v=new V(-u.y,u.x,0),p=c-Z*.038f;
                Slab(p+u*.08f-v*.036f,p+u*.39f-v*.126f,p+u*.415f+v*.019f,p+u*.1f+v*.049f,Z*.018f,j%2==0?Slate:Iron);
            }
            Tube(c-Z*.074f,c-Z*.02f,X,Y,.104f,Zinc);
            Tube(c-Z*.083f,c-Z*.074f,X,Y,.058f,Joint);
            for(int j=0;j<32;j++)
            {
                V u=Ray(j*Turn/32),v=Ray((j+1)*Turn/32),p=c-Z*.086f;
                Slab(p+u*.431f,p+u*.456f,p+v*.456f,p+v*.431f,Z*.069f,j%8==0?Oxide:Zinc);
                if(j%4==0) Tube(p+u*.086f,p+u*.44f,Z,new V(u.y,-u.x,0),.009f,Iron);
            }
            for(int j=-5;j<=5;j++)
                Box(c+new V(0,j*.076f,-.096f),2*(float)Math.Sqrt(.431f*.431f-j*j*.076f*.076f),.009f,.012f,Joint);
        }

        void Cabinet(V size,int lamp,bool tools,bool lever)
        {
            float w=size.x,h=size.y,d=size.z;
            V front=-Z*(d*.5f);
            Box(V.zero,w-.034f,h-.05f,d-.04f,Joint);
            Box(-Y*(h*.5f-.036f),w,.072f,d,Tar);
            Box(Y*(h*.5f-.034f),w,.068f,d,tools?Oxide:Zinc);
            for(int s=-1;s<=1;s+=2)
            {
                Box(X*(s*(w*.5f-.043f)),.051f,h-.08f,d-.024f,Iron);
                Box(X*(s*(w*.5f-.053f))+front,.026f,h-.093f,.021f,Chrome);
                Box(X*(s*(w*.5f-.034f))+Y*(h*.5f-.111f),.062f,.055f,d+.006f,lamp);
                for(int j=-1;j<=1;j++)
                    Box(X*(s*(w*.5f-.015f))+Y*(j*.046f-.13f),.028f,.017f,d*.56f,Ink);
            }
            Box(front+Y*(h*.5f-.121f),w-.16f,.089f,.035f,Ink);
            Box(front+Y*(h*.5f-.121f)-Z*.021f,w*.43f,.037f,.012f,lamp);
            if(tools)
            {
                for(int j=0;j<4;j++)
                {
                    V p=front+Y*(.182f-.148f*j);
                    Box(p,w-.152f,.136f,.036f,j==0?0xa76135:0x805136);
                    Box(p+Y*.032f-Z*.027f,.53f,.035f,.024f,Tar);
                    Box(p+Y*.044f-Z*.044f,.55f,.013f,.023f,Chrome);
                    Box(p+X*.323f-Z*.021f,.071f,.031f,.012f,Putty);
                }
                for(int s=-1;s<=1;s+=2)
                    Box(Y*.45f+X*(s*.119f),.024f,.055f,.032f,Iron);
                Box(Y*.481f,.266f,.026f,.033f,Joint);
            }
            else
            {
                Box(front-Y*.054f,w-.15f,h-.312f,.029f,Enamel);
                if(lever)
                {
                    Box(front-Y*.051f-Z*.024f,.18f,.453f,.043f,Ink);
                    V tip=front-Z*.127f+Y*(lamp==ServiceGreen?-.20f:.125f);
                    for(int s=-1;s<=1;s+=2) Box(tip+X*(s*.065f)+Z*.044f,.03f,.057f,.12f,Zinc);
                    Box(tip,.305f,.06f,.068f,Ochre);
                }
                else
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        V q=front+X*(s*w*.145f)+Y*.058f;
                        Tube(q-Z*.052f,q-Z*.013f,X,Y,w*.112f,Ink);
                        Tube(q-Z*.057f,q-Z*.053f,X,Y,w*.085f,Putty);
                        Box(q-Z*.061f+X*.012f,.012f,.067f,.009f,Oxide);
                        for(int j=0;j<3;j++)
                        {
                            V fuse=q+new V((j-1)*.044f,-.18f,-.032f);
                            Box(fuse,.035f,.129f,.036f,Tar);
                            Box(fuse-Z*.022f,.028f,.05f,.018f,j==1?Ochre:Chrome);
                        }
                    }
                }
                for(int j=0;j<4;j++)
                    Box(front+new V(.016f,-h*.5f+.109f+j*.024f,-.024f),.23f,.011f,.023f,Tar);
            }
            // Short chips on the exposed lip rather than a repeating texture.
            for(int j=0;j<5;j++)
                Box(front+new V(w*(.17f-.039f*j),h*.5f-.014f-j*.004f,-.002f),.009f+j*.003f,.008f,.006f,Chrome);
        }

        void Tread(float w,float h,float d,int innerSide)
        {
            bool across=w>d;
            float span=Math.Max(w,d),run=Math.Min(w,d);
            V a=across?X:Z,b=across?Z:X;
            Box(-Y*.025f,w-.012f,h-.05f,d-.012f,Joint);
            Box(Y*(h*.5f-.032f),w-.016f,.062f,d-.016f,GripSteel|0x566068);
            for(int j=-1;j<=1;j++)
                Panel(Y*(h*.5f)+b*(j*.049f),b,span-.09f,.004f,.013f,Iron);
            for(int s=-1;s<=1;s+=2)
            {
                Panel(Y*(h*.5f)+b*(s*(run*.5f-.038f)),b,span-.018f,.005f,.034f,0xb0834c);
                Panel(a*(s*(span*.5f-.094f))-Y*.191f,b,.099f,.165f,run,Iron);
                // The wider R12 return also catches falls beside the gate.
                // Keep the safety tabs within the width of the equipment deck.
                float apron=innerSide>0?3.1f:3.2f;
                float inset=s==innerSide?Math.Max(0,span-apron):0;
                V tab=a*(s*(span*.5f-.075f-inset));
                Panel(tab+Y*(h*.5f+.003f),b,.087f,.005f,run-.113f,Scuffed|0xd9a341);
                Panel(tab+Y*(h*.5f-.025f)-b*(run*.5f-.005f),b,.087f,.028f,.016f,unchecked((int)0xb5e9a246));
            }
        }

        void DeckBay(float w,float h,float d)
        {
            int nx=(int)Math.Ceiling(w/2.35f),nz=(int)Math.Ceiling(d/2.3f);
            float dx=w/nx,dz=d/nz;
            Box(-Y*.04f,w,h-.08f,d,Tar);
            for(int i=0;i<nx;i++) for(int j=0;j<nz;j++)
            {
                V q=new V((i+.5f)*dx-w*.5f,h*.5f-.043f,(j+.5f)*dz-d*.5f);
                Box(q,dx-.016f,.086f,dz-.016f,WetSteel|((i*3+j)%3==0?0x606c71:0x566269));
                for(int s=-1;s<=1;s+=2)
                {
                    Box(q+X*(s*(dx*.5f-.013f))+Y*.043f,.008f,.003f,dz-.043f,0x747c7a);
                    V plate=q+new V(s*(dx*.5f-.104f),.044f,dz*.5f-.085f);
                    Box(plate,.103f,.003f,.04f,Iron);
                    Box(plate+Y*.002f,.073f,.003f,.012f,Tar);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(new V(s*(w*.5f-.052f),h*.5f,0),.071f,.007f,d-.027f,Iron);
                Box(new V(s*(w*.5f-.12f),-.195f,0),.19f,.117f,d-.038f,Joint);
                Box(new V(s*(w*.5f-.12f),-.25f,0),.21f,.026f,d-.034f,Zinc);
            }
        }

        void Wall(float w,float h,float d,bool gate)
        {
            bool across=w>d;
            V u=across?X:Z,n=across?Z:X;
            float span=Math.Max(w,d),thick=Math.Min(w,d);
            int count=(int)Math.Ceiling(span/.72f);
            Box(V.zero,w-.023f,h-.044f,d-.023f,Joint);
            for(int j=0;j<count;j++)
                Panel(u*((j+.5f)*span/count-span*.5f),n,span/count-.026f,h-.11f,thick,
                    ShopLacquer|(gate?Iron:0x434f52));
            for(int s=-1;s<=1;s+=2)
            {
                Panel(Y*(s*(h*.5f-.042f)),n,span,.084f,thick+.01f,Zinc);
                Panel(u*(s*(span*.5f-.053f)),n,.073f,h-.036f,thick+.012f,Tar);
                Panel(n*(s*(thick*.5f+.005f))+Y*(h*.32f),n,span-.16f,.046f,.013f,gate?Ochre:Zinc);
                if(gate) for(int j=-3;j<=3;j++)
                    Panel(n*(s*(thick*.5f+.013f))+X*(j*.25f)+Y*.48f,n,.138f,.045f,.018f,Tar);
            }
        }
    }
}
