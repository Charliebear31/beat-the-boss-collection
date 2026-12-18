using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Skelgen;

/// Unity serialization: which fields a scene/prefab sets, the loader (engine/assets.rs field tree ->
/// struct), Instantiate copies (clone_box) and reference remapping, and the Component impl.
public partial class Generator
{
    static readonly HashSet<string> UnityNativeSerializable = new()
    {
        "UnityEngine.Vector2", "UnityEngine.Vector3", "UnityEngine.Vector4", "UnityEngine.Quaternion", "UnityEngine.Matrix4x4",
        "UnityEngine.Color", "UnityEngine.Color32", "UnityEngine.Vector2Int", "UnityEngine.Vector3Int", "UnityEngine.Rect",
        "UnityEngine.RectInt", "UnityEngine.Bounds", "UnityEngine.BoundsInt", "UnityEngine.LayerMask", "UnityEngine.AnimationCurve",
        "UnityEngine.Gradient", "UnityEngine.RectOffset", "UnityEngine.GUIStyle", "UnityEngine.Keyframe",
    };

    public bool IsSerializedField(IFieldSymbol f)
    {
        if (f.IsStatic || f.IsConst || f.IsReadOnly || f.AssociatedSymbol != null) return false;
        if (f.GetAttributes().Any(a => a.AttributeClass?.Name is "NonSerializedAttribute")) return false;
        bool sf = f.GetAttributes().Any(a => a.AttributeClass?.Name is "SerializeField" or "SerializeFieldAttribute" or "SerializeReference" or "SerializeReferenceAttribute");
        if (f.DeclaredAccessibility != Accessibility.Public && !sf) return false;
        return IsSerializableType(f.Type, true);
    }

    public bool IsSerializableType(ITypeSymbol t, bool allowCollection)
    {
        switch (t)
        {
            case IArrayTypeSymbol a: return allowCollection && a.Rank == 1 && IsSerializableType(a.ElementType, false);
            case ITypeParameterSymbol: return false;
        }
        if (t is not INamedTypeSymbol n) return false;
        switch (n.SpecialType)
        {
            case SpecialType.System_Boolean: case SpecialType.System_Char: case SpecialType.System_SByte: case SpecialType.System_Byte:
            case SpecialType.System_Int16: case SpecialType.System_UInt16: case SpecialType.System_Int32: case SpecialType.System_UInt32:
            case SpecialType.System_Int64: case SpecialType.System_UInt64: case SpecialType.System_Single: case SpecialType.System_Double:
            case SpecialType.System_String:
                return true;
        }
        if (n.TypeKind == TypeKind.Enum) return true;
        if (n.TypeKind is TypeKind.Delegate or TypeKind.Interface) return false;
        var key = n.OriginalDefinition.ToDisplayString();
        if (key == "System.Collections.Generic.List<T>") return allowCollection && IsSerializableType(n.TypeArguments[0], false);
        if (UnityNativeSerializable.Contains(key)) return true;
        if (IsUnityObject(n)) return true;
        if (Infos.TryGetValue(n.OriginalDefinition, out var ti))
        {
            if (ti.IsGeneric || ti.IsAbstract) return false;
            return ti.IsSerializable && ti.Kind is TKind.Class or TKind.Struct;
        }
        if (n.IsGenericType) return false;
        if (n.SpecialType != SpecialType.None) return false;
        var ns = n.ContainingNamespace?.ToDisplayString() ?? "";
        if (!(ns.StartsWith("UnityEngine") || ns.StartsWith("Unity.") || ns.StartsWith("TMPro"))) return false;
        return n.IsSerializable && n.TypeKind is TypeKind.Struct or TypeKind.Class;
    }

    bool NeedsSerialization(TypeInfo t) =>
        (t.IsMono || t.IsSO || (t.IsSerializable && t.Kind is TKind.Class or TKind.Struct)) && !t.IsGeneric && !t.IsLib;

    IEnumerable<IFieldSymbol> SerializedFields(TypeInfo t) => InstFields(t).Where(IsSerializedField);

