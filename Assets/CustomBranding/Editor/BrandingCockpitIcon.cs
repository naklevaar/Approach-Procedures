using UnityEditor;
using UnityEngine;

namespace CustomBranding.EditorTools
{
    /// <summary>
    /// Builds the layers of the animated "cockpit" loading icon around the user's emblem (e.g. a wing logo):
    /// a dark rounded-square plate, a compass ring with markings (turns slowly), a progress arc in the emblem colour,
    /// a small aircraft with a dotted trail (orbits), the emblem and a soft glow behind it (pulses).
    /// All layers are the same square size and are stacked on top of each other.
    /// </summary>
    public static class BrandingCockpitIcon
    {
        public const float RingRadius = 0.385f, FlightRadius = 0.285f;
        public static readonly string[] Names = { "plate", "ring", "arc", "glow", "emblem", "flight" };

        public class Layers
        {
            public Texture2D plate, ring, arc, glow, emblem, flight;
            public Color tint;
            public Texture2D[] All => new[] { plate, ring, arc, glow, emblem, flight };
            public void Destroy() { foreach (var t in All) if (t != null) Object.DestroyImmediate(t); }
        }

        /// <param name="emblem">readable emblem image (transparent background), or null</param>
        public static Layers Build(Texture2D emblem, int s)
        {
            var L = new Layers { tint = emblem != null ? MainColour(emblem) : new Color(0.89f, 0.22f, 0.24f) };
            float c = s * 0.5f, R = s * RingRadius;

            // plate: rounded square, soft vertical gradient, faint light edge
            L.plate = Make(s, (x, y) =>
            {
                float d = RoundRectDist(x + 0.5f - c, y + 0.5f - c, c, s * 0.22f);
                float a = Mathf.Clamp01(0.5f - d);
                if (a <= 0) return Color.clear;
                float v = (y + 0.5f) / s;
                var col = Color.Lerp(new Color32(20, 21, 23, 255), new Color32(38, 40, 43, 255), v);
                col = Color.Lerp(col, new Color(1, 1, 1), Mathf.Clamp01(1f - Mathf.Abs(d + s * 0.006f) / (s * 0.004f)) * 0.06f);
                col.a = a; return col;
            });

            // compass ring with 4 cardinal marks and small marks every 30 degrees
            var ringCol = new Color32(112, 117, 124, 255);
            L.ring = Make(s, (x, y) =>
            {
                float px = x + 0.5f - c, py = y + 0.5f - c, r = Mathf.Sqrt(px * px + py * py);
                float a = Mathf.Clamp01(s * 0.0045f + 0.5f - Mathf.Abs(r - R));
                for (int k = 0; k < 12; k++)
                {
                    float ang = k * 30f * Mathf.Deg2Rad, dx = Mathf.Sin(ang), dy = Mathf.Cos(ang);
                    bool major = k % 3 == 0;
                    float len = major ? s * 0.04f : s * 0.016f, w = major ? s * 0.0055f : s * 0.004f;
                    var p0 = new Vector2(dx, dy) * (R - s * 0.012f); var p1 = new Vector2(dx, dy) * (R - s * 0.012f - len);
                    float d = SegDist(new Vector2(px, py), p0, p1) - w;
                    a = Mathf.Max(a, Mathf.Clamp01(0.5f - d) * (major ? 1f : 0.6f));
                }
                return a <= 0 ? Color.clear : new Color(ringCol.r / 255f, ringCol.g / 255f, ringCol.b / 255f, a);
            });

            // progress arc: a full ring in the emblem colour (the app reveals it clockwise from the top)
            L.arc = Make(s, (x, y) =>
            {
                float px = x + 0.5f - c, py = y + 0.5f - c, r = Mathf.Sqrt(px * px + py * py);
                float a = Mathf.Clamp01(s * 0.0075f + 0.5f - Mathf.Abs(r - R));
                return a <= 0 ? Color.clear : new Color(L.tint.r, L.tint.g, L.tint.b, a);
            });

            // emblem fitted in the middle (69% of the icon), and its glow
            L.emblem = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var ep = new Color[s * s];
            if (emblem != null)
            {
                float box = s * 0.69f, ea = emblem.width / (float)emblem.height;
                float ew = ea >= 1 ? box : box * ea, eh = ea >= 1 ? box / ea : box, ox = c - ew / 2, oy = c - eh / 2;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float u = (x + 0.5f - ox) / ew, v = (y + 0.5f - oy) / eh;
                        ep[y * s + x] = u < 0 || u > 1 || v < 0 || v > 1 ? Color.clear : emblem.GetPixelBilinear(u, v);
                    }
            }
            L.emblem.SetPixels(ep); L.emblem.Apply(false);
            L.glow = Glow(ep, s, L.tint);

