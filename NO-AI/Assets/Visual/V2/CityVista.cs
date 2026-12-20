using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class CityVista : MonoBehaviour
    {
        readonly List<Mesh> meshes = new List<Mesh>();
        Material surface;
        GameObject district;

        void Start()
        {
            Shader shader = Resources.Load<Shader>("SignaVistaV2");
            if (!shader || !shader.isSupported)
            {
                Debug.LogWarning("CityVista needs Runtime/Resources/SignaVistaV2.shader", this);
                return;
            }
            surface = new Material(shader) { name = "Vista | wet alloy" };
            district = new GameObject("City | V2");
            district.transform.SetParent(transform, false);
            var geometry = new VistaGeometry();
            geometry.Build(Install);
            BindRoofs(geometry);
        }

        readonly List<MeshRenderer> proxies = new List<MeshRenderer>();

        void Cover(Transform part)
        {
            if (part && part.TryGetComponent(out MeshRenderer r) && !r.forceRenderingOff)
            {
                proxies.Add(r);
                r.forceRenderingOff = true;
            }
        }

        void BindRoofs(VistaGeometry geometry)
        {
            Transform owner = transform.parent;
            if (!owner) return;
            Transform roofs = owner.Find("Graybox Rooftops");
            string[] names = { "Training", "Relay", "Records" };
            string[] decks = { "Departure", "Landing", "Graybox Second Landing" };
            var roots = gameObject.scene.GetRootGameObjects();
            V[] sites = new V[3];
            for(int i=0;i<3;i++)
            {
                string key=names[i];
                Transform anchor = roofs ? roofs.Find(key+" Building/"+key+"RoofArtAnchor") : null;
                if(anchor) sites[i]=transform.InverseTransformPoint(anchor.position);
                else
                {
                    Transform pad=owner.Find(decks[i]);
                    if(!pad)
                        foreach(GameObject root in roots)
                            if(root.name==decks[i]) { pad=root.transform; break; }
                    if(!pad) return;
                    sites[i]=transform.InverseTransformPoint(pad.TransformPoint(YTop));
                }
            }
            geometry.Blocks(sites, Install, roofs != null);
            Cover(owner.Find("Distant City Landmark"));
            if(!roofs) return;
            foreach(Transform child in roofs)
                if(child.name=="Street Below" || child.name=="Alley Stripe") Cover(child);
            foreach(string key in names)
            {
                Transform body=roofs.Find(key+" Building");
                if(!body) continue;
                foreach(Transform part in body)
                    if(part.name==key+" Body" || part.name==key+" Roof Edge" ||
                       part.name==key+" Roof Deck" || part.name=="Facade Window Band" ||
                       part.name=="Side Window Band") Cover(part);
            }
        }
        static readonly V YTop = new V(0,.5f,0);

        void Install(string label, VistaGeometry data)
        {
            var mesh = new Mesh { name = label };
            meshes.Add(mesh);
            if (data.points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.points);
            mesh.SetColors(data.paint);
            mesh.SetTriangles(data.index, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            var part = new GameObject(label);
            part.layer = gameObject.layer;
            part.transform.SetParent(district.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void OnDisable() { if (district) district.SetActive(false); foreach(var r in proxies) if(r) r.forceRenderingOff=false; }
        void OnEnable() { if (district) district.SetActive(true); foreach(var r in proxies) if(r) r.forceRenderingOff=true; }
        void OnDestroy()
        {
            if (district) Destroy(district);
            foreach (Mesh mesh in meshes) if (mesh) Destroy(mesh);
            if (surface) Destroy(surface);
        }
    }

    // Face splits preserve hard edges. Alpha encodes lamp strength, never transparency.
    internal sealed partial class VistaGeometry
    {
        internal readonly List<V> points = new List<V>();
        internal readonly List<Color32> paint = new List<Color32>();
        internal readonly List<int> index = new List<int>();
        readonly System.Random rng = new System.Random(842);
        static readonly V X = new V(1,0,0), Y = new V(0,1,0), Z = new V(0,0,1);
        static readonly V hub = new V(0,5.8f,86);
        const float Turn = 6.28318530718f;
        const int Ink=0x192730, Joint=0x2c3e48, Iron=0x435760, Zinc=0x677981,
            Stone=0x859297, Ice=unchecked((int)0xffd5ffff), Pearl=unchecked((int)0xadbde3e5), Gold=unchecked((int)0xfffeeac0);

        float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
        static V Ray(float a) => new V((float)Math.Cos(a),(float)Math.Sin(a),0);

        void Face(V a,V b,V c,V d,int color)
        {
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            var tint = new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,(byte)(color>>24));
            for(int j=0;j<4;j++) paint.Add(tint);
            index.Add(i); index.Add(i+1); index.Add(i+2);
            index.Add(i); index.Add(i+2); index.Add(i+3);
        }

        void Slab(V a,V b,V c,V d,V depth,int color)
        {
            // Near polygon is clockwise viewed from the camera.
            Face(a,d,c,b,color); Face(a+depth,b+depth,c+depth,d+depth,color);
            Face(a,b,b+depth,a+depth,color); Face(b,c,c+depth,b+depth,color);
            Face(c,d,d+depth,c+depth,color); Face(d,a,a+depth,d+depth,color);
        }

        void Box(V p,float w,float h,float d,int color)
        {
            V a = p-new V(w,h,d)*.5f;
            Slab(a,a+X*w,a+X*w+Y*h,a+Y*h,Z*d,color);
        }

        // Annular sectors with open internal seams and closed end plates.
        void Arc(float ri,float ro,float z,float depth,int color,int count=192,float start=0,float span=Turn)
        {
            V o=hub+Z*z, e=Z*depth;
            for(int i=0;i<count;i++)
            {
                V u=Ray(start+span*i/count), v=Ray(start+span*(i+1)/count);
                V a=o+ri*u,b=o+ro*u,c=o+ro*v,d=o+ri*v;
                Face(a,d,c,b,color); Face(a+e,b+e,c+e,d+e,color);
                Face(b,c,c+e,b+e,color); Face(d,a,a+e,d+e,color);
                if(span<Turn && i==0) Face(a,b,b+e,a+e,color);
                if(span<Turn && i==count-1) Face(c,d,d+e,c+e,color);
            }
        }

        void Gate()
        {
            Arc(21.1f,31,-1,6,Joint);
            Arc(20.7f,22.6f,-2.6f,6,Iron);
            Arc(21.2f,21.43f,-2.68f,.12f,Ice);
            Arc(23,24.8f,-2,2,Ink);
            Arc(24.7f,25.3f,-2.25f,2,Zinc);
            Arc(30.9f,31.25f,1,1,Stone);
            Arc(32.2f,32.39f,2,1,Iron);
            for(int i=0;i<48;i++)
            {
                float a=i*Turn/48, t=Turn/48;
                Arc(25.8f,31.4f,-2.35f,4,i%3==0?Zinc:Iron,5,a+.004f,t-.008f);
                Arc(25.55f,32.95f,-3.25f,6,Joint,2,a-.012f,.024f);
                Arc(26.8f,32.96f,-3.4f,.25f,Zinc,2,a-.004f,.008f);
                Arc(26.4f,30.9f,-2.48f,.3f,Iron,4,a+.032f,.069f);
                Arc(27.95f,30.38f,-2.56f,.25f,Joint,2,a+.072f,.018f);
                Arc(30.66f,30.79f,-2.58f,.23f,Zinc,3,a+.041f,.056f);
                for(int j=0;j<4;j++)
                {
                    Arc(23.28f,23.43f,-2.12f,.25f,Ice,1,a+j*t/4,t*.21f);
                    Arc(26.3f+j*.36f,26.47f+j*.36f,-2.57f,.2f,Joint,2,a+.018f,.027f);
                }
                if(i%4==0) Arc(29,29.27f,-2.65f,.3f,Pearl,3,a+.055f,.042f);
            }
            Arc(14.55f,15.26f,.6f,1.6f,Joint);
            Arc(14.49f,14.62f,.45f,.3f,Zinc);
            for(int i=0;i<72;i++) Arc(15,15.97f,.35f,1.5f,Iron,2,i*Turn/72,.042f);
            for(int k=-6;k<=6;k++)
            {
                float x=k*1.36f, h=16.1f-1.92f*Math.Abs(k);
                Box(hub+new V(x,2,-.85f),.57f,h*2,1.25f,Joint);
                Box(hub+new V(x-.21f,2,-1.52f),.105f,h*2,.12f,Zinc);
                float y=(float)Math.Sqrt(21.1f*21.1f-x*x);
                Box(hub+new V(x,0,-.7f),.062f,2*y,.09f,Iron);
            }
            Arc(.01f,3.45f,-3.7f,2.6f,Ink,12);
            Arc(2.95f,3.34f,-3.8f,.2f,Iron,12);
            Box(hub-Z*3.89f,.29f,6.85f,.24f,Gold);
            Arc(.94f,1.58f,-4.03f,.32f,Stone,24);
            Arc(.015f,1.08f,-4.15f,.25f,Gold,32);
            for(int s=-1;s<=1;s+=2)
            {
                Box(hub+new V(s*39,0,2),18,2.6f,4,Joint);
                Box(hub+new V(s*39,0,-.1f),17,.37f,.4f,Zinc);
                Box(hub+new V(s*35,-46,2),6,96,7,Iron);
            }
        }

        // Distances measured out from the open flight corridor. Deep shadow
        // reveals separate the suspended cladding from the service shafts.
        void Pier(int s,float edge,float z,float width,float depth,float top,int variant)
        {
            float front=z-depth*.5f;
            Conduits(s,edge,z,depth);
            int skin=variant%3==1?Zinc:Iron;
            Box(new V(s*(edge+width/2),top-83,z),width,166,depth,Joint);
            Box(new V(s*(edge+width*.67f),top-70,front-.8f),width*.53f,146,1.8f,skin);
            Box(new V(s*(edge+width*.58f),top-49,front-1.79f),width*.06f,99,.28f,Iron);
            for(int i=0;i<6;i++)
            {
                float x=edge+R(.5f,width-.5f),h=R(2,14);
                Box(new V(s*x,top+h*.5f,z+R(-depth*.45f,depth*.45f)),.24f,h,.28f,Joint);
            }
            for(int i=0;i<4;i++)
            {
                float x=edge+.35f+i*width*.087f;
                Box(new V(s*x,top-62,front-.32f),width*.036f,123,.9f,i==0?Zinc:Iron);
                for(int j=0;j<35;j++)
                {
                    float y=top-4-j*2.7f;
                    Box(new V(s*x,y,front-.82f),width*.042f,.21f,.19f,Joint);
                    if(rng.Next(5)==0)
                        Box(new V(s*(x+width*.043f),y-.45f,front-.09f),width*.026f,.76f,.2f,rng.Next(6)==0?Gold:Pearl);
                }
            }
            for(int bay=0;bay<5;bay++)
            {
                float pitch=depth/5, t=front+(bay+.5f)*pitch;
                float offset=bay==variant%5?1.85f:.65f;
                Box(new V(s*(edge-offset*.5f),top-68,t),offset,135,pitch*.87f,Ink);
                Box(new V(s*(edge-offset),top-68,t-pitch*.38f),.47f,138,.24f,Zinc);
                for(int floor=0;floor<25;floor++)
                {
                    float y=top-3-floor*4.5f;
                    float x=edge-offset;
                    Box(new V(s*x,y,t),.35f,3.18f,pitch*.69f,(bay+variant)%4==0?Iron:skin);
                    Box(new V(s*(x-.16f),y-1.6f,t),.42f,.17f,pitch*.78f,Joint);
                    if((floor+bay+variant)%3==0)
                    {
                        Box(new V(s*(x-.21f),y+.1f,t+pitch*.24f),.11f,2.9f,.084f,Joint);
                        for(int slot=0;slot<5;slot++)
                            Box(new V(s*(x-.21f),y+.54f+slot*.155f,t-pitch*.12f),.1f,.081f,pitch*.29f,Joint);
                    }
                    if(rng.Next(4)==0)
                        Box(new V(s*x,y-2.3f,t),.08f,.39f,pitch*.52f,rng.Next(8)==0?Gold:Pearl);
                }
            }
            for(int j=0;j<4;j++)
            {
                float y=13+variant%3*3.6f-j*24;
                Box(new V(s*(edge+1),y,z),8,1.25f,depth+1,Joint);
                Box(new V(s*(edge-3),y+.58f,z),.22f,.19f,depth+1,Zinc);
                for(int k=0;k<=12;k++)
                    Box(new V(s*(edge-2.87f),y+1.14f,front+k*depth/12),.055f,1.12f,.06f,Iron);
                Box(new V(s*(edge-2.87f),y+1.68f,z),.085f,.08f,depth,Iron);
                Box(new V(s*(edge-2.3f),y-.7f,z),.17f,.2f,depth*.62f,Pearl);
                for(int k=0;k<4;k++)
                {
                    float t=front+(k+.5f)*depth/4;
                    V a=new V(s*(edge-2.83f),y-.62f,t);
                    V b=a+new V(s*3,-3.85f,0);
                    V h=Y*.56f;
                    if(s>0) Slab(a-h,b-h,b,a,Z*.28f,Iron);
                    else Slab(b-h,a-h,a,b,Z*.28f,Iron);
                }
            }
            // Suspended utility bundles with a catenary-like sag.
            for(int j=0;j<4;j++)
            {
                float x=s*(edge-2.2f+j*.25f), y=12+variant%3*3.6f;
                float sag=R(2,8);
                V prev=new V(x,y,front);
                for(int k=1;k<=28;k++)
                {
                    float f=k/28f;
                    V next=new V(x,y-4*f*(1-f)*sag,front+depth*f);
                    V h=Y*(j==0?.12f:.055f);
                    Slab(prev,prev+h,next+h,next,X*.06f,Ink);
                    prev=next;
                }
            }
        }

        void Conduits(int s,float edge,float z,float depth)
        {
            for(int j=0;j<3;j++)
            {
                float r=j==0?.25f:.105f;
                V o=new V(s*(edge-2.46f),-74,z+depth*.33f+j*.48f);
                for(int k=0;k<10;k++)
                {
                    float a=k*Turn/10,b=(k+1)*Turn/10;
                    V start=o+r*new V((float)Math.Cos(a),0,(float)Math.Sin(a));
                    V end=o+r*new V((float)Math.Cos(b),0,(float)Math.Sin(b));
                    Face(start,start+Y*107,end+Y*107,end,j==0?Joint:Zinc);
                }
                for(int k=0;k<19;k++)
                {
                    Box(o+Y*(k*5.7f),2*r+.11f,.2f,2*r+.11f,Ink);
                    Box(o+Y*(k*5.7f+.1f),2*r+.12f,.042f,2*r+.12f,Zinc);
                }
            }
        }

        void Horizon()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<52;i++)
                {
                    float z=R(112,260), w=R(6,24), x=s*R(11,136);
                    float top=R(-32,71);
                    if(Math.Abs(x)<.21f*z) top=R(-36,14);
                    Box(new V(x,top-116,z),w,232,16,Zinc);
                    Box(new V(x+w*.22f,top-41,z-8),w*.27f,91,3,Iron);
                    Box(new V(x,top+4,z),.86f,16,1,Joint);
                }
                for(int j=0;j<3;j++)
                {
                    float y=-29-j*19, z=48+j*16;
                    Box(new V(s*21.5f,y,z),43,1.52f,3,Joint);
                    Box(new V(s*21.5f,y+.85f,z-1.47f),43,.16f,.17f,Zinc);
                    for(int k=0;k<12;k++)
                        Box(new V(s*(k+.5f)*3.5f,y,z-1.55f),2.6f,.12f,.2f,Pearl);
                }
                for(int i=0;i<20;i++)
                {
                    float x=R(7,40), z=R(15,100), y=R(-60,-25);
                    Box(new V(s*x,y-70,z),8,140,9,Iron);
                    Box(new V(s*x,y-45,z-4.5f),3,96,1,Joint);
                    Box(new V(s*(x-3),y-40,z),1.7f,84,4,Joint);
                    Box(new V(s*(x-2.6f),y-22,z+1),.32f,57,.28f,Zinc);
                    for(int j=0;j<4;j++)
                    {
                        Box(new V(s*x,y-3-j*7,z),8.65f,.54f,9.6f,Joint);
                        Box(new V(s*(x-1.5f),y-3.54f-j*7,z-4.61f),3,.18f,.17f,Pearl);
                    }
                }
            }
        }

        internal void Build(Action<string,VistaGeometry> emit)
        {
            Gate();
            // Preserve the initial angular diameter as the gate comes out of the haze.
            V origin = new V(0,3.1f,-2.85f);
            for(int i=0;i<points.Count;i++) points[i]=origin+(points[i]-origin)*.83f;
            Flush("01 | Aperture",emit);
            Horizon(); Flush("02 | Skyline",emit);
            for(int s=-1;s<=1;s+=2)
            {
                bool left=s<0;
                Pier(s,left?12:14,left?13:16,12,14,left?32:42,left?2:3);
                Pier(s,left?22:19,left?33:35,16,17,left?53:31,left?5:4);
                Flush(left?"03 | West":"04 | East",emit);
                Pier(s,left?28:31,55,18,19,left?28:62,left?7:6);
                Pier(s,38,81,22,23,left?53:36,left?9:8);
                Flush(left?"05 | West pylons":"06 | East pylons",emit);
            }
        }

        void Flush(string name,Action<string,VistaGeometry> emit)
        {
            emit(name,this);
            points.Clear(); paint.Clear(); index.Clear();
        }
    }
}
