using UnityEngine;
using System.Collections.Generic;

namespace Signa {
public sealed class QuietStreet : MonoBehaviour {
    DroneCrossing runner;
    Transform[] heads = new Transform[9];
    Material wool, skin, black, red, pale;
    Mesh coat;
    float alarm, caught, grace;
    bool active,droneSeen;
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
        Shape(h,PrimitiveType.Cube,new Vector3(0,.115f,.13f),new Vector3(.106f,.007f,.006f),red);
        foreach(int s in new[]{-1,1}){
            Shape(t,PrimitiveType.Capsule,new Vector3(.115f*s,.333f,.041f*s),new Vector3(.134f,.32f,.142f),black);
            Shape(t,PrimitiveType.Sphere,new Vector3(.115f*s,.06f,.055f+.041f*s),new Vector3(.15f,.125f,.286f),black);
            Shape(t,PrimitiveType.Capsule,new Vector3(.255f*s,1.12f,0),new Vector3(.141f,.331f,.16f),cloth).localRotation=Quaternion.Euler(-5,0,5*s);
            Shape(t,PrimitiveType.Sphere,new Vector3(.28f*s,.782f,.034f),new Vector3(.087f,.174f,.1f),black);
        }
    }
    void Start(){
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
        Person(0,2.9f,21.2f,180,1);
        Person(1,8.1f,16.94f,0,1.06f);
        Person(2,-5,24,8,.98f);
        Person(3,-2,25,166,1.03f);
        Person(4,-.9f,23,210,.94f);
        Person(5,-4.2f,26.4f,12,1.06f);
        Person(6,-8.6f,18,83,1);
        Person(7,12.9f,20,258,.97f);
        Person(8,-6.8f,21,40,.91f);
        CreateCones();
        Debug.Log("QuietStreet ready");
    }
    void Clear(){alarm=caught=0;grace=2;lastMove=Vector3.zero;active=false;}
    void OnDestroy(){
        if(runner)runner.Retried-=Clear;
        foreach(var fan in fans)if(fan)Destroy(fan);
        foreach(var m in new[]{skin,wool,pale,black,red,sight})if(m)Destroy(m);
        if(coat)Destroy(coat);
    }

    const int Steps=44;
    const float Range=7.6f, Angle=33;
    readonly Mesh[] fans=new Mesh[9];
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
    Vector3 Facing(int i){
        float yaw=47*Mathf.Sin(Time.time*.93f+i*2.65f);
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
            Vector3 fwd=Facing(i),offset=feet-origin;
            offset.y=0;
            if(offset.sqrMagnitude<=Range*Range && feet.y<2.8f && feet.y>-.5f &&
               (offset.sqrMagnitude<.16f || Vector3.Angle(fwd,offset)<=Angle) &&
               offset.magnitude<=VisibleRange(head.position,offset.normalized)+.01f)exposed=true;
            if(!draw)continue;
            var gaze=caught>0?feet+Vector3.up*1.3f-head.position:fwd;
            if(gaze.sqrMagnitude>.001f)head.rotation=Quaternion.LookRotation(gaze);
            if(offset.sqrMagnitude>900){if(fans[i].vertexCount>0)fans[i].bounds=new Bounds(Vector3.one*99999,Vector3.zero);continue;}
            origin.y=.075f;
            vertices[0]=transform.InverseTransformPoint(origin);
            for(int j=0;j<=Steps;j++){
                Vector3 dir=Quaternion.Euler(0,Angle*(2f*j/Steps-1),0)*fwd;
                vertices[j+1]=transform.InverseTransformPoint(origin+dir*VisibleRange(head.position,dir));
            }
            fans[i].vertices=vertices;fans[i].RecalculateBounds();
        }
        return exposed;
    }
    public static float Exposure(float current,bool seen,bool unusual,bool air,float dt){
        if(seen && unusual && !air)return 1;
        float rate=seen?(air?1.25f:.48f):.75f;
        return Mathf.MoveTowards(current,seen?1:0,dt*rate);
    }
    public bool CheckAction(Vector3 move,bool linking,bool jump,float dt){
        if(caught>0)return true;
        grace-=dt;
        droneSeen=district && district.DroneSees(runner.FeetPosition);
        bool seen=(Observe(false) || droneSeen) && grace<=0;
        active=seen || alarm>0;
        bool running=move.sqrMagnitude>.01f && (Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
        bool turn=Time.time-lastWalk<.25f && Vector3.Dot(move.normalized,lastMove)<-.25f;
        if(move.sqrMagnitude>.01f){lastMove=move.normalized;lastWalk=Time.time;}
        bool unusual=running || turn || linking || jump || runner.Velocity.y>2.5f || (runner.TryGetComponent<SkyDistrict>(out var sky) && sky.Flying);
        alarm=Exposure(alarm,seen,unusual,droneSeen && district.Airborne,dt);
        if(alarm>=1)caught=.95f;
        return caught>0;
    }
    void LateUpdate(){
        Observe(true);
        sight.SetFloat("_Alert",alarm);
        if(district)district.Alert(droneSeen ? alarm : 0);
        if(caught>0){
            caught-=Time.deltaTime;
            if(caught<=0)runner.Retry();
        }
    }
    void OnGUI(){
        if(!active && alarm<=0)return;
        var old=GUI.color;
        float x=Screen.width*.5f-106,y=Screen.height*.18f;
        GUI.color=new Color(.025f,.045f,.05f,.85f);
        GUI.DrawTexture(new Rect(x,y,212,32),Texture2D.whiteTexture);
        GUI.color=alarm>0?new Color(1,.35f,.17f):Color.white;
        GUI.Label(new Rect(x+10,y+4,200,24),caught>0?"SIGNAL LOST":alarm>0?(droneSeen?"DRONE    ":"GAZE    ")+Mathf.RoundToInt(alarm*100)+"%":"시선을 피해 시장을 건너세요");
        GUI.DrawTexture(new Rect(x,y+30,212*alarm,2),Texture2D.whiteTexture);
        GUI.Box(new Rect(x-75,y+35,362,25),droneSeen?"드론 바로 아래 빈 원으로 이동하세요":"걷기만 허용 · 점프 / 질주 / 급회전 / 연결 즉시 발각");
        GUI.color=old;
    }
}
}
