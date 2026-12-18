using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Skelgen;

public enum TKind { Class, StaticClass, Struct, Enum, Interface, Delegate }

public class TypeInfo
{
    public INamedTypeSymbol Sym = null!;
    public TKind Kind;
    public string Name = "";          // Rust type name (nested: Outer_Inner)
    public string Module = "";        // crate::game::xxx
    public FileOut File = null!;
    public bool IsMono, IsSO, IsAbstract, IsPoly, IsGeneric, IsLib, IsSerializable;
    public TypeInfo? Base;             // game base class
    public List<TypeInfo> Subs = new();
    public string VirtTrait => Name + "Virtual";
    public string Accessor => Names.Snake(Name);       // quest() / quest_mut()
    public string? AliasTo;            // hand-ported type (NewWorld)
    public HashSet<ISymbol>? LibMembers; // library type: only these members
    public Dictionary<ISymbol, string> MemberNames = new(SymbolEqualityComparer.Default);
    public string FullPath => Module + "::" + Name;
    public TypeInfo Root { get { var t = this; while (t.Base != null) t = t.Base; return t; } }
    public IEnumerable<TypeInfo> Ancestors() { for (var b = Base; b != null; b = b.Base) yield return b; }
    public IEnumerable<TypeInfo> AllConcreteInHierarchy()
    {
        if (!IsAbstract) yield return this;
        foreach (var s in Subs) foreach (var x in s.AllConcreteInHierarchy()) yield return x;
    }
}

public class FileOut
{
    public string Rel = "";            // relative .cs path
    public string Dir = "";            // namespace dir module ("" = root)
    public string ModName = "";
    public string Module = "";         // crate::game::[dir::]mod
    public string OutPath = "";
    public SyntaxTree Tree = null!;
    public List<TypeInfo> Types = new();
    public bool IsLib;
    public string Note = "";
    // worklist
    public int BodyLines, TodoCount;
    public HashSet<string> RefModules = new();
}

public partial class Generator
{
    public readonly Dictionary<INamedTypeSymbol, TypeInfo> Infos = new(SymbolEqualityComparer.Default);
    public readonly List<FileOut> Files = new();
    public readonly HashSet<ISymbol> NullableStrings = new(SymbolEqualityComparer.Default);
    public readonly HashSet<ISymbol> LibUsed = new(SymbolEqualityComparer.Default);
    public static readonly string[] LibPrefixes = { "FullSerializer", "AsImpL" };

    public static bool IsLibNs(INamespaceSymbol? ns)
    {
        var n = ns?.ToDisplayString() ?? "";
        return LibPrefixes.Any(p => n == p || n.StartsWith(p + "."));
    }

    public bool InheritsFrom(INamedTypeSymbol t, string fullName)
    {
        for (var b = t.BaseType; b != null; b = b.BaseType)
            if (b.OriginalDefinition.ToDisplayString() == fullName) return true;
        return false;
    }

    public bool IsUnityObject(ITypeSymbol t)
    {
        if (t is not INamedTypeSymbol n) return false;
        for (INamedTypeSymbol? b = n; b != null; b = b.BaseType)
            if (b.ToDisplayString() == "UnityEngine.Object") return true;
        return false;
    }

    public bool IsComponentType(ITypeSymbol t)
    {
        if (t is not INamedTypeSymbol n) return false;
        for (INamedTypeSymbol? b = n; b != null; b = b.BaseType)
            if (b.ToDisplayString() == "UnityEngine.Component") return true;
        return false;
    }

