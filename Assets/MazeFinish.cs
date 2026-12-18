using UnityEngine;
public class MazeFinish : MonoBehaviour {
    public RedFollower npc;
    public GameObject gate;
    public Rigidbody player;
    public bool Won {get; private set;}
    void Update(){
        if(npc.Following && gate.activeSelf)gate.SetActive(false);
    }
    void OnTriggerEnter(Collider c){
        if(c.attachedRigidbody==player && npc.Following) Won=true;
    }
    void OnGUI(){
        float scale=Mathf.Min(Screen.width/960f,Screen.height/540f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Won?44:21,fontStyle=FontStyle.Bold};
        style.normal.textColor=Color.white;
        Rect r=new Rect(w/2-270,Won?h/2-50:18,540,Won?100:48);
        GUI.color=new Color(.025f,.075f,.14f,.9f);
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(r,Won?"Поздравляю!":npc.Following?"Выход открыт. Найдите зелёный финиш":"Найдите красного NPC, чтобы открыть выход",style);
    }
}
