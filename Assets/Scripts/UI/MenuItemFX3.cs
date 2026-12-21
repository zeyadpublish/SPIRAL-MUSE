using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>UI v3 selection grammar: brightness + scale only.
    /// Selected item is full bone-white and slightly larger; every
    /// sibling sinks to ~45% opacity, as if into fog. No boxes,
    /// borders, underlines or filled buttons.</summary>
    public class MenuItemFX3 : MonoBehaviour, IPointerEnterHandler,
        ISelectHandler
    {
        public Text label;
        public float dimAlpha = 0.45f;
        public float selectedScale = 1.07f;

        private static readonly List<MenuItemFX3> All =
            new List<MenuItemFX3>();
        private float _targetAlpha = 0.45f;
        private float _targetScale = 1f;
        private bool _selected;

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            Apply(1f);
        }

        private void OnDisable() => All.Remove(this);

        public void OnPointerEnter(PointerEventData e) => Select();
        public void OnSelect(BaseEventData e) => Select();

        public void Select()
        {
            if (_selected) return;
            foreach (var item in All)
                if (item != null && item.transform.parent == transform.parent)
                    item.SetSelected(item == this);
            if (UISoundBank.Instance != null) UISoundBank.Instance.Hover();
        }

        public void SetSelected(bool on)
        {
            _selected = on;
            _targetAlpha = on ? 1f : dimAlpha;
            _targetScale = on ? selectedScale : 1f;
        }

        /// <summary>Force state instantly (tests / first frame).</summary>
        public void Snap()
        {
            _targetAlpha = _selected ? 1f : dimAlpha;
            _targetScale = _selected ? selectedScale : 1f;
            Apply(1f);
        }

        public float CurrentAlpha =>
            label != null ? label.color.a : 0f;

        private void Update() => Apply(
            1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));

        private void Apply(float k)
        {
            if (label != null)
            {
                var c = label.color;
                c.a = Mathf.Lerp(c.a, _targetAlpha, k);
                label.color = c;
            }
            float s = Mathf.Lerp(transform.localScale.x, _targetScale, k);
            transform.localScale = Vector3.one * s;
        }
    }
}
