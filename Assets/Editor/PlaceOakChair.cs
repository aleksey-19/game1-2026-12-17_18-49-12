using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class PlaceOakChair {
 const string Dir="Assets/OakChair/";
 [InitializeOnLoadMethod] static void Load()=>EditorApplication.delayCall+=Place;
 [MenuItem("Tools/Place Oak Chair")]
 static void Place(){
  var scene=SceneManager.GetActiveScene();
  if(scene.path!="Assets/game.unity" || EditorApplication.isPlayingOrWillChangePlaymode || GameObject.Find("Oak Chair"))return;
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"OakChair.fbx");
  var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Oak.png");
  if(!model || !tex){ Debug.LogError("OakChair missing assets");return; }
  var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Oak.mat");
  if(!mat){
   mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
   mat.SetTexture("_BaseMap",tex);mat.SetColor("_BaseColor",Color.white);
   mat.SetFloat("_Smoothness",.27f);
   AssetDatabase.CreateAsset(mat,Dir+"Oak.mat");
  }
  var root=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);
  Undo.RegisterCreatedObjectUndo(root,"Place Oak Chair");
  root.name="Oak Chair";
  root.transform.SetParent(GameObject.Find("Environment").transform,false);
  var renderers=root.GetComponentsInChildren<MeshRenderer>();
  var bounds=renderers[0].bounds;
  foreach(var r in renderers){
   bounds.Encapsulate(r.bounds);
   var materials=r.sharedMaterials;
   for(int i=0;i<materials.Length;i++)materials[i]=mat;
   r.sharedMaterials=materials;
   PrefabUtility.RecordPrefabInstancePropertyModifications(r);
  }
  Debug.Log("OakChair size "+bounds.size.ToString("F4")+" texture "+tex.width+" renderers "+renderers.Length);
  if(Mathf.Abs(bounds.size.y-.9206f)>.005f){Object.DestroyImmediate(root);return;}
  root.transform.rotation=Quaternion.Euler(0,-38,0)*root.transform.rotation;
  root.transform.position=new Vector3(-4.23f,-bounds.min.y,1.35f);
  var box=root.AddComponent<BoxCollider>();box.center=root.transform.InverseTransformPoint(renderers[0].bounds.center);
  box.size=new Vector3(.46f,.92f,.5f);
  PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
  PrefabUtility.RecordPrefabInstancePropertyModifications(root);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
  if(EditorSceneManager.SaveScene(scene)) Debug.Log("OakChair saved "+renderers[0].bounds+" "+renderers[0].sharedMaterial.GetTexture("_BaseMap").name);
  Selection.activeGameObject=root;
  if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
 }
}

