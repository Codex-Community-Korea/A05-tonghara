using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    public sealed partial class CityVista
    {
        // The route owns every collider. Only substitute a visible surface after it has a mesh.
        void DressPromenade(Transform forest,VistaGeometry geo)
        {
            if (!forest.Find("West overlook rail") && !forest.Find("East arcade rail")) return;
            var replaced=new List<Transform>(7);
            foreach(Transform edge in forest)
            {
                if (!edge.TryGetComponent(out MeshRenderer old) || !old.enabled || old.forceRenderingOff) continue;
                if (geo.PromenadeEdge(edge.name,edge.position,edge.lossyScale)) replaced.Add(edge);
            }
            if (replaced.Count==0) return;
            geo.FinishEdges((label,mesh) =>
            {
                for (int j=0;j<mesh.points.Count;j++)
                    mesh.points[j]=transform.InverseTransformPoint(mesh.points[j]);
                Install(label,mesh);
            });
            foreach (Transform edge in replaced) Cover(edge);
        }
    }

    internal sealed partial class VistaGeometry
    {
        const int Hematite=0x663e2e, Salt=0x99988a, RailOxide=0xa56538, Pine=0x345052;
        const int SignalGlass=unchecked((int)0xd5ffc57f);

        internal bool PromenadeEdge(string id,V centre,V size)
        {
            if(size.x<=0 || size.y<=0 || size.z<=0)return false;
            V inside;
            switch(id)
            {
                case "West overlook rail": case "East arcade rail": case "Yard north rail": inside=-Z;break;
                case "West parapet": inside=X;break;
                case "Loading parapet": inside=-X;break;
                case "Market south curb": inside=Z;break;
                case "West dead end shutter": WestShutter(centre,size); return true;
                default:return false;
            }
            float span=inside.x==0 ? size.x : size.z;
            float thickness=inside.x==0 ? size.z : size.x;
            if(span<.4f || size.y<.6f)return false;
            bool lookout=id=="West overlook rail" || id=="East arcade rail";
            Railing(centre-Y*(size.y*.5f),inside,span,thickness,size.y,lookout);
            return true;
        }

        internal void FinishEdges(Action<string,VistaGeometry> emit) => Flush("Promenade | coping and ironwork",emit);

        void Railing(V origin,V n,float length,float thickness,float h,bool lookout)
        {
            V along=V.Cross(Y,n);
            float toe=lookout?.146f:.236f;
            // Recessed stone joints, cast drip edge, then a narrow sill under the posts.
            Panel(origin+Y*(toe*.42f),n,length,toe*.92f,thickness*.82f,Ink);
            Panel(origin-Y*.152f-n*(thickness*.45f),n,length,.29f,thickness+.056f,Joint);
            Panel(origin-Y*.303f-n*(thickness*.55f),n,length,.061f,thickness+.11f,Zinc);
            int stones=(int)Math.Ceiling(length/.71f);
            float pitch=length/stones;
            for (int j=0;j<stones;j++)
            {
                V stone=origin+along*((j+.5f)*pitch-length*.5f);
                int color=j%5==0?0x53615e:j%3==0?0x626a66:0x737b74;
                Panel(stone+Y*(toe*.5f),n,pitch-.012f,toe,thickness+.014f,color);
                Panel(stone+Y*(toe+.006f),n,pitch-.009f,.036f,thickness+.032f,j%4==1?Zinc:0x838478);
                if (j%3==1)
                    Panel(stone+n*(thickness*.5f+.011f)+Y*.053f,n,pitch*.42f,.092f,.011f,0x4a5550);
            }

            int bays=Math.Max(1,(int)Math.Ceiling(length/1.72f));
            float increment=(length-.136f)/bays;
            V start=origin-along*(increment*bays*.5f);
            for(int j=0;j<=bays;j++)
            {
                V p=start+along*(j*increment);
                bool end=j==0 || j==bays;
                float flange=end?.133f:.098f;
                Panel(p+Y*((toe+h)*.5f),n,flange,h-toe,flange,Joint);
                Panel(p+Y*(toe+.061f),n,flange+.068f,.086f,flange+.056f,Hematite);
                Panel(p+Y*(toe+.129f),n,flange+.027f,.061f,flange+.037f,Iron);
                Panel(p+Y*(h-.065f),n,flange+.025f,.094f,flange+.028f,Rust);
                Panel(p+Y*(h-.006f),n,flange+.043f,.028f,flange+.043f,Iron);
                Panel(p+Y*(h-.165f)+n*(flange*.52f),n,flange*.82f,.078f,.015f,end?SignalGlass:Salt);
                for(int k=1;k<=2;k++)
                {
                    float y=toe+(h-toe)*(.326f*k);
                    Panel(p+Y*y+n*(flange*.54f),n,.037f,.039f,.019f,Zinc);
                }
                if (j==bays) continue;
                V cap=p+Y*(h-.052f);
                V mid=p+along*(increment*.5f);
                // Worn handrail with oxide seams, two thin tension members and bolted collars.
                Tube(cap,cap+along*increment,Y,n,.041f,j%3==0?Rust:0x744b34);
                for(int k=1;k<=2;k++)
                {
                    float y=toe+(h-toe)*(.326f*k);
                    Panel(mid+Y*y,n,increment,.026f,.03f,k==1?Iron:Joint);
                }
                Panel(mid+Y*((toe+h)*.5f),n,.029f,h-toe-.073f,.031f,Iron);
                for(int s=-1;s<=1;s+=2)
                {
                    V b=mid+along*(s*(increment*.5f-.102f))+Y*(h-.052f);
                    Tube(b-along*.034f,b+along*.034f,Y,n,.047f,Iron);
                    Panel(b+Y*(toe+(h-toe)*.652f-h+.052f),n,.058f,.06f,.05f,Hematite);
                }
                if(j%3!=1)
                {
                    V tape=cap+along*(increment*.26f);
                    Tube(tape,tape+along*.17f,Y,n,.0426f,j%2==0?RailOxide:0x92764a);
                    Tube(tape+along*.191f,tape+along*.22f,Y,n,.0426f,Salt);
                }
            }
        }

        // The closed west end is a full-height obstruction. Keep the existing route sign legible.
        void WestShutter(V centre,V size)
        {
            V n=X,u=-Z;
            V foot=centre-Y*(.5f*size.y);
            float half=size.z*.5f, face=size.x*.5f;
            Panel(centre,n,size.z,size.y,size.x*.72f,Joint);
            for(int sign=-1;sign<=1;sign+=2)
            {
                V edge=foot+u*(sign*(half-.17f));
                for(int k=0;k<9;k++)
                    Panel(edge+Y*((k+.5f)*size.y/9),n,.331f,size.y/9-.013f,size.x,k%4==0?0x616a69:Plaster);
                V leaf=foot+u*(sign*half*.46f);
                float w=half-.35f;
                for(int k=0;k<19;k++)
                {
                    V strip=leaf+Y*(.087f+k*.149f)+n*(face-.034f);
                    Panel(strip,n,w,.136f,.038f,k%6==3?0x425658:Pine);
                    Panel(strip+Y*.061f+n*.021f,n,w,.027f,.028f,Iron);
                }
                Panel(leaf+Y*.084f+n*(face+.008f),n,w,.135f,.063f,Rust);
                Panel(leaf+Y*.65f+n*(face+.023f),n,.49f,.094f,.067f,Ink);
                Panel(leaf+Y*.67f+n*(face+.063f),n,.42f,.031f,.03f,Zinc);
                Panel(leaf+Y*2.92f+n*(face+.025f),n,w*.58f,.064f,.088f,SignalGlass);
            }
            Panel(centre+n*face,n,.103f,size.y,.08f,Iron);
            Panel(foot+Y*(size.y-.105f),n,size.z+.046f,.217f,size.x+.12f,Joint);
            Panel(foot+Y*size.y,n,size.z+.061f,.064f,size.x+.19f,Rust);
        }
    }
}
