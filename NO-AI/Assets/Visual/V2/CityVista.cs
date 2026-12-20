using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed partial class CityVista : MonoBehaviour
    {
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<MeshRenderer> approachCity=new List<MeshRenderer>(22);
        readonly List<MeshRenderer> approachSignal=new List<MeshRenderer>(4);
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
            surface.SetVector("_RingOrigin",transform.TransformPoint(VistaGeometry.focus));
            district = new GameObject("City | V2");
            district.transform.SetParent(transform, false);
            surface.SetFloat("_Unveil",19);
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
            if (data.walkCycle.Count != 0) mesh.SetUVs(0,data.walkCycle);
            mesh.SetTriangles(data.index, 0);
            if (data.walkCycle.Count != 0)
            {
                Bounds b = mesh.bounds;
                b.Expand(new V(.4f,.45f,6f));
                mesh.bounds = b;
            }
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            var part = new GameObject(label);
            part.layer = gameObject.layer;
            part.transform.SetParent(district.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            if (data.part!=VistaGeometry.Part.Other)
            {
                var block=new MaterialPropertyBlock();
                block.SetFloat("_VistaPart",(float)data.part);
                if(label==VistaGeometry.RelayTowers)
                {
                    V relay=VistaGeometry.RelayBackdrop;
                    block.SetVector("_RelayFront",new Vector4(relay.x,relay.y,relay.z,1));
                }
                renderer.SetPropertyBlock(block);
                if(data.part==VistaGeometry.Part.Gate || data.part==VistaGeometry.Part.Crowd)
                    approachSignal.Add(renderer);
                else approachCity.Add(renderer);
            }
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
            if (haze) Destroy(haze);
            if (contact) Destroy(contact);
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
        const float Turn = 6.28318530718f;
        const int Ink=0x192730, Joint=0x2c3e48, Iron=0x435760, Zinc=0x677981,
            Stone=0x859297, Pearl=unchecked((int)0xadbde3e5), Gold=unchecked((int)0xfffeeac0);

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

        internal void Build(Action<string,VistaGeometry> emit, bool forest=false)
        {
            Gate(forest);
            Flush("01 | Far ring",emit,Part.Gate);
            Valley(forest);
            Flush("Viaducts",emit,Part.Pier);
            Neighbourhood(emit,forest);
        }

        // Material regions share one shader. All properties are scoped to the individual renderer.
        internal enum Part { Other, Arcade, Pavement, Exchange, Flats, Crowd, Pier, Grove, Gate, Rail }
        internal Part part;
        void Flush(string name,Action<string,VistaGeometry> emit,Part region=Part.Other)
        {
            part=region;
            emit(name,this);
            part=Part.Other;
            points.Clear(); paint.Clear(); index.Clear();
        }
    }
}
