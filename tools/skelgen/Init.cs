using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Skelgen;

/// C# initializers -> Rust expressions, when they are simple (literals, constants, `new T()` of known
/// types, Vector3.zero...). Anything else: `Default::default()` and a `// PORT: init` note.
public partial class Generator
{
    (string init, string? note) FieldInit(IFieldSymbol f, string rustType)
    {
        var decl = f.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as VariableDeclaratorSyntax;
        var e = decl?.Initializer?.Value;
        if (e == null) return (DefaultFor(f.Type, rustType), null);
        var m = M.Comp.GetSemanticModel(e.SyntaxTree);
        var r = Expr(e, f.Type, rustType, m, f);
        if (r != null) return (r, null);
        return (DefaultFor(f.Type, rustType), Flat(e.ToString()));
    }

    (string init, string? note) PropInit(IPropertySymbol p, string rustType)
    {
        var decl = p.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as PropertyDeclarationSyntax;
        var e = decl?.Initializer?.Value;
        if (e == null) return (DefaultFor(p.Type, rustType), null);
        var m = M.Comp.GetSemanticModel(e.SyntaxTree);
        var r = Expr(e, p.Type, rustType, m, p);
        if (r != null) return (r, null);
        return (DefaultFor(p.Type, rustType), Flat(e.ToString()));
    }

    static string Flat(string s)
    {
        s = s.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        while (s.Contains("  ")) s = s.Replace("  ", " ");
        return s.Length > 160 ? s[..160] + " ..." : s;
    }

    /// The C# default value of a type (0, false, null) in Rust.
    string DefaultFor(ITypeSymbol t, string rustType) => "Default::default()";

    string? Expr(ExpressionSyntax e, ITypeSymbol target, string rustType, SemanticModel m, ISymbol? owner)
    {
        // constants (literals, const fields, arithmetic on them)
        var cv = m.GetConstantValue(e);
        if (cv.HasValue)
        {
            if (cv.Value == null) return rustType.StartsWith("Option<") ? "None" : (rustType == "String" ? null : null);
            var lit = ConstLit(cv.Value, target, false);
            if (lit != null && rustType == "Option<String>") return $"Some({lit})";
            return lit;
        }
        // an implicit conversion (float3 -> Vector3, int -> float...) the Rust types do not share: bail out
        var tinfo = m.GetTypeInfo(e);
        if (tinfo.Type != null && tinfo.ConvertedType != null && !SymbolEqualityComparer.Default.Equals(tinfo.Type, tinfo.ConvertedType)
            && Map(tinfo.Type, Use.Field, fc) != Map(tinfo.ConvertedType, Use.Field, fc))
            return null;
        switch (e)
        {
            case ParenthesizedExpressionSyntax pe: return Expr(pe.Expression, target, rustType, m, owner);
            case DefaultExpressionSyntax: return "Default::default()";
            case LiteralExpressionSyntax l when l.IsKind(SyntaxKind.DefaultLiteralExpression): return "Default::default()";
            case CastExpressionSyntax ce: return Expr(ce.Expression, target, rustType, m, owner);
            case MemberAccessExpressionSyntax ma:
            {
                var s = m.GetSymbolInfo(ma).Symbol;
                if (s is IPropertySymbol or IFieldSymbol)
                {
                    var full = s.ContainingType?.ToDisplayString() + "." + s.Name;
                    if (StaticProps.TryGetValue(full, out var v)) return v;
                    if (full == "string.Empty") return rustType == "Option<String>" ? "Some(String::new())" : "String::new()";
                }
                return null;
            }
            case ObjectCreationExpressionSyntax oc: return New(m.GetTypeInfo(oc).Type, oc.ArgumentList, oc.Initializer, rustType, m);
            case ImplicitObjectCreationExpressionSyntax ioc: return New(m.GetTypeInfo(ioc).Type, ioc.ArgumentList, ioc.Initializer, rustType, m);
            case ArrayCreationExpressionSyntax ac:
            {
                var at = m.GetTypeInfo(ac).Type as IArrayTypeSymbol;
                if (at == null || at.Rank != 1) return null;
                if (ac.Initializer != null) return VecInit(at.ElementType, ac.Initializer.Expressions, m);
                var size = ac.Type.RankSpecifiers[0].Sizes.FirstOrDefault();
                if (size == null) return "Vec::new()";
                var sz = m.GetConstantValue(size);
                if (!sz.HasValue || sz.Value is not int n) return null;
                if (n == 0) return "Vec::new()";
                return $"vec![Default::default(); {n}]";
            }
            case ImplicitArrayCreationExpressionSyntax iac:
            {
                if (m.GetTypeInfo(iac).Type is not IArrayTypeSymbol at) return null;
                return VecInit(at.ElementType, iac.Initializer.Expressions, m);
            }
            case InitializerExpressionSyntax ie when target is IArrayTypeSymbol at2:
                return VecInit(at2.ElementType, ie.Expressions, m);
            case PrefixUnaryExpressionSyntax pu when pu.IsKind(SyntaxKind.UnaryMinusExpression):
            {
                var inner = Expr(pu.Operand, target, rustType, m, owner);
                return inner == null ? null : "-" + inner;
            }
            case CollectionExpressionSyntax ce2 when ce2.Elements.Count == 0:
                return "Default::default()";
        }
        return null;
    }

