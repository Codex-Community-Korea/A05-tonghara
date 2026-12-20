using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    // All points use the street's metre grid. No gameplay or physics components.
    public sealed class HollowTrail : MonoBehaviour
    {
        Mesh field,wood;
        Material loam,leaves;
        GameObject land,grove;
        void Start()
        {
            Shader soil=Resources.Load<Shader>("HollowLoam");
            Shader leaf=Resources.Load<Shader>("SignaSunbank");
            if(!soil || !leaf || !soil.isSupported || !leaf.isSupported) return;
            var ground=new HollowGround();
            ground.Build();
            field=new Mesh { name="Hollow | worn path and moss" };
            field.SetVertices(ground.vertices);
            field.SetUVs(0,ground.channels);
            field.SetTriangles(ground.indices,0);
            field.RecalculateNormals();
            var garden=new Sunbank.Garden();
            garden.Hollow();
            wood=garden.Finish();
            wood.name="Hollow | valley trees and undergrowth";
            loam=new Material(soil);
            leaves=new Material(leaf);
            land=Attach(field,loam);
            grove=Attach(wood,leaves);
        }

        GameObject Attach(Mesh mesh,Material paint)
        {
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(transform,false);
            obj.transform.SetPositionAndRotation(V.zero,Quaternion.identity);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var display=obj.AddComponent<MeshRenderer>();
            display.sharedMaterial=paint;
            display.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj;
        }
        void OnDestroy()
        {
            if(land)Destroy(land);
            if(grove)Destroy(grove);
            if(field)Destroy(field);
            if(wood)Destroy(wood);
            if(loam)Destroy(loam);
            if(leaves)Destroy(leaves);
        }
    }

    internal sealed class HollowGround
    {
        internal readonly List<V> vertices=new(24000);
        internal readonly List<Vector4> channels=new(24000);
        internal readonly List<int> indices=new(140000);
        internal static readonly V[] line={
            new V(0,0,5),new V(-3,0,8.7f),new V(-7.5f,0,10.7f),new V(-12,0,10.5f),
            new V(-17,0,6),new V(-22,0,6.6f),new V(-24,0,12.8f),new V(-21.4f,0,18.6f),
            new V(-16,0,19.2f),new V(-10.9f,0,19),new V(-3,0,19)
        };
        internal static float Smooth(float a,float b,float x){
            float t=Mathf.Clamp01((x-a)/(b-a));
            return t*t*(3-2*t);
        }
        internal static float Distance(float x,float z)
        {
            float best=10000;
            for(int i=1;i<line.Length;i++){
                V a=line[i-1],b=line[i];
                float dx=b.x-a.x,dz=b.z-a.z;
                float u=Mathf.Clamp01(((x-a.x)*dx+(z-a.z)*dz)/(dx*dx+dz*dz));
                float px=x-a.x-u*dx,pz=z-a.z-u*dz;
                best=Mathf.Min(best,px*px+pz*pz);
            }
            return Mathf.Sqrt(best);
        }
        static float Wave(float x,float z) =>
            .54f*Mathf.Sin(.89f*x+.29f*z)+.31f*Mathf.Cos(.55f*z-.51f*x)+.15f*Mathf.Sin(x*2.44f-z*1.52f);
        internal static float Crest(float x,float z)
        {
            float bend=14.41f+.36f*Mathf.Sin(x*.82f)+.16f*Mathf.Sin(x*1.61f);
            float ridge=1-Smooth(.28f,2.53f,Mathf.Abs(z-bend));
            return ridge*Smooth(-19.7f,-15.7f,x)*(1-Smooth(-2.3f,.2f,x));
        }
        static float Height(float x,float z,float d)
        {
            float wave=Wave(x,z);
            float rim=Mathf.Max(Mathf.Max(-28-x,-1-z),z-23.4f);
            float upland=Smooth(-.9f,9.6f,rim);
            float swale=.29f+.18f*wave+.14f*Mathf.Sin(z*.45f+x*.63f);
            float crown=Crest(x,z)*(2.78f+.64f*wave+.53f*Mathf.Sin(x*.64f));
            float peak=upland*(4.7f+2.16f*Mathf.Sin(.23f*x+.31f*z)+1.21f*wave);
            float gentle=Smooth(2.63f,4.13f,d);
            float lift=Smooth(2.58f,3.81f,d)*crown;
            // Lower the ground inside the reed ring. Keep a continuous, shallow pool.
            float pool=1-Smooth(.59f,1.63f,Mathf.Abs(x+20.4f-.48f*Mathf.Cos(z*1.24f)));
            swale*=1-.96f*pool*Smooth(8.1f,10.8f,z)*(1-Smooth(13.6f,16.35f,z));
            float baseY=.042f+.0025f*wave;
            // Blend back into the existing porch and the market's original asphalt.
            baseY-=.081f*Smooth(-5.2f,-1.3f,x)*(1-Smooth(6.5f,8.65f,z));
            baseY-=.066f*Smooth(-11.84f,-10.56f,x)*Smooth(16.4f,17.35f,z);
            return baseY+gentle*(swale+peak)+lift;
        }
        internal static float Level(float x,float z)=>Height(x,z,Distance(x,z));

        internal void Build()
        {
            // One continuous sheet. The UV distance channel defines the clay ribbon on
            // the same triangles as the wet margins; no coplanar second path.
            const int nx=158,nz=152;
            for(int j=0;j<=nz;j++){
                float z=j<22 ? -1-(22-j)*(.35f+.027f*(22-j)) :
                    j>122 ? 23.4f+(j-122)*(.34f+.019f*(j-122)) : -1+(j-22)*.244f;
                for(int i=0;i<=nx;i++){
                    float x=i<32?-28-(32-i)*(.28f+.016f*(32-i)):-28+(i-32)*.22f;
                    float d=Distance(x,z);
                    float wave=Wave(x,z);
                    float meadow=Smooth(-12,-21,x);
                    float y=Height(x,z,d);
                    float wear=d+.13f*wave+.065f*Mathf.Sin(x*2.35f+z*.77f);
                    float hollow=1-Smooth(.1f,1.12f,Mathf.Abs(x+20.4f-.48f*Mathf.Cos(z*1.24f)));
                    float wet=hollow*Smooth(8.12f,10.87f,z)*(1-Smooth(13.42f,16.6f,z));
                    vertices.Add(new V(x,y,z));
                    channels.Add(new Vector4(wear,meadow,wet,Crest(x,z)));
                    if(i==0||j==0) continue;
                    // Keep the gate, city and original cabin floor completely outside.
                    if(x> -9.66f && (z<6.51f || z>16.18f)) continue;
                    if(z>23.42f && x> -15.25f)continue;
                    if(z>16.18f && x> -10.52f)continue;
                    if(z<5.4f && x> -10.2f)continue;
                    int q=vertices.Count-1;
                    indices.Add(q-nx-2);indices.Add(q-1);indices.Add(q);
                    indices.Add(q-nx-2);indices.Add(q);indices.Add(q-nx-1);
                }
            }
        }
    }

    internal sealed partial class Sunbank
    {
        internal sealed partial class Garden
        {
            static V SoilAt(float x,float z)=>new V(x,HollowGround.Level(x,z),z);

            // Trunks fork at different heights. Small terminal sprays share the
            // Sunbank shader and a branch-local leaf silhouette.
            void Alder(float x,float z,float h,float radius,bool distant=false)
            {
                V root=SoilAt(x,z)-Up*.18f;
                float phase=R(0,6.283f);
                V lean=new V(Mathf.Cos(phase),0,Mathf.Sin(phase));
                V baseFork=root+Up*h*R(.39f,.55f)+lean*h*.042f;
                V knee=V.Lerp(root,baseFork,.43f)-V.Cross(lean,Up)*radius*.47f;
                V top=baseFork+Up*h*.42f-lean*h*.125f;
                Limb(root,knee,radius*1.23f,radius*.86f,0x393629);
                Limb(knee,baseFork,radius*.87f,radius*.64f,0x3b3b30);
                Limb(baseFork,top,radius*.64f,radius*.18f,0x454239);
                if(!distant)for(int j=0;j<5;j++){
                    float a=phase+1.2566f*j;
                    V foot=root+new V(Mathf.Sin(a),0,Mathf.Cos(a))*(radius*R(1.8f,3.6f));
                    Limb(root+Up*radius*2.48f,SoilAt(foot.x,foot.z)-Up*.043f,radius*.49f,.026f,0x46412e);
                }
                int forks=distant?4:7;
                for(int j=0;j<forks;j++){
                    float a=phase+2.39996f*j;
                    V d=new V(Mathf.Sin(a),0,Mathf.Cos(a)),side=V.Cross(Up,d);
                    V from=V.Lerp(baseFork,top,j/(float)forks);
                    V elbow=from+(d*R(.084f,.151f)+Up*R(.036f,.108f))*h;
                    V tip=elbow+(d*R(.062f,.11f)+Up*R(.05f,.158f)+side*.052f)*h;
                    Limb(from,elbow,radius*.39f,radius*.18f,0x34332c);
                    Limb(elbow,tip,radius*.18f,.012f,0x403e33);
                    if(distant){
                        Crown(tip,h*R(.16f,.26f),h*.117f,false,j%2==0?0x415743:0x526545);
                        continue;
                    }
                    V bud=elbow+(side*(j%2==0?.12f:-.12f)+Up*.13f)*h;
                    Limb(elbow,bud,radius*.12f,.009f,0x514837);
                    Lace(tip,h*R(.17f,.259f),h*.113f,a);
                    Lace(bud,h*.139f,h*.086f,a+.78f);
                }
            }

            // Rounded weathering planes with a broken rim of moss. Sink the
            // lower ring through sloped terrain instead of balancing on a point.
            void Boulder(V p,float radius,float h)
            {
                float phase=R(0,6);
                V Ring(int j,int k){
                    float a=phase+k*.785398163f;
                    float w=(j==0?.94f:j==1?1:j==2?.72f:.41f)*radius;
                    float rise=j==0?-radius*1.31f:j==1?h*.29f:j==2?h*.79f:h*.97f;
                    return p+new V(w*(Mathf.Sin(a)+.067f*j),rise+.12f*h*Mathf.Sin(a*3.16f+j*.43f),
                        w*(.79f*Mathf.Cos(a)+.061f*Mathf.Sin(a*2)));
                }
                for(int k=0;k<8;k++){
                    for(int j=0;j<3;j++){
                        V a=Ring(j,k),b=Ring(j,(k+1)%8),c=Ring(j+1,(k+1)%8),d=Ring(j+1,k);
                        int tint=j==2?0x646b3e:j==0?0x45463b:k%3==1?0x596046:0x6b6b5a;
                        Quad(a,b,c,d,tint);
                    }
                    Facet(Ring(3,k),Ring(3,(k+1)%8),p+Up*h,0x626a3b);
                }
            }

            void Bloom(V p,float h)
            {
                V tip=p+new V(.052f,h,-.039f);
                Facet(p-V.right*.006f,p+V.right*.006f,tip,0x6c7c44,0,0,88);
                for(int i=0;i<5;i++){
                    float a=i*1.2566f+h*2;
                    V along=new V(Mathf.Cos(a),.34f,Mathf.Sin(a));
                    V far=tip+along*.047f;
                    V left=tip+along*.029f+V.Cross(Up,along)*.014f;
                    V right=tip+along*.029f-V.Cross(Up,along)*.014f;
                    Facet(tip,left,far,0xe6e0ba,88,88,88);
                    Facet(tip,far,right,0xf7ebc7,88,88,88);
                }
            }

            internal void Hollow()
            {
                // Soft northern saddle replaces the short direct exit. Keep sight
                // down the meadow, then reveal the city through the eastern gap.
                for(int i=0;i<8;i++){
                    float x=-2.34f-i*1.95f;
                    float z=14.32f+.32f*Mathf.Sin(x*.8f);
                    Alder(x,z,R(5.43f,8.81f),R(.19f,.34f));
                }
                Alder(-10.88f,6.64f,7.48f,.37f);
                Alder(-14.12f,4.11f,6.51f,.24f);
                Alder(-18.76f,2.71f,8.34f,.39f);
                Alder(-25.93f,4.42f,7.87f,.31f);
                Alder(-27.85f,11.35f,9.38f,.42f);
                Alder(-26.89f,18.32f,6.98f,.29f);
                Alder(-22.6f,22.42f,7.27f,.39f);
                Alder(-17.3f,23.11f,8.76f,.38f);
                Alder(-12.09f,23.01f,7.82f,.31f);
                for(int j=0;j<46;j++){
                    float x=R(-42,-14.87f),z=R(-7,33);
                    if(j%3==0) z=R(-9,-1.54f);
                    else if(j%3==1) x=R(-43,-30.02f);
                    else z=R(25.5f,36.36f);
                    if(x> -15.4f&&z>23)x=-16.4f;
                    Alder(x,z,R(5.5f,12.42f),R(.17f,.48f),true);
                }
                // Broken stone, ferns and soft bushes rooted in the bank.
                for(int i=0;i<94;i++){
                    float x=R(-17.87f,-1.56f), z=R(12.39f,15.97f);
                    if(HollowGround.Distance(x,z)<3.52f)continue;
                    V p=SoilAt(x,z);
                    if(i%3==0)Boulder(p,R(.28f,.66f),R(.28f,.64f));
                    V end=p+new V(R(-.28f,.28f),R(.37f,.98f),R(-.23f,.23f));
                    Limb(p-Up*.083f,end,.022f,.006f,0x4b4536);
                    Lace(end,R(.37f,.79f),R(.21f,.52f),R(0,6));
                }
                for(int j=0;j<236;j++){
                    float x=R(-30.7f,-9.94f),z=R(-.2f,23.2f);
                    if(x> -14.6f && z>16.03f)continue;
                    float distance=HollowGround.Distance(x,z);
                    if(distance<2.92f)continue;
                    V p=SoilAt(x,z);
                    if(j%6==0 && distance>3.23f)Boulder(p,R(.29f,.56f),R(.18f,.51f));
                    if(j%11==0)Fern(p,V.left,R(.36f,.64f));
                }
                for(int j=0;j<1180;j++){
                    float x=R(-30,-6.36f),z=R(.66f,23.21f);
                    if(x> -10.7f && (z<7.3f||z>16))continue;
                    if(x> -14.55f && z>16.31f)continue;
                    float d=HollowGround.Distance(x,z);
                    if(d<1.24f)continue;
                    float h=d<2.99f?R(.067f,.178f):R(.19f,.64f);
                    V p=SoilAt(x,z);
                    Grass(p,h,6);
                    if(j%9==0 && d>2.72f && d<5.5f){
                        for(int i=0;i<6;i++){
                            V flower=SoilAt(x+R(-.24f,.24f),z+R(-.24f,.24f));
                            Bloom(flower,R(.21f,.48f));
                        }
                    }
                }
                // Irregular bands of bent grass under the tree line. The path
                // edges follow actual distance, including the return bend.
                for(int i=0;i<265;i++){
                    float x=R(-27.9f,-9.81f),z=R(3.2f,21.56f);
                    if(x> -14.55f && z>16.03f)continue;
                    float d=HollowGround.Distance(x,z);
                    if(d<1.29f || d>3.56f)continue;
                    for(int k=0;k<4;k++){
                        float a=x+R(-.25f,.25f),b=z+R(-.27f,.27f);
                        Grass(SoilAt(a,b),d<3?R(.087f,.183f):R(.16f,.43f),5);
                    }
                }
                for(int j=0;j<62;j++){
                    float x=R(-17.37f,-2.28f),z=R(12.85f,15.68f);
                    if(HollowGround.Distance(x,z)<3.25f)continue;
                    V p=SoilAt(x,z);
                    for(int k=0;k<3;k++){
                        float a=x+R(-.34f,.34f),b=z+R(-.21f,.21f);
                        Grass(SoilAt(a,b),R(.26f,.67f),6);
                    }
                    if(j%5==0)Fern(p,V.back,R(.36f,.62f));
                    if(j%3==0)Boulder(p,R(.48f,.8f),R(.53f,.76f));
                }
                // The meadow stays low and open. Two irregular reed islands sit
                // beside the shallow pool, rather than across the walking line.
                for(int i=0;i<112;i++){
                    float z=R(9.83f,15.19f),x=-20.4f+.48f*Mathf.Cos(z*1.24f)+(i%2==0?.83f:-.96f)+R(-.38f,.38f);
                    if(HollowGround.Distance(x,z)>2.95f)Grass(SoilAt(x,z),R(.46f,.97f),7);
                }
            }
        }
    }
}
