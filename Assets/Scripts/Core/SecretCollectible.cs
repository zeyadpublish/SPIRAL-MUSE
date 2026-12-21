using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Secret collectible; proximity collect + autosave every
    /// progress; already-collected secrets stay collected on resume.</summary>
    public class SecretCollectible : MonoBehaviour
    {
        public string secretId;
        public bool collected;
        private void Start()
        {
            var d = SaveSystem.Load();
            if (d != null && d.secrets.Contains(secretId))
            { collected = true; gameObject.SetActive(false); }
        }
        private void Update()
        {
            if (collected) return;
            foreach (var n in new[] { "Archer", "Tinkerer" })
            {
                var kid = GameObject.Find(n);
                if (kid == null) continue;
                Vector3 d = kid.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < 1.0f) { Collect(); return; }
            }
        }
        public void Collect()
        {
            if (collected) return;
            collected = true;
            SaveSystem.RecordSecret(secretId);
            SaveSystem.RecordProgress("secret:" + secretId);
            gameObject.SetActive(false);
        }
    }
}
