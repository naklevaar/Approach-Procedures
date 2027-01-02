using UnityEngine;

namespace CustomBranding.EditorTools
{
    /// <summary>
    /// Generates the loading icon: a thin orbit ring with a fading trail and a top-view aircraft silhouette at its
    /// head, flying along the ring. Spinning the whole image makes the aircraft circle; one colour, no effects.
    /// Also renders the startup splash image used by Android and headsets.
    /// </summary>
    public static class BrandingIconGenerator
    {
        // right half of the aircraft outline, nose at +Y, length 1 (mirrored for the left half)
        static readonly Vector2[] half =
        {
            new Vector2(0f, 0.50f), new Vector2(0.028f, 0.455f), new Vector2(0.042f, 0.36f), new Vector2(0.045f, 0.12f),
            new Vector2(0.47f, -0.035f), new Vector2(0.47f, -0.095f), new Vector2(0.045f, -0.025f), new Vector2(0.036f, -0.30f),
            new Vector2(0.165f, -0.405f), new Vector2(0.165f, -0.455f), new Vector2(0.03f, -0.43f), new Vector2(0f, -0.47f)
        };

        static Vector2[] Outline()
        {
            var pts = new Vector2[half.Length * 2 - 2];
            int k = 0;
            for (int i = 0; i < half.Length; i++) pts[k++] = half[i];
            for (int i = half.Length - 2; i > 0; i--) pts[k++] = new Vector2(-half[i].x, half[i].y);
            return pts;
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }

        /// <summary>Loading icon, white-on-transparent tinted with <paramref name="color"/>.</summary>
        public static Texture2D Icon(Color color, int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            var plane = Outline();
            float c = size * 0.5f, R = size * 0.39f, stroke = size * 0.022f;
            float planeLen = size * 0.24f;
            const float trail = 300f;                      // degrees of fading trail behind the aircraft
            Vector2 head = new Vector2(c, c + R);          // aircraft at the top, flying clockwise (towards +X)
            const int ss = 4;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float fx = x + (sx + 0.5f) / ss, fy = y + (sy + 0.5f) / ss;
                            float dx = fx - c, dy = fy - c, r = Mathf.Sqrt(dx * dx + dy * dy);
                            float s = 0;
                            // ring trail: angle measured anticlockwise from the top (behind a clockwise flyer)
                            float ang = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - 90f, 360f);
                            float gap = planeLen * 0.62f / R * Mathf.Rad2Deg;   // keep the ring clear of the aircraft
                            if (Mathf.Abs(r - R) < stroke * 0.5f && ang > gap && ang < trail)
                                s = Mathf.Pow(1f - (ang - gap) / (trail - gap), 1.6f) * 0.95f;
                            // aircraft: local frame, nose pointing +X
                            Vector2 q = new Vector2(fx - head.x, fy - head.y) / planeLen;
                            if (Inside(plane, new Vector2(-q.y, q.x))) s = 1f;
                            a += s;
                        }
                    a /= ss * ss;
                    px[y * size + x] = new Color(color.r, color.g, color.b, a * color.a);
                }
            tex.SetPixels(px); tex.Apply(false);
            return tex;
        }

        /// <summary>Static startup image for Android / headsets: background colour with the icon centred.</summary>
        public static Texture2D Splash(Color bg, Texture2D icon, int w = 1024, int h = 1024)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            // icon centred, aspect kept: at most a quarter of the short side high and half of it wide
            int s = Mathf.Min(w, h), iw = s / 4, ih = s / 4;
            if (icon != null)
            {
                float a = icon.width / (float)Mathf.Max(1, icon.height);
                if (a >= 1) { iw = Mathf.RoundToInt(Mathf.Min(s / 4f * a, s / 2f)); ih = Mathf.Max(1, Mathf.RoundToInt(iw / a)); }
                else { ih = s / 4; iw = Mathf.Max(1, Mathf.RoundToInt(ih * a)); }
            }
            int ox = (w - iw) / 2, oy = (h - ih) / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color col = bg;
                    if (icon != null && x >= ox && x < ox + iw && y >= oy && y < oy + ih)
                    {
                        var ic = icon.GetPixelBilinear((x - ox + 0.5f) / iw, (y - oy + 0.5f) / ih);
                        col = Color.Lerp(bg, new Color(ic.r, ic.g, ic.b, 1), ic.a);
                    }
                    col.a = 1; px[y * w + x] = col;
                }
            tex.SetPixels(px); tex.Apply(false);
            return tex;
        }

        /// <summary>Readable copy of a PNG / JPG file (the imported asset need not be readable). Null if it cannot be read.</summary>
        public static Texture2D LoadReadable(string path)
        {
            if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (t.LoadImage(System.IO.File.ReadAllBytes(path))) return t;
            Object.DestroyImmediate(t);
            return null;
        }

        /// <summary>Square image with the source centred, aspect kept, transparent padding (favicon).</summary>
        public static Texture2D FitSquare(Texture2D src, int s)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float a = src.width / (float)Mathf.Max(1, src.height);
            float w = a >= 1 ? s : s * a, h = a >= 1 ? s / a : s, ox = (s - w) / 2, oy = (s - h) / 2;
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f - ox) / w, v = (y + 0.5f - oy) / h;
                    px[y * s + x] = u < 0 || u > 1 || v < 0 || v > 1 ? Color.clear : src.GetPixelBilinear(u, v);
                }
            t.SetPixels(px); t.Apply(false);
            return t;
        }
    }
}
