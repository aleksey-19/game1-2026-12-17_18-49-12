using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
public static class SetupRedFollower
{
    [InitializeOnLoadMethod] static void Init()=>EditorApplication.delayCall+=Build;
    static void Build(){
        var s=SceneManager.GetActiveScene();
        if(s.path!="Assets/game.unity" || s.isDirty || EditorApplication.isPlayingOrWillChangePlaymode || GameObject.Find("RedNPC") || AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/LevelNavMesh.asset")) return;
        var player=GameObject.Find("Player").transform;
        var sources=new List<NavMeshBuildSource>();
        foreach(string name in new[]{"Ground","Obstacle"}){
            var box=GameObject.Find(name).GetComponent<BoxCollider>();
            sources.Add(new NavMeshBuildSource{
                shape=NavMeshBuildSourceShape.Box,
                transform=box.transform.localToWorldMatrix*Matrix4x4.Translate(box.center),
                size=box.size, area=name=="Ground"?0:1
            });
        }
        var data=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),sources,new Bounds(Vector3.zero,new Vector3(16,10,14)),Vector3.zero,Quaternion.identity);
        if(!data)throw new System.Exception("No navigation mesh");
        var preview=NavMesh.AddNavMeshData(data);
        Vector3 spawn=new Vector3(4,0,2.7f);
        try{
            var path=new NavMeshPath();
            if(!NavMesh.SamplePosition(spawn,out var hit,.6f,NavMesh.AllAreas) ||
               !NavMesh.CalculatePath(hit.position,new Vector3(-2,0,-1),NavMesh.AllAreas,path) ||
               path.status!=NavMeshPathStatus.PathComplete ||
               NavMesh.SamplePosition(new Vector3(2,0,1),out _, .4f,NavMesh.AllAreas))
                throw new System.Exception("Invalid NPC route");
            spawn=hit.position;
            Debug.Log("NPC route verified: "+path.corners.Length+" corners");
        }finally{preview.Remove();}
        AssetDatabase.CreateAsset(data,"Assets/LevelNavMesh.asset");
        var env=GameObject.Find("Environment");
        var nav=env.AddComponent<LevelNavigation>();
        nav.enabled=false;nav.baked=data;nav.enabled=true;
        var red=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game1Player.mat"));
        red.color=new Color(.94f,.065f,.045f);
        AssetDatabase.CreateAsset(red,"Assets/NPC_Red.mat");
        var root=new GameObject("RedNPC");
        root.transform.SetParent(player.parent);
        root.transform.position=spawn;
        root.transform.rotation=Quaternion.LookRotation(new Vector3(-6,0,-3.7f));
        var model=Object.Instantiate(player.Find("Mannequin").gameObject,root.transform);
        model.name="Mannequin";
        model.transform.localPosition=Vector3.up;
        model.transform.localRotation=Quaternion.identity;
        Object.DestroyImmediate(model.GetComponent<MannequinMotion>());
        var blue=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game1Player.mat");
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
            if(r.sharedMaterial==blue)r.sharedMaterial=red;
        var col=root.AddComponent<CapsuleCollider>();
        col.center=Vector3.up;col.height=2;col.radius=.36f;
        var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
        var a=root.AddComponent<NavMeshAgent>();
        a.radius=.45f;a.height=2;a.speed=3.4f;a.acceleration=15;a.angularSpeed=480;a.stoppingDistance=1.25f;
        root.AddComponent<RedFollower>().player=player;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(s);
        if(EditorSceneManager.SaveScene(s))Debug.Log("RedNPC saved");
    }
}