    void EmitSerialization(TypeInfo t)
    {
        var value = fc.Ref("crate::engine::assets::Value");
        var lcx = fc.Ref("crate::engine::assets::LoadCtx");
        var remap = fc.Ref("crate::engine::scene::Remap");
        var fields = SerializedFields(t).ToList();
        L();
        L($"    /// Unity serialization: fills the serialized fields{(t.Base != null ? " (base class first)" : "")} from a scene/prefab field tree.");
        L($"    pub fn load_serialized(s: &mut Self, f: &{value}, cx: &{lcx}) {{");
        if (t.Base != null && NeedsSerialization(t.Base)) L($"        {fc.Ref(t.Base.FullPath)}::load_serialized(&mut s.base_class, f, cx);");
        foreach (var fs in fields)
        {
            var n = t.MemberNames[fs];
            var le = LoadExpr(fs.Type, $"f.get(\"{fs.Name}\")", fs);
            if (le == null) { L($"        // PORT: load `{fs.Name}` ({fs.Type.ToDisplayString()}): no loader for this type"); continue; }
            L($"        if f.has(\"{fs.Name}\") {{ s.{n} = {le}; }}");
        }
        if (fields.Count == 0 && t.Base == null) L("        let _ = (s, f, cx);");
        L("    }");
        L($"    pub fn from_serialized(f: &{value}, cx: &{lcx}) -> Self {{ let mut s = Self::default(); Self::load_serialized(&mut s, f, cx); s }}");
        L("    /// Instantiate: copies the serialized fields (Unity copies only those).");
        L("    pub fn copy_serialized(d: &mut Self, s: &Self) {");
        if (t.Base != null && NeedsSerialization(t.Base)) L($"        {fc.Ref(t.Base.FullPath)}::copy_serialized(&mut d.base_class, &s.base_class);");
        foreach (var fs in fields)
        {
            var n = t.MemberNames[fs];
            L($"        d.{n} = {CopyExpr(fs.Type, "s." + n)};");
        }
        if (fields.Count == 0 && t.Base == null) L("        let _ = (d, s);");
        L("    }");
        L("    /// Instantiate: points references into the copied hierarchy at the copies.");
        L($"    pub fn remap_serialized(s: &mut Self, map: &{remap}) {{");
        if (t.Base != null && NeedsSerialization(t.Base)) L($"        {fc.Ref(t.Base.FullPath)}::remap_serialized(&mut s.base_class, map);");
        int nr = 0;
        foreach (var fs in fields)
        {
            var r = RemapStmt(fs.Type, "s." + t.MemberNames[fs]);
            if (r != null) { L("        " + r); nr++; }
        }
        if (nr == 0 && (t.Base == null || !NeedsSerialization(t.Base))) L("        let _ = (s, map);");
        L("    }");
    }

    /// Kind of a reference type for loading / remapping.
    (string kind, string? path) RefKindOf(ITypeSymbol t)
    {
        if (t is not INamedTypeSymbol n) return ("", null);
        var key = n.OriginalDefinition.ToDisplayString();
        if (Table.TryGetValue(key, out var e))
        {
            if (e.Loader is "go" or "transform" or "slot") return (e.Loader, null);
            if (e.Loader == "comp") return ("comp", e.Path);
            if (e.Loader == "" && e.Store == Store.Ref && IsComponentType(n)) return ("comp", e.Path);
            if (e.Store == Store.Ref) return ("asset:" + e.Loader, e.Path);
            return ("val:" + e.Loader, e.Path);
        }
        if (Infos.TryGetValue(n.OriginalDefinition, out var ti))
        {
            if (ti.IsMono) return ti.IsPoly ? ("dyn", ti.FullPath) : ("comp", ti.FullPath);
            if (ti.IsSO) return ("so", ti.FullPath);
            if (ti.Kind == TKind.Struct) return ("ser_struct", ti.FullPath);
            if (ti.Kind == TKind.Class) return ti.IsPoly ? ("ser_dyn", ti.FullPath) : ("ser_class", ti.FullPath);
        }
        if (!Infos.ContainsKey(n.OriginalDefinition) && IsComponentType(n) && StubNames.TryGetValue(key, out var stub)) return ("comp", "uc::" + stub);
        return ("", null);
    }

    string P(string path) => path.StartsWith("uc::") ? path : fc.Ref(path);

