using System.Globalization;
using System.Text;

namespace Skelgen;

public static class Names
{
    static readonly HashSet<string> Keywords = new()
    {
        "as", "break", "const", "continue", "crate", "else", "enum", "extern", "false", "fn", "for", "if", "impl", "in",
        "let", "loop", "match", "mod", "move", "mut", "pub", "ref", "return", "self", "Self", "static", "struct", "super",
        "trait", "true", "type", "unsafe", "use", "where", "while", "async", "await", "dyn", "abstract", "become", "box",
        "do", "final", "macro", "override", "priv", "typeof", "unsized", "virtual", "yield", "try", "gen", "union",
    };

    /// Rust prelude / std names a game type must not shadow (they get a `Cs` prefix).
    public static readonly HashSet<string> PreludeTypes = new()
    {
        "Option", "Some", "None", "Result", "Ok", "Err", "Vec", "String", "Box", "Rc", "Gc", "Default", "Clone", "Copy",
        "Send", "Sync", "Sized", "Drop", "Fn", "FnMut", "FnOnce", "Iterator", "ToString", "From", "Into", "Any", "Self",
        "PartialEq", "Eq", "Hash", "Debug", "Ord", "PartialOrd", "AsRef", "AsMut", "Extend", "IntoIterator",
    };

    /// C# identifier -> snake_case Rust identifier (keywords get a trailing `_`).
    public static string Snake(string s)
    {
        s = s.TrimStart('@');
        var sb = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (char.IsUpper(c))
            {
                bool prevLowerOrDigit = i > 0 && (char.IsLower(s[i - 1]) || (char.IsDigit(s[i - 1]) && i + 1 < s.Length && char.IsLower(s[i + 1])));
                bool prevUpperNextLower = i > 0 && char.IsUpper(s[i - 1]) && i + 1 < s.Length && char.IsLower(s[i + 1]);
                if ((prevLowerOrDigit || prevUpperNextLower) && sb.Length > 0 && sb[^1] != '_') sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            else if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
            else sb.Append('_');
        }
        var r = sb.ToString();
        if (r.Length == 0) r = "_";
        if (char.IsDigit(r[0])) r = "_" + r;
        return Esc(r);
    }

    public static string Upper(string s)
    {
        var u = Snake(s).TrimEnd('_').ToUpperInvariant();
        if (u.Length == 0) u = "_";
        return u;
    }

    public static string Esc(string id)
    {
        id = id.TrimStart('@');
        if (Keywords.Contains(id)) return id + "_";
        return id;
    }

    /// A Rust identifier for a C# type/variant name (keeps case).
    public static string TypeIdent(string s)
    {
        s = s.TrimStart('@');
        var sb = new StringBuilder();
        foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
        var r = sb.ToString();
        if (Keywords.Contains(r)) r += "_";
        return r;
    }

    public static string ModName(string fileNoExt)
    {
        var m = Snake(fileNoExt.Replace('.', '_'));
        while (m.Contains("__")) m = m.Replace("__", "_");
        m = m.Trim('_');
        if (m.Length == 0 || char.IsDigit(m[0])) m = "m_" + m;
        if (Keywords.Contains(m) || m == "game" || m == "unity_compat" || m == "registry" || m == "fs_json") m += "_";
        return m;
    }

    public static string StrLit(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (var r in s.EnumerateRunes())
        {
            int v = r.Value;
            switch (v)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case 0: sb.Append("\\0"); break;
                default:
                    if (v < 0x20 || v > 0x7e) sb.Append("\\u{").Append(v.ToString("x")).Append('}');
                    else sb.Append((char)v);
                    break;
            }
        }
        return sb.Append('"').ToString();
    }

    public static string CharLit(char c)
    {
        if (char.IsSurrogate(c)) return "'\\u{fffd}'";
        return c switch
        {
            '\\' => "'\\\\'",
            '\'' => "'\\''",
            '\n' => "'\\n'",
            '\r' => "'\\r'",
            '\t' => "'\\t'",
            '\0' => "'\\0'",
            _ => c < 0x20 || c > 0x7e ? $"'\\u{{{((int)c):x}}}'" : $"'{c}'",
        };
    }

    public static string F32(float f)
    {
        if (float.IsNaN(f)) return "f32::NAN";
        if (float.IsPositiveInfinity(f)) return "f32::INFINITY";
        if (float.IsNegativeInfinity(f)) return "f32::NEG_INFINITY";
        if (f == float.MaxValue) return "f32::MAX";
        if (f == float.MinValue) return "f32::MIN";
        var s = f.ToString("R", CultureInfo.InvariantCulture);
        if (!s.Contains('.') && !s.Contains('E')) s += ".0";
        return s;
    }

    public static string F64(double f)
    {
        if (double.IsNaN(f)) return "f64::NAN";
        if (double.IsPositiveInfinity(f)) return "f64::INFINITY";
        if (double.IsNegativeInfinity(f)) return "f64::NEG_INFINITY";
        if (f == double.MaxValue) return "f64::MAX";
        if (f == double.MinValue) return "f64::MIN";
        var s = f.ToString("R", CultureInfo.InvariantCulture);
        if (!s.Contains('.') && !s.Contains('E')) s += ".0";
        return s;
    }
}

/// Per output file: `use` imports and name binding (a simple name is imported once; a second type with the
/// same simple name is written with its full path).
public class FileCtx
{
    public readonly Dictionary<string, string> Bound = new();
    public readonly SortedSet<string> Uses = new(StringComparer.Ordinal);
    public readonly string SelfPath;
    public readonly HashSet<string> RefFiles = new();
    public FileCtx(string selfPath)
    {
        SelfPath = selfPath;
        foreach (var p in Names.PreludeTypes) if (p != "Gc") Bound[p] = "<prelude>";
        Bound["uc"] = "<uc>";
    }
    public void Local(string name, string path) { Bound[name] = path; }
    public string Ref(string full)
    {
        int i = full.LastIndexOf("::", StringComparison.Ordinal);
        if (i < 0) return full;
        var simple = full[(i + 2)..];
        if (Bound.TryGetValue(simple, out var b))
        {
            if (b == full) return simple;
            return full;
        }
        Bound[simple] = full;
        if (full[..i] != SelfPath) Uses.Add(full);
        return simple;
    }
}
