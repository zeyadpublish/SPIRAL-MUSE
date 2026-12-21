using System.Collections.Generic;using System.IO;
using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;
using Spiral.Player;using Spiral.AI;
namespace Spiral.Editor{
public static class CharLightFix{
 static Texture2D Tex(string n,bool normal=false){var p=$"Assets/Textures/Characters/{n}.png";
  var imp=AssetImporter.GetAtPath(p) as TextureImporter;
  if(imp!=null){imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
   imp.sRGBTexture=!normal;imp.mipmapEnabled=true;imp.SaveAndReimport();}
  return AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
 static void ApplyMat(string path,string kind,Vector2 tiling,float smooth){
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){Debug.LogWarning("[CharFix] missing "+path);return;}
  var alb=Tex(kind+"_detail_albedo");var nor=Tex(kind+"_detail_normal",true);var rgh=Tex(kind+"_detail_rough");
  m.SetTexture("_BaseMap",alb);m.SetTextureScale("_BaseMap",tiling);
  m.SetTexture("_BumpMap",nor);m.SetTextureScale("_BumpMap",tiling);m.SetFloat("_BumpScale",1.4f);
  m.EnableKeyword("_NORMALMAP");
  m.SetTexture("_MetallicGlossMap",rgh);m.SetTextureScale("_MetallicGlossMap",tiling);
  m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0f);
  EditorUtility.SetDirty(m);Debug.Log("[CharFix] textured "+path+" "+kind);}
 static void ApplyRen(string path,string albName){
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null)return;
  m.SetTexture("_BaseMap",Tex(albName));m.SetTextureScale("_BaseMap",Vector2.one);
  m.SetTexture("_BumpMap",Tex("fabric_detail_normal",true));
  m.SetTextureScale("_BumpMap",new Vector2(6,6));m.SetFloat("_BumpScale",1.2f);
  m.EnableKeyword("_NORMALMAP");
  m.SetTexture("_MetallicGlossMap",Tex("fabric_detail_rough"));
  m.SetFloat("_Smoothness",0.22f);EditorUtility.SetDirty(m);
  Debug.Log("[CharFix] Ren textured "+path);}
 public static void Run(){
  AssetDatabase.Refresh();
  string A="Assets/Materials/CORE_Char_Archer/";
  ApplyMat(A+"skin.mat","skin",new Vector2(3,3),0.38f);
  ApplyMat(A+"red.mat","fabric",new Vector2(8,8),0.18f);
  ApplyMat(A+"red glow.mat","fabric",new Vector2(8,8),0.25f);
  ApplyMat(A+"white.mat","fabric",new Vector2(8,8),0.2f);
  ApplyMat(A+"grey.mat","fabric",new Vector2(8,8),0.18f);
  ApplyMat(A+"dark grey.mat","fabric",new Vector2(8,8),0.18f);
  ApplyMat(A+"brown.mat","leather",new Vector2(5,5),0.42f);
  ApplyMat(A+"black.mat","hair",new Vector2(4,4),0.5f);
  ApplyRen("Assets/Materials/CORE_Char_KidAlt/mini_material.mat","ren_main_albedo");
  ApplyRen("Assets/Materials/CORE_Char_KidAlt/mini_material_secondary.mat","ren_secondary_albedo");
  // Mood profile: deep teal, contrast, exposure back down
  var prof=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SpiralMoodProfile.asset");
  if(prof!=null){
   if(prof.TryGet<ColorAdjustments>(out var ca)){
    ca.postExposure.overrideState=true;ca.postExposure.value=0.1f;
    ca.contrast.overrideState=true;ca.contrast.value=24f;
    ca.saturation.overrideState=true;ca.saturation.value=-22f;
    ca.colorFilter.overrideState=true;ca.colorFilter.value=new Color(0.82f,0.98f,1.05f);}
   if(prof.TryGet<Vignette>(out var vg)){vg.intensity.overrideState=true;vg.intensity.value=0.42f;
    vg.smoothness.overrideState=true;vg.smoothness.value=0.55f;}
   if(prof.TryGet<WhiteBalance>(out var wb)){wb.temperature.overrideState=true;wb.temperature.value=-18f;}
   EditorUtility.SetDirty(prof);}
  string[] scenes={"Testbed","Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4","Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4","Ch3_Act1","Ch3_Act2","MainMenu"};
  foreach(var sc in scenes){
   var scene=EditorSceneManager.OpenScene($"Assets/Scenes/{sc}.unity",OpenSceneMode.Single);
   RenderSettings.ambientMode=AmbientMode.Flat;
   RenderSettings.ambientLight=new Color(0.10f,0.17f,0.20f); // deep teal
   RenderSettings.ambientIntensity=0.6f;
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
   RenderSettings.fogColor=new Color(0.03f,0.09f,0.11f);
   RenderSettings.fogDensity=0.02f;
   int n=0;
   foreach(var li in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){
    if(li.type==LightType.Point||li.type==LightType.Spot){
     bool rim=li.color.b>li.color.r;
     li.intensity=Mathf.Clamp(li.intensity*0.42f,1.2f,rim?7f:15f);
     li.range=Mathf.Clamp(li.range*0.8f,3f,10f);
     li.color=rim?new Color(0.45f,0.72f,0.95f):new Color(1f,0.66f,0.36f);
     if(!rim)li.shadows=LightShadows.Soft;
    }else if(li.type==LightType.Directional){
     li.intensity=0.32f;li.color=new Color(0.55f,0.75f,0.95f);
     li.shadows=LightShadows.Soft;}
    EditorUtility.SetDirty(li);n++;}
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   Debug.Log($"[CharFix] {sc} lights={n} teal mood");}
  AssetDatabase.SaveAssets();
  File.WriteAllText("Assets_Raw/Core/_previews/char_light_fix_log.txt","done "+System.DateTime.Now);
  Debug.Log("[CharFix] ALL DONE");EditorApplication.Exit(0);}}
 [InitializeOnLoad] public static class CharLightRecorder{
  const string Key="Spiral.CharLightRecorder";const int W=960,H=540,Fps=12;const float Dur=24f;
  static bool started;static float t0;static int last=-1,next;static string dir;
  static RenderTexture rt;static Texture2D tex;static Camera cam;
  static GameObject archer,tink;static WeightedChildController aC,tC;
  static readonly List<string> log=new List<string>();
  static CharLightRecorder()=>EditorApplication.update+=Tick;
  public static void Start(){EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity",OpenSceneMode.Single);
   dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Assets_Raw/Core/_previews/char_light_frames"));
   if(Directory.Exists(dir))Directory.Delete(dir,true);Directory.CreateDirectory(dir);
   SessionState.SetBool(Key,true);SessionState.SetBool(Key+".done",false);
   EditorApplication.isPlaying=true;}
  static void Tele(GameObject g,Vector3 p,float ry){var cc=g.GetComponent<CharacterController>();
   if(cc)cc.enabled=false;g.transform.position=p;g.transform.rotation=Quaternion.Euler(0,ry,0);
   if(cc)cc.enabled=true;Physics.SyncTransforms();}
  static void Tick(){if(!SessionState.GetBool(Key,false))return;
   if(!EditorApplication.isPlaying){if(SessionState.GetBool(Key+".done",false))SessionState.SetBool(Key,false);return;}
   if(Time.frameCount==last)return;last=Time.frameCount;
   if(!started){started=true;t0=Time.time;next=0;Time.captureFramerate=Fps;
    archer=GameObject.Find("Archer");tink=GameObject.Find("Tinkerer");cam=Camera.main;
    if(!archer||!tink||!cam){Finish("FAIL missing");return;}
    aC=archer.GetComponent<WeightedChildController>();tC=tink.GetComponent<WeightedChildController>();
    var ai=tink.GetComponent<CompanionAI>();if(ai)ai.enabled=false;
    var dio=cam.GetComponent<CameraRig.SplineDioramaCamera>();if(dio)dio.enabled=false;
    rt=new RenderTexture(W,H,24);tex=new Texture2D(W,H,TextureFormat.RGB24,false);
    Tele(archer,new Vector3(-2f,0.05f,0.3f),180f);Tele(tink,new Vector3(-1.1f,0.05f,0.3f),180f);
    // warm practical close, teal rim behind: single-source mood
    var pl=new GameObject("CharPractical");pl.transform.position=new Vector3(-3.4f,1.6f,-1.6f);
    var l=pl.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1f,0.66f,0.36f);
    l.intensity=9f;l.range=7f;l.shadows=LightShadows.Soft;
    log.Add("closeup start");}
   float t=Time.time-t0;
   // camera: face closeup -> body -> room wide, slow dolly
   Vector3 mid=(archer.transform.position+tink.transform.position)/2f;
   float d=t<8f?Mathf.Lerp(2.6f,1.7f,t/8f):t<16f?Mathf.Lerp(1.7f,3.4f,(t-8f)/8f):Mathf.Lerp(3.4f,6.2f,(t-16f)/8f);
   cam.transform.position=mid+new Vector3(Mathf.Sin(t*0.18f)*0.5f,0.85f,-d);
   cam.transform.LookAt(mid+Vector3.up*0.45f);cam.fieldOfView=38f;
   if(t<8f){aC.SetTestInput(Vector2.zero);tC.SetTestInput(Vector2.zero);}
   else if(t<16f){aC.SetTestInput(Vector2.right*0.55f);tC.SetTestInput(Vector2.right*0.55f);}
   else{aC.SetTestInput(Vector2.right,sprint:true);tC.SetTestInput(Vector2.right,sprint:true);}
   int idx=Mathf.FloorToInt(t*Fps);
   if(idx>=next){next=idx+1;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
    tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
    File.WriteAllBytes(Path.Combine(dir,$"frame_{idx:D4}.jpg"),tex.EncodeToJPG(86));
    cam.targetTexture=null;RenderTexture.active=null;}
   if(t>=Dur)Finish(null);}
  static void Finish(string err){log.Add($"frames={next} archerX={archer.transform.position.x:F1} grounded={aC.IsGrounded}");
   log.Add(err??"DONE");
   File.WriteAllLines(Path.GetFullPath(Path.Combine(Application.dataPath,"..","Assets_Raw/Core/_previews/char_light_result.txt")),log);
   Debug.Log("[CharRec] "+string.Join(" | ",log));
   SessionState.SetBool(Key+".done",true);started=false;EditorApplication.isPlaying=false;}}}
