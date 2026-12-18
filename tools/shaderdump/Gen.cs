// gen: host/glsl/*.glsl (one file per game shader, "// @" header lines + GLSL body) ->
//   host/shaders_game.h       complete GLSL sources (head + #defines for the material slots + libs + body)
//   core/src/engine/shader_table.rs   ids, Unity names, property -> slot tables, defaults, render state
//   <glsl-out>/NN_name.vs/.fs complete sources for the CafeGLSL check (tools/cafe-check.ps1)
// Header lines:
//   @id N  @const NAME  @unity Unity/Name (repeatable)  @lib a b  @vs name  @src text
//   @state opaque|alpha|add|addone|premul [cull=back|front|off] [zwrite=0|1] [queue=N] [ztest=always]
//   @param _Prop S | S.x      (vec4 slot S of u_params, or one lane)
//   @kw _KEYWORD S.x          (shader keyword as a 0/1 float lane; GLSL gets a bool macro)
//   @tex _Prop N              (sampler u_texN)
//   @default _Prop a b c d    (override / add a default; others come from the dump's _info.txt)
//   @texdefault _Prop white|black|gray|bump
//   @define NAME VALUE        (a constant #define for both stages, e.g. a variant switch)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

static class Gen
{
    class Def
    {
        public int Id; public string Const, File, Vs = "common", Src = "";
        public List<string> Unity = new(), Libs = new();
        public string Blend = "Opaque"; public int Cull = 2; public bool ZWrite = true; public int Queue = 2000; public bool ZAlways;
        public List<(string name, int slot, int lane)> Params = new();
        public List<(string name, int slot, int lane)> Kws = new();
        public List<(string name, int unit)> Tex = new();
        public Dictionary<string, float[]> Defaults = new();
        public Dictionary<string, string> TexDefaults = new();
        public List<string> Body = new();
        public List<string> ConstDefines = new();
    }

    static string Lit(string line) => "\"" + line.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\\n\"";

