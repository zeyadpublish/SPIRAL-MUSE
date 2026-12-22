using UnityEngine;
namespace Spiral.Enemies
{
    /// <summary>Ringmaster &amp; Dummy boss, 3 phases:
    /// 1 Seated Show: dummy's spotlight sweeps the audience rows;
    ///   moving children caught in the beam are flagged.
    /// 2 Standing Ovation Chase: ringmaster pursues the children.
    /// 3 Mirror Finale: ringmaster is drawn to the mirror, dummy
    ///   spotlight dies, mirror light flares — children escape.
    /// Body animation from Animator clips; this drives staging only.</summary>
    public class RingmasterBoss : MonoBehaviour
    {
        public int Phase { get; private set; }
        public Light dummySpotlight;
        public Transform dummyPoint;
        public Transform mirrorPoint;
        public float chaseSpeed = 1.55f;
        public bool SpotlightCaught { get; private set; }
        private float _t;
        public void StartPhase(int phase)
        {
            Phase = phase; _t = 0f; SpotlightCaught = false;
            if (dummySpotlight != null)
            {
                dummySpotlight.enabled = phase == 1;
                dummySpotlight.intensity = phase == 1 ? 110f : 0f;
            }
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.Play(phase == 2 ? "Run" : "Walk", 0, 0.1f);
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (Phase == 1)
            {
                float yaw = 180f + Mathf.Sin(_t * 0.45f) * 52f;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 2f);
                if (dummySpotlight != null)
                {
                    Vector3 origin = dummyPoint != null ? dummyPoint.position + Vector3.up * 2.2f
                        : transform.position + Vector3.up * 3.2f;
                    dummySpotlight.transform.position = origin;
                    dummySpotlight.transform.rotation = Quaternion.Euler(38f, yaw, 0f);
                }
                SpotlightCaught = false;
                foreach (var name in new[] { "Archer", "Tinkerer" })
                {
                    var go = GameObject.Find(name);
                    if (go == null) continue;
                    Vector3 to = go.transform.position - transform.position;
                    to.y = 0f;
                    float ang = Vector3.Angle(transform.forward, to.normalized);
                    var rb = go.GetComponent<Rigidbody>();
                    float spd = rb != null ? rb.linearVelocity.magnitude : 0f;
                    if (to.magnitude < 16f && ang < 16f && spd > 0.4f) SpotlightCaught = true;
                }
            }
            else if (Phase == 2)
            {
                var target = GameObject.Find("Archer");
                if (target != null)
                {
                    Vector3 to = target.transform.position - transform.position;
                    to.y = 0f;
                    if (to.magnitude > 1.8f)
                    {
                        transform.position += to.normalized * chaseSpeed * Time.deltaTime;
                        transform.rotation = Quaternion.Slerp(transform.rotation,
                            Quaternion.LookRotation(to.normalized), Time.deltaTime * 3f);
                    }
                }
            }
            else if (Phase == 3 && mirrorPoint != null)
            {
                transform.position = Vector3.MoveTowards(transform.position,
                    mirrorPoint.position, 0.8f * Time.deltaTime);
                Vector3 to = mirrorPoint.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(to.normalized), Time.deltaTime * 2f);
            }
        }
    }
}
