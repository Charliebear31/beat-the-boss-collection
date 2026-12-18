# Builds the launcher's per-game art from the user's images in btb\art (2026-12-16):
#   logoN.png  the game's title logo cut out of its cover/store image (btbN_cover.png), transparent outside
#              the logo's white outline: the game names in the launcher's list
#   artN.png   the game's background (btbN_bg.png, user-supplied) fitted to cover 1280x720; shown behind the
#              list while that game is hovered. Missing ones fall back (BTB1 office, the BTB2-4 covers).
# The logo is everything inside its box that the box edge cannot reach without crossing the white outline
# (flood fill over non-white pixels), minus small separate bits. Called by make-launcher-art.ps1.
param([Parameter(Mandatory = $true)][string]$Out)
$ErrorActionPreference = 'Stop'
$BTB = Split-Path -Parent $PSScriptRoot
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Collections.Generic;
public static class CoverTool {
    static int[] Read(Bitmap b) {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new int[b.Width * b.Height];
        System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px;
    }
    static Bitmap Write(int[] px, int w, int h) {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); return b;
    }
    static bool White(int c, int t) { return ((c >> 16) & 255) >= t && ((c >> 8) & 255) >= t && (c & 255) >= t; }
    // Mask (1 = logo) inside box rx,ry,rw,rh of the image.
    static byte[] Mask(int[] px, int w, int rx, int ry, int rw, int rh, int t) {
        var bg = new bool[rw * rh]; var q = new Queue<int>();
        Action<int, int> push = (x, y) => { int i = y * rw + x; if (bg[i] || White(px[(ry + y) * w + rx + x], t)) return; bg[i] = true; q.Enqueue(i); };
        for (int x = 0; x < rw; x++) { push(x, 0); push(x, rh - 1); }
        for (int y = 0; y < rh; y++) { push(0, y); push(rw - 1, y); }
        while (q.Count > 0) { int i = q.Dequeue(), x = i % rw, y = i / rw;
            if (x > 0) push(x - 1, y); if (x < rw - 1) push(x + 1, y); if (y > 0) push(x, y - 1); if (y < rh - 1) push(x, y + 1); }
        var m = new byte[rw * rh]; for (int i = 0; i < m.Length; i++) m[i] = (byte)(bg[i] ? 0 : 1);
        // Drop small separate bits (light fixtures, specks): keep pieces of 1500+ pixels.
        var seen = new bool[m.Length];
        for (int s0 = 0; s0 < m.Length; s0++) { if (m[s0] == 0 || seen[s0]) continue;
            var part = new List<int>(); var st = new Stack<int>(); st.Push(s0); seen[s0] = true;
            while (st.Count > 0) { int i = st.Pop(), x = i % rw, y = i / rw; part.Add(i);
                int[] nb = { x > 0 ? i - 1 : -1, x < rw - 1 ? i + 1 : -1, y > 0 ? i - rw : -1, y < rh - 1 ? i + rw : -1 };
                foreach (int j in nb) if (j >= 0 && m[j] == 1 && !seen[j]) { seen[j] = true; st.Push(j); } }
            if (part.Count < 500) foreach (int i in part) m[i] = 0; }
        return m;
    }
    public static void Logo(string src, string outPath, int rx, int ry, int rw, int rh, int t) {
        var img = new Bitmap(src); int w = img.Width; var px = Read(img); img.Dispose();
        var m = Mask(px, w, rx, ry, rw, rh, t);
        int x0 = rw, y0 = rh, x1 = 0, y1 = 0;
        for (int y = 0; y < rh; y++) for (int x = 0; x < rw; x++) if (m[y * rw + x] == 1) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
        int lw = x1 - x0 + 3, lh = y1 - y0 + 3; var lp = new int[lw * lh];
        for (int y = 0; y < lh; y++) for (int x = 0; x < lw; x++) {
            int sx = x0 + x - 1, sy = y0 + y - 1, s = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int ax = sx + dx, ay = sy + dy; if (ax >= 0 && ay >= 0 && ax < rw && ay < rh && m[ay * rw + ax] == 1) s++; }
            bool inside = sx >= 0 && sy >= 0 && sx < rw && sy < rh && m[sy * rw + sx] == 1;
            int a = inside ? 255 : s * 255 / 18; // soft 1px edge
            int c = px[(ry + Math.Max(0, Math.Min(rh - 1, sy))) * w + rx + Math.Max(0, Math.Min(rw - 1, sx))] & 0xFFFFFF;
            lp[y * lw + x] = (a << 24) | c;
        }
        var lb = Write(lp, lw, lh); lb.Save(outPath, ImageFormat.Png); lb.Dispose();
    }
    // Redraws a small / blurry logo in the style of the BTB4 logo (user request: "make the other text as good
    // as the btb4 text"): the letter shapes (coloured pixels) are traced, scaled up smoothly to innerH pixels
    // tall with crisp anti-aliased edges, filled with the reference logo's own vertical blue / red gradients,
    // and given a clean white outline of the reference's thickness.
    static float Sat(int c) { int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255; return Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)); }
    static float Ink(int c) { float a = ((c >> 24) & 255) / 255f; return a * Math.Max(0f, Math.Min(1f, (Sat(c) - 45f) / 70f)); }
    static float Red(int c) { int r = (c >> 16) & 255, b = c & 255; return Math.Max(0f, Math.Min(1f, (r - b) / 60f)); }
    const int BINS = 64;
    // Average colour per row band (over the ink's own height) of the blue (red=false) or red ink of an image.
    static float[,] Grad(int[] px, int w, int h, bool red) {
        int y0 = h, y1 = 0;
        for (int i = 0; i < px.Length; i++) if (Ink(px[i]) > 0.8f && (Red(px[i]) > 0.5f) == red) { y0 = Math.Min(y0, i / w); y1 = Math.Max(y1, i / w); }
        var acc = new float[BINS, 4];
        for (int i = 0; i < px.Length; i++) { int c = px[i]; if (Ink(c) <= 0.8f || (Red(c) > 0.5f) != red) continue;
            int bi = Math.Max(0, Math.Min(BINS - 1, (int)((i / w - y0) * (float)BINS / Math.Max(1, y1 - y0 + 1))));
            acc[bi, 0] += (c >> 16) & 255; acc[bi, 1] += (c >> 8) & 255; acc[bi, 2] += c & 255; acc[bi, 3] += 1; }
        var g = new float[BINS, 3]; int last = -1;
        for (int b = 0; b < BINS; b++) if (acc[b, 3] > 0) { for (int k = 0; k < 3; k++) g[b, k] = acc[b, k] / acc[b, 3]; if (last < 0) for (int q = 0; q < b; q++) for (int k = 0; k < 3; k++) g[q, k] = g[b, k]; last = b; }
            else if (last >= 0) for (int k = 0; k < 3; k++) g[b, k] = g[last, k];
        // Smooth the bands (few samples per band on thin numerals made stripes).
        for (int pass = 0; pass < 4; pass++) { var sm = new float[BINS, 3];
            for (int b = 0; b < BINS; b++) for (int k = 0; k < 3; k++) sm[b, k] = (g[Math.Max(0, b - 1), k] + 2 * g[b, k] + g[Math.Min(BINS - 1, b + 1), k]) / 4;
            g = sm; }
        return g;
    }
    static float Bil(float[] m, int w, int h, float x, float y) {
        x = Math.Max(0, Math.Min(w - 1.001f, x)); y = Math.Max(0, Math.Min(h - 1.001f, y));
        int ix = (int)x, iy = (int)y; float fx = x - ix, fy = y - iy;
        float a = m[iy * w + ix], b = m[iy * w + ix + 1], c = m[(iy + 1) * w + ix], d = m[(iy + 1) * w + ix + 1];
        return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
    }
    public static void Polish(string src, string refPath, string outPath, int innerH) {
        var rb = new Bitmap(refPath); int rw = rb.Width, rh = rb.Height; var rp = Read(rb); rb.Dispose();
        var blueG = Grad(rp, rw, rh, false); var redG = Grad(rp, rw, rh, true);
        // Reference outline thickness relative to its letter height (BTB4: outline / ink height).
        int ry0 = rh, ry1 = 0; for (int i = 0; i < rp.Length; i++) if (Ink(rp[i]) > 0.5f) { ry0 = Math.Min(ry0, i / rw); ry1 = Math.Max(ry1, i / rw); }
        float outlineK = 0.07f;
        var img = new Bitmap(src); int w = img.Width, h = img.Height; var px = Read(img); img.Dispose();
        // Ink and redness maps, lightly blurred so the scaled-up edge is smooth.
        var ink = new float[w * h]; var red = new float[w * h];
        for (int i = 0; i < px.Length; i++) { ink[i] = Ink(px[i]); red[i] = Red(px[i]) * ink[i]; }
        Func<float[], float[]> blur = m => { var o = new float[m.Length];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float sum = 0, n = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int ax = x + dx, ay = y + dy; if (ax < 0 || ay < 0 || ax >= w || ay >= h) continue; float k = (dx == 0 && dy == 0) ? 4 : (dx == 0 || dy == 0) ? 2 : 1; sum += m[ay * w + ax] * k; n += k; }
                o[y * w + x] = sum / n; } return o; };
        ink = blur(ink); red = blur(red);
        int x0 = w, y0 = h, x1 = 0, y1 = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (ink[y * w + x] > 0.5f) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
        float s = innerH / (float)(y1 - y0 + 1);
        int R = (int)Math.Round(outlineK * innerH), pad = R + 4;
        int ow = (int)((x1 - x0 + 1) * s) + 2 * pad, oh = innerH + 2 * pad;
        var cov = new float[ow * oh]; var rr = new float[ow * oh];
        for (int y = 0; y < oh; y++) for (int x = 0; x < ow; x++) {
            float sx = x0 + (x - pad + 0.5f) / s - 0.5f, sy = y0 + (y - pad + 0.5f) / s - 0.5f;
            float v = Bil(ink, w, h, sx, sy);
            // Crisp edge: about 1.5 output pixels of ramp around the 0.5 level.
            float edge = 0.5f / Math.Max(1f, s) * 1.5f;
            cov[y * ow + x] = Math.Max(0f, Math.Min(1f, (v - 0.5f) / (2 * edge) + 0.5f));
            rr[y * ow + x] = v > 0.05f ? Math.Max(0f, Math.Min(1f, Bil(red, w, h, sx, sy) / v)) : 0f;
        }
        // Distance (in output pixels) to the letters: two-pass chamfer.
        var dist = new float[ow * oh]; const float BIG = 1e6f;
        for (int i = 0; i < dist.Length; i++) dist[i] = cov[i] >= 0.5f ? 0f : BIG;
        for (int y = 0; y < oh; y++) for (int x = 0; x < ow; x++) { int i = y * ow + x; float d = dist[i];
            if (x > 0) d = Math.Min(d, dist[i - 1] + 1); if (y > 0) { d = Math.Min(d, dist[i - ow] + 1); if (x > 0) d = Math.Min(d, dist[i - ow - 1] + 1.4142f); if (x < ow - 1) d = Math.Min(d, dist[i - ow + 1] + 1.4142f); } dist[i] = d; }
        for (int y = oh - 1; y >= 0; y--) for (int x = ow - 1; x >= 0; x--) { int i = y * ow + x; float d = dist[i];
            if (x < ow - 1) d = Math.Min(d, dist[i + 1] + 1); if (y < oh - 1) { d = Math.Min(d, dist[i + ow] + 1); if (x < ow - 1) d = Math.Min(d, dist[i + ow + 1] + 1.4142f); if (x > 0) d = Math.Min(d, dist[i + ow - 1] + 1.4142f); } dist[i] = d; }
        // Gradient rows: blue over the blue letters' height, red over the red letters' height.
        int by0 = oh, by1 = 0, qy0 = oh, qy1 = 0;
        for (int i = 0; i < cov.Length; i++) if (cov[i] > 0.5f) { int y = i / ow; if (rr[i] > 0.5f) { qy0 = Math.Min(qy0, y); qy1 = Math.Max(qy1, y); } else { by0 = Math.Min(by0, y); by1 = Math.Max(by1, y); } }
        var op = new int[ow * oh];
        for (int y = 0; y < oh; y++) for (int x = 0; x < ow; x++) { int i = y * ow + x;
            float oa = Math.Max(0f, Math.Min(1f, R - dist[i] + 0.5f)), c = cov[i];
            float bf = Math.Max(0f, Math.Min(BINS - 1.001f, (y - by0) * (float)BINS / Math.Max(1, by1 - by0 + 1) - 0.5f));
            float qf = Math.Max(0f, Math.Min(BINS - 1.001f, (y - qy0) * (float)BINS / Math.Max(1, qy1 - qy0 + 1) - 0.5f));
            int bb = (int)bf, qb = (int)qf; float bt = bf - bb, qt = qf - qb;
            float t = rr[i]; float a = Math.Max(oa, c);
            int[] col = new int[3];
            for (int k = 0; k < 3; k++) {
                float bl = blueG[bb, k] * (1 - bt) + blueG[bb + 1, k] * bt, rl = redG[qb, k] * (1 - qt) + redG[qb + 1, k] * qt;
                float lc = bl * (1 - t) + rl * t; col[k] = Math.Max(0, Math.Min(255, (int)Math.Round(255 * (1 - c) + lc * c))); }
            op[i] = ((int)(a * 255) << 24) | (col[0] << 16) | (col[1] << 8) | col[2]; }
        var ob = Write(op, ow, oh); ob.Save(outPath, ImageFormat.Png); ob.Dispose();
    }
    // Fits the whole of src into 1280x720 (nothing cut off, user request); a picture of another shape is
    // centred and its edge rows / columns are stretched out to fill the rest of the screen.
    // Backgrounds are 1920x1080: full quality in big / fullscreen windows (drawn at the 1280x720 canvas size).
    const int OW = 1920, OH = 1080;
    public static void Fit(string src, string outPath) {
        var img = new Bitmap(src); int w = img.Width, h = img.Height;
        var o = new Bitmap(OW, OH); var gr = Graphics.FromImage(o);
        gr.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; gr.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        float s = Math.Min((float)OW / w, (float)OH / h); int dw = (int)Math.Round(w * s), dh = (int)Math.Round(h * s);
        int dx = (OW - dw) / 2, dy = (OH - dh) / 2;
        if (dx > 0) {
            gr.DrawImage(img, new Rectangle(0, 0, dx + 2, OH), new Rectangle(0, 0, 4, h), GraphicsUnit.Pixel);
            gr.DrawImage(img, new Rectangle(dx + dw - 2, 0, OW - dx - dw + 2, OH), new Rectangle(w - 4, 0, 4, h), GraphicsUnit.Pixel);
        }
        if (dy > 0) {
            gr.DrawImage(img, new Rectangle(0, 0, OW, dy + 2), new Rectangle(0, 0, w, 4), GraphicsUnit.Pixel);
            gr.DrawImage(img, new Rectangle(0, dy + dh - 2, OW, OH - dy - dh + 2), new Rectangle(0, h - 4, w, 4), GraphicsUnit.Pixel);
        }
        gr.DrawImage(img, new Rectangle(dx, dy, dw, dh), new Rectangle(0, 0, w, h), GraphicsUnit.Pixel);
        gr.Dispose(); img.Dispose(); o.Save(outPath, ImageFormat.Png); o.Dispose();
    }
}
'@
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$art = Join-Path $BTB 'art'
# cover image, logo box (x, y, w, h), white threshold
$logos = @(
    @('btb1_cover.png', 20, 160, 488, 100, 236),
    @('btb2_cover.png', 335, 345, 365, 80, 236),
    @('btb3_cover.png', 250, 45, 790, 135, 236),
    @('btb4_cover.png', 185, 8, 665, 145, 236)
)
$fallback = @((Join-Path $BTB 'work\btb1\export\ExportedProject\Assets\Texture2D\officeJoe.png'), (Join-Path $art 'btb2_cover.png'), (Join-Path $art 'btb3_cover.png'), (Join-Path $art 'btb4_cover.png'))
for ($i = 0; $i -lt 4; $i++) {
    $g = $logos[$i]
    [CoverTool]::Logo((Join-Path $art $g[0]), (Join-Path $Out "logo$($i+1).png"), $g[1], $g[2], $g[3], $g[4], $g[5])
    $bg = Join-Path $art "btb$($i+1)_bg.png"
    if (-not (Test-Path -LiteralPath $bg)) { $bg = $fallback[$i] }
    [CoverTool]::Fit($bg, (Join-Path $Out "art$($i+1).png"))
}
# Logos 1-3 redrawn in the BTB4 logo's style and size (their sources are small or soft); BTB4 stays as cut.
for ($i = 1; $i -le 3; $i++) {
    $p = Join-Path $Out "logo$i.png"
    [CoverTool]::Polish($p, (Join-Path $Out 'logo4.png'), $p, 220)
}
# shade.png: black, 80% on the left fading to clear at 60% of the width (behind the game list).
$sh = New-Object Drawing.Bitmap 256, 4
for ($x = 0; $x -lt 256; $x++) { $k = [Math]::Max(0.0, 1.0 - $x / 154.0); $a = [int](205 * $k * $k * (3 - 2 * $k)); for ($y = 0; $y -lt 4; $y++) { $sh.SetPixel($x, $y, [Drawing.Color]::FromArgb($a, 0, 0, 0)) } }
$sh.Save((Join-Path $Out 'shade.png'), [Drawing.Imaging.ImageFormat]::Png); $sh.Dispose()
"covers: logo1-4 + art1-4 + shade in $Out"
