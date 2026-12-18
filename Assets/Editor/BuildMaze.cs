using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
public static class BuildMaze {
    [InitializeOnLoadMethod] static void Init()=>EditorApplication.delayCall+=Build;
    static Vector3 P(int i)=>new Vector3(i%5*6-2,0,i/5*6-1);
    static void Build(){
        var s=SceneManager.GetActiveScene();
        if(s.path!="Assets/game.unity" || s.isDirty || EditorApplication.isPlayingOrWillChangePlaymode || GameObject.Find("Finish"))return;
        var env=GameObject.Find("Environment");
        var nav=env.GetComponent<LevelNavigation>();
        var npc=GameObject.Find("RedNPC").GetComponent<RedFollower>();
        var player=GameObject.Find("Player").GetComponent<Rigidbody>();
        var finish=GameObject.Find("TimeZone");
        if(!finish)return;
        var sources=new List<NavMeshBuildSource>();
        var walls=new List<(Vector3 pos,Vector3 size)>();
        var links=new HashSet<int>();
        void Route(params int[] cells){
            for(int i=1;i<cells.Length;i++)links.Add(Mathf.Min(cells[i-1],cells[i])*100+Mathf.Max(cells[i-1],cells[i]));
        }
        Route(0,5,6,7,12,11,16,17,18,23,24);
        Route(5,10,15,20,21,22);
        Route(6,1,2,3,4);
        Route(7,8,9,14,13);
        Route(18,19);
        void Box(Vector3 pos,Vector3 size,int area){
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.Translate(pos),size=size,area=area});
            if(area==1)walls.Add((pos,size));
        }
        Vector3 floor=P(12)-Vector3.up*.2f,scale=new Vector3(31,.4f,31);
        Box(floor,scale,0);
        for(int i=0;i<25;i++){
            Vector3 p=P(i)+Vector3.up*1.7f;
            Vector3 v=new Vector3(.5f,3.4f,6.5f),h=new Vector3(6.5f,3.4f,.5f);
            if(i%5==0)Box(p-Vector3.right*3,v,1);
            if(i<5)Box(p-Vector3.forward*3,h,1);
            if(!links.Contains(i*100+i+1))Box(p+Vector3.right*3,v,1);
            if(!links.Contains(i*100+i+5))Box(p+Vector3.forward*3,h,1);
        }
        nav.enabled=false;
        var data=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),sources,new Bounds(P(12),new Vector3(36,12,36)),Vector3.zero,Quaternion.identity);
        var temp=NavMesh.AddNavMeshData(data);
        try{
            for(int i=0;i<25;i++){
                var path=new NavMeshPath();
                if(!NavMesh.CalculatePath(P(13),P(i),NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new System.Exception("Blocked cell "+i);
            }
            Debug.Log("Maze verified all 25 cells");
        }finally{temp.Remove();nav.enabled=true;}
        AssetDatabase.CreateAsset(data,"Assets/MazeNav.asset");
        nav.enabled=false;nav.baked=data;nav.enabled=true;
        var ground=GameObject.Find("Ground").transform;
        ground.position=floor;ground.localScale=scale;
        GameObject.Find("Obstacle").SetActive(false);
        var maze=new GameObject("Maze").transform;maze.SetParent(env.transform);
        Material Paint(string name,Color color,bool glow=false){
            var m=new Material(Shader.Find("Universal Render Pipeline/"+(glow?"Unlit":"Lit")));
            m.color=color;AssetDatabase.CreateAsset(m,"Assets/"+name+".mat");return m;
        }
        var wall=Paint("Slate",new Color(.31f,.43f,.55f));
        var trim=Paint("Sand",new Color(.94f,.78f,.52f));
        var green=Paint("Goal",new Color(.16f,1,.46f),true);
        var amber=Paint("Locked",new Color(1,.32f,.04f),true);
        GameObject Cube(string name,Vector3 p,Vector3 size,Material mat,bool solid=true){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;
            g.transform.SetParent(maze);g.transform.position=p;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=mat;
            if(solid)g.layer=6;else Object.DestroyImmediate(g.GetComponent<BoxCollider>());
            return g;
        }
        foreach(var b in walls){
            Cube("Wall",b.pos,b.size,wall);
            Cube("Coping",b.pos+Vector3.up*1.64f,new Vector3(b.size.x+.04f,.14f,b.size.z+.04f),trim,false);
        }
        var gate=Cube("Locked exit",P(23)+new Vector3(3,1.7f,0),new Vector3(.4f,3.4f,5.6f),amber);
        Object.DestroyImmediate(finish.GetComponent<TimeZoneCycle>());
        finish.name="Finish";finish.transform.position=P(24)+Vector3.up*.015f;
        finish.transform.localScale=new Vector3(3,.03f,5.5f);
        finish.GetComponent<Renderer>().sharedMaterial=green;
        for(int j=-1;j<=1;j+=2)Cube("Finish post",P(24)+new Vector3(0,1.5f,j*2.55f),new Vector3(.2f,3,.2f),green,false);
        Cube("Finish arch",P(24)+Vector3.up*3,new Vector3(.2f,.25f,5.3f),green,false);
        var goal=finish.AddComponent<MazeFinish>();goal.gate=gate;goal.npc=npc;goal.player=player;
        npc.transform.position=P(13);npc.transform.rotation=Quaternion.Euler(0,90,0);
        player.transform.Find("Mannequin").localRotation=Quaternion.identity;
        var cam=Camera.main;cam.nearClipPlane=.05f;cam.fieldOfView=66;
        cam.gameObject.AddComponent<OrbitView>().player=player.transform;
        cam.transform.SetPositionAndRotation(P(0)+new Vector3(0,3,-2.35f),Quaternion.Euler(18,0,0));
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(s);
        if(EditorSceneManager.SaveScene(s))Debug.Log("Maze scene saved");
    }
}
