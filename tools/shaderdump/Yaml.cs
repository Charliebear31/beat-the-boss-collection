// Minimal block-YAML reader for AssetRipper's Unity YAML (maps, lists, "- - " nested lists, flow values kept
// as raw strings). Enough for Shader / Material assets; not a general YAML parser.
using System;
using System.Collections.Generic;
using System.Text;

public class YNode
{
    public string Scalar;                       // non-null for scalars
    public List<KeyValuePair<string, YNode>> Map; // non-null for maps
    public List<YNode> List;                    // non-null for lists

    public YNode this[string key]
    {
        get
        {
            if (Map == null) return null;
            foreach (var kv in Map) if (kv.Key == key) return kv.Value;
            return null;
        }
    }
    public YNode this[int i] => List != null && i < List.Count ? List[i] : null;
    public string S => Scalar ?? "";
    public int Count => List?.Count ?? Map?.Count ?? 0;
    public IEnumerable<YNode> Items => List ?? new List<YNode>();
}

public static class Yaml
{
    class Line { public int Col; public string Text; }

    // Returns one root node per "--- !u!" document.
    public static List<(string header, YNode node)> ParseDocs(string text)
    {
        var docs = new List<(string, YNode)>();
        var cur = new List<Line>();
        string header = null;
        foreach (var raw0 in text.Split('\n'))
        {
            var raw = raw0.TrimEnd('\r');
            if (raw.StartsWith("%")) continue;
            if (raw.StartsWith("--- "))
            {
                if (header != null) docs.Add((header, Parse(cur)));
                header = raw;
                cur = new List<Line>();
                continue;
            }
            if (raw.Trim().Length == 0) continue;
            int c = 0;
            while (c < raw.Length && raw[c] == ' ') c++;
            cur.Add(new Line { Col = c, Text = raw.Substring(c) });
        }
        if (header != null) docs.Add((header, Parse(cur)));
        return docs;
    }

    static YNode Parse(List<Line> lines)
    {
        int i = 0;
        if (lines.Count == 0) return new YNode { Scalar = "" };
        return Block(lines, ref i, lines[0].Col);
    }

    static bool IsDash(Line l) => l.Text == "-" || l.Text.StartsWith("- ");

    static int KeySplit(string t)
    {
        // "key: value" or "key:"; keys never start with '{' '[' or quote.
        if (t.Length == 0 || t[0] == '{' || t[0] == '[' || t[0] == '\'' || t[0] == '"') return -1;
        int p = t.IndexOf(": ", StringComparison.Ordinal);
        if (p > 0) return p;
        if (t.EndsWith(":")) return t.Length - 1;
        return -1;
    }

    static string Unquote(string v)
    {
        v = v.Trim();
        if (v.Length >= 2 && v[0] == '\'' && v[v.Length - 1] == '\'') return v.Substring(1, v.Length - 2).Replace("''", "'");
        if (v.Length >= 2 && v[0] == '"' && v[v.Length - 1] == '"') return v.Substring(1, v.Length - 2);
        return v;
    }

    static YNode Block(List<Line> L, ref int i, int col)
    {
        if (i >= L.Count) return new YNode { Scalar = "" };
        var l = L[i];
        if (IsDash(l)) return ListBlock(L, ref i, l.Col);
        if (KeySplit(l.Text) < 0)
        {
            i++;
            return new YNode { Scalar = Unquote(l.Text) };
        }
        return MapBlock(L, ref i, l.Col);
    }

    static YNode ListBlock(List<Line> L, ref int i, int col)
    {
        var n = new YNode { List = new List<YNode>() };
        while (i < L.Count && L[i].Col == col && IsDash(L[i]))
        {
            var l = L[i];
            if (l.Text == "-")
            {
                i++;
                if (i < L.Count && L[i].Col > col) n.List.Add(Block(L, ref i, L[i].Col));
                else n.List.Add(new YNode { Scalar = "" });
                continue;
            }
            // Strip the dash: content now starts at col + 2 on the same line.
            int sp = 2;
            while (sp < l.Text.Length && l.Text[sp] == ' ') sp++;
            L[i] = new Line { Col = col + sp, Text = l.Text.Substring(sp) };
            n.List.Add(Block(L, ref i, col + sp));
        }
        return n;
    }

    static YNode MapBlock(List<Line> L, ref int i, int col)
    {
        var n = new YNode { Map = new List<KeyValuePair<string, YNode>>() };
        while (i < L.Count && L[i].Col == col && !IsDash(L[i]))
        {
            var t = L[i].Text;
            int p = KeySplit(t);
            if (p < 0) break;
            string key = t.Substring(0, p);
            string val = p + 1 < t.Length ? t.Substring(p + 1).Trim() : "";
            i++;
            YNode child;
            if (val.Length > 0) child = new YNode { Scalar = Unquote(val) };
            else if (i < L.Count && L[i].Col > col) child = Block(L, ref i, L[i].Col);
            else if (i < L.Count && L[i].Col == col && IsDash(L[i])) child = ListBlock(L, ref i, col);
            else child = new YNode { Scalar = "" };
            n.Map.Add(new KeyValuePair<string, YNode>(key, child));
        }
        return n;
    }

    public static byte[] Hex(string h)
    {
        h = h.Trim();
        var b = new byte[h.Length / 2];
        for (int k = 0; k < b.Length; k++) b[k] = Convert.ToByte(h.Substring(k * 2, 2), 16);
        return b;
    }
    public static uint[] HexU32(string h)
    {
        var b = Hex(h);
        var r = new uint[b.Length / 4];
        for (int k = 0; k < r.Length; k++) r[k] = BitConverter.ToUInt32(b, k * 4);
        return r;
    }
    public static ushort[] HexU16(string h)
    {
        var b = Hex(h);
        var r = new ushort[b.Length / 2];
        for (int k = 0; k < r.Length; k++) r[k] = BitConverter.ToUInt16(b, k * 2);
        return r;
    }
}
