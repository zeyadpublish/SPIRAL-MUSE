using UnityEngine;
using Spiral.Player;
namespace Spiral.Enemies {
/// <summary>Weevil swarm: creeps toward nearest child in darkness, recoils from flashlight beam.</summary>
public class WeevilSwarm : MonoBehaviour {
    public float creepSpeed=0.55f, fleeSpeed=1.6f, senseRadius=13f;
    public bool repelled; public float nearestDist=99f;
    Transform[] _kids; FlashlightTool[] _lights;
    void Start(){ var a=GameObject.Find("Archer"); var t=GameObject.Find("Tinkerer");
        _kids=new[]{a?a.transform:null,t?t.transform:null};
        _lights=FindObjectsByType<FlashlightTool>(FindObjectsSortMode.None); }
    void Update(){
        Transform best=null; nearestDist=99f;
        foreach(var k in _kids){ if(k==null)continue; float d=Vector3.Distance(transform.position,k.position);
            if(d<nearestDist){nearestDist=d;best=k;} }
        if(best==null||nearestDist>senseRadius){repelled=false;return;}
        bool lit=false;
        foreach(var l in _lights){ if(l!=null&&l.IsOn&&l.beam!=null){
            Vector3 to=(transform.position-l.beam.transform.position).normalized;
            if(Vector3.Distance(l.beam.transform.position,transform.position)<9f) lit=true; } }
        repelled=lit;
        Vector3 dir=(best.position-transform.position); dir.y=0; dir.Normalize();
        transform.position += (lit?-dir*fleeSpeed:dir*creepSpeed)*Time.deltaTime;
        transform.rotation=Quaternion.LookRotation(lit?-dir:dir);
    }
}}
