// ShaderDump: Unity 2021.3 Shader assets (AssetRipper ShaderExportMode=Yaml) -> D3D11 disassembly per pass and
// keyword variant, via Windows' d3dcompiler_47 D3DDisassemble. Also counts shader use over .mat files.
//   ShaderDump dump <dir with Shader .asset files (searched recursively)> <out dir>
//   ShaderDump mats <Assets dir> <out file>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

static unsafe class D3D
{
    [DllImport("d3dcompiler_47.dll")]
    static extern int D3DDisassemble(byte* src, UIntPtr size, uint flags, byte* comments, out IntPtr blob);

    public static string Disassemble(byte[] code, int off, int len)
    {
        fixed (byte* p = code)
        {
            int hr = D3DDisassemble(p + off, (UIntPtr)len, 0, null, out var blob);
            if (hr < 0 || blob == IntPtr.Zero) return $"// D3DDisassemble failed 0x{hr:x8}\n";
            var vt = *(IntPtr**)blob;
            var getPtr = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr>)vt[3];
            var getSize = (delegate* unmanaged[Stdcall]<IntPtr, UIntPtr>)vt[4];
            var release = (delegate* unmanaged[Stdcall]<IntPtr, uint>)vt[2];
            var s = Marshal.PtrToStringAnsi(getPtr(blob), (int)getSize(blob)).TrimEnd('\0');
            release(blob);
            return s;
        }
    }
}

static class Lz4
{
    public static byte[] Decode(byte[] src, int srcOff, int srcLen, int dstLen)
    {
        var dst = new byte[dstLen];
        int ip = srcOff, iend = srcOff + srcLen, op = 0;
        while (ip < iend)
        {
            int token = src[ip++];
            int lit = token >> 4;
            if (lit == 15) { int b; do { b = src[ip++]; lit += b; } while (b == 255); }
            Buffer.BlockCopy(src, ip, dst, op, lit);
            ip += lit; op += lit;
            if (ip >= iend) break;
            int offset = src[ip] | (src[ip + 1] << 8);
            ip += 2;
            int ml = token & 15;
            if (ml == 15) { int b; do { b = src[ip++]; ml += b; } while (b == 255); }
            ml += 4;
            int from = op - offset;
            for (int k = 0; k < ml; k++) dst[op++] = dst[from + k];
        }
        if (op != dstLen) throw new Exception($"lz4: got {op} of {dstLen}");
        return dst;
    }
}

class Variant
{
    public string Stage;
    public int Tier;
    public int Blob;
    public ushort[] Kw;
    public int GpuType;
    public int ParamBlob;
    public YNode Common;
}

class PassInfo
{
    public int SubShader, Index;
    public string Name = "", LightMode = "", UseName = "", Type = "";
    public List<string> Tags = new();
    public List<string> State = new();
    public List<Variant> Vars = new();
    public Dictionary<int, string> Names = new();
}

static class Program
{
    static readonly string[] Stages = { "progVertex", "progFragment", "progGeometry", "progHull", "progDomain" };

