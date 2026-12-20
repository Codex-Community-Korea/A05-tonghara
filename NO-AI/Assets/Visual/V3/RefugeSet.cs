using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shot = Signa.Visual.RefugeArt.Shot;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class RefugeSet : MonoBehaviour
    {
        readonly Dictionary<string,Transform> nodes = new();
        readonly List<Mesh> meshes = new();
        readonly RouteSignDepth signs = new();
        RefugeArt art;
        Material paint, glass;
        Transform stage;
        LODGroup cabinDetails;
        float appliedBias;
        readonly Dictionary<string,Transform> origins = new();
        DroneCrossing crossing;
        GrayboxRoute route;
        Shot shot;
        float elapsed;
        bool explicitSelection;
        static readonly string[] anchors={"WindowAnchor","WestPlanterAnchor","EastPlanterAnchor","GateAnchor"};

        // Only the temporary graybox renderers are masked. Their physics remain owned by G2.
        static readonly string[] proxies={"West Exit Wall","East Exit Wall","Exit Header",
            "Approach West Rail","Approach East Rail","Practice Exit Sign"};
        readonly List<Renderer> masked=new();
        Transform courtyardRoot, shelter;
        void MaskProxies(bool active)
        {
            if(!active){
                foreach(var renderer in masked) if(renderer) renderer.forceRenderingOff=false;
                masked.Clear();
                return;
            }
            if(!courtyardRoot || masked.Count!=0)return;
            if(shelter){
                foreach(Transform child in shelter.parent){
                    // The replacement shell has an open east casement and a pitched roof.
                    if(child.name is not ("Log end west" or "Log end east" or "Log bench" or
                        "Shelter roof" or "Shelter east"))continue;
                    if(!child.TryGetComponent<Renderer>(out var end) || end.forceRenderingOff)continue;
                    end.forceRenderingOff=true;
                    masked.Add(end);
                }
                return;
            }
            foreach(var key in proxies){
                var proxy=courtyardRoot.Find(key);
                if(!proxy || !proxy.TryGetComponent<Renderer>(out var renderer) || renderer.forceRenderingOff)continue;
                renderer.forceRenderingOff=true;
                masked.Add(renderer);
            }
        }

        // The route owns every decision. Explicit calls let V1 choose visual timing instead.
        public void ShowOpening()=>Select(Shot.Opening);
        public void ShowLaptop()=>Select(Shot.Laptop);
        public void ShowLocked()=>Select(Shot.Locked);
        public void HideAll()=>Select(Shot.Hidden);

        void Start()
        {
            crossing=GetComponentInParent<DroneCrossing>();
            if(!crossing) return;
            route=crossing.GetComponent<GrayboxRoute>();
            if(route) signs.Attach(route.transform);
            var courtyard=crossing.transform.Find("Graybox Courtyard");
            if(!courtyard) return;
            courtyardRoot=courtyard;
            shelter=crossing.transform.Find("Forest and Market Street/LogShelterArtAnchor");
            if(shelter) origins.Add(RefugeArt.Shelter,shelter);
            foreach(string key in anchors){
                var origin=courtyard.Find(key);
                if(!origin) return;
                origins.Add(key,origin);
            }
            var notebook=crossing.transform.Find("Graybox Notebook");
            if(notebook) origins.Add("Graybox Notebook",notebook);
            if(!Build()) return;
            stage.SetParent(transform,false);
            stage.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(!explicitSelection) shot=Shot.Opening;
            Present();
        }
        void Select(Shot next)
        {
            if(next==Shot.Locked && (!crossing || crossing.State!=DroneCrossing.LinkState.FinalLinked))return;
            if((next==Shot.Opening || next==Shot.Laptop) && crossing && crossing.State==DroneCrossing.LinkState.FinalLinked)return;
            explicitSelection=true;
            if(next!=shot) elapsed=0;
            shot=next;
            if(stage) Present();
        }
        void LateUpdate()
        {
            if(!stage || !crossing) return;
            if(!explicitSelection && route){
                Shot next=crossing.State==DroneCrossing.LinkState.FinalLinked ? Shot.Locked :
                    route.CurrentStage==GrayboxRoute.Stage.FinalCrossing ? Shot.Laptop : Shot.Opening;
                if(next!=shot){ shot=next; elapsed=0; }
            }
            if(shot==Shot.Locked && crossing.State!=DroneCrossing.LinkState.FinalLinked) ShowOpening();
            if(shot==Shot.Laptop && route && route.CurrentStage<GrayboxRoute.Stage.Notebook) ShowOpening();
            if(shot==Shot.Hidden)return;
            elapsed+=Time.deltaTime;
            Present();
        }
        static Vector3 Position(System.Numerics.Vector3 v)=>new(v.X,v.Y,v.Z);
        void Present()
        {
            MaskProxies(shot!=Shot.Hidden && isActiveAndEnabled);
            if(shot==Shot.Hidden || !isActiveAndEnabled){
                stage.gameObject.SetActive(false);
                return;
            }
            bool final=crossing && crossing.State==DroneCrossing.LinkState.FinalLinked;
            art.Pose(shot,elapsed,final,out float wave);
            if(shelter){
                Vector3 feet=shelter.InverseTransformPoint(crossing.FeetPosition);
                art.Slide(feet.x,feet.z,shot==Shot.Opening);
            }
            foreach(var pair in art.parts){
                if(shelter && RefugeArt.LegacyEnclosure(pair.Key))continue;
                var part=pair.Value;
                var node=nodes[pair.Key];
                Transform origin=null;
                bool visible=part.visible && (part.anchor==null ||
                    (origins.TryGetValue(part.anchor,out origin) && origin));
                if(node.gameObject.activeSelf!=visible) node.gameObject.SetActive(visible);
                if(!visible)continue;
                Vector3 p=Position(part.pivot);
                Quaternion q=Quaternion.Euler(part.xAngle,part.yAngle,0);
                if(origin){
                    Quaternion orientation=origin.rotation;
                    if(part.anchor=="WindowAnchor") orientation*=Quaternion.Euler(0,180,0);
                    if(part.anchor=="Graybox Notebook") p+=new Vector3(0,.721f,-1.74f);
                    if(shelter && part.anchor=="WestPlanterAnchor") p+=new Vector3(-2.44f,0,-.19f);
                    if(shelter && part.anchor=="EastPlanterAnchor") p+=new Vector3(2.58f,0,.43f);
                    node.SetPositionAndRotation(origin.position+orientation*p,orientation*q);
                } else if(shelter){
                    node.SetPositionAndRotation(shelter.position,shelter.rotation*q);
                } else node.SetPositionAndRotation(p,q);
            }
            if(cabinDetails && !Mathf.Approximately(appliedBias,QualitySettings.lodBias))
                MatchDetailDistance();
            paint.SetFloat("_Clock",Time.time);
            paint.SetFloat("_SashTravel",art.parts["Moving sash"].pivot.X);
            // The warm change is visual only. G2 continues to own broadcast and dismissal.
            float receive=shot==Shot.Opening && (!route || route.RadioVisible)
                ? 1f : 0f;
            paint.SetFloat("_Receive",receive);
            paint.SetFloat("_Wave",wave);
            paint.SetFloat("_Locked",shot==Shot.Locked && final?1:0);
            if(!stage.gameObject.activeSelf) stage.gameObject.SetActive(true);
        }

        // R6 authored the cabin at floor Y=2, with its door at Z=-19.23.
        // Widen the room to the log shell without widening the porch into the bend.
        internal static Vector3 CabinPoint(string part, Vector3 p)
        {
            float x=p.x, z=p.z;
            if(part is "West bank" or "East bank"){
                float t=Mathf.InverseLerp(-19.3f,-8.75f,z);
                float start=x<0 ? 6.65f : 8.52f;
                return new Vector3(-3f+x,p.y-2f,Mathf.Lerp(start,14.72f,t)-.2f);
            }
            if(part=="Gable and shutters"){
                float edge=Mathf.Abs(x);
                x=Mathf.Sign(x)*(Mathf.Min(edge,1.6f)+Mathf.Max(0,edge-1.6f)*.56f);
            } else if(part is "Buried treads" or "Reed beds"){
                x*=1.23f;
            } else if(part!="Alder") x*=1.88f;
            if(z<-21.95f) z=-3.05f+(z+22.28f)*.42f;
            else if(z<-20.1f) z=Mathf.Lerp(-2.9114f,2.38f,Mathf.InverseLerp(-21.95f,-20.1f,z));
            else z=3.25f+(z+19.23f)*(z< -19.23f ? 1f : .58f);
            return new Vector3(x,p.y-2f,z-.2f);
        }
        bool Build()
        {
            var shader=Resources.Load<Shader>("SignaRefuge");
            if(!shader || !shader.isSupported){
                Debug.LogWarning("RefugeSet requires Runtime/Resources/SignaRefuge.shader",this);
                HideAll();
                return false;
            }
            if(paint) Release();
            paint=new Material(shader){name="Refuge | afternoon"};
            var pane=Resources.Load<Shader>("SignaWindowGlass");
            if(pane && pane.isSupported) glass=new Material(pane){name="Refuge | old glass"};
            if(shelter){
                var basePoint=shelter.position;
                paint.SetVector("_ForestShift",new Vector4(basePoint.x,basePoint.y-2f,basePoint.z+22.28f,1));
            }
            stage=new GameObject("Refuge | set").transform;
            stage.gameObject.SetActive(false);
            art=new RefugeArt();
            var detailRenderers=new List<Renderer>(8);
            foreach(var pair in art.parts){
                var part=pair.Value;
                if(shelter && RefugeArt.LegacyEnclosure(pair.Key)){
                    part.FreeGeometry();
                    continue;
                }
                var node=new GameObject(pair.Key).transform;
                node.SetParent(stage,false);
                node.localScale=Position(part.scale);
                nodes.Add(pair.Key,node);
                int count=part.vertices.Count;
                var mesh=new Mesh{name=pair.Key,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                meshes.Add(mesh);
                var points=new Vector3[count];
                var colors=new Color32[count];
                var authored=shelter && part.anchor==null ? new List<Vector4>(count) : null;
                for(int i=0;i<count;i++){
                    points[i]=Position(part.vertices[i]);
                    if(authored!=null){
                        var source=points[i]+Position(part.pivot);
                        authored.Add(new Vector4(source.x,source.y,source.z,2));
                        points[i]=CabinPoint(pair.Key,source);
                    }
                    uint c=part.colors[i];
                    colors[i]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)(c>>24));
                }
                mesh.vertices=points;
                if(authored!=null) mesh.SetUVs(1,authored);
                mesh.colors32=colors;
                mesh.SetTriangles(part.indices,0);
                var bounds=mesh.bounds;
                bounds.Expand(.48f);
                mesh.bounds=bounds;
                mesh.UploadMeshData(true);
                part.FreeGeometry();
                node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.gameObject.AddComponent<MeshRenderer>();
                if(part.glass && !glass) renderer.enabled=false;
                renderer.sharedMaterial=part.glass?glass:paint;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                if(shelter && RefugeArt.NearInterior(pair.Key)) detailRenderers.Add(renderer);
            }
            if(detailRenderers.Count>0){
                // One camera-relative group. A turn in place never changes
                // the reference distance and the final window has its own eye.
                cabinDetails=stage.gameObject.AddComponent<LODGroup>();
                cabinDetails.fadeMode=LODFadeMode.CrossFade;
                cabinDetails.animateCrossFading=false;
                cabinDetails.SetLODs(new[]{
                    new LOD(RefugeArt.DetailEnd,detailRenderers.ToArray()){
                        fadeTransitionWidth=RefugeArt.DetailFade
                    }
                });
                cabinDetails.localReferencePoint=stage.InverseTransformPoint(
                    shelter.TransformPoint(new Vector3(.65f,1.17f,2.63f)));
                MatchDetailDistance();
            }
            return true;
        }
        void MatchDetailDistance()
        {
            // Keep the full-detail range in the cabin even on low quality.
            appliedBias=QualitySettings.lodBias;
            cabinDetails.size=1f/Mathf.Max(.01f,appliedBias);
        }
        void OnEnable(){ if(route) signs.Attach(route.transform); }
        void OnDisable(){ signs.Detach(); MaskProxies(false); if(stage) stage.gameObject.SetActive(false); }
        void OnDestroy(){ signs.Detach(); MaskProxies(false); Release(); }
        void Release()
        {
            if(stage) Destroy(stage.gameObject);
            if(paint) Destroy(paint);
            if(glass) Destroy(glass);
            foreach(var mesh in meshes) if(mesh) Destroy(mesh);
            meshes.Clear(); nodes.Clear();
            cabinDetails=null; art=null;
        }
    }
}