    string? VecInit(ITypeSymbol el, SeparatedSyntaxList<ExpressionSyntax> items, SemanticModel m)
    {
        var parts = new List<string>();
        var rt = Map(el, Use.Inner, fc);
        foreach (var x in items)
        {
            var r = Expr(x, el, rt, m, null);
            if (r == null) return null;
            parts.Add(r);
        }
        return parts.Count == 0 ? "Vec::new()" : "vec![" + string.Join(", ", parts) + "]";
    }

    string? New(ITypeSymbol? t, ArgumentListSyntax? args, InitializerExpressionSyntax? init, string rustType, SemanticModel m)
    {
        if (t is not INamedTypeSymbol n) return null;
        var key = n.OriginalDefinition.ToDisplayString();
        var a = args?.Arguments.Select(x => x.Expression).ToList() ?? new List<ExpressionSyntax>();
        // collections
        if (VecLike.Contains(key) || key is "System.Collections.Generic.Queue<T>" or "System.Collections.Generic.HashSet<T>" or "System.Collections.Generic.SortedDictionary<TKey, TValue>"
            || DictLike.Contains(key))
        {
            if (a.Count == 1 && m.GetTypeInfo(a[0]).Type?.SpecialType == SpecialType.System_Int32) a.Clear(); // capacity
            if (a.Count > 0) return null;
            if (init != null && init.Expressions.Count > 0)
            {
                if (VecLike.Contains(key)) return VecInit(n.TypeArguments[0], init.Expressions, m);
                return null;
            }
            return VecLike.Contains(key) ? "Vec::new()" : "Default::default()";
        }
        if (init != null && init.Expressions.Count > 0) return null;
        string? F(int i, ITypeSymbol tt)
        {
            if (i >= a.Count) return null;
            return Expr(a[i], tt, Map(tt, Use.Inner, fc), m, null);
        }
        var fl = M.Comp.GetSpecialType(SpecialType.System_Single);
        var it = M.Comp.GetSpecialType(SpecialType.System_Int32);
        string? Args(ITypeSymbol tt, int count)
        {
            var l = new List<string>();
            for (int i = 0; i < count; i++) { var v = F(i, tt); if (v == null) return null; l.Add(v); }
            return string.Join(", ", l);
        }
        switch (key)
        {
            case "UnityEngine.Vector2": return a.Count == 0 ? $"{fc.Ref(E + "Vec2")}::ZERO" : Args(fl, 2) is { } v2 ? $"{fc.Ref(E + "Vec2")}::new({v2})" : null;
            case "UnityEngine.Vector3":
                if (a.Count == 0) return $"{fc.Ref(E + "Vec3")}::ZERO";
                if (a.Count == 2) return Args(fl, 2) is { } v32 ? $"{fc.Ref(E + "Vec3")}::new({v32}, 0.0)" : null;
                return Args(fl, 3) is { } v3 ? $"{fc.Ref(E + "Vec3")}::new({v3})" : null;
            case "UnityEngine.Vector4": return a.Count == 0 ? $"{fc.Ref(E + "Vec4")}::ZERO" : a.Count == 4 && Args(fl, 4) is { } v4 ? $"{fc.Ref(E + "Vec4")}::new({v4})" : null;
            case "UnityEngine.Color":
                if (a.Count == 0) return $"{fc.Ref(E + "Vec4")}::ZERO";
                if (a.Count == 3) return Args(fl, 3) is { } c3 ? $"{fc.Ref(E + "Vec4")}::new({c3}, 1.0)" : null;
                return Args(fl, 4) is { } c4 ? $"{fc.Ref(E + "Vec4")}::new({c4})" : null;
            case "UnityEngine.Quaternion": return a.Count == 4 && Args(fl, 4) is { } q ? $"{fc.Ref(E + "Quat")}::from_xyzw({q})" : null;
            case "UnityEngine.Vector2Int": return a.Count == 0 ? "Default::default()" : Args(it, 2) is { } i2 ? $"{fc.Ref("crate::unity::Vector2Int")}::new({i2})" : null;
            case "UnityEngine.Vector3Int": return a.Count == 0 ? "Default::default()" : Args(it, 3) is { } i3 ? $"uc::Vector3Int::new({i3})" : null;
            case "UnityEngine.RectInt": return a.Count == 0 ? "Default::default()" : Args(it, 4) is { } ri ? $"{fc.Ref("crate::unity::RectInt")}::new({ri})" : null;
            case "UnityEngine.Rect": return a.Count == 0 ? "Default::default()" : Args(fl, 4) is { } rr ? $"{RectNew(rr)}" : null;
            case "UnityEngine.AnimationCurve":
            case "UnityEngine.Gradient":
            case "UnityEngine.Events.UnityEvent":
                return a.Count == 0 ? "Default::default()" : null;
            case "Unity.Mathematics.float2": return Args(fl, 2) is { } f2 ? $"[{f2}]" : null;
            case "Unity.Mathematics.float3": return Args(fl, 3) is { } f3 ? $"[{f3}]" : null;
            case "Unity.Mathematics.int2": return Args(it, 2) is { } n2 ? $"[{n2}]" : null;
            case "System.Text.StringBuilder": return null;
            case "System.Random": return null;
        }
        if (Infos.TryGetValue(n.OriginalDefinition, out var ti))
        {
            if (ti.AliasTo != null) return a.Count == 0 ? "Default::default()" : null;
            var ctor = m.GetSymbolInfo(args?.Parent ?? (SyntaxNode)init!).Symbol as IMethodSymbol;
            if (ti.Kind == TKind.Struct)
            {
                if (a.Count == 0) return "Default::default()";
                if (ctor == null || !CtorName.TryGetValue(ctor.OriginalDefinition, out var sn)) return null;
                var sargs = CtorArgs(ctor, a, m);
                return sargs == null ? null : $"{fc.Ref(ti.FullPath)}::{sn}({sargs})";
            }
            if (ti.Kind != TKind.Class || ti.IsAbstract || ti.IsMono || ti.IsGeneric || ti.IsLib) return null;
            string call;
            if (ctor == null || ctor.IsImplicitlyDeclared)
            {
                if (a.Count > 0) return null;
                call = $"{Gc}::new({fc.Ref(ti.FullPath)}::default())";
            }
            else
            {
                if (!CtorName.TryGetValue(ctor.OriginalDefinition, out var cn)) return null;
                var cargs = CtorArgs(ctor, a, m);
                if (cargs == null) return null;
                call = $"{fc.Ref(ti.FullPath)}::{cn}({cargs})";
            }
            fc.RefFiles.Add(ti.File.Module);
            if (ti.IsPoly) return $"Some({call} as {Gc}<dyn {fc.Ref(ti.Module + "::" + ti.VirtTrait)}>)";
            return $"Some({call})";
        }
        return null;
    }

