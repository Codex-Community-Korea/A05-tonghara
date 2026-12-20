using UnityEngine;
using System.Collections.Generic;
namespace Signa {
public sealed class SkyDistrict : MonoBehaviour {
    const int Width=9, Pitch=18;
    StreetBlocks architecture;
    readonly Transform[,] blocks=new Transform[Width,Width];
    readonly Transform[,] patrol=new Transform[5,5];
    readonly List<Material> palette=new();
    Vector2Int cell=new(int.MinValue,int.MinValue);
    Transform hook,previous,target;
    WallContact contact;
    public float Bank {get;private set;}
    public float Impact {get;private set;}
    public int ScanCount => rings.Length;
    LineRenderer cable;
    Camera lens;
    DroneCrossing game;
    GrayboxRoute route;
    bool ToRecords => route && route.PatrolLeg;
    float length, lockout, fov;
    Vector3 lastAnchor;
    float takeUp;
    bool unlocked, flying, pressed;
    public bool ChangedDrone { get; private set; }
    // The market crossing and the authored transfer have their own
    // danger cues. Patrols stay active in free flight and on the side streets.
    public bool InPatrolArea(Vector3 p) => flying || ToRecords || (p.x>13.5f && p.y<2.8f && p.z<35)
        || IsExpansion(Mathf.RoundToInt(p.x/Pitch),Mathf.RoundToInt(p.z/Pitch));
    public bool Flying=>flying;
    public bool CanAimAtPatrol=>unlocked && !flying && target && InPatrolArea(game.FeetPosition);
    public bool Attached=>hook!=null;
    Material Paint(Color color,bool light=false){
        var shader=light ? Shader.Find("Unlit/Color") : null;
        bool lit=!shader;
        if(!shader)shader=Shader.Find("Standard");
        var m=new Material(shader){color=color};
        if(light && lit) {m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color);}
        palette.Add(m);
        return m;
    }
    static Transform Box(Transform parent,Vector3 pos,Vector3 size,Material m,bool solid=false){
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.transform.SetParent(parent,false);
        o.transform.localPosition=pos;
        o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=m;
        o.GetComponent<Collider>().enabled=solid;
        return o.transform;
    }
    public void Init(DroneCrossing owner,Camera cam,GameObject skin){
        game=owner;lens=cam;route=owner.GetComponent<GrayboxRoute>();
        contact=owner.Hand.parent.gameObject.AddComponent<WallContact>();
        architecture=new StreetBlocks();
        var ice=Paint(new Color(.52f,.93f,1),true);
        var road=Paint(new Color(.15f,.176f,.18f));
        for(int i=0;i<Width;i++)for(int j=0;j<Width;j++){
            var b=blocks[i,j]=new GameObject("Sky district").transform;
            b.SetParent(transform,false);
            Box(b,new Vector3(0,-.1f,0),new Vector3(18,.2f,18),road,true);
            int type=Mod(i*5+j*7+i*j,6);
            float h=StreetBlocks.Height(type);
            b.gameObject.AddComponent<MeshFilter>().sharedMesh=architecture.Get(type);
            b.gameObject.AddComponent<MeshRenderer>().sharedMaterial=architecture.finish;
            void Solid(Vector3 center,Vector3 size){
                var col=b.gameObject.AddComponent<BoxCollider>();
                col.center=center;col.size=size;
            }
            Solid(Vector3.up*(h*.5f),new Vector3(12,h,12));
            Solid(Vector3.up*(h-.12f),new Vector3(12.4f,.24f,12.4f));
            Solid(new Vector3(-4,h+.68f,-4),new Vector3(2,1.36f,2));
            Solid(Vector3.up*2.58f,new Vector3(13.6f,.2f,11));
            Solid(Vector3.up*2.58f,new Vector3(11,.2f,13.6f));
        }
        for(int i=0;i<5;i++)for(int j=0;j<5;j++){
            var t=patrol[i,j]=new GameObject("Transit drone").transform;
            t.SetParent(transform,false);
            var air=Instantiate(skin,t,false);
            foreach(var col in air.GetComponentsInChildren<Collider>())col.enabled=false;
            Box(t,new Vector3(0,-.18f,0),new Vector3(.72f,.09f,.72f),ice);
        }
        cable=new GameObject("Tow line").AddComponent<LineRenderer>();
        cable.transform.SetParent(transform,false);
        cable.sharedMaterial=ice;cable.widthMultiplier=.045f;cable.positionCount=13;
        ResetRide();
        MakeBands();
        Stream(CityLayout.Spawn);
        Debug.Log("SkyDistrict ready");
    }
    public void ResetRide(){
        System.Array.Clear(trackedSeconds,0,trackedSeconds.Length);
        Bank=Impact=0;ChangedDrone=false;unlocked=false;flying=pressed=false; hook=previous=target=null;lockout=0;
        if(cable)cable.enabled=false;
    }
    public static bool IsExpansion(int x,int z)=>x < -1 || x>3 || z< -1 || z>3;
    // Keep Wonjun's road, patrol and sight-zone grid continuous under the
    // team's ring and procession. The building and its colliders move together.
    public static bool WoodlandCell(int x,int z) => x>=-3 && x<=-2 && z>=-1 && z<=2;
    public static bool AvenueCell(int x, int z) => WoodlandCell(x,z) || (x>=1 && x<=3 && z==4) ||
        (x==0 && z>=4 && z<=8) ||
        (z==5 && Mathf.Abs(x)==1) || (x==-1 && z==4);
    static int Mod(int n,int m)=>(n%m+m)%m;
    const float Blind=3.25f, Reach=7.5f;
    Mesh band;
    Material scan;
    readonly Transform[,] rings=new Transform[5,5];
    // The soil under the cabin, the western glade and both paths ends at the market.
    public static bool InForest(Vector3 p) => CityLayout.InHollow(p) || p.x>=-18.5f && p.x<=13.5f && p.z>=-11.8f && p.z<=16f;
    public bool Airborne => game.FeetPosition.y>2.8f && !game.IsGrounded;
    static float ScaleAt(float y,float height)=>y>=height?0:Mathf.Lerp(1,.52f,y/height);
    public static bool InsideScan(Vector3 feet,Vector3 center,bool air=false){
        float k=air?ScaleAt(feet.y,center.y):1;
        if(k<=0 || (!air && feet.y>2.8f) || feet.y<-.5f)return false;
        Vector3 diff=feet-center;
        float r=diff.x*diff.x+diff.z*diff.z;
        return r>=Blind*Blind*k*k && r<=Reach*Reach*k*k;
    }
    void MakeBands(){
        const int N=96;
        var v=new Vector3[2*N+2];
        var uv=new Vector2[v.Length];
        var faces=new int[N*6];
        for(int i=0;i<=N;i++){
            float a=(float)i/N;
            var radial=Quaternion.Euler(0,360*a,0)*Vector3.forward;
            int k=2*i;
            v[k]=radial*Blind;v[k+1]=radial*Reach;
            uv[k]=new Vector2(a,0);uv[k+1]=new Vector2(a,1);
            if(i==N)break;
            int j=i*6;
            faces[j]=k;faces[j+1]=k+1;faces[j+2]=k+2;
            faces[j+3]=k+2;faces[j+4]=k+1;faces[j+5]=k+3;
        }
        band=new Mesh{vertices=v,uv=uv,triangles=faces};
        scan=new Material(Resources.Load<Shader>("DroneSweep"));
        palette.Add(scan);
        for(int i=0;i<5;i++)for(int j=0;j<5;j++){
            var obj=new GameObject("Drone blind spot and perimeter");
            rings[i,j]=obj.transform;
            obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=band;
            obj.AddComponent<MeshRenderer>().sharedMaterial=scan;
        }
    }
    const float LockSeconds=1.25f;
    readonly float[] trackedSeconds=new float[25];
    public static float Track(float seconds,bool visible,float dt) =>
        visible ? Mathf.Min(LockSeconds,seconds+dt) : 0f;