    static int Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "dump") { Dump(args[1], args[2]); return 0; }
        if (args.Length >= 3 && args[0] == "mats") { Mats(args[1], args[2]); return 0; }
        if (args.Length >= 2 && args[0] == "gen") { Gen.Run(args[1]); return 0; }
        if (args.Length >= 3 && args[0] == "builtin") { Builtin.Run(args[1], args[2], args.Skip(3).Select(long.Parse).ToArray()); return 0; }
        Console.WriteLine("usage: ShaderDump dump <dir> <out> | mats <Assets> <out>");
        return 1;
    }

    internal static string Safe(string s)
    {
        var sb = new StringBuilder();
        foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' ? c : '_');
        return sb.ToString();
    }

    static string StateVal(YNode n)
    {
        if (n == null) return "?";
        var v = n["val"]?.S ?? "";
        var nm = n["name"]?.S ?? "";
        return nm == "<noninit>" || nm == "" ? v : $"[{nm}]({v})";
    }

    static void Dump(string dir, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var index = new StringBuilder();
        foreach (var f in Directory.GetFiles(dir, "*.asset", SearchOption.AllDirectories).OrderBy(x => x))
        {
            var text = File.ReadAllText(f);
            if (!text.Contains("\nShader:")) continue;
            try { DumpShader(f, text, outDir, index); }
            catch (Exception e) { index.AppendLine($"!! {f}: {e.Message}"); Console.WriteLine($"!! {f}: {e}"); }
        }
        File.WriteAllText(Path.Combine(outDir, "index.txt"), index.ToString());
    }

    static void DumpShader(string file, string text, string outDir, StringBuilder index)
    {
        var docs = Yaml.ParseDocs(text);
        var root = docs[0].node["Shader"];
        var pf = root["m_ParsedForm"];
        string name = pf["m_Name"].S;
        var kwNames = pf["m_KeywordNames"].Items.Select(x => x.S).ToList();
        var info = new StringBuilder();
        info.AppendLine($"Shader \"{name}\"   (from {Path.GetFileName(file)})");
        info.AppendLine($"Fallback: {pf["m_FallbackName"]?.S}");
        info.AppendLine("Properties:");
        foreach (var p in pf["m_PropInfo"]["m_Props"].Items)
        {
            string[] types = { "Color", "Vector", "Float", "Range", "Texture", "Int" };
            int t = int.Parse(p["m_Type"].S);
            var dv = $"({p["m_DefValue[0]"].S}, {p["m_DefValue[1]"].S}, {p["m_DefValue[2]"].S}, {p["m_DefValue[3]"].S})";
            var tex = t == 4 ? $" tex default '{p["m_DefTexture"]["m_DefaultName"].S}' dim {p["m_DefTexture"]["m_TexDim"].S}" : "";
            var attrs = string.Join(" ", p["m_Attributes"].Items.Select(a => "[" + a.S + "]"));
            info.AppendLine($"  {p["m_Name"].S,-28} {(t < types.Length ? types[t] : t.ToString()),-7} {dv}{tex} \"{p["m_Description"].S}\" {attrs}");
        }

        // Decompressed D3D11 blob (platform 4).
        var plats = Yaml.HexU32(root["platforms"].S);
        int pi = Array.IndexOf(plats, 4u);
        byte[] blob = null;
        var entries = new List<(int off, int len)>();
        if (pi >= 0)
        {
            var offs = Yaml.HexU32(root["offsets"][pi].S);
            var clen = Yaml.HexU32(root["compressedLengths"][pi].S);
            var dlen = Yaml.HexU32(root["decompressedLengths"][pi].S);
            var comp = Yaml.Hex(root["compressedBlob"].S);
            // One segment per platform in this game (offsets has one entry); concatenate if more.
            var parts = new List<byte[]>();
            for (int s = 0; s < offs.Length; s++) parts.Add(Lz4.Decode(comp, (int)offs[s], (int)clen[s], (int)dlen[s]));
            blob = parts.SelectMany(x => x).ToArray();
            int cnt = BitConverter.ToInt32(blob, 0);
            for (int k = 0; k < cnt; k++)
                entries.Add((BitConverter.ToInt32(blob, 4 + k * 12), BitConverter.ToInt32(blob, 8 + k * 12)));
        }
        info.AppendLine($"Platforms: {string.Join(",", plats)}  D3D11 blob entries: {entries.Count}");
        info.AppendLine($"Keywords: {string.Join(" ", kwNames.Select((k, i) => $"{i}={k}"))}");

        var sdir = Path.Combine(outDir, Safe(name));
        Directory.CreateDirectory(sdir);
        int ssi = 0;
        var passes = new List<PassInfo>();
        foreach (var ss in pf["m_SubShaders"].Items)
        {
            info.AppendLine($"SubShader {ssi}: LOD {ss["m_LOD"]?.S} tags {string.Join(" ", ss["m_Tags"]?["tags"]?.Map?.Select(kv => kv.Key + "=" + kv.Value.S) ?? new string[0])}");
            int pidx = 0;
            foreach (var p in ss["m_Passes"].Items)
            {
                var P = new PassInfo { SubShader = ssi, Index = pidx };
                P.Type = p["m_Type"]?.S;
                P.UseName = p["m_UseName"]?.S ?? "";
                var st = p["m_State"];
                if (st != null)
                {
                    P.Name = st["m_Name"]?.S ?? "";
                    var tags = st["m_Tags"]?["tags"]?.Map;
                    if (tags != null)
                        foreach (var kv in tags)
                        {
                            P.Tags.Add(kv.Key + "=" + kv.Value.S);
                            if (kv.Key == "LIGHTMODE") P.LightMode = kv.Value.S;
                        }
                    var b = st["rtBlend0"];
                    P.State.Add($"Blend {StateVal(b["srcBlend"])} {StateVal(b["destBlend"])}, {StateVal(b["srcBlendAlpha"])} {StateVal(b["destBlendAlpha"])} op {StateVal(b["blendOp"])} mask {StateVal(b["colMask"])}");
                    P.State.Add($"ZTest {StateVal(st["zTest"])} ZWrite {StateVal(st["zWrite"])} Cull {StateVal(st["culling"])} Offset {StateVal(st["offsetFactor"])},{StateVal(st["offsetUnits"])} AlphaToMask {StateVal(st["alphaToMask"])}");
                    P.State.Add($"Stencil ref {StateVal(st["stencilRef"])} comp {StateVal(st["stencilOp"]?["comp"])} pass {StateVal(st["stencilOp"]?["pass"])} rmask {StateVal(st["stencilReadMask"])} wmask {StateVal(st["stencilWriteMask"])}");
                    P.State.Add($"fogMode {st["fogMode"]?.S} lighting {st["lighting"]?.S} LOD {st["m_LOD"]?.S}");
                }
                foreach (var sname in Stages)
                {
                    var prog = p[sname];
                    if (prog == null) continue;
                    int tier = 0;
                    var pbi = prog["m_ParameterBlobIndices"];
                    foreach (var tl in prog["m_PlayerSubPrograms"].Items)
                    {
                        var pidxs = pbi?[tier] != null && pbi[tier].S != "" ? Yaml.HexU32(pbi[tier].S) : new uint[0];
                        int k = 0;
                        foreach (var v in tl.Items)
                        {
                            if (v.Map == null) continue;
                            P.Vars.Add(new Variant
                            {
                                Stage = sname.Substring(4).ToLower(),
                                Tier = tier,
                                Blob = int.Parse(v["m_BlobIndex"].S),
                                Kw = Yaml.HexU16(v["m_KeywordIndices"].S),
                                GpuType = int.Parse(v["m_GpuProgramType"].S),
                                ParamBlob = k < pidxs.Length ? (int)pidxs[k] : -1,
                                Common = prog["m_CommonParameters"],
                            });
                            k++;
                        }
                        tier++;
                    }
                    var ni = p["m_NameIndices"]?.Map;
                    if (ni != null) foreach (var kv in ni) P.Names[int.Parse(kv.Value.S)] = kv.Key;
                }
                passes.Add(P);
                info.AppendLine($"  Pass {ssi}.{pidx} '{P.Name}' type {P.Type} {(P.UseName != "" ? "UsePass " + P.UseName : "")} tags {string.Join(" ", P.Tags)}");
                foreach (var s in P.State) info.AppendLine("    " + s);
                foreach (var v in P.Vars)
                {
                    var kws = string.Join(" ", v.Kw.Select(k => k < kwNames.Count ? kwNames[k] : "#" + k));
                    string fn = $"p{ssi}.{pidx}_{Safe(P.Name == "" ? P.LightMode : P.Name)}_{v.Stage}_b{v.Blob}.txt";
                    info.AppendLine($"    {v.Stage,-8} tier{v.Tier} blob {v.Blob,4} gpu {v.GpuType,2} [{kws}] -> {fn}");
                    if (blob != null && v.Blob < entries.Count)
                    {
                        var (off, len) = entries[v.Blob];
                        var sb = new StringBuilder();
                        sb.AppendLine($"// {name} pass {ssi}.{pidx} '{P.Name}' {P.LightMode} {v.Stage} blob {v.Blob} gpu {v.GpuType}");
                        sb.AppendLine($"// keywords: {kws}");
                        sb.Append(CommonText(v.Common, P.Names));
                        if (v.ParamBlob >= 0 && v.ParamBlob < entries.Count)
                        {
                            sb.AppendLine($"// variant parameters (blob {v.ParamBlob}):");
                            var (po, pl) = entries[v.ParamBlob];
                            sb.Append(Params(blob, po, pl, P.Names, false));
                        }
                        int d = FindDxbc(blob, off, len);
                        if (d < 0) sb.AppendLine("// no DXBC in this entry");
                        else
                        {
                            int dl = BitConverter.ToInt32(blob, d + 24);
                            sb.Append(D3D.Disassemble(blob, d, dl));
                        }
                        File.WriteAllText(Path.Combine(sdir, fn), sb.ToString());
                    }
                }
                pidx++;
            }
            ssi++;
        }
        File.WriteAllText(Path.Combine(sdir, "_info.txt"), info.ToString());
        index.AppendLine($"{name,-48} passes {passes.Count,2} variants {passes.Sum(p => p.Vars.Count),4}  {string.Join(" ", passes.Select(p => p.LightMode == "" ? p.Name : p.LightMode))}");
        Console.WriteLine($"{name}: {passes.Count} passes, {passes.Sum(p => p.Vars.Count)} programs");
    }

    // SerializedProgramParameters (2021.3 binary, same field order as the YAML m_CommonParameters).
    class BR
    {
        public byte[] B; public int P; public int Start;
        public int I() { int v = BitConverter.ToInt32(B, P); P += 4; return v; }
        public sbyte S8() { return (sbyte)B[P++]; }
        public void Align() { while (((P - Start) & 3) != 0) P++; }
    }

    // The per-variant parameter entries are a name-string format (not the YAML NameIndex one). Decoded
    // heuristically: every length-prefixed identifier is printed with the ints that follow it. Known shapes:
    //   cbuffer:  name, size, count, then count x param, then 0
    //   param:    name, 0, rows, cols, isMatrix, arraySize, byteOffset
    //   texture:  name, 0, tN, sampler sN (-1 = none), flags
    //   cb bind:  name, 1?, cbN
    public static string ParamsHeuristic(byte[] b, int off, int len)
    {
        var sb = new StringBuilder();
        int p = off + 4, end = off + len;
        var ints = new List<int>();
        string cur = "(header)";
        void Flush()
        {
            string extra = "";
            if ((ints.Count == 6 || ints.Count == 7) && ints[1] >= 1 && ints[1] <= 4 && ints[2] >= 1 && ints[2] <= 4 && ints[5] >= 0)
            {
                int o = ints[5];
                extra = $"   => c{o / 16}.{"xyzw"[(o % 16) / 4]}{(ints[3] == 1 ? " matrix" : "")} {ints[1]}x{ints[2]}{(ints[4] > 0 ? " [" + ints[4] + "]" : "")}";
            }
            else if (ints.Count == 4 && ints[0] == 0 && ints[1] >= 0 && ints[1] < 16)
                extra = $"   => t{ints[1]} s{ints[2]}";
            sb.AppendLine($"//   {cur,-34} {string.Join(" ", ints)}{extra}");
            ints.Clear();
        }
        sb.AppendLine($"//   (version 0x{BitConverter.ToInt32(b, off):x8})");
        while (p + 4 <= end)
        {
            int v = BitConverter.ToInt32(b, p);
            if (v >= 1 && v <= 80 && p + 4 + v <= end && IsIdent(b, p + 4, v))
            {
                Flush();
                cur = Encoding.ASCII.GetString(b, p + 4, v);
                p += 4 + v;
                while (((p - off) & 3) != 0) p++;
                continue;
            }
            ints.Add(v);
            p += 4;
        }
        Flush();
        return sb.ToString();
    }

    static bool IsIdent(byte[] b, int o, int n)
    {
        for (int k = 0; k < n; k++)
        {
            char c = (char)b[o + k];
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '$')) return false;
        }
        return char.IsLetter((char)b[o]) || b[o] == '_' || b[o] == '$';
    }

    public static int LastEnd;

    // nameIndex = false: the blob's name-string format (heuristic); true: SerializedProgramParameters.
    public static string Params(byte[] blob, int off, int len, Dictionary<int, string> names, bool nameIndex)
    {
        if (!nameIndex) return ParamsHeuristic(blob, off, len);
        var r = new BR { B = blob, P = off, Start = off };
        var sb = new StringBuilder();
        string N(int i) => names.TryGetValue(i, out var s) ? s : "#" + i;
        if (HexParams)
        {
            for (int k = 0; k < len; k += 16)
                sb.AppendLine("//   " + BitConverter.ToString(blob, off + k, Math.Min(16, len - k)));
        }
        void Vec(string ind)
        {
            int n = r.I();
            for (int k = 0; k < n; k++)
            {
                int ni = r.I(), idx = r.I(), arr = r.I(); int ty = r.S8(), dim = r.S8(); r.Align();
                sb.AppendLine($"{ind}vec   {N(ni),-32} off {idx,4} (c{idx / 16}.{"xyzw"[(idx % 16) / 4]}) arr {arr} type {ty} dim {dim}");
            }
        }
        void Mat(string ind)
        {
            int n = r.I();
            for (int k = 0; k < n; k++)
            {
                int ni = r.I(), idx = r.I(), arr = r.I(); int ty = r.S8(), rows = r.S8(); r.Align();
                sb.AppendLine($"{ind}mat   {N(ni),-32} off {idx,4} (c{idx / 16}) arr {arr} type {ty} rows {rows}");
            }
        }
        try
        {
            sb.AppendLine("// globals (outside cbuffers):");
            Vec("//   "); Mat("//   ");
            int nt = r.I();
            for (int k = 0; k < nt; k++)
            {
                int ni = r.I(), idx = r.I(), samp = r.I(); int ms = r.S8(), dim = r.S8(); r.Align();
                sb.AppendLine($"//   tex   {N(ni),-32} t{idx} sampler {samp} dim {dim}");
            }
            int nb = r.I();
            for (int k = 0; k < nb; k++) { int ni = r.I(), idx = r.I(), arr = r.I(); sb.AppendLine($"//   buf   {N(ni)} {idx} {arr}"); }
            int nc = r.I();
            for (int k = 0; k < nc; k++)
            {
                int ni = r.I();
                sb.AppendLine($"//   cbuffer {N(ni)}:");
                Mat("//     "); Vec("//     ");
                int ns = r.I();
                if (ns != 0) { sb.AppendLine($"//     ({ns} struct params, not decoded)"); return sb.ToString(); }
                int size = r.I(); int part = r.S8(); r.Align();
                sb.AppendLine($"//     size {size} partial {part}");
            }
            int ncb = r.I();
            for (int k = 0; k < ncb; k++) { int ni = r.I(), idx = r.I(), arr = r.I(); sb.AppendLine($"//   bind  {N(ni),-32} cb{idx}"); }
            int nu = r.I();
            for (int k = 0; k < nu; k++) { int ni = r.I(), idx = r.I(), oi = r.I(); sb.AppendLine($"//   uav   {N(ni)} {idx} {oi}"); }
            int nsm = r.I();
            for (int k = 0; k < nsm; k++) { uint s = (uint)r.I(); int bp = r.I(); sb.AppendLine($"//   sampler state 0x{s:x} -> s{bp}"); }
            LastEnd = r.P;
            if (len < int.MaxValue / 2 && r.P != off + len) sb.AppendLine($"//   ({off + len - r.P} trailing bytes)");
        }
        catch (Exception e) { sb.AppendLine("//   parse error " + e.Message); }
        return sb.ToString();
    }

    public static bool HexParams = Environment.GetEnvironmentVariable("SHADERDUMP_HEX") == "1";

    static string CommonText(YNode c, Dictionary<int, string> names)
    {
        if (c == null) return "";
        var sb = new StringBuilder();
        string N(string i) => names.TryGetValue(int.Parse(i), out var s) ? s : "#" + i;
        sb.AppendLine("// common parameters:");
        void Vecs(YNode l, string ind)
        {
            foreach (var v in l?.Items ?? new List<YNode>())
            {
                int idx = int.Parse(v["m_Index"].S);
                sb.AppendLine($"{ind}vec   {N(v["m_NameIndex"].S),-32} off {idx,4} (c{idx / 16}.{"xyzw"[(idx % 16) / 4]}) arr {v["m_ArraySize"].S} dim {v["m_Dim"].S}");
            }
        }
        void Mats(YNode l, string ind)
        {
            foreach (var v in l?.Items ?? new List<YNode>())
            {
                int idx = int.Parse(v["m_Index"].S);
                sb.AppendLine($"{ind}mat   {N(v["m_NameIndex"].S),-32} off {idx,4} (c{idx / 16}) arr {v["m_ArraySize"].S} rows {v["m_RowCount"].S}");
            }
        }
        Vecs(c["m_VectorParams"], "//   "); Mats(c["m_MatrixParams"], "//   ");
        foreach (var t in c["m_TextureParams"]?.Items ?? new List<YNode>())
            sb.AppendLine($"//   tex   {N(t["m_NameIndex"].S),-32} t{t["m_Index"].S} sampler {t["m_SamplerIndex"].S} dim {t["m_Dim"]?.S}");
        foreach (var cb in c["m_ConstantBuffers"]?.Items ?? new List<YNode>())
        {
            sb.AppendLine($"//   cbuffer {N(cb["m_NameIndex"].S)} size {cb["m_Size"].S}:");
            Mats(cb["m_MatrixParams"], "//     "); Vecs(cb["m_VectorParams"], "//     ");
        }
        foreach (var b in c["m_ConstantBufferBindings"]?.Items ?? new List<YNode>())
            sb.AppendLine($"//   bind  {N(b["m_NameIndex"].S),-32} cb{b["m_Index"].S}");
        foreach (var s in c["m_Samplers"]?.Items ?? new List<YNode>())
            sb.AppendLine($"//   sampler {s["sampler"]?.S} -> s{s["bindPoint"]?.S}");
        return sb.ToString();
    }

    internal static int FindDxbc(byte[] b, int off, int len)
    {
        for (int k = off; k + 4 <= off + len; k++)
            if (b[k] == 'D' && b[k + 1] == 'X' && b[k + 2] == 'B' && b[k + 3] == 'C') return k;
        return -1;
    }

    // Material usage: shader -> materials (+ keywords and properties) from every .mat under Assets.
    static void Mats(string assets, string outFile)
    {
        var shaderByGuid = new Dictionary<string, string>();
        foreach (var meta in Directory.GetFiles(assets, "*.meta", SearchOption.AllDirectories))
        {
            var asset = meta.Substring(0, meta.Length - 5);
            if (!File.Exists(asset)) continue;
            if (!(asset.EndsWith(".shader") || asset.EndsWith(".asset"))) continue;
            var head = File.ReadAllText(asset);
            if (!head.Contains("\nShader:")) { if (!asset.EndsWith(".shader")) continue; }
            var g = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(meta), @"guid: (\w+)");
            string nm = Path.GetFileNameWithoutExtension(asset);
            var m = System.Text.RegularExpressions.Regex.Match(head, @"m_Name: (.+)");
            if (m.Success) nm = m.Groups[1].Value.Trim();
            if (g.Success) shaderByGuid[g.Groups[1].Value] = nm;
        }
        var builtin = new Dictionary<string, string>
        {
            ["0000000000000000f000000000000000:45"] = "Standard (Specular setup)",
            ["0000000000000000f000000000000000:46"] = "Standard",
            ["0000000000000000f000000000000000:103"] = "Skybox/Cubemap?",
            ["0000000000000000f000000000000000:106"] = "Skybox/Procedural",
            ["0000000000000000f000000000000000:210"] = "Particles/Standard Surface",
            ["0000000000000000f000000000000000:211"] = "Particles/Standard Unlit",
            ["0000000000000000f000000000000000:10753"] = "Sprites/Default?",
            ["0000000000000000f000000000000000:10770"] = "UI/Default",
        };
        var use = new SortedDictionary<string, List<string>>();
        foreach (var mf in Directory.GetFiles(assets, "*.mat", SearchOption.AllDirectories).OrderBy(x => x))
        {
            var t = File.ReadAllText(mf);
            var m = System.Text.RegularExpressions.Regex.Match(t, @"m_Shader: \{fileID: (-?\d+), guid: (\w+)");
            if (!m.Success) continue;
            string key = m.Groups[2].Value + ":" + m.Groups[1].Value;
            string sh = shaderByGuid.TryGetValue(m.Groups[2].Value, out var s) ? s : builtin.TryGetValue(key, out var b) ? b : key;
            var kw = System.Text.RegularExpressions.Regex.Match(t, @"m_ValidKeywords:(.*?)\n  m_", System.Text.RegularExpressions.RegexOptions.Singleline);
            var kw2 = System.Text.RegularExpressions.Regex.Match(t, @"m_ShaderKeywords: (.*)");
            var q = System.Text.RegularExpressions.Regex.Match(t, @"m_CustomRenderQueue: (-?\d+)");
            string kws = kw.Success ? string.Join(" ", kw.Groups[1].Value.Split('\n').Select(x => x.Trim().TrimStart('-').Trim()).Where(x => x != "" && x != "[]")) : "";
            if (kw2.Success) kws += " " + kw2.Groups[1].Value.Trim();
            if (!use.ContainsKey(sh)) use[sh] = new List<string>();
            use[sh].Add($"{Path.GetFileName(mf)}  q={q.Groups[1].Value} kw=[{kws.Trim()}]");
        }
        var sb = new StringBuilder();
        foreach (var kv in use.OrderByDescending(k => k.Value.Count))
        {
            sb.AppendLine($"{kv.Key}  ({kv.Value.Count})");
            foreach (var x in kv.Value) sb.AppendLine("    " + x);
        }
        File.WriteAllText(outFile, sb.ToString());
    }
}