    string RectNew(string args)
    {
        var p = args.Split(", ");
        return $"{fc.Ref(E + "ui::Rect")} {{ x: {p[0]}, y: {p[1]}, width: {p[2]}, height: {p[3]} }}";
    }

    string? CtorArgs(IMethodSymbol ctor, List<ExpressionSyntax> a, SemanticModel m)
    {
        var l = new List<string>();
        for (int i = 0; i < ctor.Parameters.Length; i++)
        {
            var p = ctor.Parameters[i];
            if (i < a.Count)
            {
                var pt = ParamType(p, false);
                if (pt.StartsWith("&")) return null;
                var v = Expr(a[i], p.Type, pt, m, null);
                if (v == null) return null;
                l.Add(v);
            }
            else if (p.HasExplicitDefaultValue)
            {
                var v = ConstLit(p.ExplicitDefaultValue, p.Type, false);
                if (v == null) return null;
                l.Add(v);
            }
            else return null;
        }
        return string.Join(", ", l);
    }

    static readonly Dictionary<string, string> StaticProps = new()
    {
        ["UnityEngine.Vector3.zero"] = "crate::engine::Vec3::ZERO", ["UnityEngine.Vector3.one"] = "crate::engine::Vec3::ONE",
        ["UnityEngine.Vector3.up"] = "crate::engine::Vec3::Y", ["UnityEngine.Vector3.down"] = "crate::engine::Vec3::NEG_Y",
        ["UnityEngine.Vector3.right"] = "crate::engine::Vec3::X", ["UnityEngine.Vector3.left"] = "crate::engine::Vec3::NEG_X",
        ["UnityEngine.Vector3.forward"] = "crate::engine::Vec3::Z", ["UnityEngine.Vector3.back"] = "crate::engine::Vec3::NEG_Z",
        ["UnityEngine.Vector2.zero"] = "crate::engine::Vec2::ZERO", ["UnityEngine.Vector2.one"] = "crate::engine::Vec2::ONE",
        ["UnityEngine.Vector2.up"] = "crate::engine::Vec2::Y", ["UnityEngine.Vector2.down"] = "crate::engine::Vec2::NEG_Y",
        ["UnityEngine.Vector2.right"] = "crate::engine::Vec2::X", ["UnityEngine.Vector2.left"] = "crate::engine::Vec2::NEG_X",
        ["UnityEngine.Vector4.zero"] = "crate::engine::Vec4::ZERO", ["UnityEngine.Vector4.one"] = "crate::engine::Vec4::ONE",
        ["UnityEngine.Quaternion.identity"] = "crate::engine::Quat::IDENTITY", ["UnityEngine.Matrix4x4.identity"] = "crate::engine::Mat4::IDENTITY",
        ["UnityEngine.Color.white"] = "crate::engine::Vec4::new(1.0, 1.0, 1.0, 1.0)", ["UnityEngine.Color.black"] = "crate::engine::Vec4::new(0.0, 0.0, 0.0, 1.0)",
        ["UnityEngine.Color.red"] = "crate::engine::Vec4::new(1.0, 0.0, 0.0, 1.0)", ["UnityEngine.Color.green"] = "crate::engine::Vec4::new(0.0, 1.0, 0.0, 1.0)",
        ["UnityEngine.Color.blue"] = "crate::engine::Vec4::new(0.0, 0.0, 1.0, 1.0)", ["UnityEngine.Color.clear"] = "crate::engine::Vec4::new(0.0, 0.0, 0.0, 0.0)",
        ["UnityEngine.Color.yellow"] = "crate::engine::Vec4::new(1.0, 0.92156863, 0.015686275, 1.0)", ["UnityEngine.Color.cyan"] = "crate::engine::Vec4::new(0.0, 1.0, 1.0, 1.0)",
        ["UnityEngine.Color.magenta"] = "crate::engine::Vec4::new(1.0, 0.0, 1.0, 1.0)", ["UnityEngine.Color.gray"] = "crate::engine::Vec4::new(0.5, 0.5, 0.5, 1.0)",
        ["UnityEngine.Color.grey"] = "crate::engine::Vec4::new(0.5, 0.5, 0.5, 1.0)",
        ["UnityEngine.Vector2Int.zero"] = "crate::unity::Vector2Int::new(0, 0)", ["UnityEngine.Vector2Int.one"] = "crate::unity::Vector2Int::new(1, 1)",
        ["UnityEngine.Vector3Int.zero"] = "uc::Vector3Int::new(0, 0, 0)", ["UnityEngine.Vector3Int.one"] = "uc::Vector3Int::new(1, 1, 1)",
        ["Unity.Mathematics.float3.zero"] = "[0.0, 0.0, 0.0]", ["Unity.Mathematics.float2.zero"] = "[0.0, 0.0]",
    };

