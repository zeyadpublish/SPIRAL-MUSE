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
      var comps=t.GetComponents<Component>(); for(int ci=0;ci<comps.Length;ci++) if(comps[ci]==null){missing++; var so=new SerializedObject(t.gameObject); var arr=so.FindProperty("m_Component"); var el=arr.GetArrayElementAtIndex(ci).FindPropertyRelative("component"); Debug.Log($"MISSING_IN {path} obj={t.name} idx={ci}/{comps.Length} ref={el.objectReferenceValue} instID={el.objectReferenceEntityIdValue}");}
     }
    }
    Debug.Log($"SCENE_VALIDATE {path} roots={scene.rootCount} objects={objs} missingScripts={missing}");
    totalMissing+=missing;
    int removed=0; foreach(var go in scene.GetRootGameObjects()) foreach(var t in go.GetComponentsInChildren<Transform>(true)){ removed+=GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
      var so=new SerializedObject(t.gameObject); var arr=so.FindProperty("m_Component");
      for(int i=arr.arraySize-1;i>=0;i--){ var el=arr.GetArrayElementAtIndex(i).FindPropertyRelative("component"); if(el.objectReferenceValue==null){ arr.DeleteArrayElementAtIndex(i); removed++; } }
      so.ApplyModifiedPropertiesWithoutUndo(); }
    if(removed>0||path.EndsWith("MainMenu.unity")){ EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
    Debug.Log($"SCENE_VALIDATE {path} removedMissing={removed} saved");
   }
   Debug.Log($"SCENE_VALIDATE DONE scenes={scenes.Length} totalMissing={totalMissing}");
   EditorApplication.Exit(totalMissing==0?0:2);
  }
 }
}
