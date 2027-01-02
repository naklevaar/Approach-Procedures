using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CustomBranding.EditorTools
{
    /// <summary>
    /// Minimal GIF87a/89a decoder (LZW, local/global palettes, transparency, interlacing, all disposal modes).
    /// Decodes frame by frame into one full-size canvas and writes each finished frame, downscaled, straight
    /// into a sprite sheet, so even long GIFs never hold all full-size frames in memory.
    /// </summary>
    public static class GifDecoder
    {
        public class Result
        {
            public Texture2D sheet;
            public int frames, columns, rows, frameW, frameH, srcW, srcH;
            public float[] delays;
            public float duration;
            public string warning;
        }

        public static bool IsGif(byte[] d) => d != null && d.Length > 13 && d[0] == 'G' && d[1] == 'I' && d[2] == 'F';

        /// <summary>Counts frames and reads the size without decoding pixels.</summary>
        public static void Scan(byte[] d, out int w, out int h, out int frames)
        {
            w = d[6] | d[7] << 8; h = d[8] | d[9] << 8; frames = 0;
            int p = 13; if ((d[10] & 0x80) != 0) p += 3 * (1 << ((d[10] & 7) + 1));
            while (p < d.Length)
            {
                byte b = d[p++];
                if (b == 0x3B) break;
                if (b == 0x21) { p++; p = SkipBlocks(d, p); continue; }
                if (b == 0x2C)
                {
                    frames++;
                    byte flags = d[p + 8]; p += 9;
                    if ((flags & 0x80) != 0) p += 3 * (1 << ((flags & 7) + 1));
                    p++; p = SkipBlocks(d, p); continue;
                }
                break; // corrupt trailer: stop at what we have
            }
        }

        static int SkipBlocks(byte[] d, int p) { while (p < d.Length) { int n = d[p++]; if (n == 0) break; p += n; } return p; }

        public static Result Decode(byte[] d, int maxFrameSize, int maxSheet)
        {
            if (!IsGif(d)) throw new Exception("Not a GIF file.");
            Scan(d, out int W, out int H, out int count);
            if (W <= 0 || H <= 0 || count == 0) throw new Exception("GIF has no frames.");

            var res = new Result { srcW = W, srcH = H, frames = count };
            // frame size in the sheet: as large as allowed while the whole sheet fits in maxSheet x maxSheet
            int cols = Mathf.CeilToInt(Mathf.Sqrt(count * (float)H / W));
            cols = Mathf.Clamp(cols, 1, count);
            int rows = Mathf.CeilToInt(count / (float)cols);
            float scale = Mathf.Min(1f, maxFrameSize / (float)Mathf.Max(W, H));
            scale = Mathf.Min(scale, maxSheet / (float)(cols * W), maxSheet / (float)(rows * H));
            int fw = Mathf.Max(1, Mathf.FloorToInt(W * scale)), fh = Mathf.Max(1, Mathf.FloorToInt(H * scale));
            if (scale < 0.5f) res.warning = $"The GIF has {count} frames at {W}x{H}; frames are stored at {fw}x{fh} to keep the build small.";
            res.columns = cols; res.rows = rows; res.frameW = fw; res.frameH = fh;
            var sheetPx = new Color32[cols * fw * rows * fh];
            var delays = new List<float>();

            var canvas = new Color32[W * H];
            Color32[] previous = null;
            Color32[] gct = null;
            int bgIndex = d[11];
            int p = 13;
            if ((d[10] & 0x80) != 0) { gct = ReadPalette(d, p, 1 << ((d[10] & 7) + 1)); p += 3 * gct.Length; }

            int disposal = 0, transparent = -1; float delay = 0.1f; int frame = 0;
            while (p < d.Length && frame < count)
            {
                byte b = d[p++];
                if (b == 0x3B) break;
                if (b == 0x21)
                {
                    byte label = d[p++];
                    if (label == 0xF9 && d[p] >= 4)
                    {
                        byte packed = d[p + 1];
                        disposal = (packed >> 2) & 7;
                        int cs = d[p + 2] | d[p + 3] << 8;
                        delay = cs <= 1 ? 0.1f : cs / 100f;     // browsers treat 0/1 cs as 100 ms
                        transparent = (packed & 1) != 0 ? d[p + 4] : -1;
                    }
                    p = SkipBlocks(d, p);
                    continue;
                }
                if (b != 0x2C) break;

                int ix = d[p] | d[p + 1] << 8, iy = d[p + 2] | d[p + 3] << 8, iw = d[p + 4] | d[p + 5] << 8, ih = d[p + 6] | d[p + 7] << 8;
                byte flags = d[p + 8]; p += 9;
                bool interlaced = (flags & 0x40) != 0;
                Color32[] pal = gct;
                if ((flags & 0x80) != 0) { pal = ReadPalette(d, p, 1 << ((flags & 7) + 1)); p += 3 * pal.Length; }
                if (pal == null) pal = GreyPalette();
                int minCode = d[p++];
                var data = new List<byte>(iw * ih / 2 + 16);
                while (p < d.Length) { int n = d[p++]; if (n == 0) break; for (int i = 0; i < n && p + i < d.Length; i++) data.Add(d[p + i]); p += n; }

                if (disposal == 3) previous = (Color32[])canvas.Clone();
                var idx = Lzw(data, minCode, iw * ih);
                for (int r = 0; r < ih; r++)
                {
                    int row = interlaced ? InterlacedRow(r, ih) : r;
                    int y = iy + row; if (y >= H) continue;
                    for (int c = 0; c < iw; c++)
                    {
                        int x = ix + c; if (x >= W) continue;
                        int ci = idx[r * iw + c];
                        if (ci == transparent || ci >= pal.Length) continue;
                        canvas[y * W + x] = pal[ci];
                    }
                }

                Blit(canvas, W, H, sheetPx, cols * fw, (frame % cols) * fw, (rows - 1 - frame / cols) * fh, fw, fh);
                delays.Add(delay);
                frame++;

                // disposal before the next frame
                if (disposal == 2) { for (int y = iy; y < Mathf.Min(H, iy + ih); y++) for (int x = ix; x < Mathf.Min(W, ix + iw); x++) canvas[y * W + x] = new Color32(0, 0, 0, 0); }
                else if (disposal == 3 && previous != null) canvas = previous;
                disposal = 0; transparent = -1; delay = 0.1f;
            }

            res.frames = frame;
            res.delays = delays.ToArray();
            foreach (var x in res.delays) res.duration += x;
            var tex = new Texture2D(cols * fw, rows * fh, TextureFormat.RGBA32, false);
            tex.SetPixels32(sheetPx); tex.Apply(false);
            res.sheet = tex;
            return res;
        }

        static Color32[] ReadPalette(byte[] d, int p, int n)
        {
            var c = new Color32[n];
            for (int i = 0; i < n && p + i * 3 + 2 < d.Length; i++) c[i] = new Color32(d[p + i * 3], d[p + i * 3 + 1], d[p + i * 3 + 2], 255);
            return c;
        }

        static Color32[] GreyPalette() { var c = new Color32[256]; for (int i = 0; i < 256; i++) c[i] = new Color32((byte)i, (byte)i, (byte)i, 255); return c; }

        static int InterlacedRow(int r, int h)
        {
            int n1 = (h + 7) / 8, n2 = (h + 3) / 8, n3 = (h + 1) / 4;
            if (r < n1) return r * 8;
            r -= n1; if (r < n2) return 4 + r * 8;
            r -= n2; if (r < n3) return 2 + r * 4;
            r -= n3; return 1 + r * 2;
        }

        static byte[] Lzw(List<byte> data, int minCode, int pixels)
        {
            var output = new byte[pixels];
            int clear = 1 << minCode, eoi = clear + 1;
            var prefix = new short[4096]; var suffix = new byte[4096]; var stack = new byte[4097];
            for (int i = 0; i < clear; i++) { prefix[i] = -1; suffix[i] = (byte)i; }
            int codeSize = minCode + 1, mask = (1 << codeSize) - 1, avail = clear + 2, old = -1, first = 0;
            int bits = 0, acc = 0, op = 0, bp = 0;
            while (op < pixels)
            {
                while (bits < codeSize) { if (bp >= data.Count) return output; acc |= data[bp++] << bits; bits += 8; }
                int code = acc & mask; acc >>= codeSize; bits -= codeSize;
                if (code == clear) { codeSize = minCode + 1; mask = (1 << codeSize) - 1; avail = clear + 2; old = -1; continue; }
                if (code == eoi) break;
                if (old == -1) { output[op++] = suffix[code]; old = code; first = code; continue; }
                int inCode = code, sp = 0;
                if (code >= avail) { stack[sp++] = (byte)first; code = old; }
                while (code >= clear) { if (code >= 4096 || sp >= 4096) return output; stack[sp++] = suffix[code]; code = prefix[code]; }
                first = suffix[code]; stack[sp++] = (byte)first;
                if (avail < 4096) { prefix[avail] = (short)old; suffix[avail] = (byte)first; avail++; if ((avail & mask) == 0 && avail < 4096) { codeSize++; mask = (1 << codeSize) - 1; } }
                old = inCode;
                while (sp > 0 && op < pixels) output[op++] = stack[--sp];
            }
            return output;
        }

        // box-filtered downscale of the (top-down) GIF canvas into the (bottom-up) sheet cell
        static void Blit(Color32[] src, int W, int H, Color32[] dst, int dstW, int ox, int oy, int fw, int fh)
        {
            float sx = W / (float)fw, sy = H / (float)fh;
            for (int y = 0; y < fh; y++)
            {
                int y0 = (int)(y * sy), y1 = Mathf.Max(y0 + 1, (int)((y + 1) * sy));
                for (int x = 0; x < fw; x++)
                {
                    int x0 = (int)(x * sx), x1 = Mathf.Max(x0 + 1, (int)((x + 1) * sx));
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int yy = y0; yy < y1 && yy < H; yy++)
                        for (int xx = x0; xx < x1 && xx < W; xx++)
                        { var c = src[yy * W + xx]; r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; n++; }
                    var o = a > 0 ? new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / Mathf.Max(1, n))) : new Color32(0, 0, 0, 0);
                    dst[(oy + (fh - 1 - y)) * dstW + ox + x] = o;
                }
            }
        }

        public static byte[] ReadFile(string path) => File.ReadAllBytes(path);
    }
}