    void Analyze()
    {
        // Files and types.
        foreach (var tree in M.Trees)
        {
            var rel = M.RelPath[tree];
            if (Program.Skip.Any(p => rel.StartsWith(p, StringComparison.Ordinal))) continue;
            var dir = Path.GetDirectoryName(rel) ?? "";
            var f = new FileOut { Rel = rel, Tree = tree };
            f.Dir = dir.Length == 0 ? "" : Names.ModName(dir);
            f.ModName = Names.ModName(Path.GetFileNameWithoutExtension(rel));
            f.Module = "crate::" + Program.Mod + "::" + (f.Dir.Length > 0 ? f.Dir + "::" : "") + f.ModName;
            f.OutPath = Path.Combine(Program.OutDir, f.Dir, f.ModName + ".rs");
            var src = tree.GetText().ToString();
            if (dir == "SFB" || src.Contains("using Ookii") || src.Contains("System.Windows.Forms"))
                f.Note = "PC only (native file dialogs): no Wii U equivalent; keep these bodies as stubs.";
            else if (src.Contains("using Steamworks") || src.Contains("Steamworks."))
                f.Note = "Uses Steamworks (PC only, no Steam on Wii U): stub the Steam calls (PORTING.md).";
            else if (rel.StartsWith("FullSerializer"))
                f.Note = "FullSerializer (JSON saves): only the calls the game makes; a Rust JSON port replaces it later.";
            Files.Add(f);
        }
        // de-dup module names inside one dir
        foreach (var g in Files.GroupBy(f => f.Dir + "/" + f.ModName).Where(g => g.Count() > 1))
        {
            int i = 0;
            foreach (var f in g.Skip(1))
            {
                i++;
                f.ModName += "_" + i;
                f.Module = "crate::" + Program.Mod + "::" + (f.Dir.Length > 0 ? f.Dir + "::" : "") + f.ModName;
                f.OutPath = Path.Combine(Program.OutDir, f.Dir, f.ModName + ".rs");
            }
        }
        var fileByTree = Files.ToDictionary(f => f.Tree);
        foreach (var s in M.SourceTypes)
        {
            if (Infos.ContainsKey(s)) continue;
            var loc = s.Locations.First(l => l.IsInSource);
            var f = fileByTree[loc.SourceTree!];
            var ti = new TypeInfo { Sym = s, File = f, Module = f.Module };
            ti.Kind = s.TypeKind switch
            {
                TypeKind.Enum => TKind.Enum,
                TypeKind.Struct => TKind.Struct,
                TypeKind.Interface => TKind.Interface,
                TypeKind.Delegate => TKind.Delegate,
                _ => s.IsStatic ? TKind.StaticClass : TKind.Class,
            };
            var chain = new List<string>();
            for (INamedTypeSymbol? c = s; c != null; c = c.ContainingType) chain.Insert(0, Names.TypeIdent(c.Name));
            ti.Name = string.Join("_", chain);
            if (Names.PreludeTypes.Contains(ti.Name)) ti.Name = "Cs" + ti.Name;
            ti.IsGeneric = s.TypeParameters.Length > 0 || (s.ContainingType?.TypeParameters.Length ?? 0) > 0;
            ti.IsAbstract = s.IsAbstract && ti.Kind == TKind.Class;
            ti.IsMono = InheritsFrom(s, "UnityEngine.MonoBehaviour");
            ti.IsSO = InheritsFrom(s, "UnityEngine.ScriptableObject");
            ti.IsLib = IsLibNs(s.ContainingNamespace);
            ti.IsSerializable = s.IsSerializable || s.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializableAttribute");
            f.Types.Add(ti);
            f.IsLib |= ti.IsLib;
            Infos[s] = ti;
        }
        // Inheritance among game types.
        foreach (var ti in Infos.Values)
        {
            if (ti.Kind != TKind.Class) continue;
            var b = ti.Sym.BaseType;
            if (b != null && Infos.TryGetValue(b.OriginalDefinition, out var bi) && bi.Kind == TKind.Class)
            {
                ti.Base = bi;
                bi.Subs.Add(ti);
            }
        }
        foreach (var ti in Infos.Values) ti.IsPoly = ti.Subs.Count > 0;
        LibraryReachability();
        NullableStringScan();
        NewWorldAliases();
    }

