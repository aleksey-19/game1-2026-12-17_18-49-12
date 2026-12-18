using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerWalk : MonoBehaviour
{
    Rigidbody body;
    void Awake() => body = GetComponent<Rigidbody>();
    void FixedUpdate()
    {
        var k = Keyboard.current;
        if (k == null) return;
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0)
                - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        float z = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0)
                - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
        var velocity = Vector3.ClampMagnitude(new Vector3(x,0,z),1) * 4;
        velocity = Quaternion.Euler(0,Camera.main.transform.eulerAngles.y,0) * velocity;
        velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;
        if (body.position.y < -6) {
            body.position = new Vector3(-2,3,-1);
            body.linearVelocity = Vector3.zero;
        }
    }
}

