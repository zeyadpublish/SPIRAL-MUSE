using UnityEngine;
namespace Spiral.Enemies
{
    /// <summary>Giant Doll boss, 3 phases:
    /// 1 Stone-Gaze: sweeping gaze spotlight; children caught moving in
    ///   the beam are frozen (capture telegraph).
    /// 2 Glass-Case Chase: doll pursues along +X at chase speed.
    /// 3 Mirror Escape: doll is drawn to the mirror, gaze light dies,
    ///   mirror light flares — children escape through.
    /// Body animation from Animator clips; this drives staging only.</summary>
    public class GiantDollBoss : MonoBehaviour
    {
        public int Phase { get; private set; }
        public Light gazeLight;
        public Transform mirrorPoint;
        public float chaseSpeed = 1.35f;
        public bool GazeCaught { get; private set; }
        private float _t;
        private Vector3 _home;
        void Start() { _home = transform.position; }
        public void StartPhase(int phase)
        {
            Phase = phase; _t = 0f; GazeCaught = false;
            if (gazeLight != null)
            {
                gazeLight.enabled = phase == 1;
                gazeLight.intensity = phase == 1 ? 60f : 0f;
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
                // Sweep gaze across the gallery; doll slowly turns.
                float yaw = 90f + Mathf.Sin(_t * 0.55f) * 55f;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 2f);
                if (gazeLight != null)
                {
                    gazeLight.transform.position = transform.position + Vector3.up * 3.6f;
                    gazeLight.transform.rotation = Quaternion.Euler(38f, yaw, 0f);
                }
                // Capture check: moving child inside beam cone.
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
                    if (to.magnitude < 14f && ang < 18f && spd > 0.4f) GazeCaught = true;
                }
            }
            else if (Phase == 2)
            {
                var target = GameObject.Find("Archer");
                if (target != null)
                {
                    Vector3 to = target.transform.position - transform.position;
                    to.y = 0f;
                    if (to.magnitude > 1.6f)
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
                    mirrorPoint.position, 0.7f * Time.deltaTime);
                Vector3 to = mirrorPoint.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(to.normalized), Time.deltaTime * 2f);
            }
        }
    }
}
