using UnityEngine;
using System.Collections.Generic;
namespace Signa {
public sealed class FarBeacon:MonoBehaviour {
    Mesh mesh;
    Material mat;
    void Start(){
        var v=new List<Vector3>();
        var c=new List<Color>();
        var id=new List<int>();
        var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var points=cube.vertices;
        var faces=cube.triangles;
        void Box(Vector3 p,Vector3 size,float value,float angle=0){
            var rotation=Quaternion.AngleAxis(angle,Vector3.right);
            int offset=v.Count;
            foreach(var point in points){
                v.Add(p+rotation*Vector3.Scale(point,size));
                c.Add(value>1?new Color(0,0,0,1):new Color(value*.86f,value,value*1.06f,0));
            }
            foreach(int f in faces)id.Add(offset+f);
        }
        var center=new Vector3(79,10,20);
        for(int i=0;i<144;i++){
            float angle=i*2.5f;
            Vector3 r=Quaternion.AngleAxis(angle,Vector3.right)*Vector3.up;
            Box(center+r*9,new Vector3(2,1.4f,.43f),.19f,angle);
            Box(center+r*7.95f,new Vector3(.45f,.14f,.36f),2,angle);
            Box(center+r*6.9f,new Vector3(.6f,.25f,.32f),.25f,angle);
            if(i%3==0)Box(center+r*10,new Vector3(2.45f,1.3f,.3f),.09f,angle);
        }
        for(int i=-10;i<=10;i++){
            float width=.16f+1.45f*Mathf.Pow(1-Mathf.Abs(i)/10f,2);
            Box(center+Vector3.up*i*.6f,new Vector3(1,.62f,width),2);
        }
        mesh=new Mesh();
        mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(id,0);mesh.RecalculateNormals();
        mat=new Material(Resources.Load<Shader>("FarBeacon"));
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(mat)Destroy(mat);}
}
}
