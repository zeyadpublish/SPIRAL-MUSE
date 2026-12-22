using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Spiral.Editor {
 public static class SliceIter14Diag {
  public static void Run(){
   foreach(var act in new[]{"Ch3_Act1","Ch3_Act3"}){
    EditorSceneManager.OpenScene($"Assets/Scenes/{act}.unity",OpenSceneMode.Single);
    Debug.Log($"[Diag] {act} lights near R6:");
    foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
      if(l.transform.position.x>240&&l.transform.position.x<330)
        Debug.Log($"[Diag] light {l.name} pos={l.transform.position} int={l.intensity} range={l.range}");
    int en=0,dis=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
      var b=r.bounds;
      if(b.center.x>252&&b.center.x<308){ if(r.enabled)en++; else dis++;
        if(b.size.x>10||b.size.y>4) Debug.Log($"[Diag] big {r.name} enabled={r.enabled} center={b.center} size={b.size} parent={r.transform.parent?.name}");}
    }
    Debug.Log($"[Diag] {act} R6 renderers enabled={en} disabled={dis} ambient={RenderSettings.ambientLight} fog={RenderSettings.fogDensity}");
   }
   EditorApplication.Exit(0);
  }
 }
}
