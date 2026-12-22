using UnityEngine;
namespace Spiral.Enemies
{
    /// <summary>Furnace Warden boss, 3 phases, sound-hunting:
    /// 1 Listen: warden stands at the furnace, head cocked. Running
    ///   children are loud, walking faint, crouched silent; the
    ///   loudest child inside hearing range is flagged (freeze /
    ///   crouch to go quiet).
    /// 2 Sound Hunt: warden lumbers toward the loudest moving child,
    ///   re-targeting as noise shifts; silent children are ignored.
    /// 3 Furnace Lure: bellows roar + mirror light flare — warden
    ///   turns back to feed the furnace its own reflection-shadow
    ///   while the children escape through the silver mirror.
    /// Body animation from Animator clips; this drives staging only.</summary>
    public class FurnaceWardenBoss : MonoBehaviour
    {
        public int Phase { get; private set; }
        public Transform furnacePoint;
        public Transform mirrorPoint;
        public float huntSpeed = 1.35f;
        public float hearingRange = 20f;
        public bool Heard { get; private set; }
        public float LoudestNoise { get; private set; }
        private float _t;

        public void StartPhase(int phase)
        {
            Phase = phase; _t = 0f; Heard = false; LoudestNoise = 0f;
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.Play(phase == 2 ? "Walk" : "Idle", 0, 0.1f);
        }

        // Noise a child makes: crouch-still ~0, walk low, run loud.
        private float NoiseOf(GameObject go, out Vector3 pos)
        {
            pos = go.transform.position;
            var rb = go.GetComponent<Rigidbody>();
            float spd = rb != null ? rb.linearVelocity.magnitude : 0f;
            float dist = Vector3.Distance(transform.position, pos);
            if (dist > hearingRange || spd < 0.15f) return 0f;
            float noise = spd * (1f - dist / hearingRange);
            return noise;
        }

        private GameObject LoudestChild(out float noise)
        {
            noise = 0f; GameObject best = null;
            foreach (var name in new[] { "Archer", "Tinkerer" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                float n = NoiseOf(go, out _);
                if (n > noise) { noise = n; best = go; }
            }
            return best;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (Phase == 1)
            {
                // Cocked-head listening sway; turns toward loudest noise.
                var loud = LoudestChild(out float noise);
                LoudestNoise = noise; Heard = noise > 0.55f;
                float yaw = 180f + Mathf.Sin(_t * 0.35f) * 30f;
                if (loud != null && noise > 0.2f)
                {
                    Vector3 to = loud.transform.position - transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.01f)
                        yaw = Quaternion.LookRotation(to.normalized).eulerAngles.y;
                }
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0f, yaw, Mathf.Sin(_t * 0.35f) * 3f), Time.deltaTime * 1.6f);
            }
            else if (Phase == 2)
            {
                var loud = LoudestChild(out float noise);
                LoudestNoise = noise; Heard = noise > 0.2f;
                if (loud != null && noise > 0.2f)
                {
                    Vector3 to = loud.transform.position - transform.position; to.y = 0f;
                    if (to.magnitude > 2.2f)
                    {
                        transform.position += to.normalized * huntSpeed * Time.deltaTime;
                        transform.rotation = Quaternion.Slerp(transform.rotation,
                            Quaternion.LookRotation(to.normalized), Time.deltaTime * 2.2f);
                    }
                }
            }
            else if (Phase == 3)
            {
                Transform lure = furnacePoint != null ? furnacePoint : mirrorPoint;
                if (lure == null) return;
                transform.position = Vector3.MoveTowards(transform.position,
                    lure.position, 0.8f * Time.deltaTime);
                Vector3 to = lure.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(to.normalized), Time.deltaTime * 1.8f);
            }
        }
    }
}
