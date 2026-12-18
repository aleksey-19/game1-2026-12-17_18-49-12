using UnityEngine;
using UnityEngine.SceneManagement;

public class MazeFinish : MonoBehaviour {
    public RedFollower npc;
    public GameObject gate;
    public Rigidbody player;
    public bool Won {get; private set;}
    bool leaving;
    void Update(){
        if(npc.Following && gate.activeSelf)gate.SetActive(false);
    }
    void OnTriggerEnter(Collider c){
        if(Won || c.attachedRigidbody!=player || !npc.Following) return;
        Won=true;
        Camera.main.GetComponent<OrbitView>().enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        Time.timeScale=0f;
    }
    void OnDestroy(){
        if(Won) Time.timeScale=1f;
    }
    public void Restart(){
        if(!Won || leaving)return;
        leaving=true;
        Time.timeScale=1f;
        MazeMenu.restarting=true;
        var scene=gameObject.scene;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }
    public void ExitGame(){
        if(!Won || leaving)return;
        leaving=true;
        Time.timeScale=1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnGUI(){
        if(MazeMenu.Open)return;
        if(ChairEvening.Seated && !Won)return;
        float scale=Mathf.Min(Screen.width/960f,Screen.height/540f);
        if(scale<=0)return;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float x=Screen.width/scale/2,y=Screen.height/scale/2;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Won?44:21,fontStyle=FontStyle.Bold};
        style.normal.textColor=Color.white;
        Rect panel=Won?new Rect(x-245,y-100,490,200):new Rect(x-270,18,540,48);
        GUI.color=new Color(.025f,.075f,.14f,.96f);
        GUI.DrawTexture(panel,Texture2D.whiteTexture);
        GUI.color=Color.white;
        if(!Won){
            GUI.Label(panel,npc.Following?"Выход открыт. Найдите зелёный финиш":"Найдите красного NPC, чтобы открыть выход",style);
            return;
        }
        GUI.Label(new Rect(x-245,y-86,490,76),"Поздравляю!",style);
        var button=new GUIStyle(GUI.skin.button){fontSize=24,fontStyle=FontStyle.Bold};
        GUI.backgroundColor=new Color(.25f,1f,.72f);
        if(GUI.Button(new Rect(x-210,y+10,200,58),"Рестарт",button))Restart();
        GUI.backgroundColor=Color.white;
        if(GUI.Button(new Rect(x+10,y+10,200,58),"Выход",button))ExitGame();
    }
}


