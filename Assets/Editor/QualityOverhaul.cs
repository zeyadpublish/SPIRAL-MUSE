using System.Collections.Generic;using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.Rendering;
namespace Spiral.Editor{public static class QualityOverhaul{
 static readonly string[] Scenes={"Ch1_Act1","Ch1_Act2","Ch1_Act3","Ch1_Act4","Ch2_Act1","Ch2_Act2","Ch2_Act3","Ch2_Act4","Ch3_Act1","Ch3_Act2"};
 static Material Mat(string kind){string p=$"Assets/Materials/Quality/Q_{kind}.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m)return m;
  Directory.CreateDirectory("Assets/Materials/Quality");m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
  m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Quality/{kind}_albedo.png"));
  var n=AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Quality/{kind}_normal.png");if(n){m.SetTexture("_BumpMap",n);m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",1.2f);}
  m.SetFloat("_Metallic",kind=="metal"?0.65f:0.02f);m.SetFloat("_Smoothness",kind=="metal"?0.45f:0.18f);
  m.SetTextureScale("_BaseMap",new Vector2(2,2));AssetDatabase.CreateAsset(m,p);return m;}
 static string Kind(string s){s=s.ToLower();if(s.Contains("wood")||s.Contains("plank")||s.Contains("coffin")||s.Contains("crate")||s.Contains("barrel")||s.Contains("table")||s.Contains("chair")||s.Contains("cart"))return"wood";
  if(s.Contains("metal")||s.Contains("iron")||s.Contains("pipe")||s.Contains("machine")||s.Contains("fence")||s.Contains("chain")||s.Contains("gate")||s.Contains("conveyor")||s.Contains("valve"))return"metal";
  if(s.Contains("tent")||s.Contains("cloth")||s.Contains("banner")||s.Contains("sheet")||s.Contains("curtain")||s.Contains("carpet"))return"fabric";
  if(s.Contains("bone")||s.Contains("skull")||s.Contains("statue")||s.Contains("plaster"))return"bone";return"stone";}
 public static void Run(){var log=new List<string>();foreach(var sc in Scenes){string path=$"Assets/Scenes/{sc}.unity";if(!File.Exists(path))continue;
  var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);int coll=0,mats=0,shadows=0;
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){string n=r.gameObject.name;string low=n.ToLower();
   if(low.Contains("handprint")||low.Contains("spiral_sign")||low.Contains("decal")){r.transform.position+=r.transform.forward*0.012f;continue;}
   r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;shadows++;
   // replace flat/PSX materials on architecture & boxy props; keep characters/bosses/tools/glass/mirror/emissive
   bool flood=low.Contains("water")||low.Contains("flood")||(r.sharedMaterial&&r.sharedMaterial.name.ToLower().Contains("water"));
   if(flood){r.sharedMaterial=Mat("stone");mats++;}
   bool keep=flood||low.Contains("archer")||low.Contains("tinkerer")||low.Contains("doll")||low.Contains("overseer")||low.Contains("ringmaster")||low.Contains("clown")||low.Contains("mirror")||low.Contains("glass")||low.Contains("lantern")||low.Contains("candle")||low.Contains("water")||low.Contains("child")||low.Contains("audience")||low.Contains("dummy");
   if(!keep){var mf=r.GetComponent<MeshFilter>();var b=r.bounds;float vol=b.size.x*b.size.y*b.size.z;
    // only architecture/large props get PBR reskin; small detailed props keep authored tex
    if(vol>0.25f||low.Contains("wall")||low.Contains("floor")||low.Contains("pillar")||low.Contains("tent")||low.Contains("booth")){r.sharedMaterial=Mat(Kind(n+" "+(r.sharedMaterial?r.sharedMaterial.name:"")));mats++;}}
   if(r.sharedMaterial==null){r.sharedMaterial=Mat(Kind(n));mats++;}
   // fitted collider on every solid visible mesh
   if(r.GetComponent<Collider>()==null&&r.GetComponentInParent<Collider>()==null){
    var mf=r.GetComponent<MeshFilter>();if(mf&&mf.sharedMesh){var mc=r.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;
     mc.convex=r.GetComponentInParent<Rigidbody>()!=null;coll++;}}}
  // skinned: ensure animator not T-pose: enable + culling off
  foreach(var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)){a.enabled=true;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
  foreach(var L in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){if(L.type==LightType.Point){L.intensity*=0.55f;L.range*=0.85f;}}
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=0.016f;
  RenderSettings.fogColor=new Color(0.05f,0.07f,0.08f);RenderSettings.ambientMode=AmbientMode.Flat;
  RenderSettings.ambientLight=new Color(0.16f,0.15f,0.14f);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  log.Add($"{sc}: collidersAdded={coll} pbrReskins={mats} shadowRenderers={shadows}");}
  AssetDatabase.SaveAssets();File.WriteAllLines("Assets_Raw/Core/_previews/quality_overhaul_log.txt",log);
  Debug.Log("[Quality] "+string.Join(" | ",log));EditorApplication.Exit(0);}}}