    public float DroneExposure(Vector3 feet,bool enabledScan,float dt){
        enabledScan &= !InForest(feet) && InPatrolArea(feet);
        bool air=Airborne;
        int i=0;
        float longest=0;
        foreach(var drone in patrol){
            bool visible=false;
            if(enabledScan && InsideScan(feet,drone.position,air)){
                Vector3 ray=feet+Vector3.up*.9f-drone.position;
                visible=!Physics.Raycast(drone.position,ray,out var hit,ray.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || hit.collider is CharacterController;
            }
            trackedSeconds[i]=Track(trackedSeconds[i],visible,air ? dt : dt*.5f);
            longest=Mathf.Max(longest,trackedSeconds[i++]);
        }
        return longest/LockSeconds;
    }
    public void Alert(float amount){scan.SetFloat("_Alert",amount);}
    void Stream(Vector3 p){
        var next=new Vector2Int(Mathf.RoundToInt(p.x/Pitch),Mathf.RoundToInt(p.z/Pitch));
        if(next!=cell){
            cell=next;
            for(int x=cell.x-4;x<=cell.x+4;x++)for(int z=cell.y-4;z<=cell.y+4;z++){
                var b=blocks[Mod(x,Width),Mod(z,Width)];
                int a=x*Pitch,d=z*Pitch;
                bool outside=IsExpansion(x,z);
                b.gameObject.SetActive(outside);
                if(!outside)continue;
                b.position=new Vector3(a,0,d);
                bool tower = !AvenueCell(x,z);
                // Keep the continuous street collider under the hillside.
                b.GetChild(0).GetComponent<MeshRenderer>().enabled = !WoodlandCell(x,z);
                var view = b.GetComponent<MeshRenderer>();
                if (view.enabled != tower)
                {
                    view.enabled=tower;
                    foreach (var col in b.GetComponents<BoxCollider>()) col.enabled=tower;
                }

                b.rotation=Quaternion.Euler(0,90*Mod(x+z,4),0);
            }
            Physics.SyncTransforms();
        }
        for(int x=cell.x-2;x<=cell.x+2;x++)for(int z=cell.y-2;z<=cell.y+2;z++){
            var t=patrol[Mod(x,5),Mod(z,5)];
            float phase=Time.time*.72f+x*2.1f+z;
            // The shelter stays inside its patrol's blind spot.
            float radius=x==0 && z==0 ? 1.65f : 5;
            var pos=new Vector3(x*Pitch+radius*Mathf.Cos(phase),21+2*Mathf.Sin(phase*.65f),z*Pitch+radius*Mathf.Sin(phase));
            if(x==2 && z==3)pos=new Vector3(30+1.75f*Mathf.Cos(phase),24,52+1.75f*Mathf.Sin(phase));
            // This patrol crosses the gap above the service roofs.
            if(route && route.IsPublicDemo && route.RelaysActivated>0 && x==2 && z==3)
                pos=new Vector3(41.5f+.35f*Mathf.Cos(phase),20,56.7f+.35f*Mathf.Sin(phase));
            if(x==1 && z==3)pos=new Vector3(23+1.5f*Mathf.Cos(phase),19,44+1.5f*Mathf.Sin(phase));
            // The record clerk's lamp is directly under this patrol's blind
            // core. The same annular scan is live all around the narrow catwalk.
            if(x==3 && z==4) {
                var lamp=MaintenanceDistrict.FilmingCheckpoints[1];
                pos=new Vector3(lamp.x+.38f+.6f*Mathf.Cos(phase),21,lamp.z-1.14f+.6f*Mathf.Sin(phase));
            }
            if(t==hook && (pos-p).sqrMagnitude>40*40){previous=hook;hook=null;}
            t.position=pos;
            var ring=rings[Mod(x,5),Mod(z,5)];
            bool visible = !InForest(p) && InPatrolArea(p) && (pos-p).sqrMagnitude < 36*36;
            if (ring.gameObject.activeSelf != visible) ring.gameObject.SetActive(visible);
            float scale=Airborne?ScaleAt(p.y,pos.y):1;
            ring.localScale=new Vector3(scale,1,scale);
            ring.position=new Vector3(pos.x,Airborne?p.y-.12f:.082f,pos.z);
            t.rotation=Quaternion.Euler(0,-phase*Mathf.Rad2Deg,0);
        }
    }
    Transform Choose(Vector3 origin,Vector3 aim){
        float best=float.NegativeInfinity;
        Transform pick=null;
        foreach(var t in patrol){
            var diff=t.position-origin;
            float d=diff.magnitude;
            if(d>27 || diff.y<3 || d<4 || (previous==t && lockout>0))continue;
            float alignment=Vector3.Dot(aim,Vector3.ProjectOnPlane(diff,Vector3.up).normalized);
            float sight=Vector3.Dot(lens.transform.forward,(t.position-lens.transform.position).normalized);
            bool aimed=InPatrolArea(game.FeetPosition) && sight>.94f;
            if((!aimed && alignment<-.1f) || diff.y/d<.39f)continue;
            float drop=d-diff.y;
            float score=alignment*10-Mathf.Abs(drop-3)*2-Mathf.Max(0,drop-origin.y+2)*4;
            if(aimed)score=30f+100f*sight;
            if(ToRecords && t==patrol[2,3] && alignment>.65f && !aimed)score+=22;
            if(score<=best || Physics.Raycast(origin,diff,d-.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            pick=t;best=score;
        }
        return pick;
    }
    bool hunting, marketShot;
    Vector3 shotStart,shotEnd,focus;
    Quaternion shotRotation;
    float shotTime,shotFov;
    public bool Hunting=>hunting;
    public void FrameCapture(float dt){
        shotTime+=dt;
        float u=Mathf.SmoothStep(0,1,Mathf.Clamp01((shotTime-2f)/5f));
        if(shotTime<=2f)return;
        // Avoid bowing out through the trees as the camera rises. The
        // market's canopies and foliage don't have gameplay colliders.
        Vector3 offset=marketShot ? Vector3.Lerp(shotStart,shotEnd,u)-focus :
            Vector3.Slerp(shotStart-focus,shotEnd-focus,u);
        offset=SafeOffset(offset);
        lens.nearClipPlane=.065f;
        lens.fieldOfView=Mathf.Lerp(shotFov,69,u);
        lens.transform.SetPositionAndRotation(focus+offset,
            Quaternion.Slerp(shotRotation,Quaternion.LookRotation(-offset),Mathf.Min(1,3*u)));
    }
    Vector3 SafeOffset(Vector3 offset){
        float d=offset.magnitude;
        if(Physics.SphereCast(focus,.22f,offset.normalized,out var hit,d,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
          && !(hit.collider is CharacterController))d=Mathf.Max(.5f,hit.distance-.18f);
        return offset.normalized*d;
    }
    public void BeginPursuit(){
        hunting=true;
        fov=shotTime=0;
        shotStart=lens.transform.position;
        shotRotation=lens.transform.rotation;
        shotFov=lens.fieldOfView;
        focus=game.FeetPosition+Vector3.up*1.45f;
        Vector3 back=Vector3.ProjectOnPlane(-lens.transform.forward,Vector3.up).normalized;
        Vector3 best=Vector3.zero;
        float high=-1;
        foreach(float angle in new float[]{0,40,-40,80,-80,125,-125}){
            var v=SafeOffset(Quaternion.Euler(0,angle,0)*back*10+Vector3.up*12);
            float score=v.magnitude-Mathf.Abs(angle)*.021f;
            if(score>high){best=v;high=score;}
        }
        Vector3 feet=game.FeetPosition;
        marketShot=feet.y<2.8f && feet.x>=-4.6f && feet.x<=13.5f && feet.z>16 && feet.z<28.2f;
        if(marketShot){
            // Pull back along the street and bias towards its centre line.
            // This preserves the shot's direction even on a turn at the gate.
            bool north=feet.z>22;
            var eye=focus+back*4.5f;
            eye.x=north ? Mathf.Clamp(eye.x,-4.65f,-1.38f) : Mathf.Clamp(eye.x,-8.32f,5.44f);
            eye.z=north ? Mathf.Clamp(eye.z,19.2f,27.9f) : Mathf.Clamp(eye.z,18.47f,20.55f);
            eye.y=focus.y+8.45f;
            best=SafeOffset(eye-focus);
        }
        shotEnd=focus+best;
        cable.enabled=false;
        hook=null;
        foreach(var ring in rings)ring.gameObject.SetActive(false);
    }
    public void EndPursuit(){
        if(hunting) lens.fieldOfView=shotFov;
        hunting=false;
        Stream(game.FeetPosition);
    }
    public bool Pursue(Vector3 target,float dt,float age){
        bool contact=false;
        foreach(var drone in patrol){
            Vector3 to=target-drone.position;
            if(to.sqrMagnitude>36*36)continue;
            Vector3 flat=new Vector3(to.x,0,to.z);
            if(flat.sqrMagnitude>.001f)
                drone.rotation=Quaternion.RotateTowards(drone.rotation,Quaternion.LookRotation(flat,Vector3.up),dt*680);
            if(age<1.1f)continue;
            if(to.magnitude<1.12f){contact=true;continue;}
            if(contact && to.magnitude<3.4f)continue;
            float step=dt*Mathf.Lerp(2.1f,5.3f,Mathf.InverseLerp(2,15,to.magnitude));
            Vector3 dir=to.normalized;
            if(Physics.SphereCast(drone.position,.24f,dir,out var hit,step+.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController)){
                // Clear the roof before descending into the player's street.
                var above=target+Vector3.up*21;
                dir=(above-drone.position).normalized;
                if(Physics.SphereCast(drone.position,.22f,dir,out _,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))dir=Vector3.up;
            }
            drone.position+=dir*step;
        }
        return contact;
    }
    public void RefreshPatrol(){
        if(hunting)return;
        Stream(game.FeetPosition);
        Impact=Mathf.MoveTowards(Impact,0,Time.deltaTime*3.5f);
        if(!flying)Bank=Mathf.MoveTowards(Bank,0,Time.deltaTime*5);
    }
    // Turn with a bounded lateral acceleration; reversing first bleeds off speed.
    public static Vector3 Steer(Vector3 velocity,Vector3 input,bool tethered,float dt,out float bank){
        Vector3 flat=new Vector3(velocity.x,0,velocity.z);
        float speed=flat.magnitude;
        bank=0;
        if(input.sqrMagnitude<.001f)return velocity-flat*(.055f*dt);
        Vector3 desired=input.normalized;
        if(speed<.5f)return velocity+desired*(dt*16);
        float angle=Vector3.SignedAngle(flat,desired,Vector3.up);
        float rate=Mathf.Min(185,(tethered?42:25)*Mathf.Rad2Deg/Mathf.Max(speed,4));
        float turn=Mathf.Clamp(angle,-rate*dt,rate*dt);
        bank=Mathf.Clamp(turn/Mathf.Max(.001f,rate*dt),-1,1)*Mathf.Clamp01(speed/10);
        float accel=Mathf.Abs(angle)>110 ? -17 : (tethered?15:6);
        Vector3 next=Quaternion.AngleAxis(turn,Vector3.up)*flat.normalized*Mathf.Max(0,speed+accel*dt);
        return next+Vector3.up*velocity.y;
    }
    public bool Step(CharacterController body,Vector3 steer,bool down,bool boost,float dt,ref Vector3 velocity){
        Vector3 p=body.transform.position;

        if(body.isGrounded && ((!InForest(p) && InPatrolArea(p)) || CityLayout.OnRoof(p,CityLayout.Training,CityLayout.TrainingSize) || CityLayout.OnRoof(p,CityLayout.FirstRoof,CityLayout.FirstRoofSize)))unlocked=true;
        if(!unlocked)return false;
        lockout-=dt;
        Vector3 aim=steer.sqrMagnitude>.01f?steer.normalized:Vector3.ProjectOnPlane(lens.transform.forward,Vector3.up).normalized;
        target=hook?hook:Choose(game.Hand.position,aim);
        if(down && !pressed && target){
            if (!flying) { previous=null; ChangedDrone=false; }
            else if (previous && previous != target) ChangedDrone=true;
            hook=target;flying=true;
            lastAnchor=hook.position;
            length=Vector3.Distance(game.Hand.position,lastAnchor);
            takeUp=ToRecords && hook==patrol[2,3] ? 5f : body.isGrounded?0:Mathf.Min(2.6f,Mathf.Max(0,length-5));
            // A short jump clears the parapet. Airborne catches preserve momentum.
            if(body.isGrounded){
                Vector3 run=Vector3.ProjectOnPlane(velocity,Vector3.up);
                velocity=Vector3.ClampMagnitude(run+aim*7.5f,13)+Vector3.up*6.2f;
            }
        }
        pressed=down;
        if(!flying)return false;
        if(hook && (!down || boost || Physics.Linecast(game.Hand.position,hook.position,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))){
            previous=hook;hook=null;lockout=.48f;
            if(!down || boost){
                // Release along the existing tangent, never along a newly aimed camera.
                Vector3 travel=Vector3.ProjectOnPlane(velocity,Vector3.up);
                float kick=Mathf.Min(travel.magnitude*.19f,4.2f);
                velocity+=travel.normalized*kick;
                if(boost)velocity+=Vector3.up*4;
                if(ToRecords && previous==patrol[2,3]){
                    // Keep the release tangent, with enough braking to land on a short roof.
                    velocity=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity,Vector3.up),12.5f)
                        +Vector3.up*Mathf.Min(velocity.y,boost?3.8f:1.8f);
                }
            }
        }
        float frame=Mathf.Min(dt,.12f);
        Vector3 pivotVelocity=hook && frame>.0001f?(hook.position-lastAnchor)/frame:Vector3.zero;
        for(float remaining=frame;remaining>0;){
            float h=Mathf.Min(.01f,remaining);remaining-=h;
            float bank;
            if(hook){
                lastAnchor+=pivotVelocity*h;
                // A short, bounded take-up on a mid-air transfer arrests the fall.
                float reel=Mathf.Min(takeUp,4*h);
                length-=reel;takeUp-=reel;
                Vector3 radius=game.Hand.position-lastAnchor;
                Vector3 normal=radius.normalized;
                // Pump along the tangent only. Gravity supplies the downswing.
                Vector3 effort=Vector3.ProjectOnPlane(Vector3.ClampMagnitude(steer,1),normal);
                Vector3 relative=velocity-pivotVelocity;
                bank=Mathf.Clamp(Vector3.Cross(relative,effort).y/9,-1,1);
                float lowArc=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.98f,-normal.y));
                float drive=Mathf.Lerp(11,22,lowArc);
                velocity+=(effort*drive+Vector3.down*15-relative*.026f)*h;
                velocity=Vector3.ClampMagnitude(velocity,36);
                Vector3 predicted=radius+velocity*h;
                if(predicted.sqrMagnitude>length*length)
                    velocity=(predicted.normalized*length-radius)/h;
            }else{
                velocity=Steer(velocity,steer,false,h,out bank);
                velocity.y-=15*h;
                velocity=Vector3.ClampMagnitude(velocity,36);
            }
            Bank=Mathf.Lerp(Bank,bank,1-Mathf.Exp(-8*h));
            contact.Begin(velocity);
            var flags=body.Move(velocity*h);
            velocity=contact.Outgoing;
            if(contact.Impact>5){
                Impact=Mathf.Max(Impact,Mathf.Clamp01(contact.Impact/18));
                if(hook && contact.Impact>10){
                    previous=hook;hook=null;lockout=.38f;
                }
            }
            if(hook && (flags&CollisionFlags.Below)!=0 && velocity.y<=0){
                // Take up only the slack created by contact with a roof.
                length=Mathf.Min(length,Vector3.Distance(game.Hand.position,lastAnchor));
                velocity.y=0;
            }
            if((flags&CollisionFlags.Above)!=0)velocity.y=Mathf.Min(0,velocity.y);
            if((flags&CollisionFlags.Below)!=0 && !hook && velocity.y<=0){
                flying=false;velocity=Vector3.down*2;break;
            }
        }
        return true;
    }
    void LateUpdate(){
        if(hunting)return;
        cable.enabled=hook;
        if(hook){
            float distance=Vector3.Distance(game.Hand.position,hook.position);
            float sag=Mathf.Min(2,Mathf.Sqrt(Mathf.Max(0,length*length-distance*distance))*.38f);
            for(int i=0;i<=12;i++){
                float u=i/12f;
                cable.SetPosition(i,Vector3.Lerp(game.Hand.position,hook.position,u)+Vector3.down*(4*sag*u*(1-u)));
            }
        }
        fov=Mathf.Lerp(fov,flying?Mathf.Min(19,game.Velocity.magnitude*.88f):0,Time.deltaTime*5);
        if(fov>.1f)lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,65+fov,Mathf.Clamp01(fov/4))-Impact*4;
    }
    void OnGUI(){
        if(game.TryGetComponent<GrayboxRoute>(out var mission) && mission.InCloseUp)return;
        if(!unlocked || hunting || game.State!=DroneCrossing.LinkState.Ready || (!flying && game.RoutePriority))return;
        if(!flying && !InPatrolArea(game.FeetPosition) &&
           !CityLayout.OnRoof(game.FeetPosition, CityLayout.Training,CityLayout.TrainingSize)) return;
        Vector3 home=(ToRecords ? CityLayout.Records : CityLayout.Training)-game.FeetPosition;
        var local=lens.transform.InverseTransformDirection(home);
        if (flying && ToRecords && hook) {
            float gap=Vector3.ProjectOnPlane(home,Vector3.up).magnitude;
            string move=gap<13 && gap>7 ? "Space  지금 도약" : "WASD  방향 조절    E 놓기    Space 도약";
            GUI.Box(new Rect(Screen.width/2-215,Screen.height-84,430,28),$"{move}    /    기록동 {gap:0}m");
        }
        else if (flying) GUI.Box(new Rect(Screen.width/2-195,Screen.height-84,390,28),
          $"E 매달리기 · 놓기   SPACE 도약     {(local.x<0?"◀":"▶")} {(ToRecords?"기록동":"출발 옥상")} {home.magnitude:0}m");
        if(!target)return;
        var screen=lens.WorldToScreenPoint(target.position);
        if(screen.z>0)GUI.Box(new Rect(Mathf.Clamp(screen.x-20,4,Screen.width-44),Mathf.Clamp(Screen.height-screen.y-12,42,Screen.height-36),40,24),hook?"◆":"E");
    }
    void OnDestroy(){architecture?.Dispose();if(band)Destroy(band);foreach(var m in palette)Destroy(m);}
}
}
