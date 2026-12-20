using UnityEngine;
using System.Collections.Generic;

namespace Signa {
public sealed class QuietStreet : MonoBehaviour {
    DroneCrossing runner;
    const int MarketCount=3, Count=MarketCount+50;
    Transform[] heads = new Transform[Count];
    Material wool, skin, black, red, pale;
    Mesh coat;
    float alarm, caught, grace;
    bool active,droneSeen,gameOver,stopped;
    public bool Pursuit=>caught>0;
    public bool GameOver=>gameOver;
    float crowdTime,cycle,stare,stareAge;
    bool touched;
    public bool MarketActive {get; private set;}
    public float StopCue => !MarketActive ? 0 : Mathf.InverseLerp(1.15f,2.5f,cycle);
    public bool Frozen => MarketActive && stopped;
    public bool Staring => stare>0 || Pursuit;
    public float Alarm => alarm;
    public bool DroneSeen => droneSeen;
    float distanceAfterStop;
    const float FreezeAt=2.50f, ResumeAt=4.45f;
    internal const float DetectionCeiling=.65f;
    public static bool WithinSightHeight(float feetY) => feetY>-.5f && feetY<DetectionCeiling;
    static bool MarketLane(Vector3 p) => p.x>=-4.6f && p.x<=13.5f && p.z>16f && p.z<28.2f && WithinSightHeight(p.y);
    float ViewAngle => Mathf.Lerp(Angle,12.5f,Mathf.Max(StopCue,humanAlarm));
    float Pace => 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.16f,FreezeAt,cycle));
    readonly Transform[] mouths=new Transform[MarketCount];
    readonly Transform[,] pupils=new Transform[MarketCount,2];
    Light keyLight;
    readonly Transform[] eyes=new Transform[Count];
    readonly Vector3[] homes=new Vector3[MarketCount];
    readonly Quaternion[] rest=new Quaternion[MarketCount];
    SkyDistrict district;
    static Material Matte(Color c) => new Material(Shader.Find("Standard")) { color=c };
    static Transform Child(Transform parent,string name,Vector3 p) {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=p;
        return t;
    }
    static Transform Shape(Transform parent,PrimitiveType type,Vector3 p,Vector3 size,Material m) {
        var o=GameObject.CreatePrimitive(type);
        o.GetComponent<Collider>().enabled=false;
        Destroy(o.GetComponent<Collider>());
        o.transform.SetParent(parent,false);
        o.transform.localPosition=p;
        o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=m;
        return o.transform;
    }
    static Mesh Tailor(){
        var v=new List<Vector3>();
        var tri=new List<int>();
        Vector3[] rings={new(.3f,.38f,.19f),new(.275f,.44f,.18f),new(.205f,.99f,.134f),new(.23f,1.29f,.155f),new(.255f,1.4f,.135f),new(.122f,1.49f,.114f),new(.128f,1.56f,.115f),new(0,1.56f,0)};
        for(int j=0;j<rings.Length;j++)
        for(int i=0;i<24;i++){
            float a=i*Mathf.PI/12;
            Vector3 r=rings[j];
            float pleat=1+.055f*Mathf.Sin(a*8)*Mathf.Clamp01(1.35f-r.y);
            int k=v.Count,l=k+1;
            if(i==23)l-=24;
            v.Add(new Vector3(r.x*Mathf.Sin(a)*pleat,r.y,r.z*Mathf.Cos(a)*pleat));
            if(j>0)tri.AddRange(new[]{k-24,l-24,k,k,l-24,l});
        }
        Mesh mesh=new Mesh();
        mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
        return mesh;
    }
    void Person(int i,float x,float z,float yaw,float height){
        var t=Child(transform,"Listener "+i,Vector3.zero);
        t.position=new Vector3(x,.04f,z);
        t.rotation=Quaternion.Euler(0,yaw,0);
        t.localScale=Vector3.one*height;
        var cloth=i%3==1?pale:wool;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=coat;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cloth;
        var h=heads[i]=Child(t,"Gaze",new Vector3(0,1.53f,0));
        Shape(h,PrimitiveType.Sphere,new Vector3(0,.1f,.02f),new Vector3(.196f,.263f,.207f),skin);
        Shape(h,PrimitiveType.Sphere,new Vector3(0,.155f,-.016f),new Vector3(.222f,.218f,.235f),black);
        Shape(h,PrimitiveType.Cube,new Vector3(0,.114f,.115f),new Vector3(.143f,.026f,.026f),black);
        eyes[i]=Shape(h,PrimitiveType.Cube,new Vector3(0,.115f,.13f),new Vector3(.106f,.007f,.006f),red);
        foreach(int s in new[]{-1,1}){
            Shape(t,PrimitiveType.Capsule,new Vector3(.115f*s,.333f,.041f*s),new Vector3(.134f,.32f,.142f),black);
            Shape(t,PrimitiveType.Sphere,new Vector3(.115f*s,.06f,.055f+.041f*s),new Vector3(.15f,.125f,.286f),black);
            Shape(t,PrimitiveType.Capsule,new Vector3(.255f*s,1.12f,0),new Vector3(.141f,.331f,.16f),cloth).localRotation=Quaternion.Euler(-5,0,5*s);
            Shape(t,PrimitiveType.Sphere,new Vector3(.28f*s,.782f,.034f),new Vector3(.087f,.174f,.1f),black);
        }
        if(i<MarketCount){
            Visual.MarketCoat.Dress(t,h,i,cloth,black);
            for(int side=0;side<2;side++){
                float xEye=side==0?-.034f:.034f;
                pupils[i,side]=Shape(h,PrimitiveType.Sphere,new Vector3(xEye,.108f,.1185f),new Vector3(.015f,.018f,.012f),black);
                Shape(h,PrimitiveType.Cube,new Vector3(xEye,.129f,.116f),new Vector3(.033f,.006f,.007f),black)
                    .localRotation=Quaternion.Euler(0,0,side==0?12:-12);
            }
            Shape(h,PrimitiveType.Sphere,new Vector3(0,.085f,.121f),new Vector3(.018f,.023f,.017f),skin);
            mouths[i]=Shape(h,PrimitiveType.Sphere,new Vector3(0,.056f,.117f),new Vector3(.035f,.004f,.011f),black);
        }
    }
    AudioClip alarmSound;
    AudioSource siren;
    Font alertFont;
    public float ThreatPulse => caught<=0 || gameOver ? 0 :
        .23f+.7f*Mathf.Exp(-caught*4)+.46f*Mathf.Exp(-Mathf.Abs(caught-.32f)*10);

    void PrepareAlert(){
        alertFont=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Noto Sans KR"},32);
        siren=gameObject.AddComponent<AudioSource>();
        siren.playOnAwake=false;
        siren.spatialBlend=0;
        const int rate=24000;
        float[] samples=new float[rate];
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)rate;
            float u=t<.32f?t:t-.32f;
            float frequency=t<.32f?660:440;
            float env=Mathf.Min(1,u*150)*Mathf.Exp(-u*7)*Mathf.Clamp01((1-t)*16);
            float phase=2*Mathf.PI*frequency*u;
            samples[i]=env*(.38f*Mathf.Sin(phase)+.1f*Mathf.Sin(phase*2))
                +.38f*Mathf.Sin(2*Mathf.PI*(119*t-35*t*t))*Mathf.Exp(-t*6);
        }
        alarmSound=AudioClip.Create("Pursuit warning",samples.Length,1,rate,false);
        alarmSound.SetData(samples,0);
    }
    void DrawCapture(){
        float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,2.35f,caught));
        if(alpha<=0)return;
        Color old=GUI.color;
        float scale=Mathf.Clamp(Screen.height/900f,.67f,1.4f);
        Rect box=new Rect(Screen.width*.5f-150*scale,Screen.height*.105f,300*scale,78*scale);
        GUI.color=new Color(.14f,.012f,.018f,.91f*alpha);
        GUI.DrawTexture(box,Texture2D.whiteTexture);
        GUI.color=new Color(1,.17f,.1f,alpha);
        GUI.DrawTexture(new Rect(box.x,box.y,box.width,3*scale),Texture2D.whiteTexture);
        GUI.color=new Color(1,1,1,alpha);
        var style=new GUIStyle(GUI.skin.label){font=alertFont,alignment=TextAnchor.MiddleCenter,
            fontStyle=FontStyle.Bold,fontSize=Mathf.RoundToInt(30*scale)};
        style.normal.textColor=Color.white;
        GUI.Label(new Rect(box.x,box.y+4*scale,box.width,44*scale),"발각됨",style);
        style.fontSize=Mathf.RoundToInt(15*scale);
        style.normal.textColor=new Color(1,.65f,.51f);
        GUI.Label(new Rect(box.x,box.y+44*scale,box.width,26*scale),
            droneSeen?"드론이 위치를 전송했습니다":"잠식자들이 위치를 전송했습니다",style);
        GUI.color=old;
    }
    void Start(){
        PrepareAlert();
        runner=GetComponent<DroneCrossing>();
        district=GetComponent<SkyDistrict>();
        runner.Retried+=Clear;
        coat=Tailor();
        new GameObject("East signal tower").AddComponent<FarBeacon>();
        wool=Matte(new Color(.16f,.207f,.219f));
        pale=Matte(new Color(.29f,.314f,.306f));
        skin=Matte(new Color(.48f,.41f,.36f));
        black=Matte(new Color(.069f,.08f,.092f));
        red=Matte(Color.red);
        red.EnableKeyword("_EMISSION");
        red.SetColor("_EmissionColor",new Color(4,.06f,.015f));
        Person(0,4.6f,22.6f,197,1);
        Person(1,11.6f,16.94f,0,1.06f);
        Person(2,-2.4f,22.15f,154,.97f);
        for(int i=0;i<MarketCount;i++){
            homes[i]=heads[i].parent.position;
            rest[i]=heads[i].parent.rotation;
        }
        for(int i=MarketCount;i<Count;i++)Person(i,0,0,0,.93f+(i%6)*.026f);
        CreateCones();
        PlaceCrowd();
        Debug.Log("QuietStreet ready");
    }
    void Clear(){
        if(siren)siren.Stop();
        for(int i=0;i<MarketCount;i++)heads[i].parent.SetPositionAndRotation(homes[i],rest[i]);
        stopped=gameOver=touched=false;stareAge=0;
        cycle=stare=rise=distanceAfterStop=0;
        MarketActive=false;
        if(district)district.EndPursuit();
        alarm=humanAlarm=droneAlarm=caught=0;grace=2;lastMove=Vector3.zero;active=false;}
    void OnDestroy(){
        if(alarmSound)Destroy(alarmSound);
        if(alertFont)Destroy(alertFont);
        if(runner)runner.Retried-=Clear;
        foreach(var fan in fans)if(fan)Destroy(fan);
        foreach(var m in new[]{skin,wool,pale,black,red,sight})if(m)Destroy(m);
        if(coat)Destroy(coat);
    }

    const int Steps=44;
    const float Range=7.6f, Angle=33;
    readonly Mesh[] fans=new Mesh[Count];
    readonly Vector3[] vertices=new Vector3[Steps+2];
    Material sight;
    Vector3 lastMove;
    float lastWalk;
    void CreateCones(){
        sight=new Material(Resources.Load<Shader>("SightZone"));
        var indices=new int[Steps*3];
        var uv=new Vector2[Steps+2];
        uv[0]=new Vector2(.5f,0);
        for(int k=0;k<=Steps;k++){
            uv[k+1]=new Vector2((float)k/Steps,1);
            if(k==Steps)break;
            indices[3*k]=0;indices[3*k+1]=k+1;indices[3*k+2]=k+2;
        }
        for(int i=0;i<heads.Length;i++){
            var obj=Child(transform,"Sight sector",Vector3.zero);
            var mesh=fans[i]=new Mesh();
            mesh.MarkDynamic();mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=sight;
        }
    }
    void PlaceCrowd(){
        var p=runner.FeetPosition;
        for(int i=0;i<MarketCount;i++){
            var person=heads[i].parent;
            float distance=i<2?1.03f:1.15f;
            person.position=homes[i]+rest[i]*Vector3.right*(distance*Mathf.Sin(crowdTime*.86f+i));
            float stride=Mathf.Sin(crowdTime*.86f+i)*distance;
            var direction=rest[i]*Quaternion.Euler(0,Mathf.Cos(crowdTime*.86f+i)*52f,0);
            person.rotation=Quaternion.RotateTowards(person.rotation,direction,Time.deltaTime*121);
            Walk(person,stride*1.85f);
        }
        int cx=Mathf.RoundToInt(p.x/18),cz=Mathf.RoundToInt(p.z/18);
        for(int x=cx-2;x<=cx+2;x++)for(int z=cz-2;z<=cz+2;z++){
            int slot=((x%5+5)%5)*5+(z%5+5)%5;
            for(int k=0;k<2;k++){
                int i=MarketCount+slot*2+k;
                var person=heads[i].parent;
                bool visible=SkyDistrict.IsExpansion(x,z) && !SkyDistrict.WoodlandCell(x,z);
                if(person.gameObject.activeSelf!=visible)person.gameObject.SetActive(visible);
                if(!visible)continue;
                float phase=crowdTime*.29f+x*1.7f+z*2.2f+k*4;
                float walk=5*Mathf.Sin(phase);
                var axis=k==0?Vector3.forward:Vector3.right;
                var curb=k==0?Vector3.right:Vector3.forward;
                person.position=new Vector3(18*x,.04f,18*z)+curb*7.6f+axis*walk;
                var facing=Quaternion.LookRotation(axis*Mathf.Cos(phase)+curb*.28f);
                person.rotation=Quaternion.RotateTowards(person.rotation,facing,Time.deltaTime*130);
                Walk(person,walk);
            }
        }
    }
    static void Walk(Transform person,float walk){
        for(int side=0;side<2;side++){
            float stride=Mathf.Sin(4*walk+side*Mathf.PI);
            var boot=person.GetChild(2+side*4);
            var shin=person.GetChild(1+side*4);
            var step=boot.localPosition;
            step.z=.055f+.17f*stride;
            step.y=.06f+.045f*Mathf.Max(0,Mathf.Cos(4*walk+side*Mathf.PI));
            boot.localPosition=step;
            shin.localRotation=Quaternion.Euler(-14*stride,0,0);
            shin.localPosition=new Vector3(step.x,.333f,.085f*stride);
        }
    }
    void CloseIn(float dt){
        if(gameOver)return;
        caught+=dt;
        Vector3 feet=runner.FeetPosition;
        bool close=district && district.Pursue(feet+Vector3.up*1.35f,dt,caught);
        foreach(var head in heads){
            if(!head.parent.gameObject.activeSelf)continue;
            var person=head.parent;
            Vector3 to=feet-person.position;
            float height=Mathf.Abs(to.y);
            to.y=0;
            if(to.sqrMagnitude>22*22)continue;
            if(caught>.16f && to.sqrMagnitude>.0001f)person.rotation=Quaternion.RotateTowards(person.rotation,Quaternion.LookRotation(to),dt*410);
            if(caught<1.05f)continue;
            if(height<1.9f && to.magnitude<.88f){close=true;continue;}
            if(to.magnitude<.85f || (touched && to.magnitude<1.65f))continue;
            float step=dt*1.24f;
            if(!Physics.SphereCast(person.position+Vector3.up,.22f,to.normalized,out var hit,step+.12f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider is CharacterController){
                person.position+=to.normalized*step;
                Walk(person,caught*1.24f);
            }
        }
        touched|=close;
        if((touched && caught>=7.35f) || caught>=10f)gameOver=true;
    }
    public static bool BreaksStillness(float phase,bool moving)=>phase>=.58f && phase<2.95f && moving;
    Vector3 Facing(int i){
        Vector3 toward=runner.FeetPosition-heads[i].position;
        toward.y=0;
        if(stare>0 && toward.sqrMagnitude<225 && toward.sqrMagnitude>.001f)return toward.normalized;
        float yaw=47*Mathf.Sin(crowdTime*.93f+i*2.65f);
        return heads[i].parent.rotation*Quaternion.Euler(0,yaw,0)*Vector3.forward;
    }
    static float VisibleRange(Vector3 eye,Vector3 dir){
        if(Physics.Raycast(eye,dir,out var hit,Range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
           && !(hit.collider is CharacterController))return hit.distance;
        return Range;
    }
    bool Observe(bool draw){
        var feet=runner.FeetPosition;
        bool exposed=false;
        for(int i=0;i<heads.Length;i++){
            var head=heads[i];
            var origin=head.parent.position;
            if(i>=MarketCount){
                bool nearby=head.parent.gameObject.activeSelf && (feet-origin).sqrMagnitude<900;
                if(!nearby){
                    if(draw)fans[i].bounds=new Bounds(Vector3.one*99999,Vector3.zero);
                    continue;
                }
            }
            Vector3 fwd=Facing(i),offset=feet-origin;
            offset.y=0;
            if(offset.sqrMagnitude<=Range*Range && WithinSightHeight(feet.y) &&
               (offset.sqrMagnitude<.16f || Vector3.Angle(fwd,offset)<=ViewAngle) &&
               offset.magnitude<=VisibleRange(head.position,offset.normalized)+.01f)exposed=true;
            if(!draw)continue;
            var gaze=caught>0 && offset.sqrMagnitude<484?feet+Vector3.up*1.3f-head.position:fwd;
            bool locked=(caught>0 && offset.sqrMagnitude<484) || (stare>0 && offset.sqrMagnitude<225);
            float age=caught>0?caught:stareAge;
            float pulse=locked ? Mathf.Exp(-6*Mathf.Max(0,age-.13f)) : 0;
            if(gaze.sqrMagnitude>.001f){
                var look=Quaternion.LookRotation(gaze)*Quaternion.Euler(-8*pulse,0,9*pulse);
                head.rotation=locked?Quaternion.RotateTowards(head.rotation,look,1450*Time.deltaTime):look;
                if(caught<=0 && locked && age>.16f)
                    head.parent.rotation=Quaternion.RotateTowards(head.parent.rotation,Quaternion.LookRotation(fwd),Time.deltaTime*400);
            }
            eyes[i].localScale=new Vector3(locked?.165f:.106f,locked?.023f+.052f*pulse:.007f,.009f);
            eyes[i].localPosition=new Vector3(0,.115f,locked?.139f:.13f);
            if(caught>0)continue;
            if(offset.sqrMagnitude>900 || (i<MarketCount && !MarketActive)){if(fans[i].vertexCount>0)fans[i].bounds=new Bounds(Vector3.one*99999,Vector3.zero);continue;}
            origin.y=.092f;
            vertices[0]=transform.InverseTransformPoint(origin);
            for(int j=0;j<=Steps;j++){
                Vector3 dir=Quaternion.Euler(0,ViewAngle*(2f*j/Steps-1),0)*fwd;
                vertices[j+1]=transform.InverseTransformPoint(origin+dir*VisibleRange(head.position,dir));
            }
            fans[i].vertices=vertices;fans[i].RecalculateBounds();
        }
        return exposed;
    }
    float humanAlarm,droneAlarm;
    float rise;
    public static float UpdateWarning(float value,bool observed,bool unusual,bool wrongStep,float dt)
    {
        // The stop lasts 1.95 s. A brief late step is recoverable, walking
        // through the entire pause still attracts the crowd's attention.
        if(!observed)return Mathf.MoveTowards(value,0,dt*.85f);
        float seconds=wrongStep ? 1.5f : unusual ? 2.5f : 3.8f;
        return Mathf.MoveTowards(value,1,dt/seconds);
    }
    public void UpdatePursuit(float dt){
        if(gameOver && Input.GetKeyDown(KeyCode.R))runner.Retry();
        else CloseIn(dt);
    }
    public void AfterMotion(Vector3 before,float dt){
        if(!runner || caught>0 || dt<=0)return;
        Vector3 delta=runner.FeetPosition-before;
        Vector3 move=new Vector3(delta.x,0,delta.z)/dt;
        bool linking=runner.State==DroneCrossing.LinkState.Linked || (district && district.Attached);
        if(runner.IsGrounded)rise=0;
        else rise+=Mathf.Max(0,delta.y);
        bool jump=rise>=.4f;
        var p=runner.FeetPosition;
        bool wasMarket=MarketActive;
        bool wasFrozen=Frozen;

        MarketActive=MarketLane(p) && !(district && district.Flying);
        bool outside=district && district.InPatrolArea(p) && !SkyDistrict.InForest(p);
        if (!MarketActive && !outside) {
            stopped=active=droneSeen=false;
            stare=stareAge=cycle=distanceAfterStop=humanAlarm=droneAlarm=alarm=0;
            rise=0; lastMove=Vector3.zero;
            if(district)district.DroneExposure(p,false,dt);
            grace=Mathf.Max(0,grace-dt);
            crowdTime+=dt; PlaceCrowd();
            return;
        }
        if(!wasMarket && MarketActive) {cycle=0;lastMove=Vector3.zero;}
        cycle=MarketActive ? (cycle+dt)%ResumeAt : (cycle+dt)%12f;
        stopped=MarketActive ? cycle>=FreezeAt : cycle>=9f;
        stare=Mathf.Max(0,stare-dt);
        if(!stopped && stare<=0) {crowdTime+=dt*(MarketActive ? Pace : 1);PlaceCrowd();}
        if(!wasFrozen || !Frozen)distanceAfterStop=0;
        if(Frozen && cycle>FreezeAt+.27f)distanceAfterStop+=move.magnitude*dt;
        if(grace>0)grace=Mathf.Max(0,grace-dt);
        bool wrongStep=Frozen && ((distanceAfterStop>.22f && move.sqrMagnitude>.01f) || jump || linking);
        if (grace<=0 && WithinSightHeight(p.y) && (wrongStep || (!MarketActive && BreaksStillness(cycle-9,move.sqrMagnitude>.01f || jump || linking)))) stare=1.65f;
        stareAge=stare>0?stareAge+dt:0;
        droneAlarm=district ? district.DroneExposure(p,grace<=0 && outside,dt) : 0;
        bool seen=grace<=0 && Observe(false);
        active=seen || droneAlarm>0 || humanAlarm>0;
        bool running=move.magnitude>DroneCrossing.WalkSpeed+.5f;
        bool turn=Time.time-lastWalk<.25f && Vector3.Dot(move.normalized,lastMove)<-.25f;
        if(move.sqrMagnitude>.01f){lastMove=move.normalized;lastWalk=Time.time;}
        bool unusual=running || turn || linking || jump;
        bool noticed=grace<=0 && (wrongStep || (seen && (!MarketActive || unusual)));
        humanAlarm=UpdateWarning(humanAlarm,noticed,unusual,wrongStep,dt);
        droneSeen=droneAlarm>humanAlarm;
        alarm=Mathf.Max(humanAlarm,droneAlarm);
        if(alarm>=1){
            caught=.001f;
            siren.PlayOneShot(alarmSound,.8f);
            if(district)district.BeginPursuit();
        }
    }
    // Reuse the three market actors. Their walk clock is paused by the radio cut.
    public Transform ListenerHead(int index) => heads[index];
    float lucidTime = -1;
    public void EndBlackoutCut(float elapsed)
    {
        ShowAwakening(-1);
        grace=Mathf.Max(grace,10f-elapsed);
    }
    public void ShowAwakening(float seconds)
    {
        if(seconds==0){
            alarm=humanAlarm=droneAlarm=stare=stareAge=0;
            foreach(var fan in fans)fan.bounds=new Bounds(Vector3.one*99999,Vector3.zero);
        }
        if(!keyLight && seconds>=0){
            keyLight=Child(transform,"Market signal reflection",Vector3.zero).gameObject.AddComponent<Light>();
            keyLight.range=3.5f;
            keyLight.color=new Color(.85f,.96f,1f);
        }
        if(keyLight){
            keyLight.enabled=seconds>=0;
            var subject=heads[seconds>=5.12f?0:2];
            keyLight.transform.position=subject.position+subject.parent.forward*1.1f+Vector3.up*.45f;
            keyLight.intensity=1.7f+.45f*Mathf.Exp(-3f*Mathf.Max(seconds,0));
        }
        lucidTime=seconds;
        for(int i=0;i<MarketCount;i++){
            var h=heads[i];
            float t=seconds-.23f*i;
            float wake=seconds<0 ? 0 : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.3f,t));
            eyes[i].gameObject.SetActive(wake<.3f);
            // The dark visor lifts above the eyes.
            h.GetChild(2).localPosition=new Vector3(0,.114f+.055f*wake,.115f);
            float voiceAge=seconds-(i==2?2.32f:5.12f);
            bool speaking=i!=1 && voiceAge>0 && voiceAge<(i==2?1.24f:3.33f);
            float open=speaking ? Mathf.Abs(Mathf.Sin(voiceAge*14f)*Mathf.Cos(voiceAge*3f)) : 0;
            mouths[i].localScale=new Vector3(.035f,.004f+.018f*open,.011f);
            float blink=1-.93f*Mathf.Clamp01(1-Mathf.Abs(t-1.6f)*9);
            for(int side=0;side<2;side++)pupils[i,side].localScale=new Vector3(.015f,.018f*blink,.012f);
            if(seconds<0) { h.localRotation=Quaternion.identity; continue; }
            float glance=Mathf.Sin(t*2.1f+i)*25f;
            h.localRotation=Quaternion.Euler(20*(1-wake)+4*Mathf.Sin(t*3),glance*wake,5*wake*Mathf.Sin(t*2));
        }
    }
    void LateUpdate(){
        if(lucidTime>=0)return;
        if(caught>0){
            foreach(var fan in fans)fan.bounds=new Bounds(Vector3.one*99999,Vector3.zero);
        }
        Observe(true);
        sight.SetFloat("_Alert",Mathf.Max(humanAlarm,StopCue));
        if(district)district.Alert(droneAlarm);

    }
    void OnGUI(){
        if(gameOver){
            if(Event.current.type!=EventType.Repaint)return;
            Color previous=GUI.color;
            float unit=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float mid=Screen.height*.5f;
            GUI.color=new Color(.014f,.009f,.017f,.62f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            var title=new GUIStyle(GUI.skin.label) { font=alertFont, fontStyle=FontStyle.Bold,
                padding=new RectOffset(),alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(94*unit)};
            var box=new Rect(0,mid-77*unit,Screen.width,154*unit);
            title.normal.textColor=Color.white;
            GUI.color=new Color(0,0,0,.75f);
            box.y+=4*unit; GUI.Label(box,"GAME OVER",title);box.y-=4*unit;
            GUI.color=new Color(1,.965f,.934f);
            GUI.Label(box,"GAME OVER",title);
            box.x+=unit;GUI.Label(box,"GAME OVER",title);
            GUI.color=new Color(1,.80f,.56f);
            title.fontSize=Mathf.RoundToInt(24*unit);
            GUI.Label(new Rect(0,mid+68*unit,Screen.width,48*unit),"R   마지막 경유지에서 다시 시작",title);
            GUI.color=previous;
            return;
        }
        if(caught>0){DrawCapture();return;}
        if(MarketActive)return;
        if(stopped)GUI.Box(new Rect(Screen.width/2-112,Screen.height*.31f,224,32),stare>0?"모두가 당신을 보고 있습니다":"움직이지 마세요");
        if(!active && alarm<=0)return;
        var old=GUI.color;
        float x=Screen.width*.5f-106,y=Screen.height*.18f;
        GUI.color=new Color(.025f,.045f,.05f,.85f);
        GUI.DrawTexture(new Rect(x,y,212,32),Texture2D.whiteTexture);
        GUI.color=alarm>0?new Color(1,.35f,.17f):Color.white;
        GUI.Label(new Rect(x+10,y+4,200,24),alarm>0?(droneSeen?"DRONE    ":"GAZE    ")+Mathf.RoundToInt(alarm*100)+"%":"시선을 피해 시장을 건너세요");
        GUI.DrawTexture(new Rect(x,y+30,212*alarm,2),Texture2D.whiteTexture);
        GUI.Box(new Rect(x-75,y+35,362,25),droneSeen?"드론 바로 아래 빈 원으로 이동하세요":"걷기만 허용 · 점프 / 질주 / 급회전 / 연결 즉시 발각");
        GUI.color=old;
    }
}
}
