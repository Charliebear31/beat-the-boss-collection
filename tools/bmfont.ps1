# BMFont (AngelCode text format) text renderer for the launcher art: draws text with one of BTB2's own EZ GUI
# fonts (work\btb2\export\...\Resources\font\full\*.txt + .png), so the collection menus use the game's lettering.
#   . .\bmfont.ps1;  New-BmText -Font <path to .txt> -Text 'SETTINGS' -Out x.png [-Scale 2] [-Tint 'FFFFFF'] [-Shadow]
Add-Type -AssemblyName System.Drawing
if (-not ('BmFontTool' -as [type])) {
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

public static class BmFontTool {
    class Ch { public int x, y, w, h, xo, yo, xa; }
    static int Val(string line, string key) {
        var m = Regex.Match(line, "\\b" + key + "=(-?\\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
    }
    // Renders `text` (one line) with the font at `scale`; rgb tint multiplies the glyphs (white fonts take any colour);
    // shadow adds BTB2's soft dark drop shadow under the glyphs. Returns the image size.
    public static int[] Render(string fontTxt, string text, float scale, string tintHex, bool shadow, float shadowAlpha, string outPath) {
        var lines = File.ReadAllLines(fontTxt);
        var chars = new Dictionary<int, Ch>();
        var kern = new Dictionary<long, int>();
        int lineH = 0, bas = 0;
        string page = null;
        foreach (var l in lines) {
            if (l.StartsWith("common ")) { lineH = Val(l, "lineHeight"); bas = Val(l, "base"); }
            else if (l.StartsWith("page ")) page = Regex.Match(l, "file=\"([^\"]+)\"").Groups[1].Value;
            else if (l.StartsWith("char ")) {
                chars[Val(l, "id")] = new Ch { x = Val(l, "x"), y = Val(l, "y"), w = Val(l, "width"), h = Val(l, "height"), xo = Val(l, "xoffset"), yo = Val(l, "yoffset"), xa = Val(l, "xadvance") };
            } else if (l.StartsWith("kerning ")) kern[((long)Val(l, "first") << 32) | (uint)Val(l, "second")] = Val(l, "amount");
        }
        var atlas = new Bitmap(Path.Combine(Path.GetDirectoryName(fontTxt), page));
        // Layout in font pixels.
        int pen = 0, minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        var placed = new List<int[]>();
        int prev = -1;
        foreach (char c in text) {
            Ch g;
            if (!chars.TryGetValue(c, out g)) { if (!chars.TryGetValue(' ', out g)) continue; }
            int k;
            if (prev >= 0 && kern.TryGetValue(((long)prev << 32) | (uint)c, out k)) pen += k;
            if (g.w > 0 && g.h > 0) {
                placed.Add(new[] { g.x, g.y, g.w, g.h, pen + g.xo, g.yo });
                minX = Math.Min(minX, pen + g.xo); maxX = Math.Max(maxX, pen + g.xo + g.w);
                minY = Math.Min(minY, g.yo); maxY = Math.Max(maxY, g.yo + g.h);
            }
            pen += g.xa;
            prev = c;
        }
        if (placed.Count == 0) { minX = 0; maxX = 1; minY = 0; maxY = 1; }
        int pad = (int)Math.Ceiling(6 * scale);
        int sh = shadow ? (int)Math.Ceiling(4 * scale) : 0;
        int W = (int)Math.Ceiling((maxX - minX) * scale) + 2 * pad;
        int H = (int)Math.Ceiling((maxY - minY) * scale) + 2 * pad + sh;
        var glyphs = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(glyphs)) {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            foreach (var p in placed) {
                var dst = new RectangleF(pad + (p[4] - minX) * scale, pad + (p[5] - minY) * scale, p[2] * scale, p[3] * scale);
                g.DrawImage(atlas, dst, new RectangleF(p[0], p[1], p[2], p[3]), GraphicsUnit.Pixel);
            }
        }
        atlas.Dispose();
        Color tint = ColorTranslator.FromHtml("#" + tintHex);
        var outB = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        // Shadow: the glyph alpha, darkened, offset down and blurred a little.
        if (shadow) {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
                int sum = 0, n = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
                    int sx = x + dx, sy = y - sh + dy;
                    if (sx >= 0 && sy >= 0 && sx < W && sy < H) { sum += glyphs.GetPixel(sx, sy).A; n++; }
                }
                int a = n > 0 ? (int)(sum / n * shadowAlpha) : 0;
                if (a > 0) outB.SetPixel(x, y, Color.FromArgb(a, 0, 0, 0));
            }
        }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
            var s = glyphs.GetPixel(x, y);
            if (s.A == 0) continue;
            var c = Color.FromArgb(s.A, s.R * tint.R / 255, s.G * tint.G / 255, s.B * tint.B / 255);
            var d = outB.GetPixel(x, y);
            float sa = c.A / 255f, da = d.A / 255f, oa = sa + da * (1 - sa);
            Func<int, int, int> mix = (cs, ds) => oa <= 0 ? 0 : (int)Math.Round((cs * sa + ds * da * (1 - sa)) / oa);
            outB.SetPixel(x, y, Color.FromArgb((int)Math.Round(oa * 255), mix(c.R, d.R), mix(c.G, d.G), mix(c.B, d.B)));
        }
        glyphs.Dispose();
        outB.Save(outPath, ImageFormat.Png);
        outB.Dispose();
        return new[] { W, H };
    }
}
'@
}

function New-BmText([string]$Font, [string]$Text, [string]$Out, [float]$Scale = 1, [string]$Tint = 'FFFFFF', [switch]$Shadow, [float]$ShadowAlpha = 0.45) {
    [void][BmFontTool]::Render($Font, $Text, $Scale, $Tint, [bool]$Shadow, $ShadowAlpha, $Out)
}
