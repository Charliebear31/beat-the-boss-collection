using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Skelgen;

public enum Place { Inherent, PolyGeneric, Trait, Struct, Static }

/// One Rust function generated for a C# method / constructor / accessor.
public class RFn
{
    public ISymbol Sym = null!;          // method or property
    public IMethodSymbol? Method;        // the C# method (accessor for properties)
    public string Name = "";
    public Place Place;
    public TypeInfo? PlaceOwner;          // Trait: root declaring the virtual; PolyGeneric: the class
    public bool IsAsync, IsCtor, IsAbstract, IsGetter, IsSetter, IsAuto;
    public string Generics = "";          // <T: ..>
    public List<(string name, string type, string csName)> Params = new();
    public string Ret = "()";
    public bool RetDefault = true;
    public SyntaxNode? Decl;              // for the comment block
    public string Key = "";               // "Class.Method" for todo_port
    public string? Body;                  // set = not a todo
    public string? Note;
}

public partial class Generator
{
    readonly Model M;
    public Generator(Model m) { M = m; }

    public readonly List<string> Report = new();
    public readonly Dictionary<string, int> UnwiredMessages = new();
    public readonly List<(string cls, string full)> Registry = new();
    int totalTodo;

    public void Run()
    {
        Analyze();
        foreach (var ti in Infos.Values.Where(t => t.IsLib)) { ti.Base = null; ti.IsPoly = false; ti.Subs.Clear(); }
        // BTB: base classes first, so an override can find its root's Rust name (Juice's order happened to work).
        int Depth(TypeInfo t) { int d = 0; for (var b = t.Sym.BaseType; b != null; b = b.BaseType) d++; return d; }
        foreach (var ti in Infos.Values.OrderBy(Depth).ToList()) AssignMemberNames(ti);
        Directory.CreateDirectory(Program.OutDir);
        foreach (var f in Files)
        {
            var types = f.Types.Where(t => LibTypeIncluded(t)).ToList();
            if (types.Count == 0) { f.OutPath = ""; continue; }
            EmitFile(f, types);
        }
        EmitModTree();
        EmitRegistry();
        EmitCompat();
        Worklist();
        Console.Error.WriteLine($"skelgen: wrote {Files.Count(f => f.OutPath != "")} modules, {totalTodo} todo_port bodies, {StubTypes.Count} compat stubs");
        File.WriteAllLines(Path.Combine(Program.OutDir, "..", "skelgen-report.txt"), Report);
    }

    // ---------------------------------------------------------------- naming

    static readonly HashSet<string> GcMethods = new() { "m", "get", "ptr_eq", "addr", "downgrade", "into_any", "from_any", "clone", "deref", "deref_mut", "eq", "ne", "hash", "fmt" };
    static readonly HashSet<string> CompMethods = new()
    {
        "base", "base_mut", "type_name", "awake", "on_enable", "on_disable", "start", "update", "fixed_update", "late_update",
        "on_destroy", "on_collision_enter", "on_collision_stay", "on_collision_exit", "on_trigger_enter", "on_trigger_stay",
        "on_trigger_exit", "on_joint_break", "messages", "clone_box", "remap", "load_fields",
    };
    static readonly HashSet<string> Generated = new()
    {
        "new", "statics", "load_serialized", "from_serialized", "copy_serialized", "remap_serialized", "dyn_from_slot", "into_any_rc", "ctor",
    };

