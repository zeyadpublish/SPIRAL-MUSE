using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spiral.UI
{
    /// <summary>Opening cutscene (Zeyad canon): park slides/swings beside a huge
    /// fenced forest; monster bursts through fence opening, grabs Mira by the
    /// legs and runs; Ren shocked, chases; monster grabs Ren by the face,
    /// takes both toward the Spiral; fade; wake imprisoned in a many-level
    /// prison; gameplay (Ch1) begins. Mixamo animations only (Speed param /
    /// states), no procedural character animation. Skip: Esc/Space/button.</summary>
    public class OpeningCutscene : MonoBehaviour
    {
        public Transform mira, ren, monster, cam;
        public Transform miraHold, renHold;      // attach points on monster
        public Transform prisonWakeMira, prisonWakeRen;
        public string nextScene = "Ch1_Act1";
        public bool autoLoadNext = true;
        public float duration = 34f;

        private Animator _ma, _ra, _moa;
        private float _fade = 1f; // start black, fade in
        private bool _done;
        public float Elapsed { get; private set; }
        public string Beat { get; private set; } = "park";

        private void Awake()
        {
            Application.runInBackground = true;
            if (mira) _ma = mira.GetComponentInChildren<Animator>();
            if (ren) _ra = ren.GetComponentInChildren<Animator>();
            if (monster) _moa = monster.GetComponentInChildren<Animator>();
            foreach (var a in new[] { _ma, _ra, _moa })
                if (a) { a.applyRootMotion = false; SetSpeed(a, 0f); }
        }

        private void Start() => StartCoroutine(Run());

        private static void SetSpeed(Animator a, float s)
        {
            if (!a) return;
            a.SetFloat("Speed", s);
            a.SetBool("Grounded", true);
            a.SetBool("Crouch", false);
        }

        private IEnumerator Move(Transform t, Vector3 to, float speed, Animator a, float animSpeed)
        {
            SetSpeed(a, animSpeed);
            while (Vector3.Distance(t.position, to) > 0.08f && !_done)
            {
                var dir = to - t.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    t.rotation = Quaternion.Slerp(t.rotation,
                        Quaternion.LookRotation(dir.normalized), Time.deltaTime * 6f);
                t.position = Vector3.MoveTowards(t.position, to, speed * Time.deltaTime);
                yield return null;
            }
            SetSpeed(a, 0f);
        }

        private IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s && !_done) { t += Time.deltaTime; yield return null; }
        }

        private IEnumerator FadeTo(float target, float speed)
        {
            while (Mathf.Abs(_fade - target) > 0.01f && !_done)
            {
                _fade = Mathf.MoveTowards(_fade, target, speed * Time.deltaTime);
                yield return null;
            }
            _fade = target;
        }

        private IEnumerator Run()
        {
            // Beat 1: park, kids playing near swings (idle, gentle camera drift)
            Beat = "park";
            yield return FadeTo(0f, 0.5f);
            yield return Wait(3.2f);

            // Beat 2: monster bursts through fence opening toward Mira
            Beat = "monster_burst";
            yield return Move(monster, mira.position + new Vector3(0.55f, 0f, 0.25f), 4.2f, _moa, 2.6f);

            // Beat 3: grab Mira by the legs, drag/run toward fence gap
            Beat = "grab_mira_legs";
            Attach(mira, miraHold, new Vector3(0f, -0.55f, 0.15f), new Vector3(115f, 0f, 0f));
            SetSpeed(_ma, 0f);
            yield return Wait(0.7f);
            Beat = "drag_mira";
            var gap = new Vector3(-9.5f, 0f, 4.5f);
            var drag = StartCoroutine(Move(monster, gap, 3.4f, _moa, 2.6f));
            yield return Wait(1.1f);

            // Beat 4: Ren shocked (freeze, face monster), then chases
            Beat = "ren_shocked";
            ren.LookAt(new Vector3(monster.position.x, ren.position.y, monster.position.z));
            yield return Wait(1.0f);
            Beat = "ren_chase";
            yield return Move(ren, monster.position + new Vector3(1.1f, 0f, -0.4f), 3.1f, _ra, 2.3f);

            // Beat 5: monster turns, grabs Ren by the face
            StopCoroutine(drag);
            Beat = "grab_ren_face";
            monster.LookAt(new Vector3(ren.position.x, monster.position.y, ren.position.z));
            yield return Wait(0.6f);
            Attach(ren, renHold, new Vector3(0f, -0.75f, 0.35f), new Vector3(12f, 180f, 0f));
            SetSpeed(_ra, 0f);
            yield return Wait(0.8f);

            // Beat 6: run with both toward the Spiral (far statue / forest dark)
            Beat = "run_to_spiral";
            yield return Move(monster, new Vector3(-20f, 0f, 10f), 4.0f, _moa, 2.6f);
            yield return FadeTo(1f, 0.8f);

            // Beat 7: wake imprisoned, many-level prison, then gameplay
            Beat = "prison_wake";
            Detach(mira, prisonWakeMira);
            Detach(ren, prisonWakeRen);
            if (cam) { cam.position = new Vector3(28f, 2.0f, -4.4f); cam.LookAt(new Vector3(28f, 1.2f, 2f)); }
            if (monster) monster.gameObject.SetActive(false);
            yield return FadeTo(0f, 0.45f);
            yield return Wait(3.4f);
            Beat = "gameplay_begins";
            yield return FadeTo(1f, 0.9f);
            Finish();
        }

        private static void Attach(Transform kid, Transform hold, Vector3 localPos, Vector3 localEuler)
        {
            if (!kid || !hold) return;
            kid.SetParent(hold, false);
            kid.localPosition = localPos;
            kid.localRotation = Quaternion.Euler(localEuler);
            kid.localScale = Vector3.one;
            foreach (var c in kid.GetComponentsInChildren<Collider>()) c.enabled = false;
            var cc = kid.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
        }

        private static void Detach(Transform kid, Transform wake)
        {
            if (!kid || !wake) return;
            kid.SetParent(null, false);
            kid.position = wake.position;
            kid.rotation = wake.rotation;
            kid.localScale = Vector3.one;
        }

        private void Update()
        {
            Elapsed += Time.deltaTime;
            if (!_done && ((UnityEngine.InputSystem.Keyboard.current != null && (UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame))))
                Skip();
            if (cam) CinematicCamera();
        }

        private Vector3 _lookCur = new Vector3(0.4f, 1f, 1.6f);
        private bool _lookInit;

        /// <summary>Close diorama camera per beat: characters large and
        /// readable, playground/fence/forest filling frame, grab closeups.</summary>
        private void CinematicCamera()
        {
            Vector3 pos, look;
            var m = monster ? monster.position : Vector3.zero;
            var mid = (m + (ren ? ren.position : m)) * 0.5f;
            switch (Beat)
            {
                case "park": // close two-shot, playground foreground
                    pos = new Vector3(0.2f, 1.35f, -3.6f);
                    look = new Vector3(0.4f, 1.0f, 1.6f);
                    break;
                case "monster_burst": // track monster through fence gap
                    pos = m + new Vector3(2.6f, 1.7f, -5.6f);
                    look = m + new Vector3(0f, 1.4f, 0f);
                    break;
                case "grab_mira_legs": // closeup on the grab
                    pos = m + new Vector3(1.7f, 1.4f, -4.0f);
                    look = m + new Vector3(0f, 1.0f, 0f);
                    break;
                case "drag_mira":
                case "ren_shocked":
                case "ren_chase": // side tracking, both in frame
                    pos = mid + new Vector3(0.6f, 2.0f, -6.2f);
                    look = mid + new Vector3(0f, 1.1f, 0f);
                    break;
                case "grab_ren_face": // closeup face grab
                    pos = m + new Vector3(-1.6f, 1.5f, -4.2f);
                    look = m + new Vector3(0f, 1.2f, 0f);
                    break;
                case "run_to_spiral": // pull wide, spiral house + forest
                    pos = m + new Vector3(2.8f, 2.0f, -6.0f);
                    look = m + new Vector3(0f, 1.6f, 0f);
                    break;
                default: // prison wake medium shot, cell doors behind kids
                    pos = new Vector3(28f, 1.7f, -3.2f);
                    look = new Vector3(28f, 1.25f, 2f);
                    break;
            }
            if (!_lookInit) { _lookCur = look; _lookInit = true; }
            float k = 1f - Mathf.Exp(-2.4f * Time.deltaTime);
            cam.position = Vector3.Lerp(cam.position, pos, k);
            _lookCur = Vector3.Lerp(_lookCur, look, k);
            cam.LookAt(_lookCur);
        }

        public void Skip()
        {
            if (_done) return;
            Beat = "skipped";
            Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            if (autoLoadNext && Application.CanStreamedLevelBeLoaded(nextScene))
                SceneManager.LoadScene(nextScene);
        }

        private void OnGUI()
        {
            if (_fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, _fade);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            if (!_done)
            {
                GUI.color = new Color(0.92f, 0.88f, 0.78f, 0.85f);
                var s = new GUIStyle(GUI.skin.button) { fontSize = 15 };
                if (GUI.Button(new Rect(Screen.width - 150, Screen.height - 52, 126, 34), "Skip  >|", s))
                    Skip();
            }
        }
    }
}
