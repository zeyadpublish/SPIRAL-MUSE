using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;
namespace Spiral.Editor {
 public static class SceneValidator {
  public static void ValidateAll(){
   var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
   int totalMissing=0;
   foreach(var path in scenes){
    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
    int missing=0, objs=0;
    foreach(var go in scene.GetRootGameObjects()){
     foreach(var t in go.GetComponentsInChildren<Transform>(true)){
      objs++;
      foreach(var c in t.GetComponents<Component>()) if(c==null) missing++;
     }
    }
    Debug.Log($"SCENE_VALIDATE {path} roots={scene.rootCount} objects={objs} missingScripts={missing}");
    totalMissing+=missing;
    if(path.EndsWith("MainMenu.unity")){ EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); Debug.Log("SCENE_VALIDATE MainMenu reserialized"); }
   }
   Debug.Log($"SCENE_VALIDATE DONE scenes={scenes.Length} totalMissing={totalMissing}");
   EditorApplication.Exit(totalMissing==0?0:2);
  }
 }
}
