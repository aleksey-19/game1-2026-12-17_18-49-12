using UnityEngine;
using UnityEngine.AI;

[ExecuteAlways, DefaultExecutionOrder(-500)]
public class LevelNavigation : MonoBehaviour
{
    public NavMeshData baked;
    NavMeshDataInstance instance;
    void OnEnable(){
        if(baked && !instance.valid) instance=NavMesh.AddNavMeshData(baked);
    }
    void OnDisable(){
        if(instance.valid) instance.Remove();
    }
}
