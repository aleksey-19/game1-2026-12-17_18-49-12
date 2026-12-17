using UnityEngine;
public class MannequinMotion : MonoBehaviour
{
    Animator anim;
    Rigidbody body;
    void Awake(){
        anim=GetComponent<Animator>();
        body=GetComponentInParent<Rigidbody>();
    }
    void Update(){
        Vector3 v=body.linearVelocity;
        v.y=0;
        float speed=v.magnitude;
        anim.SetFloat("Speed",speed);
        anim.SetFloat("Rate",Mathf.Clamp(speed/2.6f,.45f,1.55f));
        if(speed>.12f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(v),720*Time.deltaTime);
    }
}
