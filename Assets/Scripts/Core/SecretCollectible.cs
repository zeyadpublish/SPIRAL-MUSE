using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Secret collectible (Spiral Statue etc.); counted by the PlaytimeAuditor.</summary>
    public class SecretCollectible : MonoBehaviour
    {
        public string secretId;
        public bool collected;
    }
}
