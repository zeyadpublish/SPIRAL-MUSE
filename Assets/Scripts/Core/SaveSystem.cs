using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Serializable campaign progress (JSON in persistentDataPath).</summary>
    [Serializable]
    public class SaveData
    {
        public int chapter = 1;
        public int act = 1;
        public string checkpointId = "";
        public List<string> secrets = new List<string>();
        public float playtimeSeconds;
        public string savedAtUtc = "";
    }

    /// <summary>
    /// JSON save/load. One slot for now (spiral_save.json); chapter/act/
    /// checkpoint/secrets roundtrip. Network-ready: host owns the save.
    /// </summary>
    public static class SaveSystem
    {
        public static string SavePath =>
            Path.Combine(Application.persistentDataPath, "spiral_save.json");

        public static SaveData Current { get; private set; } = new SaveData();

        public static bool Save(SaveData data = null)
        {
            if (data != null) Current = data;
            Current.savedAtUtc = DateTime.UtcNow.ToString("o");
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(Current, true));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Write failed: {e.Message}");
                return false;
            }
        }

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                Current = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                return Current;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Load failed: {e.Message}");
                return null;
            }
        }

        public static bool HasSave => File.Exists(SavePath);

        public static void RecordSecret(string secretId)
        {
            if (!string.IsNullOrEmpty(secretId) && !Current.secrets.Contains(secretId))
                Current.secrets.Add(secretId);
        }
    }
}
