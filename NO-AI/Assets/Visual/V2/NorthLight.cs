using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    public sealed partial class CityVista
    {
        Material haze;

        // Draw in depth order, behind all opaque objects. V7 provides the ambient air.
        // The rear wash, local lens scatter and thin bands above the pavement share a draw.
        void NorthLight(V ring,V seam)
        {
            Shader light=Resources.Load<Shader>("SignaNorthLightV2");
            if(!light || !light.isSupported) return;
            haze=new Material(light){name="Vista | light through the aperture"};
            var positions=new List<V>(20);
            var coords=new List<V>(20);
            var triangles=new List<int>(30);
            void Band(V centre,float rx,float ry,float profile)
            {
                int start=positions.Count;
                for(int j=0;j<4;j++)
                {
                    float u=j==0||j==3?-1:1,v=j<2?-1:1;
                    positions.Add(transform.InverseTransformPoint(centre+new V(u*rx,v*ry,0)));
                    coords.Add(new V(u,v,profile));
                }
                triangles.Add(start); triangles.Add(start+2); triangles.Add(start+1);
                triangles.Add(start); triangles.Add(start+3); triangles.Add(start+2);
            }
            Band(ring+new V(1.3f,-.8f,4.8f),28.6f,27.5f,0);
            Band(ring-V.forward*(VistaGeometry.RingScale*2.48f),8.4f,8.4f,1);
            Band(seam+new V(0,.74f,52f),17.3f,6.1f,2);
            Band(seam+new V(0,.67f,29f),12.9f,4.45f,3);
            Band(seam+new V(0,.51f,14f),9.5f,2.3f,4);
            var mesh=new Mesh{name="North | scattered light"};
            meshes.Add(mesh);
            mesh.SetVertices(positions);
            mesh.SetUVs(0,coords);
            mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);
            var part=new GameObject(mesh.name){layer=gameObject.layer};
            part.transform.SetParent(district.transform,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=haze;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
    }
}
