using UnityEngine;
namespace Signa {
public class Twilight : MonoBehaviour {
    Material film;
    QuietStreet watch;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install(){
        var runner=Object.FindAnyObjectByType<DroneCrossing>();
        if(runner && !runner.GetComponent<QuietStreet>())runner.gameObject.AddComponent<QuietStreet>();
        var cam=Object.FindAnyObjectByType<Visual.SignaCamera>();
        if(cam && !cam.GetComponent<Twilight>())cam.gameObject.AddComponent<Twilight>();
    }
    void OnEnable(){
        watch=Object.FindAnyObjectByType<QuietStreet>();
        var shader=Resources.Load<Shader>("SignaTwilight");
        if(shader && shader.isSupported)film=new Material(shader);
    }
    void OnRenderImage(RenderTexture src,RenderTexture dest){
        if(film)film.SetFloat("_Threat",watch ? watch.ThreatPulse : 0);
        if(film){
            var glow=RenderTexture.GetTemporary(Mathf.Max(1,src.width/4),Mathf.Max(1,src.height/4),0,RenderTextureFormat.ARGB32);
            glow.filterMode=FilterMode.Bilinear;
            Graphics.Blit(src,glow,film,1);
            film.SetTexture("_Amber",glow);
            Graphics.Blit(src,dest,film,0);
            RenderTexture.ReleaseTemporary(glow);
        }
        else Graphics.Blit(src,dest);
    }
    void OnDisable(){if(film)Destroy(film);}
}
}