    static IEnumerable<string> CodeLines(string text)
    {
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            var l = raw;
            int c = l.IndexOf("//", StringComparison.Ordinal);
            if (c >= 0) l = l.Substring(0, c);
            l = l.TrimEnd();
            if (l.Trim().Length == 0) continue;
            yield return l;
        }
    }

    public static void Run(string root)
    {
        string glsl = Path.Combine(root, "host", "glsl");
        string dump = Path.Combine(root, "dump");
        string outH = Path.Combine(root, "host", "shaders_game.h");
        string outRs = Path.Combine(root, "core", "src", "engine", "shader_table.rs");
        string outDir = Path.Combine(root, "glsl-out");
        Directory.CreateDirectory(outDir);
        string headFs = File.ReadAllText(Path.Combine(glsl, "head_fs.glsl"));
        string headVs = File.ReadAllText(Path.Combine(glsl, "head_vs.glsl"));
        var defs = new List<Def>();
        foreach (var f in Directory.GetFiles(glsl, "*.glsl").OrderBy(x => x))
        {
            var fn = Path.GetFileName(f);
            if (!char.IsDigit(fn[0])) continue;
            var d = new Def { File = fn };
            foreach (var raw in File.ReadAllText(f).Replace("\r", "").Split('\n'))
            {
                var m = Regex.Match(raw, @"^//\s*@(\w+)\s*(.*)$");
                if (!m.Success) { d.Body.Add(raw); continue; }
                string k = m.Groups[1].Value, v = m.Groups[2].Value.Trim();
                var a = v.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                switch (k)
                {
                    case "id": d.Id = int.Parse(v); break;
                    case "const": d.Const = v; break;
                    case "unity": d.Unity.Add(v); break;
                    case "lib": d.Libs.AddRange(a); break;
                    case "vs": d.Vs = v; break;
                    case "src": d.Src += (d.Src.Length > 0 ? "; " : "") + v; break;
                    case "state":
                        foreach (var s in a)
                        {
                            if (s == "opaque") d.Blend = "Opaque";
                            else if (s == "alpha") d.Blend = "Alpha";
                            else if (s == "add") d.Blend = "Add";
                            else if (s == "addone") d.Blend = "AddOne";
                            else if (s == "premul") d.Blend = "Premultiply";
                            else if (s == "dstcolorone") d.Blend = "DstColorOne";
                            else if (s == "softadd") d.Blend = "SoftAdd"; // BTB: One, OneMinusSrcColor
                            else if (s.StartsWith("cull=")) d.Cull = s.Substring(5) switch { "off" => 0, "front" => 1, _ => 2 };
                            else if (s.StartsWith("zwrite=")) d.ZWrite = s.EndsWith("1");
                            else if (s.StartsWith("queue=")) d.Queue = int.Parse(s.Substring(6));
                            else if (s == "ztest=always") d.ZAlways = true;
                            else throw new Exception($"{fn}: bad @state {s}");
                        }
                        break;
                    case "param":
                    case "kw":
                        {
                            var sl = a[1].Split('.');
                            int slot = int.Parse(sl[0]);
                            int lane = sl.Length > 1 ? "xyzw".IndexOf(sl[1]) : -1;
                            if (slot < 0 || slot > 15 || (sl.Length > 1 && lane < 0)) throw new Exception($"{fn}: bad slot {a[1]}");
                            if (k == "kw" && lane < 0) throw new Exception($"{fn}: keyword needs a lane");
                            (k == "param" ? d.Params : d.Kws).Add((a[0], slot, lane));
                            break;
                        }
                    case "tex": d.Tex.Add((a[0], int.Parse(a[1]))); break;
                    case "define": d.ConstDefines.Add(v); break;
                    case "default": d.Defaults[a[0]] = a.Skip(1).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); break;
                    case "texdefault": d.TexDefaults[a[0]] = a[1]; break;
                    default: throw new Exception($"{fn}: unknown @{k}");
                }
            }
            if (d.Const == null) throw new Exception($"{fn}: no @const");
            // Overlap check: a whole slot and a lane in it, or two lanes, may not collide.
            var used = new Dictionary<(int, int), string>();
            foreach (var p in d.Params.Concat(d.Kws))
                for (int l = 0; l < 4; l++)
                    if (p.lane < 0 || p.lane == l)
                    {
                        if (used.TryGetValue((p.slot, l), out var o)) throw new Exception($"{fn}: {p.name} overlaps {o}");
                        used[(p.slot, l)] = p.name;
                    }
            foreach (var t in d.Tex) if (t.unit < 0 || t.unit > 7) throw new Exception($"{fn}: tex unit {t.unit}");
            // Defaults from the dumped property list (the shader's own Properties block).
            foreach (var u in d.Unity)
            {
                var info = Path.Combine(dump, Program.Safe(u), "_info.txt");
                if (!File.Exists(info)) continue;
                foreach (var line in File.ReadAllLines(info))
                {
                    var m = Regex.Match(line, @"^  (\S+)\s+(Color|Vector|Float|Range|Texture|Int)\s+\(([^,]+), ([^,]+), ([^,]+), ([^)]+)\)(?: tex default '([^']*)')?");
                    if (!m.Success) continue;
                    string pn = m.Groups[1].Value, ty = m.Groups[2].Value;
                    var v4 = new[] { 3, 4, 5, 6 }.Select(i => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture)).ToArray();
                    if (ty == "Texture") { if (!d.TexDefaults.ContainsKey(pn)) d.TexDefaults[pn] = m.Groups[7].Value == "" ? "gray" : m.Groups[7].Value; continue; }
                    if (ty == "Float" || ty == "Range" || ty == "Int") v4 = new[] { v4[0], 0f, 0f, 0f };
                    if (!d.Defaults.ContainsKey(pn)) d.Defaults[pn] = v4;
                }
                break;
            }
            // _ST defaults (tiling 1, offset 0).
            foreach (var p in d.Params) if (p.name.EndsWith("_ST") && !d.Defaults.ContainsKey(p.name)) d.Defaults[p.name] = new[] { 1f, 1f, 0f, 0f };
            defs.Add(d);
        }
        if (defs.Select(x => x.Id).Distinct().Count() != defs.Count) throw new Exception("duplicate @id");
        int num = defs.Max(x => x.Id) + 1;

        string Defines(Def d)
        {
            var sb = new StringBuilder();
            foreach (var c in d.ConstDefines) sb.AppendLine("#define " + c);
            foreach (var p in d.Params) sb.AppendLine($"#define {p.name} u_params[{p.slot}]{(p.lane >= 0 ? "." + "xyzw"[p.lane] : "")}");
            foreach (var p in d.Kws) sb.AppendLine($"#define {p.name} (u_params[{p.slot}].{"xyzw"[p.lane]} > 0.5)");
            foreach (var t in d.Tex) sb.AppendLine($"#define {t.name} u_tex{t.unit}");
            return sb.ToString();
        }
        string Libs(Def d) => string.Concat(d.Libs.Select(l => File.ReadAllText(Path.Combine(glsl, "lib_" + l + ".glsl")) + "\n"));

        var h = new StringBuilder();
        h.AppendLine("// GENERATED by tools/shaderdump (ShaderDump gen) from host/glsl/*.glsl. Do not edit; edit the .glsl files.");
        h.AppendLine("// The game's Unity shaders translated from their D3D11 disassembly (dump/). Each source is complete");
        h.AppendLine("// (the host only prepends \"#version 330 core\"). Index = shader id (core/src/engine/shader_table.rs);");
        h.AppendLine("// NULL entries fall back to the DEV shaders in shaders.h; a NULL vertex source = jg_game_vs_common.");
        h.AppendLine("#pragma once");
        h.AppendLine($"#define JG_GAME_NUM_SHADERS {num}");
        h.AppendLine();
        h.AppendLine("static const char jg_game_vs_common[] =");
        foreach (var l in CodeLines(headVs + "\n" + File.ReadAllText(Path.Combine(glsl, "vs_common.glsl")))) h.AppendLine("    " + Lit(l));
        h.AppendLine("    ;");
        File.WriteAllText(Path.Combine(outDir, "vs_common.vs"), headVs + "\n" + File.ReadAllText(Path.Combine(glsl, "vs_common.glsl")));
        // Custom vertex shaders read the material macros, so each shader gets its own copy (two shaders
        // may share a vs_*.glsl with different slot layouts).
        foreach (var d in defs.Where(x => x.Vs != "common").OrderBy(x => x.Id))
        {
            h.AppendLine();
            h.AppendLine($"static const char jg_game_vs_{d.Id}[] =");
            var text = headVs + "\n" + Defines(d) + File.ReadAllText(Path.Combine(glsl, "vs_" + d.Vs + ".glsl"));
            foreach (var l in CodeLines(text)) h.AppendLine("    " + Lit(l));
            h.AppendLine("    ;");
        }
        foreach (var d in defs.OrderBy(x => x.Id))
        {
            var full = headFs + "\n" + Defines(d) + Libs(d) + string.Join("\n", d.Body);
            h.AppendLine();
            h.AppendLine($"// {d.Id} {d.Const}: {string.Join(", ", d.Unity)}  ({d.File})");
            if (d.Src != "") h.AppendLine($"// from {d.Src}");
            h.AppendLine($"static const char jg_game_fs_{d.Id}[] =");
            foreach (var l in CodeLines(full)) h.AppendLine("    " + Lit(l));
            h.AppendLine("    ;");
            var nm = $"{d.Id:00}_{d.Const.ToLower()}";
            File.WriteAllText(Path.Combine(outDir, nm + ".fs"), full);
            var vsText = d.Vs == "common" ? headVs + "\n" + File.ReadAllText(Path.Combine(glsl, "vs_common.glsl"))
                : headVs + "\n" + Defines(d) + File.ReadAllText(Path.Combine(glsl, "vs_" + d.Vs + ".glsl"));
            File.WriteAllText(Path.Combine(outDir, nm + ".vs"), vsText);
        }
        h.AppendLine();
        h.AppendLine($"static const char* const jg_game_fs[JG_GAME_NUM_SHADERS] = {{");
        for (int i = 0; i < num; i++) h.AppendLine(defs.Any(x => x.Id == i) ? $"    jg_game_fs_{i}," : "    0,");
        h.AppendLine("};");
        h.AppendLine($"static const char* const jg_game_vs[JG_GAME_NUM_SHADERS] = {{");
        for (int i = 0; i < num; i++)
        {
            var d = defs.FirstOrDefault(x => x.Id == i);
            h.AppendLine(d == null || d.Vs == "common" ? "    0," : $"    jg_game_vs_{d.Id},");
        }
        h.AppendLine("};");
        File.WriteAllText(outH, h.ToString().Replace("\r\n", "\n"));

        // ---- Rust table
        string F(float x) { var s = x.ToString("R", CultureInfo.InvariantCulture); return s.Contains('.') || s.Contains('E') ? s : s + ".0"; }
        int Enc((string name, int slot, int lane) p) => p.lane < 0 ? p.slot : 16 + p.slot * 4 + p.lane;
        var r = new StringBuilder();
        r.AppendLine("//! GENERATED by tools/shaderdump (ShaderDump gen) from host/glsl/*.glsl. Do not edit; edit the .glsl files.");
        r.AppendLine("//! The game's shaders as the host implements them (host/shaders_game.h): ids, the Unity shader names each");
        r.AppendLine("//! one stands for, and where every material property goes. Slot encoding (render.rs Material.slots):");
        r.AppendLine("//! 0..15 = the whole vec4 u_params[n] (a Float in .x); 16 + 4*n + lane = one float lane of u_params[n].");
        r.AppendLine("//! Shader keywords are float lanes too (1.0 = enabled, Material::enable_keyword).");
        r.AppendLine();
        r.AppendLine("use super::render::Blend;");
        r.AppendLine();
        r.AppendLine("pub struct ShaderDef {");
        r.AppendLine("    pub id: u32,");
        r.AppendLine("    pub name: &'static str,");
        r.AppendLine("    /// Unity shader names (Shader.Find / material m_Shader) drawn with this host shader.");
        r.AppendLine("    pub unity: &'static [&'static str],");
        r.AppendLine("    /// Material property (Color/Vector/Float/Range and keywords) -> encoded slot.");
        r.AppendLine("    pub slots: &'static [(&'static str, u8)],");
        r.AppendLine("    /// Shader keywords the program reads (a subset of `slots`).");
        r.AppendLine("    pub keywords: &'static [&'static str],");
        r.AppendLine("    /// Texture property -> sampler unit u_texN.");
        r.AppendLine("    pub tex_slots: &'static [(&'static str, u8)],");
        r.AppendLine("    /// Shader Properties defaults (Float/Range in [0]).");
        r.AppendLine("    pub defaults: &'static [(&'static str, [f32; 4])],");
        r.AppendLine("    /// Default texture per texture property: \"white\", \"black\", \"gray\", \"bump\".");
        r.AppendLine("    pub tex_defaults: &'static [(&'static str, &'static str)],");
        r.AppendLine("    pub blend: Blend,");
        r.AppendLine("    /// Unity Cull: 0 Off, 1 Front, 2 Back.");
        r.AppendLine("    pub cull: u32,");
        r.AppendLine("    pub zwrite: bool,");
        r.AppendLine("    pub ztest_always: bool,");
        r.AppendLine("    pub queue: i32,");
        r.AppendLine("}");
        r.AppendLine();
        r.AppendLine("pub const fn slot(n: u8) -> u8 { n }");
        r.AppendLine("pub const fn lane(n: u8, lane: u8) -> u8 { 16 + n * 4 + lane }");
        r.AppendLine();
        foreach (var d in defs.OrderBy(x => x.Id)) r.AppendLine($"pub const {d.Const}: u32 = {d.Id};");
        r.AppendLine($"pub const NUM_SHADERS: u32 = {num};");
        r.AppendLine();
        r.AppendLine("pub static SHADERS: &[ShaderDef] = &[");
        foreach (var d in defs.OrderBy(x => x.Id))
        {
            r.AppendLine("    ShaderDef {");
            r.AppendLine($"        id: {d.Id},");
            r.AppendLine($"        name: \"{d.Const}\",");
            r.AppendLine($"        unity: &[{string.Join(", ", d.Unity.Select(u => "\"" + u + "\""))}],");
            r.AppendLine($"        slots: &[{string.Join(", ", d.Params.Concat(d.Kws).Select(p => $"(\"{p.name}\", {Enc(p)})"))}],");
            r.AppendLine($"        keywords: &[{string.Join(", ", d.Kws.Select(p => "\"" + p.name + "\""))}],");
            r.AppendLine($"        tex_slots: &[{string.Join(", ", d.Tex.Select(t => $"(\"{t.name}\", {t.unit})"))}],");
            var defl = d.Params.Where(p => d.Defaults.ContainsKey(p.name)).Select(p => $"(\"{p.name}\", [{string.Join(", ", d.Defaults[p.name].Concat(new float[4]).Take(4).Select(F))}])");
            r.AppendLine($"        defaults: &[{string.Join(", ", defl)}],");
            r.AppendLine($"        tex_defaults: &[{string.Join(", ", d.Tex.Select(t => $"(\"{t.name}\", \"{(d.TexDefaults.TryGetValue(t.name, out var td) ? td : "white")}\")"))}],");
            r.AppendLine($"        blend: Blend::{d.Blend},");
            r.AppendLine($"        cull: {d.Cull},");
            r.AppendLine($"        zwrite: {(d.ZWrite ? "true" : "false")},");
            r.AppendLine($"        ztest_always: {(d.ZAlways ? "true" : "false")},");
            r.AppendLine($"        queue: {d.Queue},");
            r.AppendLine("    },");
        }
        r.AppendLine("];");
        r.AppendLine();
        r.Append(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "shader_table_tail.rs")).Replace("\r\n", "\n"));
        File.WriteAllText(outRs, r.ToString().Replace("\r\n", "\n"));
        Console.WriteLine($"gen: {defs.Count} shaders, ids 0..{num - 1} -> {outH}, {outRs}");
    }
}
