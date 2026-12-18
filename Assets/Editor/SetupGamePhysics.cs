using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class SetupGamePhysics
{
    [InitializeOnLoadMethod] static void Load() => EditorApplication.delayCall += Setup;
    static void Setup()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/game.unity" || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode || GameObject.Find("Finish") || GameObject.Find("TimeZone")) return;
        var p = GameObject.Find("Player");
        var rb = p.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        p.transform.position = new Vector3(-2,3,-1);
        p.AddComponent<PlayerWalk>();
        var zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        zone.name = "TimeZone";
        zone.transform.SetParent(GameObject.Find("Environment").transform);
        zone.transform.position = new Vector3(2,.015f,-1);
        zone.transform.localScale = new Vector3(2,.03f,2);
        var box = zone.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0,49.5f,0);
        box.size = new Vector3(1,100,1);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.color = new Color(.95f,.25f,.85f);
        AssetDatabase.CreateAsset(mat,"Assets/TimeZone.mat");
        zone.GetComponent<Renderer>().sharedMaterial = mat;
        var cycle = zone.AddComponent<TimeZoneCycle>();
        cycle.player = rb;
        cycle.sun = GameObject.Find("Directional Light").GetComponent<Light>();
        cycle.view = Camera.main;
        EditorSceneManager.MarkSceneDirty(scene);
        if(EditorSceneManager.SaveScene(scene)) Debug.Log("Game1 physics saved");
    }
}