    string? LoadExpr(ITypeSymbol t, string v, ISymbol? owner)
    {
        if (t is IArrayTypeSymbol a)
        {
            var inner = LoadExpr(a.ElementType, "e", null);
            return inner == null ? null : $"uc::ld_vec({v}, |e| {inner})";
        }
        if (t is not INamedTypeSymbol n) return null;
        switch (n.SpecialType)
        {
            case SpecialType.System_Boolean: return $"{v}.bool()";
            case SpecialType.System_Single: return $"{v}.f32()";
            case SpecialType.System_Double: return $"{v}.f64()";
            case SpecialType.System_Int32: return $"{v}.i32()";
            case SpecialType.System_UInt32: return $"{v}.u32()";
            case SpecialType.System_Int64: return $"{v}.i64()";
            case SpecialType.System_UInt64: return $"{v}.i64() as u64";
            case SpecialType.System_Int16: return $"{v}.i64() as i16";
            case SpecialType.System_UInt16: return $"{v}.i64() as u16";
            case SpecialType.System_Byte: return $"{v}.i64() as u8";
            case SpecialType.System_SByte: return $"{v}.i64() as i8";
            case SpecialType.System_Char: return $"uc::ld_char({v})";
            case SpecialType.System_String:
                return owner != null && NullableStrings.Contains(owner.OriginalDefinition) ? $"Some({v}.str())" : $"{v}.str()";
        }
        var key = n.OriginalDefinition.ToDisplayString();
        if (key == "System.Collections.Generic.List<T>")
        {
            var inner = LoadExpr(n.TypeArguments[0], "e", null);
            return inner == null ? null : $"uc::ld_vec({v}, |e| {inner})";
        }
        if (n.TypeKind == TypeKind.Enum)
        {
            var mapped = Map(n, Use.Field, fc);
            if (Infos.ContainsKey(n.OriginalDefinition) || mapped.StartsWith("uc::")) return $"{mapped}::from_i32({v}.i32())";
            if (Table.TryGetValue(key, out var ee) && ee.Loader == "enum_from_i32") return $"{mapped}::from_i32({v}.i32())";
            return null;
        }
        var (kind, path) = RefKindOf(n);
        switch (kind)
        {
            case "go": return $"uc::ld_go({v}, cx)";
            case "transform": return $"uc::ld_transform({v}, cx)";
            case "slot": return $"uc::ld_slot({v}, cx)";
            case "comp": return $"uc::ld_comp::<{P(path!)}>({v}, cx)";
            case "dyn":
            {
                var ti = Infos[n.OriginalDefinition];
                return $"uc::ld_slot({v}, cx).and_then(|s| {fc.Ref(ti.FullPath)}::dyn_from_slot(&s))";
            }
            case "so": return $"uc::ld_scriptable::<{fc.Ref(path!)}>({v}, cx, {fc.Ref(path!)}::from_serialized)";
            case "ser_struct": return $"{fc.Ref(path!)}::from_serialized({v}, cx)";
            case "ser_class": return $"Some({Gc}::new({fc.Ref(path!)}::from_serialized({v}, cx)))";
            case "ser_dyn":
            {
                var ti = Infos[n.OriginalDefinition];
                return $"Some({Gc}::new({fc.Ref(ti.FullPath)}::from_serialized({v}, cx)) as {Gc}<dyn {fc.Ref(ti.Module + "::" + ti.VirtTrait)}>)";
            }
        }
        if (kind.StartsWith("asset:"))
        {
            var l = kind[6..];
            return l.Length == 0 ? null : $"uc::ld_{l}({v}, cx)";
        }
        if (kind.StartsWith("val:"))
        {
            var l = kind[4..];
            return l switch
            {
                "" => null,
                "vec2" or "vec3" or "vec4" or "quat" or "mat4" or "color" => $"{v}.{l}()",
                "enum_from_i32" => $"{Map(n, Use.Field, fc)}::from_i32({v}.i32())",
                _ => $"uc::ld_{l}({v})",
            };
        }
        return null;
    }