    public static readonly Dictionary<string, (int min, int max, string? param)> Messages = new()
    {
        ["Awake"] = (0, 0, null), ["Start"] = (0, 0, null), ["OnEnable"] = (0, 0, null), ["OnDisable"] = (0, 0, null),
        ["OnDestroy"] = (0, 0, null), ["Update"] = (0, 0, null), ["FixedUpdate"] = (0, 0, null), ["LateUpdate"] = (0, 0, null),
        ["OnCollisionEnter"] = (0, 1, "UnityEngine.Collision"), ["OnCollisionStay"] = (0, 1, "UnityEngine.Collision"),
        ["OnCollisionExit"] = (0, 1, "UnityEngine.Collision"), ["OnTriggerEnter"] = (0, 1, "UnityEngine.Collider"),
        ["OnTriggerStay"] = (0, 1, "UnityEngine.Collider"), ["OnTriggerExit"] = (0, 1, "UnityEngine.Collider"),
        ["OnJointBreak"] = (1, 1, "float"),
    };
    static readonly HashSet<string> OtherMessages = new()
    {
        "OnGUI", "OnApplicationQuit", "OnApplicationFocus", "OnApplicationPause", "OnValidate", "Reset", "OnDrawGizmos",
        "OnDrawGizmosSelected", "OnBecameVisible", "OnBecameInvisible", "OnAnimatorMove", "OnAnimatorIK", "OnParticleCollision",
        "OnParticleTrigger", "OnTransformChildrenChanged", "OnTransformParentChanged", "OnRenderImage", "OnPreCull", "OnPreRender",
        "OnPostRender", "OnRenderObject", "OnWillRenderObject", "OnMouseDown", "OnMouseUp", "OnMouseEnter", "OnMouseExit",
        "OnMouseOver", "OnMouseDrag", "OnControllerColliderHit", "OnRectTransformDimensionsChange", "OnCanvasGroupChanged",
        "OnLevelWasLoaded", "OnServerInitialized", "OnAudioFilterRead",
    };

    public bool IsMessage(IMethodSymbol m)
    {
        if (m.IsStatic || m.IsGenericMethod || m.MethodKind != MethodKind.Ordinary) return false;
        if (!Messages.TryGetValue(m.Name, out var spec)) return false;
        if (m.Parameters.Length < spec.min || m.Parameters.Length > spec.max) return false;
        if (m.Parameters.Length == 1 && m.Parameters[0].Type.ToDisplayString() != spec.param) return false;
        if (!(m.ReturnsVoid || IsIterator(m))) return false;
        var ct = m.ContainingType;
        return Infos.TryGetValue(ct.OriginalDefinition, out var ti) && ti.IsMono;
    }

    public bool IsIterator(IMethodSymbol m)
    {
        var rt = m.ReturnType.OriginalDefinition.ToDisplayString();
        if (rt is not ("System.Collections.IEnumerator" or "System.Collections.Generic.IEnumerator<T>" or "System.Collections.IEnumerable" or "System.Collections.Generic.IEnumerable<T>")) return false;
        foreach (var r in m.DeclaringSyntaxReferences)
        {
            var n = r.GetSyntax();
            if (n.DescendantNodes().Any(x => x is YieldStatementSyntax && !x.Ancestors().TakeWhile(a => a != n).Any(a => a is LocalFunctionStatementSyntax || a is AnonymousFunctionExpressionSyntax))) return true;
        }
        return false;
    }

    public bool IsCoroutine(IMethodSymbol m) => IsIterator(m) && m.ReturnType.OriginalDefinition.ToDisplayString() is "System.Collections.IEnumerator" or "System.Collections.Generic.IEnumerator<T>";

    /// The game poly class that first declared this virtual, or null.
    public TypeInfo? VirtualRoot(ISymbol s)
    {
        if (s is IMethodSymbol m)
        {
            if (!(m.IsVirtual || m.IsAbstract || m.IsOverride)) return null;
            var o = m;
            while (o.OverriddenMethod != null) o = o.OverriddenMethod;
            if (Infos.TryGetValue(o.ContainingType.OriginalDefinition, out var ti) && ti.IsPoly && ti.Kind == TKind.Class) return ti;
            return null;
        }
        if (s is IPropertySymbol p)
        {
            if (!(p.IsVirtual || p.IsAbstract || p.IsOverride)) return null;
            var o = p;
            while (o.OverriddenProperty != null) o = o.OverriddenProperty;
            if (Infos.TryGetValue(o.ContainingType.OriginalDefinition, out var ti) && ti.IsPoly && ti.Kind == TKind.Class) return ti;
        }
        return null;
    }

    public ISymbol OriginalVirtual(ISymbol s)
    {
        if (s is IMethodSymbol m) { while (m.OverriddenMethod != null) m = m.OverriddenMethod; return m.OriginalDefinition; }
        if (s is IPropertySymbol p) { while (p.OverriddenProperty != null) p = p.OverriddenProperty; return p.OriginalDefinition; }
        return s;
    }

    public bool Included(TypeInfo ti, ISymbol m) => ti.LibMembers == null || ti.LibMembers.Contains(m);

