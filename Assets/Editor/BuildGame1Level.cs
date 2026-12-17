using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class BuildGame1Level {
 [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall += Build;}
 static void Build(){
 var s=SceneManager.GetActiveScene();
 if(s.path!="Assets/game.unity" || s.isDirty || GameObject.Find("Level") || AssetDatabase.LoadAssetAtPath<Material>("Assets/Game1Ground.mat")) return;
 var root=new GameObject("Level");
 var env=new GameObject("Environment");
 env.transform.SetParent(root.transform);
 void Add(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 size,Color color){
 var go=GameObject.CreatePrimitive(type);
 go.name=name;
 go.transform.SetParent(parent);
 go.transform.position=pos;
 go.transform.localScale=size;
 var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
 mat.color=color;
 AssetDatabase.CreateAsset(mat,"Assets/Game1"+name+".mat");
 go.GetComponent<Renderer>().sharedMaterial=mat;
 }
 Add("Ground",PrimitiveType.Cube,env.transform,new Vector3(0,-.2f,0),new Vector3(12,.4f,9),new Color(.25f,.53f,.43f));
 Add("Obstacle",PrimitiveType.Cube,env.transform,new Vector3(2,.8f,1),new Vector3(2,1.6f,2),new Color(1,.38f,.08f));
 Add("Player",PrimitiveType.Capsule,root.transform,new Vector3(-2,1,-1),Vector3.one,new Color(.06f,.45f,1));
 Camera.main.transform.position=new Vector3(4,8,-12);
 Camera.main.transform.LookAt(Vector3.zero);
 EditorSceneManager.MarkSceneDirty(s);
 EditorSceneManager.SaveScene(s);
 Selection.activeGameObject=root;
 if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(Vector3.zero,Quaternion.Euler(32,-18,0),8);
 Debug.Log("Game1 level saved");
 }
}
