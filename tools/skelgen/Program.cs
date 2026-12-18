// skelgen: C# (decompiled Juice Galaxy, juice/work/src) -> Rust skeletons (juice/wip/skelgen/game).
// Usage: skelgen [survey|gen] [--src DIR] [--out DIR] [--managed DIR] [--engine DIR] [--export DIR]
// See juice/PORTING.md for the type mapping this implements.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Skelgen;

public static class Program
{
    public static string Juice = @"C:\Users\ilove\pvz-wiiu-port\btb";
    /// BTB: the game module under crate:: (btb1, btb2, ...); --mod.
    public static string Mod = "btb1";
    public static string SrcDir = "";
    public static string OutDir = "";
    public static string ManagedDir = @"C:\Users\ilove\Downloads\Juice Galaxy\Juice Galaxy_Data\Managed";
    public static string EngineDir = "";
    public static string ExportDir = "";
    public static string NewWorldRs = "";
    public static string[] Skip = Array.Empty<string>();

    public static int Main(string[] args)
    {
        SrcDir = Path.Combine(Juice, "work", "src");
        OutDir = Path.Combine(Juice, "wip", "skelgen", "game");
        EngineDir = Path.Combine(Juice, "core", "src", "engine");
        ExportDir = Path.Combine(Juice, "work", "export", "ExportedProject", "Assets");
        NewWorldRs = Path.Combine(Juice, "core", "src", "new_world.rs");
        string mode = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "gen";
        for (int i = 0; i < args.Length - 1; i++)
        {
            switch (args[i])
            {
                case "--src": SrcDir = Path.GetFullPath(args[++i]); break;
                case "--mod": Mod = args[++i]; break;
                case "--out": OutDir = Path.GetFullPath(args[++i]); break;
                case "--managed": ManagedDir = Path.GetFullPath(args[++i]); break;
                case "--engine": EngineDir = Path.GetFullPath(args[++i]); break;
                case "--export": ExportDir = Path.GetFullPath(args[++i]); break;
                case "--newworld": NewWorldRs = Path.GetFullPath(args[++i]); break;
                // BTB3: comma list of source folder prefixes (e.g. BestHTTP,Org.BouncyCastle) compiled for binding
                // but given no Rust skeleton (network/SDK code the port replaces).
                case "--skip": Skip = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries); break;
            }
        }
        var model = Model.Load(SrcDir, ManagedDir);
        if (mode == "survey") { Survey.Run(model); return 0; }
        var gen = new Generator(model);
        gen.Run();
        return 0;
    }
}

/// The parsed + bound C# project.
public class Model
{
    public CSharpCompilation Comp = null!;
    public List<SyntaxTree> Trees = new();
    public Dictionary<SyntaxTree, string> RelPath = new();
    public List<INamedTypeSymbol> SourceTypes = new();

    public static Model Load(string src, string managed)
    {
        var m = new Model();
        var opts = new CSharpParseOptions(LanguageVersion.Latest);
        foreach (var f in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            var rel = Path.GetRelativePath(src, f);
            if (rel.StartsWith("Properties" + Path.DirectorySeparatorChar) || rel.Contains(Path.DirectorySeparatorChar + "Properties" + Path.DirectorySeparatorChar)) continue;
            var text = File.ReadAllText(f);
            var t = CSharpSyntaxTree.ParseText(text, opts, path: f);
            m.Trees.Add(t);
            m.RelPath[t] = rel;
        }
        var refs = new List<MetadataReference>();
        foreach (var d in Directory.GetFiles(managed, "*.dll"))
        {
            var n = Path.GetFileName(d);
            // BTB: the firstpass assembly is decompiled into the same source tree, so its DLL would define every type twice.
            if (n == "Assembly-CSharp.dll" || n == "Assembly-CSharp-firstpass.dll" || n == "Assembly-UnityScript-firstpass.dll") continue;
            try { refs.Add(MetadataReference.CreateFromFile(d)); } catch { }
        }
        m.Comp = CSharpCompilation.Create("Assembly-CSharp", m.Trees, refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        var errs = m.Comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Console.Error.WriteLine($"skelgen: {m.Trees.Count} files, {errs.Count} C# compile errors");
        foreach (var g in errs.GroupBy(e => e.Id).OrderByDescending(g => g.Count())) Console.Error.WriteLine($"  {g.Key} x{g.Count()}: {g.First()}");
        foreach (var t in m.Trees)
        {
            if (Program.Skip.Any(p => m.RelPath[t].StartsWith(p, StringComparison.Ordinal))) continue;
            var sm = m.Comp.GetSemanticModel(t);
            foreach (var td in t.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
            {
                if (sm.GetDeclaredSymbol(td) is INamedTypeSymbol s) m.SourceTypes.Add(s);
            }
            foreach (var dd in t.GetRoot().DescendantNodes().OfType<DelegateDeclarationSyntax>())
            {
                if (sm.GetDeclaredSymbol(dd) is INamedTypeSymbol s) m.SourceTypes.Add(s);
            }
        }
        return m;
    }

    public bool IsSource(ITypeSymbol t) => t.Locations.Any(l => l.IsInSource);
}

public static class Survey
{
    public static void Run(Model m)
    {
        var counts = new Dictionary<string, int>();
        void Add(ITypeSymbol? t)
        {
            if (t == null) return;
            if (t is IArrayTypeSymbol a) { Add(a.ElementType); return; }
            if (t is IPointerTypeSymbol p) { Add(p.PointedAtType); return; }
            if (t is ITypeParameterSymbol) return;
            if (t is INamedTypeSymbol n)
            {
                foreach (var ta in n.TypeArguments) Add(ta);
                if (m.IsSource(n)) return;
                var key = n.OriginalDefinition.ToDisplayString() + "  [" + n.TypeKind + "]";
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }
        }
        foreach (var t in m.SourceTypes)
        {
            Add(t.BaseType);
            foreach (var i in t.Interfaces) Add(i);
            foreach (var mem in t.GetMembers())
            {
                switch (mem)
                {
                    case IFieldSymbol f: Add(f.Type); break;
                    case IPropertySymbol p: Add(p.Type); foreach (var pp in p.Parameters) Add(pp.Type); break;
                    case IMethodSymbol me: Add(me.ReturnType); foreach (var pp in me.Parameters) Add(pp.Type); break;
                    case IEventSymbol e: Add(e.Type); break;
                }
            }
            if (t.DelegateInvokeMethod is { } inv) { Add(inv.ReturnType); foreach (var pp in inv.Parameters) Add(pp.Type); }
        }
        foreach (var kv in counts.OrderByDescending(k => k.Value)) Console.WriteLine($"{kv.Value,5} {kv.Key}");
        Console.WriteLine($"source types: {m.SourceTypes.Count}");
    }
}
