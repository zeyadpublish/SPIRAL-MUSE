using Spiral.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Spiral.UI
{
    /// <summary>
    /// REAL 3D skin select (Zeyad 2026-12-21): the actual in-game
    /// Mira / Ren models stand in the forest-menu theme, Mixamo idle,
    /// bow / wrench in hand. No boxes, no panels: names float under
    /// the children, a spiral glyph marks the selected child, rim
    /// light warms on the chosen one. Left/Right or A/D to choose,
    /// Enter/click to confirm, Esc to go back. The other child
    /// stays as the AI companion (CampaignFlow.StartNewGame).
    /// </summary>
    public class SkinSelectController : MonoBehaviour
    {
        public Transform miraRoot;
        public Transform renRoot;
        public Light miraRim;
        public Light renRim;
        public Light miraKey;
        public Light renKey;
        public RectTransform glyph;
        public Text miraName;
        public Text renName;
        public Text miraRole;
        public Text renRole;
        public Vector2 glyphMira = new Vector2(-430f, -60f);
        public Vector2 glyphRen = new Vector2(430f, -60f);

        private int _sel; // 0 Mira, 1 Ren
        private float _glyphT = 1f;
        private Vector2 _glyphFrom;
        private Vector3 _miraPin, _renPin;
        private bool _pinned;

        public int Selected => _sel;
        public string SelectedName => _sel == 0 ? "Mira" : "Ren";

        private void Awake()
        {
            // Pin the display models: no physics may move them.
            // CharacterController/Rigidbody left over from gameplay
            // prefabs made them sink through the shrine floor.
            foreach (var root in new[] { miraRoot, renRoot })
            {
                if (root == null) continue;
                foreach (var cc in root.GetComponentsInChildren<CharacterController>(true))
                    cc.enabled = false;
                foreach (var rb in root.GetComponentsInChildren<Rigidbody>(true))
                {
                    rb.useGravity = false;
                    rb.isKinematic = true;
                    rb.linearVelocity = Vector3.zero;
                }
            }
            if (miraRoot != null) _miraPin = miraRoot.position;
            if (renRoot != null) _renPin = renRoot.position;
            _pinned = true;
        }

        private void LateUpdate()
        {
            if (!_pinned) return;
            if (miraRoot != null) miraRoot.position = _miraPin;
            if (renRoot != null) renRoot.position = _renPin;
        }

        private void Start()
        {
            // hero models idle in frames: grounded locomotion at Speed 0
            foreach (var root in new[] { miraRoot, renRoot })
            {
                if (root == null) continue;
                foreach (var a in root.GetComponentsInChildren<Animator>(true))
                {
                    a.applyRootMotion = false;
                    a.enabled = false; // natural standing pose in frame
                    foreach (var p in a.parameters)
                    {
                        if (p.name == "Speed" || p.name == "VerticalSpeed")
                            a.SetFloat(p.name, 0f);
                        if (p.name == "Grounded") a.SetBool(p.name, true);
                        if (p.name == "Crouch") a.SetBool(p.name, false);
                    }
                }
            }
            _glyphFrom = glyphMira;
            Apply(true);
            Debug.Log("[Skin] real-3D selector ready, Mira selected");
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame ||
                    kb.aKey.wasPressedThisFrame) Select(0);
                if (kb.rightArrowKey.wasPressedThisFrame ||
                    kb.dKey.wasPressedThisFrame) Select(1);
                if (kb.enterKey.wasPressedThisFrame ||
                    kb.numpadEnterKey.wasPressedThisFrame ||
                    kb.spaceKey.wasPressedThisFrame) Confirm();
                if (kb.escapeKey.wasPressedThisFrame) Back();
            }

            // glyph glides to the selected child, slow uneven ease
            if (glyph != null && _glyphT < 1f)
            {
                _glyphT = Mathf.Min(1f, _glyphT + Time.deltaTime * 2.6f);
                float e = 1f - Mathf.Pow(1f - _glyphT, 3f);
                Vector2 target = _sel == 0 ? glyphMira : glyphRen;
                glyph.anchoredPosition =
                    Vector2.Lerp(_glyphFrom, target, e);
                float s = 1f + 0.10f * Mathf.Sin(Time.time * 2.1f);
                glyph.localScale = new Vector3(s, s, 1f);
                glyph.Rotate(0f, 0f, -38f * Time.deltaTime);
            }
            else if (glyph != null)
            {
                float s = 1f + 0.08f * Mathf.Sin(Time.time * 2.1f);
                glyph.localScale = new Vector3(s, s, 1f);
                glyph.Rotate(0f, 0f, -24f * Time.deltaTime);
            }

            // rim light breathing, stronger on the selected child
            float pulse = 0.92f + 0.08f * Mathf.Sin(Time.time * 1.7f);
            if (miraRim != null)
                miraRim.intensity = (_sel == 0 ? 26f : 7f) * pulse;
            if (renRim != null)
                renRim.intensity = (_sel == 1 ? 24f : 6f) * pulse;
            if (miraKey != null)
                miraKey.intensity = _sel == 0 ? 15f : 7f;
            if (renKey != null)
                renKey.intensity = _sel == 1 ? 14f : 6.5f;
        }

        public void Select(int index)
        {
            index = Mathf.Clamp(index, 0, 1);
            if (index == _sel) return;
            _sel = index;
            _glyphFrom = glyph != null
                ? glyph.anchoredPosition
                : (_sel == 0 ? glyphRen : glyphMira);
            _glyphT = 0f;
            Apply(false);
            Debug.Log($"[Skin] selected {SelectedName}");
        }

        private void Apply(bool instant)
        {
            var gold = new Color(1f, 0.80f, 0.46f, 1f);
            var bone = new Color(0.86f, 0.82f, 0.72f, 0.55f);
            if (miraName != null)
            {
                miraName.color = _sel == 0 ? gold : bone;
                miraName.fontSize = _sel == 0 ? 46 : 38;
            }
            if (renName != null)
            {
                renName.color = _sel == 1 ? gold : bone;
                renName.fontSize = _sel == 1 ? 46 : 38;
            }
            if (miraRole != null)
                miraRole.color = _sel == 0
                    ? new Color(0.92f, 0.86f, 0.72f, 0.9f)
                    : new Color(0.86f, 0.82f, 0.72f, 0.4f);
            if (renRole != null)
                renRole.color = _sel == 1
                    ? new Color(0.92f, 0.86f, 0.72f, 0.9f)
                    : new Color(0.86f, 0.82f, 0.72f, 0.4f);
            if (instant && glyph != null)
                glyph.anchoredPosition = _sel == 0 ? glyphMira : glyphRen;
        }

        public void Confirm()
        {
            Debug.Log($"[Skin] confirm {SelectedName} -> Opening");
            CampaignFlow.StartNewGame(SelectedName);
        }

        public void Back() =>
            SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
    }
}
