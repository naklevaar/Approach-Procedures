using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// State looks for an Image whose colours are baked into PNG files (Assets/UI/Sprites): each state colour the
    /// scripts use maps to its own sprite, shown untinted. Scripts call UILook.SetColor(image, colour) instead of
    /// setting image.color; a colour with a baked sprite swaps to it, an unknown colour falls back to tinting the
    /// neutral source sprite, and a fully transparent colour just hides the image.
    /// Images without UILook behave exactly like setting image.color.
    /// </summary>
    [DisallowMultipleComponent]
    public class UILook : MonoBehaviour
    {
        [Serializable]
        public struct Variant
        {
            public string state;
            public Color color;
            public Sprite sprite;
        }

        [Tooltip("Neutral (white) sprite used with a tint when a colour has no baked variant.")]
        public Sprite tintSource;
        public List<Variant> variants = new List<Variant>();

        const float Tolerance = 0.003f;

        /// <summary>Shows the look for this colour (baked sprite if there is one).</summary>
        public static void SetColor(Graphic graphic, Color color)
        {
            if (graphic == null) return;
            if (graphic is Image image && image.TryGetComponent(out UILook look)) look.Apply(image, color);
            else graphic.color = color;
        }

        void Apply(Image image, Color color)
        {
            if (color.a <= 0.001f)
            {
                image.color = new Color(1f, 1f, 1f, 0f);
                return;
            }
            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i].sprite == null || !Same(variants[i].color, color)) continue;
                if (image.sprite != variants[i].sprite) image.sprite = variants[i].sprite;
                image.color = Color.white;
                return;
            }
            if (tintSource != null && image.sprite != tintSource) image.sprite = tintSource;
            image.color = color;
        }

        static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < Tolerance && Mathf.Abs(a.g - b.g) < Tolerance &&
            Mathf.Abs(a.b - b.b) < Tolerance && Mathf.Abs(a.a - b.a) < Tolerance;
    }
}