    public static bool IsAutoProp(IPropertySymbol p)
    {
        if (p.IsAbstract || p.IsIndexer || p.ContainingType.TypeKind == TypeKind.Interface) return false;
        foreach (var r in p.DeclaringSyntaxReferences)
        {
            if (r.GetSyntax() is not PropertyDeclarationSyntax pd) return false;
            if (pd.ExpressionBody != null || pd.AccessorList == null) return false;
            if (pd.AccessorList.Accessors.Any(a => a.Body != null || a.ExpressionBody != null)) return false;
            if (pd.Modifiers.Any(x => x.IsKind(SyntaxKind.ExternKeyword))) return false;
            return true;
        }
        return false;
    }

    /// Rust names for every member (fields, statics, methods, accessors) of a type; overloads get _1, _2..
    void AssignMemberNames(TypeInfo ti)
    {
        var used = new HashSet<string>(Generated);
        used.UnionWith(GcMethods);
        if (ti.IsMono) used.UnionWith(CompMethods);
        if (ti.IsPoly) { used.Add(ti.Accessor); used.Add(ti.Accessor + "_mut"); }
        string Take(string n)
        {
            var b = n; int i = 1;
            while (used.Contains(n)) n = b + "_" + i++;
            used.Add(n);
            return n;
        }
        var fieldsUsed = new HashSet<string> { "base", "base_class" };
        string TakeField(string n)
        {
            var b = n; int i = 1;
            while (fieldsUsed.Contains(n)) n = b + "_" + i++;
            fieldsUsed.Add(n);
            return n;
        }
        var staticsUsed = new HashSet<string>();
        string TakeStatic(string n)
        {
            var b = n; int i = 1;
            while (staticsUsed.Contains(n)) n = b + "_" + i++;
            staticsUsed.Add(n);
            return n;
        }
        // Inherited field names must not be reused? (they live in base_class, so no clash.)
        foreach (var m in ti.Sym.GetMembers())
        {
            if (m.IsImplicitlyDeclared) continue;
            switch (m)
            {
                case IFieldSymbol f when f.AssociatedSymbol == null:
                    if (ti.Kind == TKind.Enum) ti.MemberNames[f] = Names.TypeIdent(f.Name);
                    else if (f.IsConst) ti.MemberNames[f] = TakeStatic(Names.Upper(f.Name));
                    else if (f.IsStatic) ti.MemberNames[f] = TakeStatic(Names.Snake(f.Name));
                    else ti.MemberNames[f] = TakeField(Names.Snake(f.Name));
                    break;
                case IEventSymbol e:
                    if (e.IsStatic) ti.MemberNames[e] = TakeStatic(Names.Snake(e.Name));
                    else ti.MemberNames[e] = TakeField(Names.Snake(e.Name));
                    break;
                case IPropertySymbol p when IsAutoProp(p):
                    ti.MemberNames[p] = p.IsStatic ? TakeStatic("bk_" + Names.Snake(p.Name)) : TakeField("bk_" + Names.Snake(p.Name));
                    break;
            }
        }
        // consts are associated items too (UPPER case, separate in practice)
        foreach (var m in ti.Sym.GetMembers().OfType<IFieldSymbol>().Where(f => f.IsConst)) used.Add(ti.MemberNames[m]);
        // BTB: reserve the inherited names of overrides first, so a new overload declared earlier in the class
        // (EZ GUI's AutoSpriteBase.PlayAnim(UVAnimation, int) before its override PlayAnim(int)) cannot take them.
        foreach (var m in ti.Sym.GetMembers().OfType<IMethodSymbol>())
        {
            if (m.IsImplicitlyDeclared || !m.IsOverride) continue;
            var vr0 = VirtualRoot(m);
            if (vr0 == null || vr0 == ti) continue;
            var orig0 = OriginalVirtual(m);
            if (Infos.TryGetValue(orig0.ContainingType.OriginalDefinition, out var oti0) && oti0.MemberNames.TryGetValue(orig0, out var on0)) used.Add(on0);
        }
        foreach (var m in ti.Sym.GetMembers())
        {
            if (m.IsImplicitlyDeclared) continue;
            if (!Included(ti, m)) continue;
            if (m is IMethodSymbol ms && ms.MethodKind is MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Conversion or MethodKind.ExplicitInterfaceImplementation)
            {
                string n;
                if (ms.MethodKind == MethodKind.UserDefinedOperator || ms.MethodKind == MethodKind.Conversion) n = Names.Snake(ms.Name);
                else if (ms.MethodKind == MethodKind.ExplicitInterfaceImplementation) n = Names.Snake(ms.Name.Split('.').Last());
                else n = Names.Snake(ms.Name);
                if (ti.IsMono && CompMethods.Contains(n) && IsMessage(ms)) { used.Remove(n); }
                else if (ti.IsMono && CompMethods.Contains(n)) n += "_";
                // a virtual override keeps the name of the root declaration
                var vr = VirtualRoot(ms);
                if (vr != null && ms.IsOverride && vr != ti)
                {
                    var orig = OriginalVirtual(ms);
                    if (Infos.TryGetValue(orig.ContainingType.OriginalDefinition, out var oti) && oti.MemberNames.TryGetValue(orig, out var on)) { ti.MemberNames[ms] = on; continue; }
                }
                ti.MemberNames[ms] = Take(n);
            }
        }
        foreach (var p in ti.Sym.GetMembers().OfType<IPropertySymbol>())
        {
            if (p.IsImplicitlyDeclared) continue;
            string g = p.IsIndexer ? "get_item" : Names.Snake(p.Name);
            string s = p.IsIndexer ? "set_item" : "set_" + Names.Snake(p.Name).TrimEnd('_');
            var vr = VirtualRoot(p);
            if (vr != null && p.IsOverride && vr != ti)
            {
                var orig = (IPropertySymbol)OriginalVirtual(p);
                if (Infos.TryGetValue(orig.ContainingType.OriginalDefinition, out var oti) && oti.MemberNames.TryGetValue(orig, out var on))
                {
                    ti.MemberNames[p] = on;
                    PropSetter[p] = PropSetter.GetValueOrDefault(orig, "set_" + on);
                    continue;
                }
            }
            if (ti.IsMono && CompMethods.Contains(g)) g += "_";
            var gn = Take(g);
            var sn = Take(s);
            PropGetter[p] = gn;
            PropSetter[p] = sn;
            if (!ti.MemberNames.ContainsKey(p)) ti.MemberNames[p] = gn;
            else ti.MemberNames[p] = ti.MemberNames[p]; // auto prop: backing field name stays
        }
        foreach (var f in ti.Sym.GetMembers().OfType<IFieldSymbol>().Where(f => f.IsStatic && !f.IsConst && f.AssociatedSymbol == null))
        {
            var n = ti.MemberNames[f];
            StaticGetter[f] = Take(n);
            StaticSetter[f] = Take("set_" + n.TrimEnd('_'));
        }
        foreach (var e in ti.Sym.GetMembers().OfType<IEventSymbol>().Where(e => e.IsStatic))
        {
            StaticGetter[e] = Take(ti.MemberNames[e]);
        }
        foreach (var p in ti.Sym.GetMembers().OfType<IPropertySymbol>().Where(p => p.IsStatic && IsAutoProp(p))) { }
        int ci = 0;
        foreach (var c in ti.Sym.InstanceConstructors.Where(c => !c.IsImplicitlyDeclared && Included(ti, c)))
        {
            CtorName[c] = ci == 0 ? "new" : "new_" + ci;
            if (ci > 0) used.Add(CtorName[c]);
            ci++;
        }
    }

    public readonly Dictionary<ISymbol, string> PropGetter = new(SymbolEqualityComparer.Default);
    public readonly Dictionary<ISymbol, string> PropSetter = new(SymbolEqualityComparer.Default);
    public readonly Dictionary<ISymbol, string> StaticGetter = new(SymbolEqualityComparer.Default);
    public readonly Dictionary<ISymbol, string> StaticSetter = new(SymbolEqualityComparer.Default);
    public readonly Dictionary<ISymbol, string> CtorName = new(SymbolEqualityComparer.Default);

    public string Name(ISymbol s)
    {
        var ct = s.ContainingType?.OriginalDefinition;
        if (ct != null && Infos.TryGetValue(ct, out var ti) && ti.MemberNames.TryGetValue(s.OriginalDefinition, out var n)) return n;
        return Names.Snake(s.Name);
    }
}
