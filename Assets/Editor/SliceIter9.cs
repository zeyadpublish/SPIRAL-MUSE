using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Spiral.CameraRig;

namespace Spiral.Editor
{
    /// <summary>Slice iteration 9: apply Act1 slice quality to Ch1 Acts2-4
    /// (side diorama camera + occlusion fade, spawn staging, per-room warm/
    /// teal practicals, hero gallery/prison backdrops, pullback zones,
    /// white/green material tone, mirror silver), doll rig humanoid test,
    /// snapshot every room Acts2-4 for frame gate.</summary>
    public static class SliceIter9
    {
        private static readonly string[] Acts = { "Ch1_Act2", "Ch1_Act3", "Ch1_Act4" };

        public static void Run()
        {
            DollRigTest();
            foreach (var act in Acts)
            {
                string path = $"Assets/Scenes/{act}.unity";
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                ApplyCamera(act);
                StageSpawn(act);
                RoomLights(act);
                HeroPlacement(act);
                PullbackZones(act);
                ToneMaterials(act);
                MirrorSilver(act);
                LogAngels(act);
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc, path);
                CaptureRooms(act);
                Debug.Log($"[Iter9] {act} DONE");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Iter9] ALL DONE");
            EditorApplication.Exit(0);
        }

        private static void ApplyCamera(string act)
        {
            foreach (var cam in Object.FindObjectsByType<SplineDioramaCamera>(FindObjectsSortMode.None))
            {
                cam.offsetDirection = new Vector3(-0.22f, 0.20f, -1f);
                cam.interiorMaxAbsZ = 3.9f;
                cam.interiorMaxY = 2.05f;
                cam.lookHeight = 0.58f;
                if (cam.maxDistance < 11f) cam.maxDistance = 11f;
                if (cam.GetComponent<CameraOcclusionFade>() == null)
                    cam.gameObject.AddComponent<CameraOcclusionFade>();
            }
            Debug.Log($"[Iter9] {act} fogDensity={RenderSettings.fogDensity} ambientMode={RenderSettings.ambientMode} ambient={RenderSettings.ambientLight}");
            if (RenderSettings.fogDensity > 0.01f) RenderSettings.fogDensity = 0.0075f;
            if (RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Skybox)
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.30f, 0.34f, 0.36f);
            }
        }

        private static void StageSpawn(string act)
        {
            var tink = GameObject.Find("Tinkerer");
            var arch = GameObject.Find("Archer");
            if (tink == null || arch == null) { Debug.Log($"[Iter9] {act} kids missing"); return; }
            Vector3 sp = tink.transform.position;
            tink.transform.position = new Vector3(sp.x, sp.y, 0.55f);
            tink.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            arch.transform.position = new Vector3(sp.x - 0.62f, arch.transform.position.y, 0.95f);
            arch.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Debug.Log($"[Iter9] {act} spawn tink={tink.transform.position} arch={arch.transform.position}");
        }

        private static void AddLight(string name, Vector3 pos, Color col, float intensity, float range)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var lg = new GameObject(name);
            lg.transform.position = pos;
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = col;
            li.intensity = intensity; li.range = range;
        }

        private static void RoomLights(string act)
        {
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                AddLight($"Iter9_{act}_R{i + 1}Warm", new Vector3(cx - 2f, 2.6f, -3.2f),
                    new Color(1f, 0.70f, 0.44f), 26f, 17f);
                AddLight($"Iter9_{act}_R{i + 1}Teal", new Vector3(cx + 8f, 1.9f, 2.8f),
                    new Color(0.52f, 0.78f, 0.82f), 14f, 15f);
            }
        }

        private static GameObject Place(string model, string name, Vector3 pos, float rotY, float height)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/HeroEnv/HERO_{model}.fbx");
            if (prefab == null) { Debug.LogWarning("[Iter9] missing " + model); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/HeroEnv_{model}.mat");
            var rends = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends) if (mat) r.sharedMaterial = mat;
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    go.transform.localScale *= height / b.size.y;
                    b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
                }
            }
            Debug.Log($"[Iter9] placed {name} at {go.transform.position}");
            return go;
        }

        private static void HeroPlacement(string act)
        {
            if (act == "Ch1_Act2")
            {
                Place("Prison", "Iter9_Prison_Room1", new Vector3(-2f, 0f, 3.4f), 180f, 3.8f);
                Place("Gallery", "Iter9_Gallery_Room5", new Vector3(112f, 0f, 2.6f), 180f, 4.4f);
                Place("Prison", "Iter9_Prison_Room8", new Vector3(190f, 0f, 3.4f), 180f, 3.8f);
            }
            else if (act == "Ch1_Act3")
            {
                Place("Gallery", "Iter9_Gallery_Room1", new Vector3(0f, 0f, 2.6f), 180f, 4.4f);
                Place("Prison", "Iter9_Prison_Room6", new Vector3(140f, 0f, 3.4f), 180f, 3.8f);
                Place("Gallery", "Iter9_Gallery_Room8", new Vector3(196f, 0f, 2.6f), 180f, 4.4f);
            }
            else if (act == "Ch1_Act4")
            {
                Place("Prison", "Iter9_Prison_Room1", new Vector3(-2f, 0f, 3.4f), 180f, 3.8f);
                Place("Gallery", "Iter9_Gallery_Boss", new Vector3(168f, 0f, 2.8f), 180f, 5.2f);
                Place("Prison", "Iter9_Prison_Room8", new Vector3(190f, 0f, 3.4f), 180f, 3.8f);
                Place("Prison", "Iter9_Prison_Room8b", new Vector3(202f, 0f, 3.2f), 165f, 3.4f);
            }
        }

        private static void Zone(string name, float cx, float extra)
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
            var go = new GameObject(name);
            go.transform.position = new Vector3(cx, 1.2f, 0f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(18f, 4f, 9f);
            var z = go.AddComponent<CameraPullbackZone>();
            z.extraDistance = extra;
        }

        private static void PullbackZones(string act)
        {
            Zone($"Iter9_PullEntry_{act}", 0f, 2.5f);
            Zone($"Iter9_PullMirror_{act}", 196f, 2f);
            if (act == "Ch1_Act2") Zone("Iter9_PullChase_Act2", 140f, 3.5f);
            if (act == "Ch1_Act4") Zone("Iter9_PullBoss_Act4", 168f, 4f);
        }

        private static void ToneMaterials(string act)
        {
            var seen = new HashSet<Material>();
            int toned = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m)) continue;
                    string n = m.name;
                    if (n.Contains("Lantern") || n.Contains("Light") || n.Contains("Glass") ||
                        n.Contains("Chalk") || n.Contains("Handprint") || n.Contains("HeroEnv") ||
                        n.Contains("Iter7") || n.Contains("Iter6")) continue;
                    if (!m.HasProperty("_BaseColor")) continue;
                    if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) continue;
                    Color c = m.GetColor("_BaseColor");
                    bool white = c.r > 0.93f && c.g > 0.93f && c.b > 0.93f;
                    bool green = c.g > c.r + 0.25f && c.g > c.b + 0.25f;
                    if (white || green)
                    {
                        m.SetColor("_BaseColor", new Color(0.58f, 0.56f, 0.52f, c.a));
                        EditorUtility.SetDirty(m);
                        toned++;
                        Debug.Log($"[Iter9] {act} toned {(white ? "white" : "green")} mat {n} was {c}");
                    }
                }
            }
            Debug.Log($"[Iter9] {act} toned materials={toned}");
        }

        private static void MirrorSilver(string act)
        {
            var silver = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter7_MirrorSilver.mat");
            if (silver == null) return;
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.gameObject.name;
                if (!nm.Contains("Mirror") || nm.Contains("Threshold") || nm.Contains("Frame") ||
                    nm.Contains("Arch") || nm.Contains("Wall")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = silver;
                r.sharedMaterials = mats;
                n++;
            }
            Debug.Log($"[Iter9] {act} mirror silver renderers={n}");
        }

        private static void LogAngels(string act)
        {
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Iter6_AngelStone.mat");
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.name.Contains("Angel")) continue;
                Debug.Log($"[Iter9] {act} angel {r.gameObject.name} c={r.bounds.center} s={r.bounds.size} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")}");
                if (stone && r.bounds.size.y > 1f) r.sharedMaterial = stone;
            }
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name.Contains("Doll") || go.name.Contains("Boss"))
                    Debug.Log($"[Iter9] {act} doll/boss {go.name} pos={go.transform.position} scale={go.transform.localScale}");
        }

        // ---- Doll rig test: humanoid avatar from fitted mixamorig armature,
        // Mixamo Walking clip, posed snapshot beside current static doll.
        private static void DollRigTest()
        {
            string fbx = "Assets/Models/Slice2/SL_HorrorDollRigged.fbx";
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp != null && imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
            }
            Avatar avatar = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (a is Avatar av) avatar = av;
            Debug.Log($"[Iter9] doll avatar={(avatar ? avatar.name : "null")} human={(avatar && avatar.isHuman)} valid={(avatar && avatar.isValid)}");

            AnimationClip walk = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/Mixamo/MIXAMO_Walking.fbx"))
                if (a is AnimationClip c && !c.name.Contains("__preview")) walk = c;
            Debug.Log($"[Iter9] walk clip={(walk ? walk.name : "null")}");

            string ctrlPath = "Assets/Animations/Iter9_DollWalk.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null && walk != null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                var state = ctrl.layers[0].stateMachine.AddState("Walk");
                state.motion = walk;
                state.speed = 0.55f;
            }

            EditorSceneManager.OpenScene("Assets/Scenes/Ch1_Act1.unity", OpenSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (prefab == null) { Debug.LogWarning("[Iter9] rigged doll prefab missing"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Iter9_DollRigTest";
            go.transform.position = new Vector3(143.5f, 0f, 0.4f);
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                Debug.Log($"[Iter9] rigged doll raw bounds c={b.center} s={b.size}");
                if (b.size.y > 0.01f) go.transform.localScale *= 3.0f / b.size.y;
            }
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.Rebind();
            for (int i = 0; i < 40; i++) anim.Update(0.05f);
            var b2 = rends.Length > 0 ? rends[0].bounds : new Bounds();
            foreach (var r in rends) b2.Encapsulate(r.bounds);
            Debug.Log($"[Iter9] rigged doll posed bounds c={b2.center} s={b2.size}");

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v9"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            Shot(cam, dir, "DollRigTest.png",
                new Vector3(140f, 1.7f, -4.6f), new Vector3(141.5f, 1.1f, 0.4f));
            Object.DestroyImmediate(go);
            // Do not save Act1: test only.
        }

        private static void Shot(Camera cam, string dir, string file, Vector3 pos, Vector3 look)
        {
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        private static void CaptureRooms(string act)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Assets_Raw/Core/_previews/slice_ch1_v9"));
            Directory.CreateDirectory(dir);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            foreach (var c in camGo.GetComponents<MonoBehaviour>())
                if (c != null && c.GetType().Name.Contains("Camera")) c.enabled = false;
            cam.fieldOfView = 44f;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name.Contains("SouthWall")) r.enabled = false;
            string tag = act.Replace("Ch1_", "");
            for (int i = 0; i < 8; i++)
            {
                float cx = i * 28f;
                Shot(cam, dir, $"{tag}_Room{i + 1}.png",
                    new Vector3(cx - 2.6f, 2.0f, -6.4f),
                    new Vector3(cx + 0.8f, 0.8f, 1.8f));
            }
            var tink = GameObject.Find("Tinkerer");
            Vector3 sp = tink != null ? tink.transform.position : Vector3.zero;
            Shot(cam, dir, $"{tag}_Spawn.png",
                sp + new Vector3(-1.7f, 1.35f, -3.7f),
                sp + new Vector3(0.7f, 0.6f, 0.9f));
        }
    }
}