    /// A C# constant value as a Rust literal of the target type.
    public string? ConstLit(object? v, ITypeSymbol target, bool inConst)
    {
        if (v == null) return null;
        if (target is INamedTypeSymbol { TypeKind: TypeKind.Enum } en)
        {
            long iv = Convert.ToInt64(v);
            var mem = en.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => f.HasConstantValue && Convert.ToInt64(f.ConstantValue) == iv);
            string ename;
            if (Infos.TryGetValue(en.OriginalDefinition, out var eti)) { ename = fc.Ref(eti.FullPath); fc.RefFiles.Add(eti.File.Module); }
            else
            {
                var mapped = Map(en, Use.Field, fc);
                ename = mapped;
            }
            bool flags = en.GetAttributes().Any(a => a.AttributeClass?.Name == "FlagsAttribute");
            if (flags || (Infos.TryGetValue(en.OriginalDefinition, out var fti) == false && !ename.StartsWith("uc::")))
            {
                if (flags) return $"{ename}({iv})";
                return null; // engine enum: variant names unknown
            }
            if (mem == null) return inConst ? null : $"{ename}::from_i32({iv})";
            // first member with this value is the variant; aliases are consts on the type
            var first = en.GetMembers().OfType<IFieldSymbol>().First(f => f.HasConstantValue && Convert.ToInt64(f.ConstantValue) == iv);
            return $"{ename}::{Names.TypeIdent(first.Name)}";
        }
        switch (target.SpecialType)
        {
            case SpecialType.System_Single: return Names.F32(Convert.ToSingle(v, CultureInfo.InvariantCulture));
            case SpecialType.System_Double: return Names.F64(Convert.ToDouble(v, CultureInfo.InvariantCulture));
            case SpecialType.System_Decimal: return Names.F64(Convert.ToDouble(v, CultureInfo.InvariantCulture));
            case SpecialType.System_Boolean: return (bool)v ? "true" : "false";
            case SpecialType.System_Char: return Names.CharLit(Convert.ToChar(v));
            case SpecialType.System_String: return inConst ? Names.StrLit((string)v) : Names.StrLit((string)v) + ".to_string()";
            case SpecialType.System_Int32: { var x = Convert.ToInt64(v); return x == int.MinValue ? "i32::MIN" : x.ToString(); }
            case SpecialType.System_Int64: { var x = Convert.ToInt64(v); return x == long.MinValue ? "i64::MIN" : x.ToString(); }
            case SpecialType.System_Int16: { var x = Convert.ToInt64(v); return x == short.MinValue ? "i16::MIN" : x.ToString(); }
            case SpecialType.System_SByte: { var x = Convert.ToInt64(v); return x == sbyte.MinValue ? "i8::MIN" : x.ToString(); }
            case SpecialType.System_UInt32: case SpecialType.System_UInt64: case SpecialType.System_UInt16: case SpecialType.System_Byte:
                return Convert.ToUInt64(v).ToString();
            case SpecialType.System_Object: return null;
            case SpecialType.System_Nullable_T: return null;
        }
        if (target is INamedTypeSymbol nn && nn.SpecialType == SpecialType.None && nn.OriginalDefinition.ToDisplayString() == "System.Nullable<T>")
        {
            var inner = ConstLit(v, nn.TypeArguments[0], inConst);
            return inner == null ? null : $"Some({inner})";
        }
        if (target.ToDisplayString() == "UnityEngine.LayerMask") return Convert.ToInt64(v).ToString();
        return null;
    }
}
