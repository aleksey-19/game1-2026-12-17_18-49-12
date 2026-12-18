using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(500)]
public class ChairEvening : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){
        SceneManager.sceneLoaded-=Setup;
        SceneManager.sceneLoaded+=Setup;
    }
    static void Setup(Scene scene,LoadSceneMode mode){
        var chair=GameObject.Find("Oak Chair");
        if(scene.path=="Assets/game.unity" && chair && !chair.GetComponent<ChairEvening>())
            chair.AddComponent<ChairEvening>();
    }
    Rigidbody body;
    Animator anim;
    Transform model,hips,spine;
    Transform[] thighs=new Transform[2], knees=new Transform[2], arms=new Transform[2], elbows=new Transform[2];
    Camera cam;
    Light sun;
    Material sky, glow;
    ParticleSystem flies;
    ParticleSystem.Particle[] dots=new ParticleSystem.Particle[110];
    Vector3 start,front,seat,camStart;
    Quaternion facing,initial,camRot;
    public bool resting;
    float progress,clock;
    public float Night => Mathf.SmoothStep(0,1,(clock-6)/6);
    bool active;
    public static bool Seated {get; private set;}
    void Start(){
        body=GameObject.Find("Player").GetComponent<Rigidbody>();
        anim=body.GetComponentInChildren<Animator>();
        model=anim.transform;hips=model.Find("Hips");spine=hips.Find("Spine");
        for(int i=0;i<2;i++){
            string side=i==0?"L":"R";
            thighs[i]=hips.Find(side+"Thigh"); knees[i]=thighs[i].Find("Knee");
            arms[i]=spine.Find(side+"Arm"); elbows[i]=arms[i].Find("Elbow");
        }
        cam=Camera.main;sun=GameObject.Find("Directional Light").GetComponent<Light>();
        facing=Quaternion.Euler(0,125,0);
        transform.rotation=facing;
        front=transform.forward;seat=transform.position;
        sky=new Material(Resources.Load<Shader>("EveningSky"));
        RenderSettings.skybox=sky;cam.clearFlags=CameraClearFlags.Skybox;
        RenderSettings.ambientMode=AmbientMode.Flat;
        glow=new Material(Resources.Load<Shader>("Firefly"));
        var obj=new GameObject("Fireflies");
        obj.transform.SetParent(transform,false);
        flies=obj.AddComponent<ParticleSystem>();
        flies.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=flies.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=dots.Length;main.playOnAwake=false;
        var em=flies.emission;em.enabled=false;
        var renderer=obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=glow;renderer.maxParticleSize=.18f;
        flies.Play();LightScene();
    }
    bool Near()=>Vector3.Distance(body.position,seat+Vector3.up)<1.9f;
    public void Interact(){
        if(active){if(progress>=1)resting=false;return;}
        if(!Near() || Time.timeScale==0)return;
        Seated=active=resting=true;
        start=body.position;initial=model.rotation;
        camStart=cam.transform.position;camRot=cam.transform.rotation;
        body.GetComponent<PlayerWalk>().enabled=false;
        model.GetComponent<MannequinMotion>().enabled=false;
        body.linearVelocity=Vector3.zero;body.isKinematic=true;
        body.GetComponent<CapsuleCollider>().enabled=false;
        anim.enabled=false;
    }
    void Update(){
        if(Time.timeScale==0)return;
        if(Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame)Interact();
        if(!active)return;
        progress=Mathf.MoveTowards(progress,resting?1:0,Time.deltaTime/1.65f);
        if(progress>=1)clock=Mathf.Min(12,clock+Time.deltaTime);
        if(!resting)clock=Mathf.Max(0,clock-Time.deltaTime*8);
        LightScene();
    }
    void LightScene(){
        float t=Mathf.SmoothStep(0,1,clock/6),n=Night;
        sky.SetFloat("_Phase",t+n);
        sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(54,22,t)+n*18,192,0);
        sun.color=Color.Lerp(Color.Lerp(Color.white,new Color(1,.46f,.19f),t),new Color(.44f,.56f,1),n);
        sun.intensity=1.15f+.18f*t-.95f*n;
        RenderSettings.ambientLight=Color.Lerp(Color.Lerp(new Color(.74f,.79f,.87f),new Color(.76f,.47f,.4f),t),new Color(.24f,.31f,.52f),n);
        RenderSettings.reflectionIntensity=.65f-.58f*n;
        float time=Time.time;
        for(int i=0;i<dots.Length;i++){
            float a=i*13.72f;
            float pulse=.55f+.45f*Mathf.Sin(time*1.9f+a);
            dots[i].position=new Vector3(-2.1f+2.18f*Mathf.Sin(a)+.21f*Mathf.Cos(time+a),1.9f+1.42f*Mathf.Sin(i*7.9f)+.29f*Mathf.Sin(time*.8f+i),2.6f+3.45f*Mathf.Cos(i*4.29f)+.35f*Mathf.Sin(time*.62f+a));
            dots[i].startLifetime=dots[i].remainingLifetime=10;
            dots[i].startSize=.105f+.11f*pulse;
            dots[i].startColor=new Color(1,1,1,(.35f+.65f*pulse)*Mathf.SmoothStep(0,1,n*2-i*.009f));
        }
        flies.SetParticles(dots,n>0?dots.Length:0);
    }
    void LateUpdate(){
        if(!active)return;
        float approach=Mathf.SmoothStep(0,1,progress/.47f);
        float bend=Mathf.SmoothStep(0,1,(progress-.47f)/.53f);
        Vector3 stand=seat+front*.46f+Vector3.up;
        body.position=Vector3.Lerp(start,stand,approach)-front*(bend*.43f);
        body.transform.position=body.position;
        model.rotation=Quaternion.Slerp(initial,facing,approach);
        hips.localPosition=Vector3.up*Mathf.Lerp(-.04f,-.41f,bend);
        hips.localRotation=Quaternion.identity;
        spine.localRotation=Quaternion.Euler(4+19*Mathf.Sin(bend*Mathf.PI)+Mathf.Sin(Time.time*2),0,0);
        float dx=.43f*bend,dy=.84f-.37f*bend;
        float half=Mathf.Acos(Mathf.Clamp01(Mathf.Sqrt(dx*dx+dy*dy)/.84f))*Mathf.Rad2Deg;
        float angle=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg+half;
        for(int i=0;i<2;i++){
            float step=Mathf.Sin(progress*26)*Mathf.Sin(approach*Mathf.PI)*(i==0?1:-1)*21;
            thighs[i].localRotation=Quaternion.Euler(-angle+step,0,0);
            knees[i].localRotation=Quaternion.Euler(2*half+Mathf.Max(0,-step),0,0);
            knees[i].Find("Ankle").localRotation=Quaternion.Euler(angle-2*half,0,0);
            arms[i].localRotation=Quaternion.Euler(-bend*22-step,0,i==0?-7:7);
            elbows[i].localRotation=Quaternion.Euler(-10-bend*47,0,0);
        }
        float blend=Mathf.SmoothStep(0,1,progress);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(camStart,new Vector3(-2.67f,.72f,-2.62f),blend),Quaternion.Slerp(camRot,Quaternion.Euler(-10,0,0),blend));
        if(progress<=0){
            Seated=active=false;body.position=start;
            body.GetComponent<CapsuleCollider>().enabled=true;
            body.isKinematic=false;
            anim.enabled=true;model.GetComponent<MannequinMotion>().enabled=true;
            body.GetComponent<PlayerWalk>().enabled=true;
        }
    }
    void OnGUI(){
        if(Time.timeScale==0 || (!active&&!Near()) || (active&&progress<1))return;
        var r=new Rect(Screen.width*.5f-92,Screen.height-60,184,38);
        GUI.color=new Color(.025f,.045f,.09f,.86f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(r,active?"[ E ]   Встать":"[ E ]   Сесть",new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=18});
    }
    void OnDestroy(){Seated=false;Destroy(sky);Destroy(glow);}
}



