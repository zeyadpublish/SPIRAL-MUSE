using System.Collections.Generic;using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
namespace Spiral.Editor{public static class HQSwap{
 static GameObject Place(string model,string name,Vector3 pos,float rotY,float scale=1f){
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/HQ/{model}.fbx");
  if(prefab==null){Debug.LogError("[HQ] missing "+model);return null;}
  var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
  go.name=name;go.transform.position=pos;go.transform.rotation=Quaternion.Euler(0,rotY,0);go.transform.localScale=Vector3.one*scale;
  // ground: shift so bounds min.y = pos.y, center xz = pos
  var rends=go.GetComponentsInChildren<Renderer>(true);
  if(rends.Length>0){var b=rends[0].bounds;foreach(var r in rends)b.Encapsulate(r.bounds);
   go.transform.position+=new Vector3(pos.x-b.center.x,pos.y-b.min.y,pos.z-b.center.z);}
  int coll=0;
  foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true)){
   if(mf.sharedMesh==null)continue;
   var mc=mf.gameObject.GetComponent<MeshCollider>();if(mc==null)mc=mf.gameObject.AddComponent<MeshCollider>();
   mc.sharedMesh=mf.sharedMesh;mc.convex=false;coll++;}
  foreach(var r in rends){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;r.receiveShadows=true;}
  var lgo=new GameObject("HQLight");lgo.transform.SetParent(go.transform);
  lgo.transform.position=pos+new Vector3(0,2.2f,-1.2f);
  var li=lgo.AddComponent<Light>();li.type=LightType.Point;li.color=new Color(1f,0.72f,0.42f);
  li.intensity=14f;li.range=7f;li.shadows=LightShadows.None;
  Debug.Log($"[HQ] {name} colliders={coll} renderers={rends.Length}");
  return go;}
 static void ClearOld(){foreach(var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
  if(go!=null&&go.transform.parent==null&&go.name.StartsWith("HQSwap_"))Object.DestroyImmediate(go);}
 static void Scene(string sc,System.Action body){
  var scene=EditorSceneManager.OpenScene($"Assets/Scenes/{sc}.unity",OpenSceneMode.Single);
  ClearOld();body();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  Debug.Log("[HQ] saved "+sc);}
 public static void Run(){
  // extract embedded textures so materials show
  foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{"Assets/Models/HQ"})){
   string p=AssetDatabase.GUIDToAssetPath(guid);var imp=AssetImporter.GetAtPath(p) as ModelImporter;
   if(imp==null)continue;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
   string dir="Assets/Textures/HQ/"+Path.GetFileNameWithoutExtension(p);
   Directory.CreateDirectory(dir);
   try{imp.ExtractTextures(dir);}catch(System.Exception e){Debug.LogWarning("[HQ] extract "+p+" "+e.Message);}
   imp.SaveAndReimport();}
  AssetDatabase.Refresh();
  Scene("Ch1_Act1",()=>{
   Place("HQ_Angel","HQSwap_Angel_R1",new Vector3(-6,0,3.0f),180);
   Place("HQ_Lantern","HQSwap_Lantern_R1",new Vector3(-3.5f,0,2.6f),0,1.6f);
   Place("HQ_CratesBarrels","HQSwap_Crates_R1",new Vector3(6,0,2.9f),20,1.4f);
   Place("HQ_Coffin","HQSwap_Coffin_R2",new Vector3(28-6,0,3.0f),180);
   Place("HQ_Coffin","HQSwap_Coffin_R2b",new Vector3(28+6,0,3.0f),195);
   Place("HQ_SkullCabinet","HQSwap_Cabinet_R3",new Vector3(56,0,3.3f),180);
   Place("HQ_Doll","HQSwap_Doll_R6",new Vector3(140+5,0,2.7f),180,0.9f);
   Place("HQ_Beetle","HQSwap_Beetle_R6a",new Vector3(140-4,0,1.6f),90,1.4f);
   Place("HQ_Beetle","HQSwap_Beetle_R6b",new Vector3(140+1,0,-1.8f),-90,1.2f);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);
   Place("HQ_Lantern","HQSwap_Lantern_R8",new Vector3(196+5.5f,0,2.8f),0,1.6f);});
  Scene("Ch1_Act2",()=>{
   Place("HQ_Cloister","HQSwap_Cloister_R1",new Vector3(0,0,3.4f),180,0.8f);
   Place("HQ_VampireCorridor","HQSwap_VampCorridor_R2",new Vector3(28,0,3.6f),180,0.55f);
   Place("HQ_Angel","HQSwap_Angel_R5",new Vector3(112-6,0,3.0f),180);
   Place("HQ_Beetle","HQSwap_Beetle_R4a",new Vector3(84-3,0,1.5f),90,1.5f);
   Place("HQ_Beetle","HQSwap_Beetle_R4b",new Vector3(84+3,0,-1.6f),-60,1.3f);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);});
  Scene("Ch1_Act4",()=>{
   Place("HQ_SkullCabinet","HQSwap_Cabinet_R2",new Vector3(28,0,3.3f),180);
   Place("HQ_Doll","HQSwap_DollBoss_R7",new Vector3(168+6,0,2.6f),180,1.15f);
   Place("HQ_Angel","HQSwap_Angel_R7",new Vector3(168-8,0,3.0f),180);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);});
  Scene("Ch2_Act1",()=>{
   Place("HQ_Conveyor","HQSwap_Conveyor_R2",new Vector3(28,0,3.0f),0,0.8f);
   Place("HQ_CratesBarrels","HQSwap_Crates_R1",new Vector3(6,0,2.9f),-15,1.5f);
   Place("HQ_Lantern","HQSwap_Lantern_R4",new Vector3(84-5,0,2.7f),0,1.6f);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);});
  Scene("Ch2_Act2",()=>{
   Place("HQ_Conveyor","HQSwap_Conveyor_R1",new Vector3(0,0,3.0f),0,0.8f);
   Place("HQ_CratesBarrels","HQSwap_Crates_R4",new Vector3(84+6,0,2.9f),30,1.5f);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);});
  Scene("Ch3_Act1",()=>{
   Place("HQ_Ferris","HQSwap_Ferris_R1",new Vector3(0,0,10f),0,0.85f);
   Place("HQ_Doll","HQSwap_Doll_R1",new Vector3(7,0,2.7f),180,0.8f);
   Place("HQ_Lantern","HQSwap_Lantern_R3",new Vector3(56-6,0,2.7f),0,1.6f);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);});
  Scene("Ch3_Act2",()=>{
   Place("HQ_Ferris","HQSwap_Ferris_R5",new Vector3(112,0,10f),0,0.85f);
   Place("HQ_Doll","HQSwap_Doll_R7",new Vector3(168+6,0,2.7f),180,0.85f);
   Place("HQ_CratesBarrels","HQSwap_Crates_R2",new Vector3(28+6,0,2.9f),10,1.4f);
   Place("HQ_Mirror","HQSwap_Mirror_R8",new Vector3(196+8,0,3.2f),180);});
  // showcase remaining HQ in Testbed (hospital bed/wheelchair/lighthouse for Ch4/Ch6)
  Scene("Testbed",()=>{
   Place("HQ_HospitalBed","HQSwap_Bed",new Vector3(-6,0,2.6f),90);
   Place("HQ_Wheelchair","HQSwap_Wheelchair",new Vector3(-3,0,2.7f),180);
   Place("HQ_Lighthouse","HQSwap_Lighthouse",new Vector3(10,0,9f),0,0.7f);});
  AssetDatabase.SaveAssets();
  File.WriteAllText("Assets_Raw/Core/_previews/hq_swap_log.txt","HQ swap done "+System.DateTime.Now);
  Debug.Log("[HQ] ALL DONE");EditorApplication.Exit(0);}
}}
