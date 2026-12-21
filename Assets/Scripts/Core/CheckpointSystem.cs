using System;
using System.Collections.Generic;
using Spiral.Player;
using UnityEngine;

namespace Spiral.Core
{
    /// <summary>
    /// Checkpoint triggers + fast respawn. Touching a checkpoint sets the
    /// respawn point for BOTH kids (co-op: partner teleports in beside the
    /// survivor, Little-Nightmares style) and autosaves. Death (fall below
    /// killY or hazard stub) respawns at the last checkpoint.
    /// </summary>
    public class CheckpointSystem : MonoBehaviour
    {
        [Serializable]
        public class Checkpoint
        {
            public string id;
            public Transform point;
            public int chapter = 1;
            public int act = 1;
        }

        public List<Checkpoint> checkpoints = new List<Checkpoint>();
        public WeightedChildController[] kids;
        public float killY = -6f;
        public bool autosave = true;

        public Checkpoint Active { get; private set; }
        public int Respawns { get; private set; }
        public event Action<Checkpoint> OnCheckpointActivated;
        public event Action OnRespawned;

        public float activationRadius = 1.1f;

        private void Update()
        {
            if (kids == null) return;
            // Polling fallback: CharacterController teleports/fast passes
            // can miss OnTriggerEnter; proximity activation is reliable.
            foreach (var cp in checkpoints)
            {
                if (cp == Active || cp.point == null) continue;
                foreach (var kid in kids)
                {
                    if (kid == null) continue;
                    Vector3 d = kid.transform.position - cp.point.position;
                    d.y = 0f;
                    if (d.magnitude < activationRadius) Activate(cp.id);
                }
            }
            foreach (var kid in kids)
            {
                if (kid != null && kid.transform.position.y < killY)
                {
                    RespawnAll();
                    return;
                }
            }
        }

        public void Activate(string checkpointId)
        {
            var cp = checkpoints.Find(c => c.id == checkpointId);
            if (cp == null || cp == Active) return;
            Active = cp;
            SaveSystem.Current.chapter = cp.chapter;
            SaveSystem.Current.act = cp.act;
            SaveSystem.Current.checkpointId = cp.id;
            SaveSystem.Current.sceneName =
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            foreach (var s in FindObjectsByType<SecretCollectible>(
                         FindObjectsSortMode.None))
                if (s.collected) SaveSystem.RecordSecret(s.secretId);
            if (autosave) SaveSystem.Save();
            OnCheckpointActivated?.Invoke(cp);
            Debug.Log($"[Checkpoint] Activated {cp.id} (ch{cp.chapter} act{cp.act})");
        }

        /// <summary>Hazard/death stub entry point (enemy grab, trap, fall).</summary>
        public void KillKid(WeightedChildController kid) => RespawnAll();

        public void RespawnAll()
        {
            if (Active == null || Active.point == null || kids == null) return;
            for (int i = 0; i < kids.Length; i++)
            {
                var kid = kids[i];
                if (kid == null) continue;
                var cc = kid.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                Vector3 side = Active.point.right * (i == 0 ? -0.45f : 0.45f);
                kid.transform.position = Active.point.position + side + Vector3.up * 0.02f;
                kid.transform.rotation = Active.point.rotation;
                if (cc != null) cc.enabled = true;
                kid.driftVelocity = Vector3.zero;
                kid.Launch(0f);
            }
            Physics.SyncTransforms();
            Respawns++;
            OnRespawned?.Invoke();
            Debug.Log($"[Checkpoint] Respawned both kids at {Active.id} (#{Respawns})");
        }

        /// <summary>Restore from save file: activate saved checkpoint, respawn there.</summary>
        public bool RestoreFromSave()
        {
            var data = SaveSystem.Load();
            if (data == null || string.IsNullOrEmpty(data.checkpointId)) return false;
            var cp = checkpoints.Find(c => c.id == data.checkpointId);
            if (cp == null) return false;
            Active = cp;
            RespawnAll();
            return true;
        }
    }

    /// <summary>Invisible trigger wrapper placed at a checkpoint location.</summary>
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        public string checkpointId;
        public CheckpointSystem system;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (system != null &&
                other.GetComponentInParent<WeightedChildController>() != null)
                system.Activate(checkpointId);
        }
    }
}
