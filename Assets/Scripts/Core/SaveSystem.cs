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
        public string sceneName = "Ch1_Act1";
        public string selectedCharacter = "Mira"; // Mira | Ren
        public string mode = "Singleplayer";
        public List<string> secrets = new List<string>();
        public List<string> solvedPuzzles = new List<string>();
        public List<string> visitedRooms = new List<string>();
        public List<string> tools = new List<string>();
        public string lastRoomId = "";
        public string lastSaveReason = "";
        public Vector3 archerPosition;
        public Vector3 tinkererPosition;
        public bool hasPositions;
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
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Current, true));
                if (File.Exists(SavePath)) File.Replace(tmp, SavePath, null);
                else File.Move(tmp, SavePath);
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

        /// <summary>Autosave on EVERY progress (Zeyad): puzzle, room,
        /// checkpoint, secret, tool, transition. Captures exact kid
        /// positions so reconnect resumes the same state.</summary>
        public static void RecordProgress(string reason)
        {
            var a = GameObject.Find("Archer");
            var t = GameObject.Find("Tinkerer");
            if (a != null) Current.archerPosition = a.transform.position;
            if (t != null) Current.tinkererPosition = t.transform.position;
            Current.hasPositions = a != null || t != null;
            Current.sceneName =
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            CampaignFlow.Parse(Current.sceneName, out int ch, out int act);
            if (CampaignFlow.IsGameplay(Current.sceneName))
            { Current.chapter = ch; Current.act = act; }
            Current.lastSaveReason = reason;
            Current.playtimeSeconds += Time.deltaTime;
            Save();
            Debug.Log($"[Autosave] {reason} scene={Current.sceneName} room={Current.lastRoomId} cp={Current.checkpointId}");
        }

        public static void RecordUnique(List<string> list, string id)
        {
            if (!string.IsNullOrEmpty(id) && !list.Contains(id)) list.Add(id);
        }

        public static void RecordSecret(string secretId)
        {
            if (!string.IsNullOrEmpty(secretId) && !Current.secrets.Contains(secretId))
                Current.secrets.Add(secretId);
        }
    }
}
