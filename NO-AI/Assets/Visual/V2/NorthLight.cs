using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    public sealed partial class CityVista
    {
        Material haze, contact;

        // One transparent mesh under the whole procession, before the distance air pass.
        // Its two sharp heel contacts use exactly the same stride function as the feet.
        void SoleShadows(List<Vector4> tracks,V seam)
        {
            Shader shader=Resources.Load<Shader>("SignaSoleV2");
            if(!shader || !shader.isSupported || tracks.Count==0)return;
            contact=new Material(shader){name="Vista | boot contact"};
            contact.SetVector("_NorthSeam",seam);
            var positions=new List<V>(tracks.Count*12);
            var tags=new List<Vector4>(tracks.Count*12);
            var uvs=new List<Vector2>(tracks.Count*12);
            var indices=new List<int>(tracks.Count*18);
            foreach(var walk in tracks)
            {
                for(int side=-1;side<=1;side++)
                {
                    int first=positions.Count;
                    for(int k=0;k<4;k++)
                    {
                        float u=k==0||k==3?-1:1,v=k<2?-1:1;
                        float x=side==0 ? .374f*u : .105f*side+.152f*u;
                        float z=side==0 ? .849f*v-.314f : .049f+.269f*v;
                        V p=new V(walk.x+x*walk.w,seam.y+.0018f,walk.y+z*walk.w);
                        positions.Add(transform.InverseTransformPoint(p));
                        uvs.Add(new Vector2(u,v));
                        tags.Add(new Vector4(walk.z,walk.w,side,0));
                    }
                    indices.Add(first); indices.Add(first+2); indices.Add(first+1);
                    indices.Add(first); indices.Add(first+3); indices.Add(first+2);
                }
            }
            var mesh=new Mesh{name="North | foot contact"};
            meshes.Add(mesh);
            mesh.SetVertices(positions);
            mesh.SetUVs(0,tags);
            mesh.SetUVs(1,uvs);
            mesh.SetTriangles(indices,0);
            Bounds b=mesh.bounds;
            b.Expand(new V(.7f,.6f,7));
            mesh.bounds=b;
            mesh.UploadMeshData(true);
            Mount(mesh,contact);
        }

        // Draw in depth order, behind all opaque objects. V7 provides the ambient air.
        // The rear wash, local lens scatter and thin bands above the pavement share a draw.
        void NorthLight(V ring,V seam)
        {
            Shader light=Resources.Load<Shader>("SignaNorthLightV2");
            if(!light || !light.isSupported) return;
            haze=new Material(light){name="Vista | light through the aperture"};
            var positions=new List<V>(36);
            var coords=new List<V>(36);
            var triangles=new List<int>(54);
            void Band(V centre,float rx,float ry,float profile,bool floor=false)
            {
                int start=positions.Count;
                for(int j=0;j<4;j++)
                {
                    float u=j==0||j==3?-1:1,v=j<2?-1:1;
                    V offset=floor?new V(u*rx,0,v*ry):new V(u*rx,v*ry,0);
                    positions.Add(transform.InverseTransformPoint(centre+offset));
                    coords.Add(new V(u,v,profile));
                }
                triangles.Add(start); triangles.Add(start+2); triangles.Add(start+1);
                triangles.Add(start); triangles.Add(start+3); triangles.Add(start+2);
            }
            // Two soft horizontal layers stay below the lowest traversable surface.
            // They share the existing haze draw and only cover the river channel.
            Band(seam+new V(32,-21.5f,16.9f),31,19,8,true);
            Band(seam+new V(23,-10.7f,21.6f),22,11,7,true);
            Band(ring+new V(1.3f,-.8f,4.8f),28.6f,27.5f,0);
            Band(ring-V.forward*(VistaGeometry.RingScale*2.48f),8.4f,8.4f,1);
            Band(seam+new V(0,.74f,52f),17.3f,6.1f,2);
            Band(seam+new V(0,.67f,29f),12.9f,4.45f,3);
            Band(seam+new V(0,.51f,14f),9.5f,2.3f,4);
            Band(seam+new V(-.71f,.341f,6.15f),9.61f,1.247f,5);
            // Local spill under the market awning, touching the first stair.
            // Ends inside the existing apron. No renderer or real-time light added.
            Band(seam+new V(8.26f,.016f,-7.796f),.837f,.914f,6,true);
            var mesh=new Mesh{name="North | scattered light"};
            meshes.Add(mesh);
            mesh.SetVertices(positions);
            mesh.SetUVs(0,coords);
            mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);
            Mount(mesh,haze);
        }

        void Mount(Mesh mesh,Material material)
        {
            var part=new GameObject(mesh.name){layer=gameObject.layer};
            part.transform.SetParent(district.transform,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            approachSignal.Add(renderer);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
    }
}
