using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spiral.UI
{
/// <summary>Chalk-handprint cursor (Mira/Ren motif).</summary>
    public class ChalkCursor : MonoBehaviour
    {
        public Texture2D handprint;
        private void Start()
        {
            if (handprint != null)
                Cursor.SetCursor(handprint,
                    new Vector2(handprint.width * 0.5f,
                                handprint.height * 0.35f),
                    CursorMode.Auto);
        }
}
}
