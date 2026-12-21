using Spiral.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Editor
{
    /// <summary>UI v4 — Zeyad: remove the mirrors in the back.
    /// Deletes the 3D chapter-mirror row, drapes and glows from the
    /// MainMenu backdrop. Chapter select stays panel-free floating
    /// text names (brightness selection), no mirror staging.</summary>
    public static class UIV4Builder
    {
        [MenuItem("SPIRAL/UI V4 Remove Mirrors")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            int removed = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go == null) continue;
                string n = go.name;
                if (n.StartsWith("ChapterMirror") ||
                    n.StartsWith("MirrorDrape") ||
                    n.StartsWith("MirrorGlow"))
                { Object.DestroyImmediate(go); removed++; }
            }
            int fxRemoved = 0;
            foreach (var fx in Object.FindObjectsByType<MirrorChapterFX>(FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            { Object.DestroyImmediate(fx); fxRemoved++; }
            // Zeyad order: 3rd = Singleplayer, 4th = Multiplayer
            // (Continue / New game / Singleplayer / Multiplayer /
            //  Settings / Quit)
            Relabel("Item_Solo", "Item_Singleplayer", "Singleplayer", 6f);
            Relabel("Item_Co-op", "Item_Multiplayer", "Multiplayer", -56f);
            // warm the empty backdrop a touch so the corridor reads
            var warm = GameObject.Find("LanternGlow");
            if (warm != null)
            {
                var li = warm.GetComponent<Light>();
                if (li != null) { li.intensity = 9f; li.range = 12f; }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,
                "Assets/Scenes/MainMenu.unity");
            Debug.Log($"[UI4] removed mirrors/drapes/glows={removed} " +
                      $"mirrorFX={fxRemoved}");
        }

        private static void Relabel(string oldName, string newName,
            string label, float y)
        {
            var go = GameObject.Find(oldName) ?? GameObject.Find(newName);
            if (go == null) { Debug.LogWarning($"[UI4] missing {oldName}"); return; }
            go.name = newName;
            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            var txt = go.GetComponentInChildren<UnityEngine.UI.Text>();
            if (txt != null)
                txt.text = string.Join("\u2009",
                    System.Linq.Enumerable.Select(label, c => c.ToString()));
        }
    }
}
