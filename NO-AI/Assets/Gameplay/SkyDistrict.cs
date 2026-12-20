using UnityEngine;
using System.Collections.Generic;
namespace Signa {
public sealed class SkyDistrict : MonoBehaviour {
    const int Width=9, Pitch=18;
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
    float length, lockout, fov;
    bool unlocked, flying, pressed;
    public bool Flying=>flying;
    public bool Attached=>hook!=null;
    Material Paint(Color color,bool light=false){
        var m=new Material(Shader.Find(light?"Unlit/Color":"Standard")){color=color};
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
        game=owner;lens=cam;
        contact=owner.Hand.parent.gameObject.AddComponent<WallContact>();
        var concrete=Paint(new Color(.32f,.38f,.4f));
        var glass=Paint(new Color(.103f,.155f,.18f));
        var roof=Paint(new Color(.42f,.46f,.45f));
        var amber=Paint(new Color(1,.55f,.13f),true);
        var ice=Paint(new Color(.52f,.93f,1),true);
        var road=Paint(new Color(.15f,.176f,.18f));
        for(int i=0;i<Width;i++)for(int j=0;j<Width;j++){
            var b=blocks[i,j]=new GameObject("Sky district").transform;
            b.SetParent(transform,false);
            Box(b,new Vector3(0,-.1f,0),new Vector3(18,.2f,18),road,true);
            Box(b,new Vector3(0,.49f,0),new Vector3(12,.98f,12),concrete,true);
            Box(b,new Vector3(0,.99f,0),new Vector3(12.4f,.02f,12.4f),roof,true);
            for(int k=1;k<5;k++)Box(b,new Vector3(0,k*.19f,0),new Vector3(12.06f,.09f,12.06f),glass);
            Box(b,new Vector3(-4,1.065f,-4),new Vector3(2,.13f,2),glass,true);
            for(int s=-1;s<=1;s+=2)Box(b,new Vector3(0,1.003f,5.8f*s),new Vector3(8,.005f,.11f),(i+j)%3==0?amber:ice);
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
        cable.sharedMaterial=ice;cable.widthMultiplier=.045f;cable.positionCount=2;
        ResetRide();
        MakeBands();
        Stream(CityLayout.Spawn);
        Debug.Log("SkyDistrict ready");
    }
    public void ResetRide(){
        Bank=Impact=0;unlocked=false;flying=pressed=false; hook=previous=target=null;lockout=0;
        if(cable)cable.enabled=false;
    }
    static int Mod(int n,int m)=>(n%m+m)%m;
    const float Blind=3.25f, Reach=7.5f;
    Mesh band;
    Material scan;
    readonly Transform[,] rings=new Transform[5,5];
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
    public bool DroneSees(Vector3 feet){
        bool air=Airborne;
        foreach(var drone in patrol){
            if(!InsideScan(feet,drone.position,air))continue;
            Vector3 ray=feet+Vector3.up*.9f-drone.position;
            if(!Physics.Raycast(drone.position,ray,out var hit,ray.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || hit.collider is CharacterController)return true;
        }
        return false;
    }
    public void Alert(float amount){scan.SetFloat("_Alert",amount);}
    void Stream(Vector3 p){
        var next=new Vector2Int(Mathf.RoundToInt(p.x/Pitch),Mathf.RoundToInt(p.z/Pitch));
        if(next!=cell){
            cell=next;
            for(int x=cell.x-4;x<=cell.x+4;x++)for(int z=cell.y-4;z<=cell.y+4;z++){
                var b=blocks[Mod(x,Width),Mod(z,Width)];
                int a=x*Pitch,d=z*Pitch;
                bool outside=a < -27 || a>54 || d< -18 || d>63;
                b.gameObject.SetActive(outside);
                if(!outside)continue;
                b.position=new Vector3(a,0,d);
                b.localScale=new Vector3(1,6+Mod(x*37+z*19+x*z,9),1);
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
            if(t==hook && (pos-p).sqrMagnitude>40*40){previous=hook;hook=null;}
            t.position=pos;
            var ring=rings[Mod(x,5),Mod(z,5)];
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
            if(d>34 || diff.y< -3 || d<3 || (previous==t && lockout>0))continue;
            float score=Vector3.Dot(aim,Vector3.ProjectOnPlane(diff,Vector3.up).normalized)*18-Mathf.Abs(d-21);
            if(score<=best || Physics.Raycast(origin,diff,d-.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            pick=t;best=score;
        }
        return pick;
    }
    public void RefreshPatrol(){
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

        if(body.isGrounded && (CityLayout.OnRoof(p,CityLayout.Training,CityLayout.TrainingSize) || CityLayout.OnRoof(p,CityLayout.FirstRoof,CityLayout.FirstRoofSize)))unlocked=true;
        if(!unlocked)return false;
        lockout-=dt;
        Vector3 aim=steer.sqrMagnitude>.01f?steer.normalized:Vector3.ProjectOnPlane(lens.transform.forward,Vector3.up).normalized;
        target=hook?hook:Choose(game.Hand.position,aim);
        if(down && !pressed && target){
            hook=target;flying=true;
            length=Vector3.Distance(game.Hand.position,hook.position);
            velocity=Vector3.ClampMagnitude(velocity+aim*5,27);
            velocity.y=Mathf.Max(velocity.y,12);
        }
        pressed=down;
        if(!flying)return false;
        if(hook && (!down || boost || Physics.Linecast(game.Hand.position,hook.position,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))){
            previous=hook;hook=null;lockout=.48f;
            velocity+=aim*2+Vector3.up*(boost?6:2);
        }
        for(float remaining=Mathf.Min(dt,.12f);remaining>0;){
            float h=Mathf.Min(.012f,remaining);remaining-=h;
            velocity=Steer(velocity,steer,hook,h,out float bank);
            Bank=Mathf.Lerp(Bank,bank,1-Mathf.Exp(-8*h));
            velocity.y-=17*h;
            if(hook){
                Vector3 ray=hook.position-game.Hand.position;
                float dist=ray.magnitude;
                Vector3 n=ray.normalized;
                length=Mathf.MoveTowards(length,5,h*11);
                float tension=Mathf.Max(0,(dist-length)*48-Vector3.Dot(velocity,n)*6);
                velocity+=n*Mathf.Min(88,tension)*h;
            }
            velocity=Vector3.ClampMagnitude(velocity,30);
            contact.Begin(velocity);
            var flags=body.Move(velocity*h);
            velocity=contact.Outgoing;
            if(contact.Impact>5){
                Impact=Mathf.Max(Impact,Mathf.Clamp01(contact.Impact/18));
                if(hook && contact.Impact>10){
                    previous=hook;hook=null;lockout=.38f;
                }
            }
            if((flags&CollisionFlags.Above)!=0)velocity.y=Mathf.Min(0,velocity.y);
            if((flags&CollisionFlags.Below)!=0 && !hook && velocity.y<=0){
                flying=false;velocity=Vector3.down*2;break;
            }
        }
        return true;
    }
    void LateUpdate(){
        cable.enabled=hook;
        if(hook){cable.SetPosition(0,game.Hand.position);cable.SetPosition(1,hook.position);}
        fov=Mathf.Lerp(fov,flying?Mathf.Min(16,game.Velocity.magnitude*.65f):0,Time.deltaTime*5);
        if(fov>.1f)lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,65+fov,Mathf.Clamp01(fov/4))-Impact*4;
    }
    void OnGUI(){
        if(!unlocked)return;
        Vector3 home=CityLayout.Training-game.FeetPosition;
        var local=lens.transform.InverseTransformDirection(home);
        GUI.Box(new Rect(Screen.width/2-195,Screen.height-84,390,28),
          $"Q 매달리기 · 놓기   SPACE 도약     {(local.x<0?"◀":"▶")} 출발 옥상 {home.magnitude:0}m");
        if(!target)return;
        var screen=lens.WorldToScreenPoint(target.position);
        if(screen.z>0)GUI.Box(new Rect(Mathf.Clamp(screen.x-20,4,Screen.width-44),Mathf.Clamp(Screen.height-screen.y-12,42,Screen.height-36),40,24),hook?"◆":"Q");
    }
    void OnDestroy(){if(band)Destroy(band);foreach(var m in palette)Destroy(m);}
}
}
