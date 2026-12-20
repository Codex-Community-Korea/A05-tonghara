using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        const int Ice=unchecked((int)0xfff3fffe);
        static readonly V hub = new V(0,0,0);
        internal static readonly V focus = new V(11.5f,10.6f,88);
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

        void Gate(bool forest)
        {
            Arc(21.1f,31,-1,6,Joint);
            Arc(20.7f,22.6f,-2.6f,6,Iron);
            Arc(21.2f,21.46f,-2.68f,.12f,Ice);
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
                    Arc(23.28f,23.45f,-2.12f,.25f,Ice,1,a+j*t/4,t*.085f);
                    Arc(26.3f+j*.36f,26.47f+j*.36f,-2.57f,.2f,Joint,2,a+.018f,.027f);
                }
                if(i%4==0) Arc(29,29.27f,-2.65f,.3f,Pearl,3,a+.055f,.042f);
            }
            Arc(14.55f,15.26f,.6f,1.6f,Joint);
            Arc(14.49f,14.62f,.45f,.3f,Zinc);
            for(int i=0;i<72;i++) Arc(15,15.97f,.35f,1.5f,Iron,2,i*Turn/72,.042f);
            for(int k=-6;k<=6;k++)
            {
                float x=k*.72f, h=16.1f-1.34f*Math.Abs(k);
                Box(hub+new V(x,2,-.85f),.415f,h*2,1.25f,Joint);
                Box(hub+new V(x-.15f,2,-1.52f),.105f,h*2,.12f,Zinc);
                float y=(float)Math.Sqrt(21.1f*21.1f-x*x);
                Box(hub+new V(x,0,-.7f),.062f,2*y,.09f,Iron);
            }
            Arc(.01f,2.45f,-2.6f,1.1f,Joint,12);
            if(forest)
            {
                // A small vertical hot slit at walking height. The air around it catches light.
                Box(new V(0,0,-2.79f),.48f,1.94f,.36f,Ice);
                Box(new V(0,0,-2.99f),.18f,1.56f,.111f,Gold);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    Box(new V(sign*.46f,0,-2.75f),.068f,1.74f,.08f,Iron);
                    Box(new V(sign*.65f,0,-2.71f),.045f,1.45f,.09f,Chrome);
                }
            }
            else Arc(.01f,.87f,-2.79f,.32f,Ice,32);
            Box(hub+new V(0,-10.9f,-2.14f),.09f,20,.18f,Zinc);
            // The gate stays fixed in world space. Preserve the approach and oblique views.
            for(int i=0;i<points.Count;i++) points[i]=points[i]*.78f+focus;
        }

        // Only visual infrastructure below the playable routes.
        void Viaduct(float x,float y,float z,float span,float depth)
        {
            V p=new V(x,y,z);
            Box(p,span,1.05f,depth,Iron);
            Box(p+Y*.56f,span+.18f,.16f,depth+.27f,Stone);
            Box(p-Y*.65f,span,.29f,depth*.72f,Joint);
            Box(p+Y*.79f-Z*(depth*.46f),span,.32f,.13f,Slate);
            Box(p+Y*.79f+Z*(depth*.46f),span,.32f,.13f,Slate);
            int count=(int)(span/16);
            for(int j=0;j<count;j++)
            {
                V stem=p+X*(span*((j+.5f)/count-.5f));
                Box(stem-Y*32,1.15f,63,depth*.55f,Iron);
                Box(stem-Y*32-Z*depth*.28f,.48f,62,.22f,Joint);
                Box(stem-Y*.96f,3.7f,.44f,depth*.81f,Iron);
                Box(stem-Y*1.33f,2.31f,.33f,depth*.7f,Joint);
                Box(stem-Z*(depth*.5f)-Y*.04f,11,.067f,.09f,Pearl);
                Box(stem+Y*.63f,.075f,.09f,depth*.86f,Iron);
            }
        }

        void Valley(bool forest)
        {
            // Keep all tiers away from the landing and do not terminate a deck mid-air.
            // Route the first crossing through the open gap, not through a tower.
            float back=CityLayout.Training.z-MarketOrigin.z+CityLayout.TrainingSize.z*.5f;
            float front=RelayLot.z-CityLayout.FirstRoofSize.z*.5f;
            float gap=(back+front)*.5f;
            float far=RecordLot.z+CityLayout.RecordsSize.z*.5f+8;
            Viaduct(0,-3.85f,forest?gap:39,100,3.45f);
            Viaduct(5,-9.6f,forest?far:62,98,2.45f);
            Viaduct(0,-18.4f,forest?back-CityLayout.TrainingSize.z-3.85f:29.6f,94,3.5f);
            Viaduct(-4,-23.5f,75,136,2.64f);
            Viaduct(6,-14.8f,94,154,2.25f);
            for(int s=-1;s<=1;s+=2)
            {
                // The east service viaduct runs between the two full-height cores.
                float inner=RelayLot.x+CityLayout.FirstRoofSize.x*.5f;
                float outer=RecordLot.x-CityLayout.RecordsSize.x*.5f;
                float lane=s<0 ? -TakeoffEdge-2.63f : (inner+outer)*.5f;
                float span=forest ? far-gap+2.4f : 44;
                V center=forest ? new V(lane,-12.2f,(gap+far)*.5f)
                                : new V(s<0?-8.5f:20,-12.2f,50.8f);
                Box(center,3.7f,.9f,span,Zinc);
                for(int edge=-1;edge<=1;edge+=2)
                    Box(center+X*(edge*1.78f)+Y*.48f,.12f,.25f,span,Joint);
                Box(center+Y*.48f,.09f,.055f,span,Stone);
                Box(center-Y*.6f,2.8f,.49f,span,Joint);
                for(int k=-2;k<=2;k++)
                    Box(center+new V(0,-24,k*(span-4)*.25f),1.35f,47,1.15f,Slate);
                // Forest has its own poles at the road edge. The old stays would end in mid-air.
                if (!forest)
                {
                    Bundle(new V(s<0?-23:42,8,72),focus+new V(s*22,1,0));
                    Bundle(new V(s<0?-21:37,2,s<0?28:31),new V(s*15,-3.18f,39));
                }
                // Broken piers descend into the lower street fog.
                for(int i=0;i<7;i++)
                {
                    V mast=new V(s*(9+i%3*3),-11-i*1.35f,7+i*8);
                    if(forest && s>0) mast.x=LowerStreetX+(i%3-1)*1.68f;
                    Box(mast-Y*23,.64f,46,.64f,Joint);
                    Box(mast,.68f,.14f,.68f,Pearl);
                    Box(mast+Y*.13f,.68f,.12f,.68f,Iron);
                }
            }
        }
    }
}
