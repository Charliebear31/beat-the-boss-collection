// Shaders inside a player's unity_builtin_extra (SerializedFile v22, no type trees: Standard, Particles/...,
// Skybox/..., UI/Default...). AssetRipper does not export them, so the Shader objects are read here:
//  - object table from the file header,
//  - m_Name = first field,
//  - pass names (m_NameIndices maps), LIGHTMODE tags and SerializedPrograms are found by scanning the
//    object for their exact binary shapes (same field order as AssetRipper's YAML of the game's own shaders),
//  - the platforms/offsets/lengths/compressedBlob tail is found by shape and LZ4-decoded.
// Output is the same dump layout as the YAML path.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

static class Builtin
{
    static uint BE32(byte[] b, int o) => (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]);
    static ulong BE64(byte[] b, int o) => (ulong)BE32(b, o) << 32 | BE32(b, o + 4);
    static int I(byte[] b, int o) => BitConverter.ToInt32(b, o);

    public static void Run(string path, string outDir, long[] only)
    {
        if (Directory.Exists(path))
        {
            foreach (var f in Directory.GetFiles(path).OrderBy(x => x))
            {
                var fn = Path.GetFileName(f);
                if (fn.EndsWith(".resS") || fn.EndsWith(".resource") || fn.EndsWith(".json") || fn.EndsWith(".info") || fn.EndsWith(".config")) continue;
                Console.WriteLine("== " + fn);
                try { RunFile(f, Path.Combine(outDir, Program.Safe(fn)), only); }
                catch (Exception e) { Console.WriteLine("   skip: " + e.Message); }
            }
            return;
        }
        RunFile(path, outDir, only);
    }

    static void RunFile(string file, string outDir, long[] only)
    {
        var b = File.ReadAllBytes(file);
        uint ver = BE32(b, 8);
        if (ver != 22) throw new Exception("SerializedFile version " + ver);
        long dataOffset = (long)BE64(b, 32);
        int p = 48;
        while (b[p] != 0) p++;
        p++;
        p += 4; // platform
        bool typeTree = b[p++] != 0;
        if (typeTree) throw new Exception("type trees present: not handled");
        int ntypes = I(b, p); p += 4;
        var classes = new List<int>();
        for (int k = 0; k < ntypes; k++)
        {
            int cls = I(b, p); p += 4;
            p += 1 + 2;
            if (cls == 114) p += 16;
            p += 16;
            classes.Add(cls);
        }
        int nobj = I(b, p); p += 4;
        while ((p & 3) != 0) p++;
        var index = new StringBuilder();
        for (int k = 0; k < nobj; k++)
        {
            long pathId = BitConverter.ToInt64(b, p);
            long start = BitConverter.ToInt64(b, p + 8);
            int size = I(b, p + 16);
            int type = I(b, p + 20);
            p += 24;
            if (classes[type] != 48) continue;
            if (only.Length > 0 && !only.Contains(pathId)) continue;
            var obj = new byte[size];
            Buffer.BlockCopy(b, (int)(dataOffset + start), obj, 0, size);
            try { DumpOne(pathId, obj, outDir, index); }
            catch (Exception e) { index.AppendLine($"!! {pathId}: {e.Message}"); Console.WriteLine($"!! {pathId}: {e}"); }
        }
        if (index.Length > 0) { Directory.CreateDirectory(outDir); File.WriteAllText(Path.Combine(outDir, "index_builtin.txt"), index.ToString()); }
    }

    static string Str(byte[] b, int p, out int next)
    {
        next = p;
        if (p + 4 > b.Length) return null;
        int n = I(b, p);
        if (n < 1 || n > 96 || p + 4 + n > b.Length) return null;
        for (int k = 0; k < n; k++) { byte c = b[p + 4 + k]; if (c < 32 || c > 126) return null; }
        next = (p + 4 + n + 3) & ~3;
        return Encoding.ASCII.GetString(b, p + 4, n);
    }

    class Rec { public int Blob; public ushort[] Kw; public int Gpu; }

    // SerializedProgram: m_SubPrograms (empty), m_PlayerSubPrograms vector<vector<rec>>,
    // m_ParameterBlobIndices vector<vector<u32>>, m_CommonParameters.
    static bool TryProgram(byte[] b, int p, int nblobs, out List<List<Rec>> tiers, out List<uint[]> pidx, out int end)
    {
        tiers = null; pidx = null; end = p;
        if (p + 8 > b.Length || I(b, p) != 0) return false;
        int nt = I(b, p + 4);
        if (nt < 1 || nt > 8) return false;
        int q = p + 8;
        var T = new List<List<Rec>>();
        int total = 0;
        for (int t = 0; t < nt; t++)
        {
            if (q + 4 > b.Length) return false;
            int n = I(b, q); q += 4;
            if (n < 0 || n > 4096) return false;
            var L = new List<Rec>();
            for (int k = 0; k < n; k++)
            {
                if (q + 8 > b.Length) return false;
                int blob = I(b, q); int kc = I(b, q + 4);
                if (blob < 0 || blob >= nblobs || kc < 0 || kc > 32) return false;
                q += 8;
                var kw = new ushort[kc];
                for (int j = 0; j < kc; j++) kw[j] = BitConverter.ToUInt16(b, q + j * 2);
                q += kc * 2;
                q = (q + 3) & ~3;
                if (q + 12 > b.Length) return false;
                long req = BitConverter.ToInt64(b, q);
                int gpu = I(b, q + 8);
                if (req < 0 || req > 1L << 40 || gpu < 1 || gpu > 40) return false;
                q += 12;
                L.Add(new Rec { Blob = blob, Kw = kw, Gpu = gpu });
            }
            total += n;
            T.Add(L);
        }
        if (total == 0) return false;
        if (q + 4 > b.Length || I(b, q) != nt) return false;
        q += 4;
        var P = new List<uint[]>();
        for (int t = 0; t < nt; t++)
        {
            int n = I(b, q); q += 4;
            if (n != 0 && n != T[t].Count) return false;
            var a = new uint[n];
            for (int k = 0; k < n; k++) a[k] = (uint)I(b, q + k * 4);
            q += n * 4;
            P.Add(a);
        }
        tiers = T; pidx = P; end = q;
        return true;
    }

    static void DumpOne(long pathId, byte[] o, string outDir, StringBuilder index)
    {
        string name = Str(o, 0, out int p0) ?? ("#" + pathId);
        // Tail: platforms [4], offsets [[..]], compressedLengths, decompressedLengths, blob.
        byte[] blob = null;
        int tailAt = -1;
        for (int p = o.Length - 16; p >= 0 && blob == null; p -= 4)
        {
            if (I(o, p) != 1 || I(o, p + 4) != 4 || I(o, p + 8) != 1) continue;
            int segs = I(o, p + 12);
            if (segs < 1 || segs > 8) continue;
            int q = p + 16;
            var offs = new uint[segs]; for (int k = 0; k < segs; k++) offs[k] = (uint)I(o, q + k * 4); q += segs * 4;
            if (I(o, q) != 1 || I(o, q + 4) != segs) continue; q += 8;
            var cl = new uint[segs]; for (int k = 0; k < segs; k++) cl[k] = (uint)I(o, q + k * 4); q += segs * 4;
            if (I(o, q) != 1 || I(o, q + 4) != segs) continue; q += 8;
            var dl = new uint[segs]; for (int k = 0; k < segs; k++) dl[k] = (uint)I(o, q + k * 4); q += segs * 4;
            int blen = I(o, q); q += 4;
            if (blen <= 0 || q + blen > o.Length) continue;
            try
            {
                var parts = new List<byte[]>();
                for (int s = 0; s < segs; s++) parts.Add(Lz4.Decode(o, q + (int)offs[s], (int)cl[s], (int)dl[s]));
                blob = parts.SelectMany(x => x).ToArray();
                tailAt = p;
            }
            catch { blob = null; }
        }
        if (blob == null) { index.AppendLine($"{pathId,6} {name}: no D3D11 blob"); return; }
        int cnt = I(blob, 0);
        var entries = new List<(int off, int len)>();
        for (int k = 0; k < cnt; k++) entries.Add((I(blob, 4 + k * 12), I(blob, 8 + k * 12)));

        // Keyword names: the vector<string> starting with STEREO_INSTANCING_ON nearest the tail.
        var kwNames = new List<string>();
        for (int p = tailAt - 8; p >= 0; p -= 4)
        {
            if (Str(o, p + 4, out _) != "STEREO_INSTANCING_ON") continue;
            int n = I(o, p);
            if (n < 1 || n > 512) continue;
            int q = p + 4;
            var L = new List<string>();
            for (int k = 0; k < n; k++) { var s = Str(o, q, out q); if (s == null) { L = null; break; } L.Add(s); }
            if (L != null)
            {
                kwNames = L;
                // m_KeywordFlags (vector<u8>), then the parsed form's m_Name.
                int nf = I(o, q);
                if (nf >= 0 && nf <= 4096)
                {
                    q = (q + 4 + nf + 3) & ~3;
                    var pn = Str(o, q, out _);
                    if (pn != null) name = pn;
                }
                break;
            }
        }

        var sdir = Path.Combine(outDir, Program.Safe(name));
        Directory.CreateDirectory(sdir);
        var info = new StringBuilder();
        info.AppendLine($"Shader \"{name}\"   (unity_builtin_extra pathID {pathId})");
        info.AppendLine($"D3D11 blob entries: {entries.Count}");
        info.AppendLine($"Keywords: {string.Join(" ", kwNames.Select((k, i) => $"{i}={k}"))}");
        // Property names (m_Props: name, description, attributes...) are the first strings after m_Name.
        string lightMode = "", passName = "";
        var names = new Dictionary<int, string>();
        int passNo = -1, progs = 0;
        string[] stageOf = { "vertex", "fragment", "geometry", "hull", "domain", "raytracing" };
        int stageIdx = 0;
        for (int p = p0; p < tailAt;)
        {
            var s = Str(o, p, out int nx);
            if (s != null)
            {
                if (s == "LIGHTMODE") { var v = Str(o, nx, out int nx2); if (v != null) { lightMode = v; nx = nx2; } }
                else if (s == "$Globals" && nx + 4 <= o.Length && I(o, nx) < 4096)
                {
                    // m_NameIndices map of a new pass: read (string, int) pairs backwards/forwards from here.
                    // The map starts with its count; "$Globals" sorts first, so it is the first pair.
                    int cntPos = p - 4;
                    int n = I(o, cntPos);
                    if (n > 0 && n < 4096)
                    {
                        names = new Dictionary<int, string>();
                        int q = p;
                        for (int k = 0; k < n; k++)
                        {
                            var nm = Str(o, q, out q);
                            if (nm == null) break;
                            names[I(o, q)] = nm; q += 4;
                        }
                        passNo++;
                        stageIdx = 0;
                        lightMode = "";
                        info.AppendLine($"  Pass {passNo} ({names.Count} names)");
                        nx = q;
                    }
                }
                p = nx;
                continue;
            }
            if (TryProgram(o, p, entries.Count, out var tiers, out var pidx, out int end))
            {
                // Common parameters follow the parameter blob indices.
                string common = Program.Params(o, end, int.MaxValue, names, true);
                int after = Program.LastEnd;
                string stage = stageOf[Math.Min(stageIdx, stageOf.Length - 1)];
                // Stages are serialized in order; empty stages have no records and are skipped by the
                // scan, so the stage is taken from the GPU program type instead when it is known.
                for (int t = 0; t < tiers.Count; t++)
                {
                    for (int k = 0; k < tiers[t].Count; k++)
                    {
                        var r = tiers[t][k];
                        string st = r.Gpu == 15 || r.Gpu == 2 ? "vertex" : r.Gpu == 17 || r.Gpu == 3 ? "fragment" : r.Gpu == 16 ? "geometry" : stage;
                        var kws = string.Join(" ", r.Kw.Select(x => x < kwNames.Count ? kwNames[x] : "#" + x));
                        string fn = $"p{passNo}_{Program.Safe(lightMode == "" ? "pass" : lightMode)}_{st}_b{r.Blob}.txt";
                        info.AppendLine($"    {lightMode,-14} {st,-8} tier{t} blob {r.Blob,4} gpu {r.Gpu,2} [{kws}] -> {fn}");
                        var sb = new StringBuilder();
                        sb.AppendLine($"// {name} pass {passNo} {lightMode} {st} blob {r.Blob} gpu {r.Gpu}");
                        sb.AppendLine($"// keywords: {kws}");
                        sb.AppendLine("// common parameters:");
                        sb.Append(common);
                        int pb = k < pidx[t].Length ? (int)pidx[t][k] : -1;
                        if (pb >= 0 && pb < entries.Count)
                        {
                            sb.AppendLine($"// variant parameters (blob {pb}):");
                            sb.Append(Program.Params(blob, entries[pb].off, entries[pb].len, names, false));
                        }
                        var (off, len) = entries[r.Blob];
                        int d = Program.FindDxbc(blob, off, len);
                        if (d < 0) sb.AppendLine("// no DXBC in this entry");
                        else sb.Append(D3D.Disassemble(blob, d, I(blob, d + 24)));
                        File.WriteAllText(Path.Combine(sdir, fn), sb.ToString());
                        progs++;
                    }
                }
                stageIdx++;
                p = Math.Max(after, end);
                p = (p + 3) & ~3;
                continue;
            }
            p += 4;
        }
        File.WriteAllText(Path.Combine(sdir, "_info.txt"), info.ToString());
        index.AppendLine($"{pathId,6} {name,-44} passes {passNo + 1,2} programs {progs,4}");
        Console.WriteLine($"{pathId} {name}: {passNo + 1} passes, {progs} programs");
    }
}
