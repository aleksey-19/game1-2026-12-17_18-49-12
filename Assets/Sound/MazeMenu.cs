using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(800)]
public class MazeMenu : MonoBehaviour {
    public static bool Open { get; private set; }
    public static bool restarting;
    public AudioSource music,crickets;
    OrbitView orbit;
    MazeFinish goal;
    ChairEvening chair;
    bool networkPage,editing,racing;
    string ip="127.0.0.1",hint="На одном ПК оставьте 127.0.0.1";
    public void StartRace(bool host){
        if(!System.Net.IPAddress.TryParse(ip,out var address) || address.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork || ip.Split('.').Length!=4){
            hint="Укажите IPv4, например 127.0.0.1";return;
        }
        Play();racing=true;
        gameObject.AddComponent<MazeRace>().Begin(host,ip);
    }
    void ReadIP(Keyboard k){
        if(k.backspaceKey.wasPressedThisFrame && ip.Length>0)ip=ip.Substring(0,ip.Length-1);
        if(k.ctrlKey.isPressed && k.aKey.wasPressedThisFrame)ip="";
        if(k.ctrlKey.isPressed && k.vKey.wasPressedThisFrame){
            var value=GUIUtility.systemCopyBuffer.Trim();
            if(value.Length<=15 && System.Net.IPAddress.TryParse(value,out _))ip=value;
        }
        if(ip.Length>=15)return;
        if(k.periodKey.wasPressedThisFrame||k.numpadPeriodKey.wasPressedThisFrame)ip+=".";
        for(int i=0;i<10;i++)
            if(k[i==0?Key.Digit0:(Key)((int)Key.Digit1+i-1)].wasPressedThisFrame||k[(Key)((int)Key.Numpad0+i)].wasPressedThisFrame)ip+=i.ToString();
    }
    bool started,drag;
    float level;
    Vector3 pos;
    Quaternion rot;
    const string VolumeKey="Maze.MasterVolume";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){
        restarting=false; Open=false;
        SceneManager.sceneLoaded-=Load;
        SceneManager.sceneLoaded+=Load;
    }
    static void Load(Scene s,LoadSceneMode mode){
        if(s.path=="Assets/game.unity" && Camera.main && !Camera.main.GetComponent<MazeMenu>())
            Camera.main.gameObject.AddComponent<MazeMenu>();
    }
    AudioSource Track(string id,float volume){
        var a=gameObject.AddComponent<AudioSource>();
        a.playOnAwake=false;a.loop=true;a.spatialBlend=0;
        a.clip=Resources.Load<AudioClip>(id);a.volume=volume;
        return a;
    }
    void Start(){
        level=Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey,.55f));
        AudioListener.volume=level;
        orbit=GetComponent<OrbitView>();goal=Object.FindFirstObjectByType<MazeFinish>();
        chair=Object.FindFirstObjectByType<ChairEvening>();
        music=Track("Courtyard",.58f);crickets=Track("Crickets",0);
        music.Play();
        started=restarting;restarting=false;
        if(!started)Show();
    }
    public void Show(){
        if(Open || goal.Won)return;
        pos=transform.position;rot=transform.rotation;
        Open=true;Time.timeScale=0;orbit.enabled=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public void Play(){
        Save();
        transform.SetPositionAndRotation(pos,rot);
        Open=false;started=true;Time.timeScale=1;orbit.enabled=true;
        Cursor.lockState=CursorLockMode.Locked;
    }
    void Save(){PlayerPrefs.SetFloat(VolumeKey,level);PlayerPrefs.Save();}
    public void Quit(){
        Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    public void Volume(float value){AudioListener.volume=level=Mathf.Clamp01(value);}
    void Update(){
        float night=chair ? chair.Night : 0;
        if(night>0 && !crickets.isPlaying)crickets.Play();
        if(night<=0 && crickets.isPlaying)crickets.Stop();
        crickets.volume=.44f*night;
        music.volume=.58f-.19f*night;
        if(racing)return;
        var k=Keyboard.current;
        if(networkPage && k!=null){
            if(k.escapeKey.wasPressedThisFrame){networkPage=false;return;}
            if(editing)ReadIP(k);
        }
        if(k!=null && !goal.Won){
            if(k.escapeKey.wasPressedThisFrame){
                if(!Open)Show();else if(started)Play();
                return;
            }
            if(!networkPage && Open && k.enterKey.wasPressedThisFrame){Play();return;}
        }
        if(!Open || Mouse.current==null)return;
        var m=Mouse.current;
        var p=m.position.ReadValue();p.y=Screen.height-p.y;p=p/Scale-Origin;
        if(m.leftButton.wasPressedThisFrame){
            if(networkPage){
                editing=new Rect(0,108,300,40).Contains(p);
                if(new Rect(0,166,300,48).Contains(p))StartRace(true);
                if(new Rect(0,223,300,48).Contains(p))StartRace(false);
                if(new Rect(0,304,300,48).Contains(p))networkPage=false;
                return;
            }
            if(new Rect(0,106,300,44).Contains(p)){Play();return;}
            if(!started && new Rect(0,157,300,44).Contains(p)){networkPage=true;drag=false;return;}
            if(new Rect(0,304,300,48).Contains(p)){Quit();return;}
            drag=new Rect(-8,241,316,44).Contains(p);
        }
        if(drag)Volume(p.x/300);
        if(m.leftButton.wasReleasedThisFrame && drag){drag=false;Save();}
    }
    void LateUpdate(){
        if(!Open)return;
        Cursor.lockState=CursorLockMode.None;
        if(!started){
            transform.position=new Vector3(-10,22,-9);
            transform.LookAt(new Vector3(6,0,14));
        }
    }
    float Scale=>Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/540f));
    Vector2 Origin=>new Vector2(62,Screen.height/Scale*.5f-180);
    void OnGUI(){
        if(!Open)return;
        GUI.depth=-100;
        var old=GUI.matrix;var tint=GUI.color;
        var o=Origin;
        GUI.matrix=Matrix4x4.TRS(new Vector3(o.x*Scale,o.y*Scale,0),Quaternion.identity,Vector3.one*Scale);
        var mint=new Color(.53f,.95f,.77f);var ink=new Color(.045f,.1f,.16f);
        void Box(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(string str,float y,int size,Color c,TextAnchor anchor=TextAnchor.MiddleLeft){
            var st=new GUIStyle(GUI.skin.label){alignment=anchor,fontSize=size,fontStyle=FontStyle.Bold,padding=new RectOffset()};
            st.normal.textColor=c;GUI.Label(new Rect(0,y,300,58),str,st);
        }
        Box(-62,-o.y,Screen.width/Scale,Screen.height/Scale,new Color(.02f,.06f,.12f,.29f));
        Box(-62,-o.y,425,Screen.height/Scale,new Color(.025f,.072f,.123f,.95f));
        bool Hover(float y,float height)=>new Rect(0,y,300,height).Contains(Event.current.mousePosition);
        void Button(string caption,float y,float height,bool primary){
            Box(0,y,300,height,primary?(Hover(y,height)?Color.white:mint):(Hover(y,height)?new Color(.2f,.34f,.41f):new Color(.12f,.21f,.29f)));
            Text(caption,y+height/2-29,19,primary?ink:Color.white,TextAnchor.MiddleCenter);
        }
        Box(0,0,46,4,mint);
        if(networkPage){
            Text("Гонка на двоих",8,33,Color.white);
            Text("IPv4 хоста   /   UDP 7777",52,16,mint);
            Box(0,108,300,40,editing?Color.white:mint);
            Text(ip+(editing?"|":""),99,18,ink,TextAnchor.MiddleCenter);
            Button("Создать комнату",166,48,true);
            Button("Подключиться",223,48,false);
            Text(hint,260,14,mint);
            Button("Назад",304,48,false);
        }else{
            Text(started?"Пауза":"Лабиринт",7,40,Color.white);
            Text("Найди спутника и открой выход",48,16,mint);
            Button(started?"Продолжить":"Одиночная игра",106,44,true);
            if(!started)Button("Мультиплеер",157,44,false);
            Text("Громкость",199,17,Color.white);
            Text(Mathf.RoundToInt(level*100)+" %",199,17,mint,TextAnchor.MiddleRight);
            Box(0,260,300,6,new Color(.26f,.34f,.41f));Box(0,260,300*level,6,mint);
            Box(level*300-6,252,12,22,Color.white);
            Button("Выйти из игры",304,48,false);
        }
        GUI.color=tint;GUI.matrix=old;
    }
    void OnDestroy(){if(Open)Time.timeScale=1;Open=false;AudioListener.volume=1;}
}
