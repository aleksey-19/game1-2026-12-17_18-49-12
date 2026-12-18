using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class RedFollower : MonoBehaviour
{
    public Transform player;
    public float activationDistance=3f;
    public bool Following {get; private set;}
    NavMeshAgent agent;
    Animator anim;
    float nextUpdate;
    void Awake(){
        agent=GetComponent<NavMeshAgent>();
        anim=GetComponentInChildren<Animator>();
    }
    void Start(){
        if(!agent.isOnNavMesh){agent.enabled=false;agent.enabled=true;}
    }
    void Update(){
        if(!player || !agent.isOnNavMesh) return;
        Vector3 target=player.position-Vector3.up;
        Vector3 delta=target-transform.position;
        if(!Following && delta.sqrMagnitude<=activationDistance*activationDistance && !Physics.Linecast(transform.position+Vector3.up,player.position,1<<6,QueryTriggerInteraction.Ignore))
            Following=true;
        if(Following && Time.time>=nextUpdate){
            nextUpdate=Time.time+.1f;
            if(NavMesh.SamplePosition(target,out var hit,1.4f,agent.areaMask))
                agent.SetDestination(hit.position);
            else agent.ResetPath();
        }
        float speed=agent.velocity.magnitude;
        anim.SetFloat("Speed",speed);
        anim.SetFloat("Rate",Mathf.Clamp(speed/2.6f,.45f,1.55f));
        delta.y=0;
        if(Following && speed<.1f && delta.sqrMagnitude>.01f)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),360*Time.deltaTime);
    }
}
