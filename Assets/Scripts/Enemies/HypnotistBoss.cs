using UnityEngine;
namespace Spiral.Enemies
{
    /// <summary>Elongated Hypnotist boss, 3 phases:
    /// 1 Pendulum Gaze: hypnotist stands at the arena end, pendulum
    ///   spotlight sweeps the ward; moving children caught in the gaze
    ///   cone are flagged (freeze / hide behind beds to break it).
    /// 2 Name Hunt: hypnotist glides after the children, calling the
    ///   name he is erasing; blind nurses stir at the edges.
    /// 3 Mirror Lure: mirror light flares, hypnotist is drawn to his
    ///   own reflection and smooths it instead — children escape
    ///   through the silver mirror, names intact.
    /// Body animation from Animator clips; this drives staging only.</summary>
    public class HypnotistBoss : MonoBehaviour
    {
        public int Phase { get; private set; }
        public Light gazeSpotlight;
        public Transform pendulumPoint;
        public Transform mirrorPoint;
        public float huntSpeed = 1.45f;
        public bool GazeCaught { get; private set; }
        private float _t;
        public void StartPhase(int phase)
        {
            Phase = phase; _t = 0f; GazeCaught = false;
            if (gazeSpotlight != null)
            {
                gazeSpotlight.enabled = phase == 1;
                gazeSpotlight.intensity = phase == 1 ? 130f : 0f;
            }
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.Play(phase == 2 ? "Walk" : "Idle", 0, 0.1f);
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (Phase == 1)
            {
                // Slow pendulum sway of the whole elongated body + gaze.
                float yaw = 180f + Mathf.Sin(_t * 0.5f) * 46f;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0f, yaw, Mathf.Sin(_t * 0.5f) * 4f), Time.deltaTime * 2f);
                if (gazeSpotlight != null)
                {
                    Vector3 origin = pendulumPoint != null ? pendulumPoint.position + Vector3.up * 1.2f
                        : transform.position + Vector3.up * 3.4f;
                    gazeSpotlight.transform.position = origin;
                    gazeSpotlight.transform.rotation = Quaternion.Euler(34f, yaw, 0f);
                }
                GazeCaught = false;
                foreach (var name in new[] { "Archer", "Tinkerer" })
                {
                    var go = GameObject.Find(name);
                    if (go == null) continue;
                    Vector3 to = go.transform.position - transform.position;
                    to.y = 0f;
                    float ang = Vector3.Angle(transform.forward, to.normalized);
                    var rb = go.GetComponent<Rigidbody>();
                    float spd = rb != null ? rb.linearVelocity.magnitude : 0f;
                    if (to.magnitude < 18f && ang < 15f && spd > 0.4f) GazeCaught = true;
                }
            }
            else if (Phase == 2)
            {
                var target = GameObject.Find("Tinkerer");
                if (target != null)
                {
                    Vector3 to = target.transform.position - transform.position;
                    to.y = 0f;
                    if (to.magnitude > 2.0f)
                    {
                        transform.position += to.normalized * huntSpeed * Time.deltaTime;
                        transform.rotation = Quaternion.Slerp(transform.rotation,
                            Quaternion.LookRotation(to.normalized), Time.deltaTime * 2.5f);
                    }
                }
            }
            else if (Phase == 3 && mirrorPoint != null)
            {
                transform.position = Vector3.MoveTowards(transform.position,
                    mirrorPoint.position, 0.75f * Time.deltaTime);
                Vector3 to = mirrorPoint.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(to.normalized), Time.deltaTime * 2f);
            }
        }
    }
}
