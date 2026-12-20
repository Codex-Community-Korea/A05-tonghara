using UnityEngine;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    // Forest uses the R6 builders but retains its own street, obstacles, CC0 props and colliders.
    public sealed partial class CityVista
    {
        internal void BindForest(Transform forest, Shader shader)
        {
            if (enabled || district || !forest) return;
            Transform towers = forest.parent.Find("Graybox Rooftops");
            if (!towers) return;
            string[] names = { "Training", "Relay", "Records" };
            var anchors = new Transform[3];
            for (int i=0;i<3;i++)
            {
                anchors[i] = towers.Find(names[i]+" Building/"+names[i]+"RoofArtAnchor");
                if (!anchors[i]) return;
            }

            Transform north = forest.Find("North street arm");
            Transform closure = forest.Find("North closed road barriers");
            if (!north || !closure) return;
            V seam = north.TransformPoint(new V(0,.5f,.5f));
            // One landmark, fixed in the world for walking, flight and free orbit.
            V training = anchors[0].position;
            V ring = VistaGeometry.NorthBeacon(seam);
            // The market and northern avenue stay put when the transfer grows.
            V ground = training - CityLayout.Training + VistaGeometry.MarketOrigin;
            surface = new Material(shader) { name="Vista | Forest" };
            surface.SetVector("_RingOrigin",ring);
            surface.SetVector("_RingBasis",VistaGeometry.RingBasis);
            surface.SetVector("_NorthSeam",seam);
            district = new GameObject("Forest | Vista");
            district.transform.SetParent(transform,false);
            var geo = new VistaGeometry();
            System.Action<string,VistaGeometry> place=(label,mesh) =>
            {
                mesh.StripHiddenFaces(seam);
                for (int j=0;j<mesh.points.Count;j++)
                    mesh.points[j]=transform.InverseTransformPoint(mesh.points[j]);
                Install(label,mesh);
            };
            // Use the same lot coordinates as the visible apartment meshes.
            // The distant skyline and the old hidden proxies are not solid.
            geo.lotCollider=(centre,size) => {
                var body=new GameObject("Apartment shell").transform;
                body.SetParent(district.transform,false);
                body.position=ground+centre;
                body.gameObject.AddComponent<BoxCollider>().size=size;
            };
            geo.ForestCity(ground,ring,place);
            geo.lotCollider=null;
            geo.Avenue(seam,north.lossyScale.x,north.lossyScale.z,closure.position.z,place);
            geo.SignalDistrict(ring,place);
            NorthLight(ring,seam);
            SoleShadows(geo.tracks,seam);
            district.AddComponent<AvenueReveal>().Bind(surface,haze,contact,seam,approachCity,approachSignal);
            // This replacement contains low tension wire and marked posts on the collision line.
            Cover(closure);
            Transform barrier=forest.Find("CC0 Closed road barrier");
            if (barrier)
                foreach (MeshRenderer r in barrier.GetComponentsInChildren<MeshRenderer>(true))
                    Cover(r.transform);
            DressPromenade(forest,geo);
            foreach (Transform piece in forest)
                if (piece.name=="Ring landmark segment" || piece.name=="District skyline mass" ||
                    piece.name=="West ring support" || piece.name=="East ring support") Cover(piece);
            foreach (Transform part in towers)
                if (part.name=="Street Below" || part.name=="Alley Stripe") Cover(part);

            V[] dimensions = { CityLayout.TrainingSize, CityLayout.FirstRoofSize, CityLayout.RecordsSize };
            for (int i=0;i<3;i++)
            {
                var building = anchors[i].parent;
                string name = names[i];
                Transform sign = building.Find(name+" Sign Back");
                geo.ForestRoof(i,anchors[i].position,dimensions[i],sign,transform);
                Install(name+" | Forest roof",geo);
                foreach (Transform part in building)
                    if (part.name==name+" Body" || part.name==name+" Roof Edge" ||
                        part.name==name+" Roof Deck" || part.name=="Facade Window Band" ||
                        part.name=="Side Window Band") Cover(part);
            }
        }
    }

    internal sealed partial class VistaGeometry
    {
        // Relative to the market, common to the geometry builder and the live anchors.
        internal static V MarketOrigin => new V(CityLayout.Training.x,0,CityLayout.Training.z-27);
        static V RelayLot => CityLayout.FirstRoof-MarketOrigin;
        static V RecordLot => CityLayout.Records-MarketOrigin;
        static float TakeoffEdge => CityLayout.TrainingSize.x*.5f;
        static float ArrivalEdge => RelayLot.x-CityLayout.FirstRoofSize.x*.5f;
        static float LowerStreetX => (TakeoffEdge+ArrivalEdge)*.5f;

        internal void ForestCity(V ground,V ring,System.Action<string,VistaGeometry> emit)
        {
            Build((label,mesh) =>
            {
                bool gate=label=="01 | Far ring";
                bool banks=label=="Elevator banks";
                V shift=gate ? ring-focus : ground;
                // Even at the far end of the Records alley, the 9 by 9 block
                // stream stops at z=153. Keep the non-playable skyline beyond it.
                if (label=="Skyline") shift+=new V(-16,0,59);
                if (label=="Lower avenue") shift.y-=15f;
                for (int j=0;j<points.Count;j++)
                {
                    V v=points[j];
                    if (banks) v.x+=v.x<0 ? -12f : 42f;
                    points[j]=(gate ? ForestArc(v) : v)+shift;
                }
                emit(label,mesh);
            },true);
        }

        // The Forest district swaps X and Z. Restoring winding prevents back-face culling.
        internal void SwapDistrictAxes()
        {
            for (int j=0;j<points.Count;j++) points[j]=CityLayout.DistrictDirection(points[j]);
            for (int j=0;j<index.Count;j+=3)
            {
                int temp=index[j+1];
                index[j+1]=index[j+2];
                index[j+2]=temp;
            }
        }

        internal void ForestRoof(int type,V centre,V size,Transform sign,Transform owner)
        {
            points.Clear(); paint.Clear(); index.Clear();
            Roof(V.zero,type,false);
            if (type!=0) SwapDistrictAxes();
            float w=type==0?5:type==1?6:7, d=type==0?5:6;
            V scale=new V(size.x/w,1,size.z/d);
            for(int j=0;j<points.Count;j++) points[j]=V.Scale(points[j],scale);
            if (sign)
            {
                V delta=sign.position-centre;
                Box(new V(delta.x,.7f,delta.z),.08f,1.42f,.08f,Iron);
            }
            for(int j=0;j<points.Count;j++) points[j]=owner.InverseTransformPoint(centre+points[j]);
        }
    }
}
