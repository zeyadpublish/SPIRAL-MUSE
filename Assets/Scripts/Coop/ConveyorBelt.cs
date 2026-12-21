using UnityEngine;
namespace Spiral.Coop {
/// <summary>Candy-factory conveyor: carries rigidbodies + children standing in zone along +X local.</summary>
public class ConveyorBelt : MonoBehaviour {
    public Vector3 direction = Vector3.right; public float speed = 0.9f; public bool powered = true;
    public float carriedDistance;
    void FixedUpdate(){
        if(!powered) return;
        var col=GetComponent<BoxCollider>(); if(col==null) return;
        foreach(var other in Physics.OverlapBox(transform.position,col.size*0.5f,transform.rotation,Physics.AllLayers,QueryTriggerInteraction.Collide))
            Carry(other);
    }
    void OnTriggerStay(Collider other){ Carry(other); }
    void Carry(Collider other){
        if(!powered) return;
        var rb=other.attachedRigidbody;
        if(rb!=null && !rb.isKinematic){ rb.WakeUp(); var v=rb.linearVelocity; v.x=direction.normalized.x*speed; v.z=direction.normalized.z*speed; rb.linearVelocity=v; carriedDistance+=speed*Time.fixedDeltaTime; return; }
        var cc=other.GetComponent<CharacterController>();
        if(cc!=null){ cc.Move(direction.normalized*speed*Time.deltaTime); carriedDistance+=speed*Time.deltaTime; }
    }
}}