    /// Library namespaces (FullSerializer, AsImpL): keep only what game code references.
    void LibraryReachability()
    {
        var work = new Stack<ISymbol>();
        void Use(ISymbol? s)
        {
            if (s == null) return;
            s = s.OriginalDefinition;
            if (s is IMethodSymbol { MethodKind: MethodKind.PropertyGet or MethodKind.PropertySet } am && am.AssociatedSymbol != null) s = am.AssociatedSymbol.OriginalDefinition;
            if (s is IMethodSymbol { ReducedFrom: { } rf }) s = rf.OriginalDefinition;
            INamedTypeSymbol? t = s as INamedTypeSymbol ?? s.ContainingType;
            if (t == null || !Infos.TryGetValue(t.OriginalDefinition, out var ti) || !ti.IsLib) return;
            if (LibUsed.Add(s)) work.Push(s);
            // containing types of nested types
            for (var c = t; c != null; c = c.ContainingType)
                if (Infos.ContainsKey(c.OriginalDefinition) && LibUsed.Add(c.OriginalDefinition)) work.Push(c.OriginalDefinition);
        }
        void UseType(ITypeSymbol? t)
        {
            switch (t)
            {
                case null: return;
                case IArrayTypeSymbol a: UseType(a.ElementType); return;
                case INamedTypeSymbol n:
                    Use(n);
                    foreach (var x in n.TypeArguments) UseType(x);
                    return;
            }
        }
        foreach (var f in Files.Where(f => !f.IsLib))
        {
            var sm = M.Comp.GetSemanticModel(f.Tree);
            foreach (var node in f.Tree.GetRoot().DescendantNodes())
            {
                if (node is ExpressionSyntax or TypeSyntax || node is ConstructorInitializerSyntax)
                {
                    var si = sm.GetSymbolInfo(node);
                    Use(si.Symbol);
                    foreach (var c in si.CandidateSymbols) Use(c);
                }
            }
            foreach (var ti in f.Types)
            {
                UseType(ti.Sym.BaseType);
                foreach (var i in ti.Sym.Interfaces) UseType(i);
            }
        }
        while (work.Count > 0)
        {
            var s = work.Pop();
            switch (s)
            {
                case IFieldSymbol fs: UseType(fs.Type); break;
                case IPropertySymbol ps: UseType(ps.Type); foreach (var p in ps.Parameters) UseType(p.Type); break;
                case IMethodSymbol ms: UseType(ms.ReturnType); foreach (var p in ms.Parameters) UseType(p.Type); break;
                case IEventSymbol es: UseType(es.Type); break;
                case INamedTypeSymbol nt:
                    if (nt.TypeKind == TypeKind.Enum) foreach (var m in nt.GetMembers().OfType<IFieldSymbol>()) LibUsed.Add(m);
                    if (nt.DelegateInvokeMethod is { } inv) { UseType(inv.ReturnType); foreach (var p in inv.Parameters) UseType(p.Type); }
                    if (nt.TypeKind == TypeKind.Struct)
                        foreach (var m in nt.GetMembers().OfType<IFieldSymbol>().Where(x => !x.IsStatic)) Use(m);
                    break;
            }
        }
        foreach (var ti in Infos.Values.Where(t => t.IsLib))
        {
            ti.LibMembers = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var m in ti.Sym.GetMembers()) if (LibUsed.Contains(m.OriginalDefinition)) ti.LibMembers.Add(m);
        }
    }

    public bool LibTypeIncluded(TypeInfo ti) => !ti.IsLib || LibUsed.Contains(ti.Sym);

    /// `Option<String>` for string fields/properties the code tests for (or sets to) null.
    void NullableStringScan()
    {
        foreach (var f in Files)
        {
            var sm = M.Comp.GetSemanticModel(f.Tree);
            void Mark(ExpressionSyntax? e)
            {
                if (e == null) return;
                var s = sm.GetSymbolInfo(e).Symbol;
                if (s is IFieldSymbol { Type.SpecialType: SpecialType.System_String } or IPropertySymbol { Type.SpecialType: SpecialType.System_String })
                    NullableStrings.Add(s.OriginalDefinition);
            }
            bool IsNull(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.NullLiteralExpression);
            foreach (var n in f.Tree.GetRoot().DescendantNodes())
            {
                switch (n)
                {
                    case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.EqualsExpression) || b.IsKind(SyntaxKind.NotEqualsExpression):
                        if (IsNull(b.Right)) Mark(b.Left);
                        if (IsNull(b.Left)) Mark(b.Right);
                        break;
                    case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.CoalesceExpression):
                        Mark(b.Left);
                        break;
                    case IsPatternExpressionSyntax ip when ip.Pattern is ConstantPatternSyntax cp && IsNull(cp.Expression):
                        Mark(ip.Expression);
                        break;
                    case ConditionalAccessExpressionSyntax ca:
                        Mark(ca.Expression);
                        break;
                    case AssignmentExpressionSyntax a when IsNull(a.Right):
                        Mark(a.Left);
                        break;
                    case InvocationExpressionSyntax inv when inv.Expression.ToString() is "string.IsNullOrEmpty" or "string.IsNullOrWhiteSpace" or "String.IsNullOrEmpty":
                        if (inv.ArgumentList.Arguments.Count == 1) Mark(inv.ArgumentList.Arguments[0].Expression);
                        break;
                }
            }
        }
    }

    // ---------------------------------------------------------------- NewWorld hand port
    public readonly HashSet<string> NewWorldFns = new();
    public readonly HashSet<string> NewWorldTypes = new();

    void NewWorldAliases()
    {
        if (!System.IO.File.Exists(Program.NewWorldRs)) return;
        foreach (var line in System.IO.File.ReadAllLines(Program.NewWorldRs))
        {
            var t = line.Trim();
            var m = System.Text.RegularExpressions.Regex.Match(t, @"^pub fn ([a-z0-9_]+)\(");
            if (m.Success && !line.StartsWith(" ")) NewWorldFns.Add(m.Groups[1].Value);
            m = System.Text.RegularExpressions.Regex.Match(t, @"^pub struct (\w+)");
            if (m.Success) NewWorldTypes.Add(m.Groups[1].Value);
        }
        foreach (var ti in Infos.Values)
        {
            if (ti.Sym.ContainingType?.Name != "NewWorld" || ti.Sym.ContainingType.ContainingType != null) continue;
            if (NewWorldTypes.Contains(ti.Sym.Name) && ti.Sym.Name is "ChunkData")
                ti.AliasTo = "crate::new_world::" + ti.Sym.Name;
        }
    }
}
