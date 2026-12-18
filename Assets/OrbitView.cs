using UnityEngine;
using UnityEngine.InputSystem;
public class OrbitView : MonoBehaviour {
    public Transform player;
    float yaw, pitch=18, distance=2;
    void Start() { Cursor.lockState=CursorLockMode.Locked; }
    void OnDisable(){ Cursor.lockState=CursorLockMode.None; }
    void LateUpdate(){
        var m=Mouse.current;
        if(m!=null && m.leftButton.wasPressedThisFrame) Cursor.lockState=CursorLockMode.Locked;
        if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) Cursor.lockState=CursorLockMode.None;
        if(m!=null && Cursor.lockState==CursorLockMode.Locked){
            var d=m.delta.ReadValue();
            yaw+=d.x*.13f;
            pitch=Mathf.Clamp(pitch-d.y*.11f,-10,52);
        }
        var rot=Quaternion.Euler(pitch,yaw,0);
        Vector3 pivot=player.position+Vector3.up*.58f;
        Vector3 back=rot*Vector3.back;
        float limit=4.4f;
        if(Physics.SphereCast(pivot,.22f,back,out var hit,limit,1<<6,QueryTriggerInteraction.Ignore))
            limit=Mathf.Max(.08f,hit.distance-.06f);
        distance=Mathf.Min(limit,Mathf.MoveTowards(distance,limit,8*Time.deltaTime));
        transform.SetPositionAndRotation(pivot+back*distance,rot);
    }
}