            // aircraft at the top of its orbit, heading clockwise, with a fading dotted trail behind it
            var plane = PlaneOutline();
            var head = new Vector2(c, c + s * FlightRadius);
            float plen = s * 0.13f;
            var planeCol = new Color(0.87f, 0.89f, 0.91f);
            L.flight = Make(s, (x, y) =>
            {
                float a = 0;
                const int ss = 3;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float fx = x + (sx + 0.5f) / ss, fy = y + (sy + 0.5f) / ss;
                        var q = new Vector2(fx - head.x, fy - head.y) / plen;
                        if (Inside(plane, new Vector2(-q.y, q.x))) a += 1;
                    }
                a /= ss * ss;
                for (int k = 0; k < 6; k++)
                {
                    float ang = (15f + k * 8f) * Mathf.Deg2Rad;            // behind the aircraft (anticlockwise)
                    var p = new Vector2(c - s * FlightRadius * Mathf.Sin(ang), c + s * FlightRadius * Mathf.Cos(ang));
                    float rad = s * Mathf.Lerp(0.0085f, 0.0035f, k / 5f), d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), p) - rad;
                    a = Mathf.Max(a, Mathf.Clamp01(0.5f - d) * Mathf.Lerp(0.85f, 0.25f, k / 5f));
                }
                return a <= 0 ? Color.clear : new Color(planeCol.r, planeCol.g, planeCol.b, a);
            });
            return L;
        }

        /// <summary>Average colour of the solid pixels: the arc and glow match the emblem.</summary>
        public static Color MainColour(Texture2D t)
        {
            var px = t.GetPixels(); Vector3 acc = Vector3.zero; int n = 0;
            for (int i = 0; i < px.Length; i += 3) if (px[i].a > 0.9f) { acc += new Vector3(px[i].r, px[i].g, px[i].b); n++; }
            if (n == 0) return new Color(0.89f, 0.22f, 0.24f);
            acc /= n; return new Color(acc.x, acc.y, acc.z, 1);
        }

        static Texture2D Glow(Color[] emblem, int s, Color tint)
        {
            // blurred emblem silhouette (blur on a quarter-size grid, three box passes)
            int g = s / 4; var a = new float[g * g];
            for (int y = 0; y < g; y++) for (int x = 0; x < g; x++)
                {
                    float m = 0; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) m += emblem[(y * 4 + j) * s + x * 4 + i].a;
                    a[y * g + x] = m / 16f;
                }
            int r = Mathf.Max(1, g / 40);
            for (int pass = 0; pass < 3; pass++) { a = Box(a, g, r, true); a = Box(a, g, r, false); }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f) / 4f - 0.5f, v = (y + 0.5f) / 4f - 0.5f;
                    int x0 = Mathf.Clamp((int)u, 0, g - 1), y0 = Mathf.Clamp((int)v, 0, g - 1), x1 = Mathf.Min(x0 + 1, g - 1), y1 = Mathf.Min(y0 + 1, g - 1);
                    float fx = Mathf.Clamp01(u - x0), fy = Mathf.Clamp01(v - y0);
                    float val = Mathf.Lerp(Mathf.Lerp(a[y0 * g + x0], a[y0 * g + x1], fx), Mathf.Lerp(a[y1 * g + x0], a[y1 * g + x1], fx), fy);
                    px[y * s + x] = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(val * 1.4f));
                }
            tex.SetPixels(px); tex.Apply(false);
            return tex;
        }

        static float[] Box(float[] src, int g, int r, bool horizontal)
        {
            var dst = new float[src.Length];
            for (int y = 0; y < g; y++) for (int x = 0; x < g; x++)
                {
                    float sum = 0; int n = 0;
                    for (int k = -r; k <= r; k++)
                    {
                        int xx = horizontal ? x + k : x, yy = horizontal ? y : y + k;
                        if (xx < 0 || yy < 0 || xx >= g || yy >= g) continue;
                        sum += src[yy * g + xx]; n++;
                    }
                    dst[y * g + x] = sum / n;
                }
            return dst;
        }

        static Texture2D Make(int s, System.Func<int, int, Color> f)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) px[y * s + x] = f(x, y);
            t.SetPixels(px); t.Apply(false);
            return t;
        }

        static float RoundRectDist(float x, float y, float half, float rad)
        {
            float qx = Mathf.Abs(x) - (half - rad), qy = Mathf.Abs(y) - (half - rad);
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - rad;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        // top-view airliner outline, nose at +Y, length 1 (same silhouette as the generated loading icon)
        static readonly Vector2[] half =
        {
            new Vector2(0f, 0.50f), new Vector2(0.028f, 0.455f), new Vector2(0.042f, 0.36f), new Vector2(0.045f, 0.12f),
            new Vector2(0.47f, -0.035f), new Vector2(0.47f, -0.095f), new Vector2(0.045f, -0.025f), new Vector2(0.036f, -0.30f),
            new Vector2(0.165f, -0.405f), new Vector2(0.165f, -0.455f), new Vector2(0.03f, -0.43f), new Vector2(0f, -0.47f)
        };

        static Vector2[] PlaneOutline()
        {
            var pts = new Vector2[half.Length * 2 - 2]; int k = 0;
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

        /// <summary>Editor preview (IMGUI) of the animated icon; <paramref name="done"/> 0..1 blends to the final icon.</summary>
        public static void Draw(Rect r, Layers L, Texture finalIcon, float t, float progress, float done, float alpha)
        {
            if (L == null) return;
            var keep = GUI.color; var m = GUI.matrix;
            float anim = alpha * (1 - done);
            GUI.color = new Color(1, 1, 1, anim);
            GUI.DrawTexture(r, L.plate);
            GUIUtility.RotateAroundPivot(t * 4f, r.center); GUI.DrawTexture(r, L.ring); GUI.matrix = m;
            // progress arc, clockwise from the top
            if (progress > 0.001f && anim > 0)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(96 * progress));
                var pts = new Vector3[n + 1]; float rad = r.width * RingRadius;
                for (int i = 0; i <= n; i++) { float a = progress * i / n * Mathf.PI * 2; pts[i] = new Vector3(r.center.x + Mathf.Sin(a) * rad, r.center.y - Mathf.Cos(a) * rad, 0); }
                Handles.color = new Color(L.tint.r, L.tint.g, L.tint.b, anim);
                Handles.DrawAAPolyLine(Mathf.Max(2f, r.width * 0.016f), pts);
            }
            GUI.color = new Color(1, 1, 1, anim * (0.45f + 0.3f * Mathf.Sin(t * 2.4f)));
            GUI.DrawTexture(r, L.glow);
            GUI.color = new Color(1, 1, 1, anim);
            GUI.DrawTexture(r, L.emblem);
            GUIUtility.RotateAroundPivot(t * 30f, r.center); GUI.DrawTexture(r, L.flight); GUI.matrix = m;
            if (done > 0 && finalIcon != null) { GUI.color = new Color(1, 1, 1, alpha * done); GUI.DrawTexture(r, finalIcon, ScaleMode.ScaleToFit); }
            GUI.color = keep;
        }
    }
}
