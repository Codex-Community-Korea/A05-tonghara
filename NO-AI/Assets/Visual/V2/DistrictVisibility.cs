using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // Conservative camera volume around the entire route including free orbit,
        // both swings, a fall through y=-6, the closing insert and the junction reflection.
        // Testing the most favourable corner proves a face is behind its own plane
        // for every point inside. No view-dependent mesh rebuilding or angle cutoff.
        internal static readonly V EyeMin=new V(-35,-14,-14);
        internal static readonly V EyeMax=new V(57,27,72);

        static bool AlwaysBehind(V a,V b,V c,V low,V high)
        {
            V normal=V.Cross(b-a,c-a);
            V corner=new V(normal.x<0?low.x:high.x,
                           normal.y<0?low.y:high.y,
                           normal.z<0?low.z:high.z);
            return V.Dot(corner-a,normal)<-.00002f;
        }

        internal void StripHiddenFaces(V seam)
        {
            // Only fixed hard-edged quads created by Face. Never touch deforming
            // citizens, other artists' roofs, route objects or transparent meshes.
            if(part==Part.Other || part==Part.Rail || part==Part.Crowd || walkCycle.Count!=0 ||
               points.Count%4!=0 || index.Count!=points.Count/4*6)return;
            V offset=seam-new V(-3,0,29.42f);
            V low=offset+EyeMin,high=offset+EyeMax;
            int dst=0,tri=0;
            for(int j=0;j<points.Count;j+=4)
            {
                V a=points[j],b=points[j+1],c=points[j+2],d=points[j+3];
                if(AlwaysBehind(a,b,c,low,high) && AlwaysBehind(a,c,d,low,high))continue;
                if(dst!=j)
                {
                    for(int k=0;k<4;k++)
                    {
                        points[dst+k]=points[j+k];
                        paint[dst+k]=paint[j+k];
                    }
                }
                // Index order already repeats 0 1 2 0 2 3 for every quad.
                dst+=4;
                tri+=6;
            }
            if(dst==points.Count)return;
            points.RemoveRange(dst,points.Count-dst);
            paint.RemoveRange(dst,paint.Count-dst);
            index.RemoveRange(tri,index.Count-tri);
        }
    }
}
