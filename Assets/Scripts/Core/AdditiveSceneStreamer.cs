using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.Core
{
    /// <summary>
    /// Additive Act streaming (Phase 1e). Chapters are 4 additive
    /// sub-scenes (Act1..Act4); this manager loads the next Act ahead
    /// of the players and unloads the previous one behind them, so
    /// only ~2 Acts are resident at once. Load is async with
    /// activation gated until requested (no hitch spike on trigger).
    /// </summary>
    public class AdditiveSceneStreamer : MonoBehaviour
    {
        public static AdditiveSceneStreamer Instance { get; private set; }

        public event Action<string, float> OnSceneLoaded;   // name, seconds
        public event Action<string, float> OnSceneUnloaded;

        private readonly HashSet<string> _loaded = new();
        private readonly Dictionary<string, AsyncOperation> _pending = new();

        public IReadOnlyCollection<string> LoadedScenes => _loaded;
        public bool IsLoaded(string scene) => _loaded.Contains(scene);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                _loaded.Add(SceneManager.GetSceneAt(i).name);
        }

        /// <summary>Begin async preload; activate when ready (or on Activate).</summary>
        public void Preload(string sceneName)
        {
            if (_loaded.Contains(sceneName) || _pending.ContainsKey(sceneName))
                return;
            var op = SceneManager.LoadSceneAsync(sceneName,
                LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogError($"[Streamer] Scene not in build settings: {sceneName}");
                return;
            }
            op.allowSceneActivation = false;
            _pending[sceneName] = op;
            Debug.Log($"[Streamer] Preloading {sceneName}...");
        }

        public bool PreloadProgress(string sceneName, out float progress)
        {
            progress = _loaded.Contains(sceneName) ? 1f : 0f;
            if (_pending.TryGetValue(sceneName, out var op))
                progress = Mathf.Clamp01(op.progress / 0.9f);
            return _pending.ContainsKey(sceneName) || _loaded.Contains(sceneName);
        }

        /// <summary>Activate a preloaded scene (or load+activate now).</summary>
        public IEnumerator Activate(string sceneName)
        {
            float t0 = Time.realtimeSinceStartup;
            if (_loaded.Contains(sceneName)) yield break;
            if (!_pending.TryGetValue(sceneName, out var op))
            {
                Preload(sceneName);
                if (!_pending.TryGetValue(sceneName, out op)) yield break;
            }
            while (op.progress < 0.9f) yield return null;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            _pending.Remove(sceneName);
            _loaded.Add(sceneName);
            float dt = Time.realtimeSinceStartup - t0;
            Debug.Log($"[Streamer] Loaded {sceneName} in {dt:F2}s " +
                      $"(resident: {string.Join(",", _loaded)})");
            OnSceneLoaded?.Invoke(sceneName, dt);
        }

        public IEnumerator Unload(string sceneName)
        {
            if (!_loaded.Contains(sceneName)) yield break;
            if (SceneManager.sceneCount <= 1)
            {
                Debug.LogWarning("[Streamer] Refusing to unload last scene");
                yield break;
            }
            float t0 = Time.realtimeSinceStartup;
            var op = SceneManager.UnloadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            _loaded.Remove(sceneName);
            float dt = Time.realtimeSinceStartup - t0;
            Debug.Log($"[Streamer] Unloaded {sceneName} in {dt:F2}s");
            OnSceneUnloaded?.Invoke(sceneName, dt);
        }

        /// <summary>Chapter flow helper: stream in next Act, drop previous.</summary>
        public IEnumerator AdvanceAct(string nextAct, string previousAct)
        {
            yield return Activate(nextAct);
            if (!string.IsNullOrEmpty(previousAct))
                yield return Unload(previousAct);
        }
    }

    /// <summary>
    /// Invisible trigger wrapper: when a kid crosses, preload/activate
    /// the next Act and optionally unload the previous one.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class StreamTrigger : MonoBehaviour
    {
        public string activateScene;
        public string unloadScene;
        public bool preloadOnly;
        private bool _fired;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fired || other.GetComponent<Player.WeightedChildController>() == null)
                return;
            _fired = true;
            var streamer = AdditiveSceneStreamer.Instance;
            if (streamer == null) return;
            if (preloadOnly) streamer.Preload(activateScene);
            else streamer.StartCoroutine(
                streamer.AdvanceAct(activateScene, unloadScene));
        }
    }
}