    string CopyExpr(ITypeSymbol t, string x)
    {
        var (kind, _) = RefKindOf(t is IArrayTypeSymbol a ? a.ElementType : t is INamedTypeSymbol n && n.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>" ? n.TypeArguments[0] : t);
        bool coll = t is IArrayTypeSymbol || (t is INamedTypeSymbol nn && nn.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>");
        if (kind == "ser_class") return coll ? $"{x}.iter().map(uc::deep_gc).collect()" : $"uc::deep_gc(&{x})";
        return $"{x}.clone()";
    }

    string? RemapStmt(ITypeSymbol t, string x)
    {
        bool coll = false;
        ITypeSymbol el = t;
        if (t is IArrayTypeSymbol a) { coll = true; el = a.ElementType; }
        else if (t is INamedTypeSymbol n && n.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") { coll = true; el = n.TypeArguments[0]; }
        var (kind, path) = RefKindOf(el);
        var it = coll ? $"for e in {x}.iter_mut() {{ " : "";
        var tgt = coll ? "e" : $"&mut {x}";
        var end = coll ? " }" : "";
        switch (kind)
        {
            case "go": return $"{it}uc::remap_go({tgt}, map);{end}";
            case "transform": return $"{it}uc::remap_transform({tgt}, map);{end}";
            case "slot": return $"{it}uc::remap_slot({tgt}, map);{end}";
            case "comp": return $"{it}uc::remap_comp({tgt}, map);{end}";
            case "dyn":
            {
                var ti = Infos[(INamedTypeSymbol)el.OriginalDefinition];
                return $"{it}uc::remap_dyn({tgt}, map, {fc.Ref(ti.FullPath)}::dyn_from_slot);{end}";
            }
            case "ser_struct": return $"{it}{fc.Ref(path!)}::remap_serialized({tgt}, map);{end}";
            case "ser_class":
                return coll ? $"for e in {x}.iter() {{ if let Some(g) = e {{ {fc.Ref(path!)}::remap_serialized(g.m(), map); }} }}"
                            : $"if let Some(g) = &{x} {{ {fc.Ref(path!)}::remap_serialized(g.m(), map); }}";
        }
        return null;
    }

    void EmitDynFromSlot(TypeInfo t)
    {
        var slot = fc.Ref("crate::engine::scene::CompSlot");
        var tr = fc.Ref(t.Module + "::" + t.VirtTrait);
        L();
        L($"    /// GetComponent<{t.Sym.Name}>() semantics: the slot as `{t.Sym.Name}` or any subclass.");
        L($"    pub fn dyn_from_slot(s: &{slot}) -> Option<{Gc}<dyn {tr}>> {{");
        foreach (var c in t.AllConcreteInHierarchy())
        {
            if (c.IsGeneric) continue;
            L($"        if let Some(g) = {Gc}::<{fc.Ref(c.FullPath)}>::from_any(&s.any) {{ return Some(g); }}");
            fc.RefFiles.Add(c.File.Module);
        }
        L("        None");
        L("    }");
    }

    // ---------------------------------------------------------------- Component

    /// The most-derived definition of a Unity message for concrete class t.
    (IMethodSymbol m, TypeInfo owner)? FindMessage(TypeInfo t, string name)
    {
        for (TypeInfo? x = t; x != null; x = x.Base)
            foreach (var m in x.Sym.GetMembers(name).OfType<IMethodSymbol>())
                if (IsMessage(m)) return (m, x);
        return null;
    }

    void EmitComponent(TypeInfo t)
    {
        var comp = fc.Ref("crate::engine::scene::Component");
        var bp = BasePath(t);
        var wired = new List<(string name, IMethodSymbol m, TypeInfo owner)>();
        foreach (var msg in Messages.Keys)
        {
            var f = FindMessage(t, msg);
            if (f != null) wired.Add((msg, f.Value.m, f.Value.owner));
        }
        var mask = new List<string>();
        if (wired.Any(w => w.name == "Update")) mask.Add("MSG_UPDATE");
        if (wired.Any(w => w.name == "FixedUpdate")) mask.Add("MSG_FIXED");
        if (wired.Any(w => w.name == "LateUpdate")) mask.Add("MSG_LATE");
        if (wired.Any(w => w.name.StartsWith("OnCollision"))) mask.Add("MSG_COLLISION");
        if (wired.Any(w => w.name.StartsWith("OnTrigger"))) mask.Add("MSG_TRIGGER");
        var maskS = mask.Count == 0 ? "0" : string.Join(" | ", mask.Select(x => fc.Ref("crate::engine::scene::" + x)));
        L($"impl {comp} for {t.Name} {{");
        if (t.Base == null) L($"    crate::component_base!({t.Name}, {maskS});");
        else
        {
            L($"    fn base(&self) -> &{fc.Ref("crate::engine::scene::Base")} {{ &self.{bp} }}");
            L($"    fn base_mut(&mut self) -> &mut {fc.Ref("crate::engine::scene::Base")} {{ &mut self.{bp} }}");
            L($"    fn type_name(&self) -> &'static str {{ \"{t.Name}\" }}");
            L($"    fn messages(&self) -> u32 {{ {maskS} }}");
        }
        foreach (var (name, m, owner) in wired)
        {
            var rn = Names.Snake(name);
            var ownerTy = fc.Ref(owner.FullPath);
            string sig, args;
            switch (name)
            {
                case "OnCollisionEnter": case "OnCollisionStay": case "OnCollisionExit":
                    sig = $"self: {Gc}<Self>, c: &{fc.Ref(E + "physics::Collision")}";
                    args = m.Parameters.Length == 1 ? ", c" : "";
                    if (m.Parameters.Length == 0) sig = $"self: {Gc}<Self>, _c: &{fc.Ref(E + "physics::Collision")}";
                    break;
                case "OnTriggerEnter": case "OnTriggerStay": case "OnTriggerExit":
                    sig = $"self: {Gc}<Self>, other: &{Gc}<{fc.Ref(E + "physics::Collider")}>";
                    args = m.Parameters.Length == 1 ? ", Some(other.clone())" : "";
                    if (m.Parameters.Length == 0) sig = $"self: {Gc}<Self>, _other: &{Gc}<{fc.Ref(E + "physics::Collider")}>";
                    break;
                case "OnJointBreak":
                    sig = $"self: {Gc}<Self>, break_force: f32";
                    args = ", break_force";
                    break;
                default:
                    sig = $"self: {Gc}<Self>";
                    args = "";
                    break;
            }
            var mname = Name(m);
            var root = VirtualRoot(m);
            string call;
            if (root != null)
            {
                var tr = fc.Ref(root.Module + "::" + root.VirtTrait);
                call = IsCoroutine(m)
                    ? $"let _ = uc::start_ie(self.base(), <Self as {tr}>::{mname}(self.clone(){args}));"
                    : $"<Self as {tr}>::{mname}(self{args});";
            }
            else if (IsCoroutine(m))
                call = $"let _ = {fc.Ref("crate::engine::coroutine::start_coroutine")}(self.base(), {ownerTy}::{mname}(self.clone(){args}));";
            else
                call = $"{ownerTy}::{mname}(&self{args});";
            L($"    fn {rn}({sig}) {{ {call} }}");
        }
        L("    fn clone_box(&self) -> Option<Box<dyn " + comp + ">> {");
        L("        let mut c = Self::default();");
        L($"        c.{bp}.enabled = self.{bp}.enabled;");
        L("        Self::copy_serialized(&mut c, self);");
        L("        Some(Box::new(c))");
        L("    }");
        L($"    fn remap(&mut self, map: &{fc.Ref("crate::engine::scene::Remap")}) {{ Self::remap_serialized(self, map) }}");
        L("}");
        L();
        var lf = fc.Ref("crate::engine::assets::LoadFields");
        L($"impl {lf} for {t.Name} {{");
        L($"    fn load_fields(self: &{Gc}<Self>, f: &{fc.Ref("crate::engine::assets::Value")}, cx: &{fc.Ref("crate::engine::assets::LoadCtx")}) {{ Self::load_serialized(self.m(), f, cx) }}");
        L("}");
        L();
        var ns = t.Sym.ContainingNamespace?.IsGlobalNamespace == false ? t.Sym.ContainingNamespace.ToDisplayString() + "." : "";
        if (t.Sym.ContainingType == null) Registry.Add((ns + t.Sym.Name, t.FullPath));
    }
}
