using UnityEngine;
namespace Signa {
public class Twilight : MonoBehaviour {
    Material film;
    QuietStreet watch;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install(){
        var runner=Object.FindFirstObjectByType<DroneCrossing>();
        if(runner && !runner.GetComponent<QuietStreet>())runner.gameObject.AddComponent<QuietStreet>();
        var cam=Object.FindFirstObjectByType<Visual.SignaCamera>();
        if(cam && !cam.GetComponent<Twilight>())cam.gameObject.AddComponent<Twilight>();
    }
    void OnEnable(){
        watch=Object.FindFirstObjectByType<QuietStreet>();
        var shader=Resources.Load<Shader>("SignaTwilight");
        if(shader && shader.isSupported)film=new Material(shader);
    }
    void OnRenderImage(RenderTexture src,RenderTexture dest){
        if(film)film.SetFloat("_Threat",watch ? watch.ThreatPulse : 0);
        if(film)Graphics.Blit(src,dest,film);
        else Graphics.Blit(src,dest);
    }
    void OnDisable(){if(film)Destroy(film);}
}
}
