using UnityEngine;

namespace Spiral.UI
{
    /// <summary>Amber spiral selector glyph that drifts to the
    /// hovered main-menu item (forest menu, Zeyad ref).</summary>
    public class MenuSelectorFX : MonoBehaviour
    {
        public RectTransform glyph;
        public RectTransform[] items;
        private void Update()
        {
            if (glyph == null || items == null) return;
            foreach (var it in items)
            {
                if (it == null) continue;
                var fx = it.GetComponent<MenuItemFX3>();
                if (fx != null && fx.CurrentAlpha > 0.8f)
                {
                    var p = glyph.anchoredPosition;
                    p.y = Mathf.Lerp(p.y,
                        it.anchoredPosition.y,
                        1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
                    glyph.anchoredPosition = p;
                    glyph.Rotate(0f, 0f,
                        -25f * Time.unscaledDeltaTime);
                }
            }
        }
    }
}
