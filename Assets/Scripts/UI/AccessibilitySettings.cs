using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
/// <summary>Accessibility: text size, text colour, background
    /// (fog/shade) opacity. Persisted in PlayerPrefs, applied live
    /// to every Text under the menu canvas.</summary>
    public class AccessibilitySettings : MonoBehaviour
    {
        public CanvasGroup shadeGroup;      // fog/shade backdrop layer
        public Transform textRoot;
        private readonly Dictionary<Text, int> _baseSizes =
            new Dictionary<Text, int>();

        public float TextScale
        {
            get => PlayerPrefs.GetFloat("ui3.textScale", 1f);
            set { PlayerPrefs.SetFloat("ui3.textScale", value); Apply(); }
        }
        public float TextWarmth  // 0 = cool white, 1 = warm bone
        {
            get => PlayerPrefs.GetFloat("ui3.textWarmth", 0.7f);
            set { PlayerPrefs.SetFloat("ui3.textWarmth", value); Apply(); }
        }
        public float BackgroundOpacity
        {
            get => PlayerPrefs.GetFloat("ui3.bgOpacity", 0.55f);
            set { PlayerPrefs.SetFloat("ui3.bgOpacity", value); Apply(); }
        }

        private void Start() => Apply();

        public void Apply()
        {
            if (shadeGroup != null) shadeGroup.alpha = BackgroundOpacity;
            if (textRoot == null) return;
            var tint = Color.Lerp(new Color(0.92f, 0.95f, 1f),
                new Color(0.93f, 0.89f, 0.80f), TextWarmth);
            foreach (var t in textRoot.GetComponentsInChildren<Text>(true))
            {
                if (!_baseSizes.TryGetValue(t, out int baseSize))
                { baseSize = t.fontSize; _baseSizes[t] = baseSize; }
                t.fontSize = Mathf.RoundToInt(baseSize * TextScale);
                var c = tint; c.a = t.color.a; t.color = c;
            }
        }
}
}
