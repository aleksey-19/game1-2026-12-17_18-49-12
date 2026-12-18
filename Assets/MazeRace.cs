using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.AI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Collections;
using System.Collections;

public class MazeRace : MonoBehaviour {
    const string InputChannel="race.input", StateChannel="race.state";
    NetworkManager net;
    OrbitView orbit;
    MazeFinish goal;
    Rigidbody[] players=new Rigidbody[2];
    RedFollower[] guides=new RedFollower[2];
    Transform[] parts=new Transform[4];
    Animator[] anim=new Animator[4];
    Vector3[] target=new Vector3[4];
    Quaternion[] rotation=new Quaternion[4];
    bool[] found=new bool[2];
    bool host,ready,leaving,paused,received;
    int me,winner=-1;
    ulong peer;
    float countdown=3,sendAt,expires,created;
    Vector3 remote;
    string problem;
    public void Begin(bool server,string ip){
        host=server;me=host?0:1;created=Time.realtimeSinceStartup;
        Application.runInBackground=true;
        orbit=GetComponent<OrbitView>();
        goal=Object.FindAnyObjectByType<MazeFinish>();
        goal.enabled=false;goal.GetComponent<Collider>().enabled=false;
        goal.gate.SetActive(false);
        var chair=Object.FindAnyObjectByType<ChairEvening>();
        if(chair)chair.enabled=false;
        players[0]=goal.player;guides[0]=goal.npc;
        players[1]=Instantiate(players[0]);guides[1]=Instantiate(guides[0]);
        for(int i=0;i<2;i++){
            var p=players[i];var g=guides[i];
            p.GetComponent<PlayerWalk>().enabled=false;
            p.position=new Vector3(i==0?-3:-1,1,-1);
            g.player=p.transform;
            var agent=g.GetComponent<NavMeshAgent>();
            g.enabled=false;agent.enabled=false;
            g.transform.position=i==0?new Vector3(16,0,11):new Vector3(21.9f,0,-1);
            g.GetComponent<Collider>().enabled=false;
            agent.stoppingDistance=.95f;
            agent.obstacleAvoidanceType=ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.enabled=host;
            if(!host){p.isKinematic=true;p.GetComponent<Collider>().enabled=false;p.GetComponentInChildren<MannequinMotion>().enabled=false;}
            parts[i]=p.transform;parts[2+i]=g.transform;
            anim[i]=p.GetComponentInChildren<Animator>();anim[2+i]=g.GetComponentInChildren<Animator>();
            foreach(var a in new[]{anim[i],anim[2+i]})
                foreach(var r in a.GetComponentsInChildren<MeshRenderer>()){
                    var name=r.sharedMaterial.name;
                    if(name.StartsWith("Game1Player")||name.StartsWith("NPC_Red"))
                        r.material.color=i==0?new Color(.06f,.46f,1):new Color(1,.32f,.035f);
                }
        }
        if(host)Physics.IgnoreCollision(players[0].GetComponent<Collider>(),players[1].GetComponent<Collider>());
        orbit.player=players[me].transform;
        var go=new GameObject("Race Network");
        var transport=go.AddComponent<UnityTransport>();
        net=go.AddComponent<NetworkManager>();
        net.NetworkConfig=new NetworkConfig{NetworkTransport=transport,EnableSceneManagement=false,ConnectionApproval=true};
        transport.SetConnectionData(ip,7777,ip=="127.0.0.1"?ip:"0.0.0.0");
        if(host)net.ConnectionApprovalCallback=(request,response)=>{
            response.CreatePlayerObject=false;
            response.Approved=!ready && net.ConnectedClientsIds.Count<2;
            response.Reason=response.Approved?"":"Комната занята";
            response.Pending=false;
        };
        net.OnClientConnectedCallback+=id=>{
            if(host && id!=NetworkManager.ServerClientId){peer=id;ready=true;}
        };
        net.OnClientDisconnectCallback+=id=>{
            if(!leaving && winner<0 && (!host || (ready && id==peer)))
                problem="Соединение прервано";
        };
        if(!(host?net.StartHost():net.StartClient())){problem="Не удалось начать сеанс";return;}
        net.CustomMessagingManager.RegisterNamedMessageHandler(host?InputChannel:StateChannel,Receive);
    }
    void Receive(ulong from,FastBufferReader r){
        if(host){
            if(!ready||from!=peer||r.Length-r.Position!=12)return;
            r.ReadValueSafe(out Vector3 input);
            if(!float.IsFinite(input.x)||!float.IsFinite(input.z))return;
            input.y=0;remote=Vector3.ClampMagnitude(input,1);expires=Time.unscaledTime+.32f;
        }else{
            if(from!=NetworkManager.ServerClientId || winner>=0)return;
            r.ReadValueSafe(out countdown);r.ReadValueSafe(out winner);
            for(int i=0;i<2;i++)r.ReadValueSafe(out found[i]);
            for(int i=0;i<4;i++){
                r.ReadValueSafe(out target[i]);r.ReadValueSafe(out rotation[i]);
                if(!received || winner>=0){
                    parts[i].position=target[i];
                    (i<2?anim[i].transform:parts[i]).rotation=rotation[i];
                }
            }
            if(!received){problem=null;Time.timeScale=1;}
            received=ready=true;
        }
    }
    void Broadcast(){
        using var w=new FastBufferWriter(192,Allocator.Temp);
        w.WriteValueSafe(countdown);w.WriteValueSafe(winner);
        for(int i=0;i<2;i++)w.WriteValueSafe(found[i]);
        for(int i=0;i<4;i++){
            w.WriteValueSafe(parts[i].position);
            w.WriteValueSafe(i<2?anim[i].transform.rotation:parts[i].rotation);
        }
        net.CustomMessagingManager.SendNamedMessage(StateChannel,peer,w,winner>=0?NetworkDelivery.ReliableSequenced:NetworkDelivery.UnreliableSequenced);
    }
    Vector3 Direction(){
        var k=Keyboard.current;
        if(paused||k==null||countdown>0)return Vector3.zero;
        int x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
        int z=(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
        return Quaternion.Euler(0,transform.eulerAngles.y,0)*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
    }
    void FixedUpdate(){
        if(!host||leaving||!ready||problem!=null||winner>=0||countdown>0)return;
        for(int i=0;i<2;i++){
            var p=players[i];var v=i==0?Direction():(Time.unscaledTime<expires?remote:Vector3.zero);
            v*=4;v.y=p.linearVelocity.y;p.linearVelocity=v;
            if(p.position.y < -6){p.position=new Vector3(i==0?-3:-1,1,-1);p.linearVelocity=Vector3.zero;}
        }
    }
    bool Finished(int i){
        var b=goal.GetComponent<BoxCollider>();
        bool Inside(Vector3 pos){
            var v=goal.transform.InverseTransformPoint(pos)-b.center;
            return Mathf.Abs(v.x)<=b.size.x*.5f && Mathf.Abs(v.z)<=b.size.z*.5f;
        }
        return found[i] && Inside(players[i].position) && Inside(guides[i].transform.position);
    }
    void Update(){
        if(leaving)return;
        if(!ready&&!host && problem==null && Time.realtimeSinceStartup-created>25)problem="Хост не отвечает";
        var k=Keyboard.current;
        if(k!=null&&k.escapeKey.wasPressedThisFrame && ready && winner<0)paused=!paused;
        if(!ready||problem!=null||winner>=0){StopControls();return;}
        if(orbit.enabled==paused){orbit.enabled=!paused;Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;}
        if(host){
            countdown=Mathf.Max(0,countdown-Time.deltaTime);
            for(int i=0;i<2;i++){
                guides[i].enabled=countdown<=0;found[i]=guides[i].Following;
            }
            bool a=Finished(0),b=Finished(1);
            if(a||b){
                winner=a&&b?2:a?0:1;
                Broadcast();StopControls();return;
            }
        }else if(received){
            for(int i=0;i<4;i++){
                float s=1-Mathf.Exp(-22*Time.deltaTime);
                var delta=target[i]-parts[i].position;
                float speed=Mathf.Min(4,delta.magnitude*22);
                parts[i].position+=delta*s;
                var facing=i<2?anim[i].transform:parts[i];
                facing.rotation=Quaternion.Slerp(facing.rotation,rotation[i],s);
                anim[i].SetFloat("Speed",speed);anim[i].SetFloat("Rate",Mathf.Clamp(speed/2.6f,.45f,1.55f));
            }
        }
        if(Time.unscaledTime<sendAt)return;
        sendAt=Time.unscaledTime+.033f;
        if(host)Broadcast();
        else{
            using var w=new FastBufferWriter(16,Allocator.Temp);
            w.WriteValueSafe(Direction());
            net.CustomMessagingManager.SendNamedMessage(InputChannel,NetworkManager.ServerClientId,w,NetworkDelivery.UnreliableSequenced);
        }
    }
    void StopControls(){
        orbit.enabled=false;Cursor.lockState=CursorLockMode.None;
        if(winner>=0||problem!=null)Time.timeScale=0;
    }
    void OnGUI(){
        if(leaving)return;
        float x=Screen.width/2f,y=Screen.height/2f;
        string label=winner>=0?(winner==2?"Ничья":winner==me?"Вы победили!":"Вы проиграли"):problem??(!ready?(host?"Ждём второго игрока":"Подключение…"):paused?"Матч продолжается":null);
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=20,fontStyle=FontStyle.Bold};
        style.normal.textColor=Color.white;
        if(label!=null){
            GUI.color=new Color(.025f,.075f,.14f,.96f);GUI.DrawTexture(new Rect(x-205,y-92,410,184),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(x-200,y-82,400,58),label,style);
            if(paused && winner<0 && problem==null && GUI.Button(new Rect(x-110,y-20,220,38),"Продолжить"))paused=false;
            if(GUI.Button(new Rect(x-110,y+28,220,42),"В главное меню"))StartCoroutine(Leave());
            return;
        }
        string msg=countdown>0?"Старт через "+Mathf.CeilToInt(countdown):found[me]?"Доведите спутника на зелёную площадку":me==0?"Найдите синего спутника":"Найдите оранжевого спутника";
        GUI.color=new Color(.025f,.075f,.14f,.92f);GUI.DrawTexture(new Rect(x-250,12,500,50),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(x-250,12,500,50),msg,style);
        for(int i=0;i<4;i++){
            if(i==me)continue;
            var p=Camera.main.WorldToScreenPoint(parts[i].position+Vector3.up*(i<2?1.27f:2.27f));
            if(p.z<=0||Physics.Linecast(transform.position,parts[i].position+Vector3.up,1<<6))continue;
            GUI.Box(new Rect(p.x-64,Screen.height-p.y-12,128,24),i<2?"Соперник":i-2==me?"Ваш спутник":"Чужой спутник");
        }
    }
    IEnumerator Leave(){
        leaving=true;Time.timeScale=1;
        if(net){net.Shutdown();yield return null;if(net)Destroy(net.gameObject);}
        yield return null;
        SceneManager.LoadScene("game");
    }
}
