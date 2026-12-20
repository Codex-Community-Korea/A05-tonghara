using UnityEngine;
using System.Collections.Generic;
namespace Signa {
    // One shared mesh per architecture, with metre-scale details independent of height.
    internal sealed class StreetBlocks {
        readonly Mesh[] variants=new Mesh[6];
        readonly Mesh cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        public readonly Material finish=new Material(Resources.Load<Shader>("StreetBrick"));
        public static float Height(int variant)=>6+variant*2;
        public Mesh Get(int variant){
            if(variants[variant])return variants[variant];
            var points=cube.vertices;
            var faces=cube.triangles;
            var v=new List<Vector3>();
            var c=new List<Color>();
            var idx=new List<int>();
            void Part(Vector3 p,Vector3 size,Color color,int side=0){
                var rotation=Quaternion.Euler(0,90*side,0);
                int start=v.Count;
                foreach(var point in points){
                    v.Add(rotation*(p+Vector3.Scale(point,size)));
                    c.Add(color);
                }
                foreach(int f in faces)idx.Add(start+f);
            }
            float h=Height(variant);
            Color trim=new Color(.21f,.265f,.28f),dark=new Color(.075f,.116f,.14f);
            Color light=variant%2==0?new Color(1,.62f,.22f):new Color(.56f,.87f,.94f);
            Color tile=Color.Lerp(new Color(.45f,.32f,.27f),new Color(.26f,.36f,.405f),variant/5f);
            Part(new Vector3(0,h*.5f,0),new Vector3(12,h,12),tile);
            Part(new Vector3(0,h-.12f,0),new Vector3(12.4f,.24f,12.4f),trim);
            Part(new Vector3(0,.025f,0),new Vector3(13.9f,.05f,13.9f),new Color(.38f,.43f,.44f));
            for(int s=0;s<4;s++){
                Part(new Vector3(0,1.24f,6.02f),new Vector3(10.9f,2.44f,.06f),dark,s);
                for(int i=-3;i<=3;i++)Part(new Vector3(i*1.64f,1.25f,6.09f),new Vector3(.09f,2.5f,.13f),trim,s);
                Part(new Vector3(0,2.58f,6.36f),new Vector3(11,.2f,.89f),trim,s);
                Part(new Vector3(0,2.57f,6.82f),new Vector3(3,.085f,.04f),light,s);
                Part(new Vector3(.68f,1.12f,6.14f),new Vector3(.06f,.56f,.055f),light,s);
                for(float y=4;y<h-.6f;y+=2){
                    for(int i=-3;i<=3;i++){
                        bool lit=((int)y+3*i+7*s+variant)%11==0;
                        Part(new Vector3(i*1.56f,y,6.024f),new Vector3(variant%2==0?1.36f:1.03f,1.16f,.08f),lit?light:dark,s);
                    }
                    Part(new Vector3(0,y-.64f,6.08f),new Vector3(11.6f,.1f,.22f),trim,s);
                }
                Part(new Vector3(0,h+.015f,5.8f),new Vector3(6,.03f,.08f),light,s);
                Part(new Vector3(0,.016f,8.96f),new Vector3(3,.025f,.065f),Color.gray,s);
            }
            Part(new Vector3(-4,h+.68f,-4),new Vector3(2,1.36f,2),trim);
            for(int k=0;k<6;k++)Part(new Vector3(-4,h+.24f+k*.17f,-2.98f),new Vector3(1.68f,.08f,.06f),dark);
            var mesh=variants[variant]=new Mesh();
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();
            return mesh;
        }
        public void Dispose(){
            foreach(var m in variants)if(m)Object.Destroy(m);
            Object.Destroy(finish);
        }
    }
}
