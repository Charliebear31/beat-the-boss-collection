using Microsoft.CodeAnalysis;

namespace Skelgen;

public enum Use { Field, Param, Ret, Inner }

/// How a mapped type is stored: Val = by value; Ref = `Option<Gc<T>>`; Slot = `Option<CompSlot>`;
/// Opt = `Option<T>` in fields/returns, `&T` as a parameter, plain T inside collections (no Default).
public enum Store { Val, Ref, Slot, Opt }

public record Ext(string Path, Store Store, string Loader = "", bool Comp = false, bool NoClone = false);

public partial class Generator
{
    const string E = "crate::engine::";
    // Fully-qualified C# type -> Rust. Loader: how a serialized field of this type is read (see unity_compat.rs).
    public static readonly Dictionary<string, Ext> Table = new()
    {
        ["UnityEngine.Vector2"] = new(E + "Vec2", Store.Val, "vec2"),
        ["UnityEngine.Vector3"] = new(E + "Vec3", Store.Val, "vec3"),
        ["UnityEngine.Vector4"] = new(E + "Vec4", Store.Val, "vec4"),
        ["UnityEngine.Quaternion"] = new(E + "Quat", Store.Val, "quat"),
        ["UnityEngine.Matrix4x4"] = new(E + "Mat4", Store.Val, "mat4"),
        ["UnityEngine.Color"] = new(E + "Vec4", Store.Val, "color"),
        ["UnityEngine.Color32"] = new("uc::Color32", Store.Val, "color32"),
        ["UnityEngine.Vector2Int"] = new("crate::unity::Vector2Int", Store.Val, "v2i"),
        ["UnityEngine.Vector3Int"] = new("uc::Vector3Int", Store.Val, "v3i"),
        ["UnityEngine.RectInt"] = new("crate::unity::RectInt", Store.Val, "rect_int"),
        ["UnityEngine.Rect"] = new(E + "ui::Rect", Store.Val, "rect"),
        ["UnityEngine.Bounds"] = new(E + "physics::Bounds", Store.Val, "bounds"),
        ["UnityEngine.Ray"] = new("uc::Ray", Store.Val),
        ["UnityEngine.Plane"] = new("uc::Plane", Store.Val),
        ["UnityEngine.Resolution"] = new("uc::Resolution", Store.Val),
        ["UnityEngine.LayerMask"] = new("i32", Store.Val, "layer_mask"),
        ["UnityEngine.Keyframe"] = new(E + "curves::Keyframe", Store.Val, "keyframe"),
        ["UnityEngine.AnimationCurve"] = new(E + "curves::AnimationCurve", Store.Val, "curve"),
        ["UnityEngine.Gradient"] = new(E + "curves::Gradient", Store.Val, "gradient"),
        ["UnityEngine.RectOffset"] = new(E + "ui::layout::RectOffset", Store.Val, "rect_offset"),
        ["UnityEngine.JointDrive"] = new(E + "physics::JointDrive", Store.Val, "joint_drive"),
        ["UnityEngine.JointLimits"] = new(E + "physics::JointLimits", Store.Val),
        ["UnityEngine.JointSpring"] = new(E + "physics::JointSpring", Store.Val),
        ["UnityEngine.JointMotor"] = new(E + "physics::JointMotor", Store.Val),
        ["UnityEngine.SoftJointLimit"] = new(E + "physics::SoftJointLimit", Store.Val),
        ["UnityEngine.SoftJointLimitSpring"] = new(E + "physics::SoftJointLimitSpring", Store.Val),
        ["UnityEngine.ParticleSystem.Particle"] = new(E + "particles::Particle", Store.Val),
        ["UnityEngine.ParticleSystem.EmitParams"] = new(E + "particles::EmitParams", Store.Val),
        ["UnityEngine.ParticleSystem.MainModule"] = new(E + "particles::MainModule", Store.Val),
        ["UnityEngine.ParticleSystem.EmissionModule"] = new(E + "particles::EmissionModule", Store.Val),
        ["UnityEngine.ParticleSystem.ShapeModule"] = new(E + "particles::ShapeModule", Store.Val),
        ["UnityEngine.ParticleSystem.MinMaxCurve"] = new(E + "curves::MinMaxCurve", Store.Val),
        ["UnityEngine.ParticleSystem.MinMaxGradient"] = new(E + "curves::MinMaxGradient", Store.Val),
        ["UnityEngine.ParticleSystem.Burst"] = new(E + "particles::Burst", Store.Val),
        ["UnityEngine.UI.ColorBlock"] = new(E + "ui::selectable::ColorBlock", Store.Val),
        ["UnityEngine.UI.Navigation"] = new(E + "ui::Navigation", Store.Val),
        ["UnityEngine.UI.SpriteState"] = new(E + "ui::selectable::SpriteState", Store.Val),
        ["UnityEngine.RaycastHit"] = new(E + "physics::RaycastHit", Store.Opt),
        ["UnityEngine.ContactPoint"] = new(E + "physics::ContactPoint", Store.Opt),
        ["UnityEngine.Collision"] = new(E + "physics::Collision", Store.Opt),
        ["UnityEngine.ForceMode"] = new(E + "physics::ForceMode", Store.Val),
        ["UnityEngine.RigidbodyInterpolation"] = new(E + "physics::RigidbodyInterpolation", Store.Val),
        ["UnityEngine.CollisionDetectionMode"] = new(E + "physics::CollisionDetectionMode", Store.Val),
        ["UnityEngine.ConfigurableJointMotion"] = new(E + "physics::ConfigurableJointMotion", Store.Val, "enum_from_i32"),
        ["UnityEngine.RotationDriveMode"] = new(E + "physics::RotationDriveMode", Store.Val),
        ["UnityEngine.JointProjectionMode"] = new(E + "physics::JointProjectionMode", Store.Val),
        ["UnityEngine.QueryTriggerInteraction"] = new(E + "physics::QueryTriggerInteraction", Store.Val),
        ["UnityEngine.PhysicMaterialCombine"] = new(E + "physics::PhysicMaterialCombine", Store.Val, "enum_from_i32"),
        ["UnityEngine.AudioRolloffMode"] = new(E + "audio::AudioRolloffMode", Store.Val),
        ["UnityEngine.ParticleSystemSimulationSpace"] = new(E + "particles::SimulationSpace", Store.Val),
        ["UnityEngine.ParticleSystemRenderMode"] = new(E + "particles::RenderMode", Store.Val),
        ["UnityEngine.ParticleSystemShapeType"] = new(E + "particles::ShapeType", Store.Val, "enum_from_i32"),
        ["UnityEngine.UI.Image.Type"] = new(E + "ui::ImageType", Store.Val, "enum_from_i32"),
        ["UnityEngine.UI.Image.FillMethod"] = new(E + "ui::graphic::FillMethod", Store.Val, "enum_from_i32"),
        ["UnityEngine.RenderMode"] = new(E + "ui::RenderMode", Store.Val, "enum_from_i32"),
        ["UnityEngine.UI.Slider.Direction"] = new(E + "ui::widgets::Direction", Store.Val, "enum_from_i32"),
        ["UnityEngine.UI.Navigation.Mode"] = new(E + "ui::NavigationMode", Store.Val, "enum_from_i32"),
        ["UnityEngine.UI.ScrollRect.MovementType"] = new(E + "ui::scroll::MovementType", Store.Val),
        ["UnityEngine.UI.CanvasScaler.ScaleMode"] = new(E + "ui::canvas::ScaleMode", Store.Val),
        ["TMPro.TextOverflowModes"] = new(E + "ui::text::Overflow", Store.Val, "enum_from_i32"),
        ["TMPro.TMP_InputField.ContentType"] = new(E + "ui::input_field::ContentType", Store.Val, "enum_from_i32"),
        ["UnityEngine.WrapMode"] = new(E + "animation::WrapMode", Store.Val),

        ["UnityEngine.GameObject"] = new(E + "scene::GameObject", Store.Ref, "go"),
        ["UnityEngine.Transform"] = new(E + "scene::Transform", Store.Ref, "transform"),
        ["UnityEngine.RectTransform"] = new(E + "scene::Transform", Store.Ref, "transform"),
        ["UnityEngine.Component"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.Behaviour"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.MonoBehaviour"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.Renderer"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.Joint"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.UI.Graphic"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.UI.MaskableGraphic"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.EventSystems.UIBehaviour"] = new(E + "scene::CompSlot", Store.Slot, "slot"),
        ["UnityEngine.Rigidbody"] = new(E + "physics::Rigidbody", Store.Ref, "comp", true),
        ["UnityEngine.Collider"] = new(E + "physics::Collider", Store.Ref, "comp", true),
        ["UnityEngine.BoxCollider"] = new(E + "physics::Collider", Store.Ref, "comp", true),
        ["UnityEngine.SphereCollider"] = new(E + "physics::Collider", Store.Ref, "comp", true),
        ["UnityEngine.CapsuleCollider"] = new(E + "physics::Collider", Store.Ref, "comp", true),
        ["UnityEngine.MeshCollider"] = new(E + "physics::Collider", Store.Ref, "comp", true),
        ["UnityEngine.ConfigurableJoint"] = new(E + "physics::ConfigurableJoint", Store.Ref, "comp", true),
        ["UnityEngine.CharacterJoint"] = new(E + "physics::CharacterJoint", Store.Ref, "comp", true),
        ["UnityEngine.HingeJoint"] = new(E + "physics::HingeJoint", Store.Ref, "comp", true),
        ["UnityEngine.FixedJoint"] = new(E + "physics::FixedJoint", Store.Ref, "comp", true),
        ["UnityEngine.SpringJoint"] = new(E + "physics::SpringJoint", Store.Ref, "comp", true),
        ["UnityEngine.PhysicMaterial"] = new(E + "physics::PhysicMaterial", Store.Ref, "physic_material"),
        ["UnityEngine.AudioSource"] = new(E + "audio::AudioSource", Store.Ref, "comp", true),
        ["UnityEngine.AudioListener"] = new(E + "audio::AudioListener", Store.Ref, "comp", true),
        ["UnityEngine.AudioLowPassFilter"] = new(E + "audio::AudioLowPassFilter", Store.Ref, "comp", true),
        ["UnityEngine.AudioReverbFilter"] = new(E + "audio::AudioReverbFilter", Store.Ref, "comp", true),
        ["UnityEngine.AudioReverbZone"] = new(E + "audio::AudioReverbZone", Store.Ref, "comp", true),
        ["UnityEngine.AudioClip"] = new(E + "audio::AudioClip", Store.Ref, "audio_clip"),
        ["UnityEngine.Audio.AudioMixer"] = new(E + "audio::AudioMixer", Store.Ref),
        ["UnityEngine.Audio.AudioMixerGroup"] = new(E + "audio::AudioMixerGroup", Store.Ref),
        ["UnityEngine.Audio.AudioMixerSnapshot"] = new(E + "audio::AudioMixerSnapshot", Store.Ref),
        ["UnityEngine.Material"] = new(E + "render::Material", Store.Ref, "material"),
        ["UnityEngine.Mesh"] = new(E + "render::Mesh", Store.Ref, "mesh"),
        ["UnityEngine.Texture"] = new(E + "render::Texture", Store.Ref, "texture"),
        ["UnityEngine.Texture2D"] = new(E + "render::Texture", Store.Ref, "texture"),
        ["UnityEngine.RenderTexture"] = new(E + "render::Texture", Store.Ref, "texture"),
        ["UnityEngine.Cubemap"] = new(E + "render::Texture", Store.Ref, "texture"),
        ["UnityEngine.MeshRenderer"] = new(E + "render::MeshRenderer", Store.Ref, "comp", true),
        ["UnityEngine.Camera"] = new(E + "render::Camera", Store.Ref, "comp", true),
        ["UnityEngine.MeshFilter"] = new(E + "builtin::MeshFilter", Store.Ref, "comp", true),
        ["UnityEngine.Light"] = new(E + "builtin::Light", Store.Ref, "comp", true),
        ["UnityEngine.SkinnedMeshRenderer"] = new(E + "skinning::SkinnedMeshRenderer", Store.Ref, "comp", true),
        ["UnityEngine.LineRenderer"] = new(E + "lines::LineRenderer", Store.Ref, "comp", true),
        ["UnityEngine.ParticleSystem"] = new(E + "particles::ParticleSystem", Store.Ref, "comp", true),
        ["UnityEngine.ParticleSystemRenderer"] = new(E + "particles::ParticleSystemRenderer", Store.Ref, "comp", true),
        ["UnityEngine.Animator"] = new(E + "animation::Animator", Store.Ref, "comp", true),
        ["UnityEngine.Animation"] = new(E + "animation::Animation", Store.Ref, "comp", true),
        ["UnityEngine.AnimationClip"] = new(E + "animation::AnimationClip", Store.Ref),
        ["UnityEngine.Canvas"] = new(E + "ui::Canvas", Store.Ref, "comp", true),
        ["UnityEngine.CanvasGroup"] = new(E + "ui::CanvasGroup", Store.Ref, "comp", true),
        ["UnityEngine.UI.CanvasScaler"] = new(E + "ui::CanvasScaler", Store.Ref, "comp", true),
        ["UnityEngine.UI.GraphicRaycaster"] = new(E + "ui::GraphicRaycaster", Store.Ref, "comp", true),
        ["UnityEngine.UI.Image"] = new(E + "ui::Image", Store.Ref, "comp", true),
        ["UnityEngine.UI.RawImage"] = new(E + "ui::RawImage", Store.Ref, "comp", true),
        ["UnityEngine.UI.Button"] = new(E + "ui::Button", Store.Ref, "comp", true),
        ["UnityEngine.UI.Slider"] = new(E + "ui::Slider", Store.Ref, "comp", true),
        ["UnityEngine.UI.Toggle"] = new(E + "ui::Toggle", Store.Ref, "comp", true),
        ["UnityEngine.UI.ToggleGroup"] = new(E + "ui::ToggleGroup", Store.Ref, "comp", true),
        ["UnityEngine.UI.Selectable"] = new(E + "ui::Selectable", Store.Ref, "comp", true),
        ["UnityEngine.UI.ScrollRect"] = new(E + "ui::ScrollRect", Store.Ref, "comp", true),
        ["UnityEngine.UI.Scrollbar"] = new(E + "ui::Scrollbar", Store.Ref, "comp", true),
        ["UnityEngine.UI.Mask"] = new(E + "ui::Mask", Store.Ref, "comp", true),
        ["UnityEngine.UI.RectMask2D"] = new(E + "ui::RectMask2D", Store.Ref, "comp", true),
        ["UnityEngine.UI.LayoutElement"] = new(E + "ui::LayoutElement", Store.Ref, "comp", true),
        ["UnityEngine.UI.HorizontalLayoutGroup"] = new(E + "ui::HorizontalLayoutGroup", Store.Ref, "comp", true),
        ["UnityEngine.UI.VerticalLayoutGroup"] = new(E + "ui::VerticalLayoutGroup", Store.Ref, "comp", true),
        ["UnityEngine.UI.GridLayoutGroup"] = new(E + "ui::GridLayoutGroup", Store.Ref, "comp", true),
        ["UnityEngine.UI.ContentSizeFitter"] = new(E + "ui::ContentSizeFitter", Store.Ref, "comp", true),
        ["UnityEngine.EventSystems.EventSystem"] = new(E + "ui::EventSystem", Store.Ref, "comp", true),
        ["UnityEngine.EventSystems.EventTrigger"] = new(E + "ui::EventTrigger", Store.Ref, "comp", true),
        ["UnityEngine.EventSystems.PointerEventData"] = new(E + "ui::events::PointerEventData", Store.Ref),
        ["UnityEngine.EventSystems.BaseEventData"] = new(E + "ui::events::PointerEventData", Store.Ref),
        ["UnityEngine.EventSystems.AxisEventData"] = new(E + "ui::events::AxisEventData", Store.Ref),
        ["TMPro.TextMeshProUGUI"] = new(E + "ui::TextMeshProUgui", Store.Ref, "comp", true),
        ["TMPro.TMP_Text"] = new(E + "ui::TextMeshProUgui", Store.Ref, "comp", true),
        ["TMPro.TextMeshPro"] = new(E + "ui::TextMeshPro", Store.Ref, "comp", true),
        ["TMPro.TMP_InputField"] = new(E + "ui::TmpInputField", Store.Ref, "comp", true),
        ["TMPro.TMP_Dropdown"] = new(E + "ui::TmpDropdown", Store.Ref, "comp", true),
        ["TMPro.TMP_Dropdown.OptionData"] = new(E + "ui::dropdown::OptionData", Store.Ref),
        ["TMPro.TMP_FontAsset"] = new(E + "ui::font::FontAsset", Store.Ref, "font"),
        ["UnityEngine.Sprite"] = new(E + "ui::Sprite", Store.Ref, "sprite"),
        ["UnityEngine.Events.UnityEvent"] = new(E + "ui::UnityEvent<()>", Store.Val, "unity_event"),
        ["UnityEngine.UI.Button.ButtonClickedEvent"] = new(E + "ui::UnityEvent<()>", Store.Val, "unity_event"),
        ["UnityEngine.Coroutine"] = new(E + "coroutine::CoroutineId", Store.Opt),
        ["UnityEngine.SceneManagement.Scene"] = new("uc::Scene", Store.Val),
        ["UnityEngine.Shader"] = new("uc::Shader", Store.Ref, "shader"),
        ["UnityEngine.TextAsset"] = new("uc::TextAsset", Store.Ref, "text_asset"),
        ["UnityEngine.Random.State"] = new("uc::RandomState", Store.Val),
        ["System.Collections.IEnumerator"] = new("uc::IEnumerator", Store.Val),
        ["System.Type"] = new("uc::Type", Store.Val),
        ["System.Exception"] = new("uc::Exception", Store.Ref),
        ["System.Random"] = new("uc::SysRandom", Store.Ref),
        ["System.Text.StringBuilder"] = new("uc::StringBuilder", Store.Ref),
        ["System.DateTime"] = new("uc::DateTime", Store.Val),
        ["System.TimeSpan"] = new("uc::TimeSpan", Store.Val),
        ["System.Guid"] = new("uc::Guid", Store.Val),
        ["System.Diagnostics.Stopwatch"] = new("uc::Stopwatch", Store.Ref),
        ["Unity.Jobs.JobHandle"] = new("uc::JobHandle", Store.Val),
        ["Unity.Mathematics.float2"] = new("[f32; 2]", Store.Val, "f2"),
        ["Unity.Mathematics.float3"] = new("[f32; 3]", Store.Val, "f3"),
        ["Unity.Mathematics.float4"] = new("[f32; 4]", Store.Val, "f4"),
        ["Unity.Mathematics.int2"] = new("[i32; 2]", Store.Val, "i2"),
        ["Unity.Mathematics.int3"] = new("[i32; 3]", Store.Val, "i3"),
        ["Unity.Mathematics.int4"] = new("[i32; 4]", Store.Val, "i4"),
        ["Unity.Mathematics.bool2"] = new("[bool; 2]", Store.Val),
        ["Unity.Mathematics.bool3"] = new("[bool; 3]", Store.Val),
        ["Unity.Mathematics.float3x3"] = new("[[f32; 3]; 3]", Store.Val),
        ["Unity.Mathematics.float4x4"] = new("[[f32; 4]; 4]", Store.Val),
        ["Unity.Mathematics.quaternion"] = new("[f32; 4]", Store.Val, "f4"),
        ["GLTFast.GltfImport"] = new(E + "gltf_import::GltfImport", Store.Ref),
        ["GLTFast.ImportSettings"] = new(E + "gltf_import::ImportSettings", Store.Ref),
        ["GLTFast.InstantiationSettings"] = new(E + "gltf_import::InstantiationSettings", Store.Ref),
    };

    static readonly HashSet<string> VecLike = new()
    {
        "System.Collections.Generic.List<T>", "System.Collections.Generic.IList<T>", "System.Collections.Generic.ICollection<T>",
        "System.Collections.Generic.IEnumerable<T>", "System.Collections.Generic.IReadOnlyList<T>",
        "System.Collections.Generic.IReadOnlyCollection<T>", "System.Collections.Generic.Stack<T>",
        "System.Collections.Generic.LinkedList<T>", "Unity.Collections.NativeArray<T>", "Unity.Collections.NativeList<T>",
        "System.Collections.ObjectModel.ReadOnlyCollection<T>", "System.Collections.Generic.SortedSet<T>",
    };
    static readonly HashSet<string> ReadOnlySeq = new()
    {
        "System.Collections.Generic.IEnumerable<T>", "System.Collections.Generic.IReadOnlyList<T>",
        "System.Collections.Generic.IReadOnlyCollection<T>", "System.Collections.ObjectModel.ReadOnlyCollection<T>",
    };
    static readonly HashSet<string> DictLike = new()
    {
        "System.Collections.Generic.Dictionary<TKey, TValue>", "System.Collections.Generic.IDictionary<TKey, TValue>",
        "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>", "System.Collections.Concurrent.ConcurrentDictionary<TKey, TValue>",
    };

    // External types without a mapping: generated as stubs in unity_compat.rs (listed in the report).
    public readonly Dictionary<string, INamedTypeSymbol> StubTypes = new();
    public readonly Dictionary<string, string> StubNames = new();
    public readonly Dictionary<string, int> StubUses = new();

    public string StubName(INamedTypeSymbol t)
    {
        var key = t.OriginalDefinition.ToDisplayString();
        if (StubNames.TryGetValue(key, out var n)) return n;
        var chain = new List<string>();
        for (INamedTypeSymbol? c = t.OriginalDefinition; c != null; c = c.ContainingType) chain.Insert(0, Names.TypeIdent(c.Name));
        n = string.Join("_", chain);
        if (StubNames.Values.Contains(n) || Names.PreludeTypes.Contains(n) || HandCompat.Contains(n))
            n = Names.TypeIdent(key.Replace('.', '_').Replace("<", "").Replace(">", "").Replace(",", "").Replace(" ", ""));
        StubNames[key] = n;
        StubTypes[key] = t.OriginalDefinition;
        return n;
    }

    /// Names defined by hand in unity_compat_head.rs.
    public static readonly HashSet<string> HandCompat = new()
    {
        "Object", "Dictionary", "HashSet", "IEnumerator", "Color32", "Vector3Int", "Ray", "Plane", "Resolution", "Scene",
        "Shader", "TextAsset", "RandomState", "Type", "Exception", "SysRandom", "StringBuilder", "DateTime", "TimeSpan",
        "Guid", "Stopwatch", "JobHandle", "IJob", "Fn",
    };

    public bool IsRefTypeParam(ITypeParameterSymbol tp) =>
        tp.HasReferenceTypeConstraint || tp.ConstraintTypes.Any(c => c.TypeKind == TypeKind.Class);

    public bool TypeParamIsComponent(ITypeParameterSymbol tp) => tp.ConstraintTypes.Any(c => IsComponentType(c));

    /// The Rust type for a C# type in a given position.
    public string Map(ITypeSymbol t, Use u, FileCtx fc, ISymbol? owner = null)
    {
        switch (t)
        {
            case ITypeParameterSymbol tp:
                if (IsRefTypeParam(tp)) return $"Option<{fc.Ref(E + "Gc")}<{tp.Name}>>";
                return tp.Name;
            case IArrayTypeSymbol a:
            {
                var el = Map(a.ElementType, Use.Inner, fc);
                var v = $"Vec<{el}>";
                if (u == Use.Param) return $"&mut {v}";
                return v;
            }
            case IPointerTypeSymbol p:
                return "*mut " + Map(p.PointedAtType, Use.Inner, fc);
            case IFunctionPointerTypeSymbol:
                return "usize";
            case IDynamicTypeSymbol:
                return "uc::Object";
        }
        if (t is not INamedTypeSymbol n) return "uc::Object /* " + t.ToDisplayString() + " */";
        switch (n.SpecialType)
        {
            case SpecialType.System_Void: return "()";
            case SpecialType.System_Boolean: return "bool";
            case SpecialType.System_Char: return "char";
            case SpecialType.System_SByte: return "i8";
            case SpecialType.System_Byte: return "u8";
            case SpecialType.System_Int16: return "i16";
            case SpecialType.System_UInt16: return "u16";
            case SpecialType.System_Int32: return "i32";
            case SpecialType.System_UInt32: return "u32";
            case SpecialType.System_Int64: return "i64";
            case SpecialType.System_UInt64: return "u64";
            case SpecialType.System_Single: return "f32";
            case SpecialType.System_Double: return "f64";
            case SpecialType.System_Decimal: return "f64";
            case SpecialType.System_IntPtr: return "isize";
            case SpecialType.System_UIntPtr: return "usize";
            case SpecialType.System_Object: return "uc::Object";
            case SpecialType.System_Enum: return "i32";
            case SpecialType.System_String:
                if (u == Use.Param) return "&str";
                if (owner != null && NullableStrings.Contains(owner.OriginalDefinition)) return "Option<String>";
                return "String";
            case SpecialType.System_Nullable_T:
                return $"Option<{Map(n.TypeArguments[0], Use.Inner, fc)}>";
        }
        if (n.IsTupleType)
            return "(" + string.Join(", ", n.TupleElements.Select(e => Map(e.Type, Use.Inner, fc))) + (n.TupleElements.Length == 1 ? ",)" : ")");
        if (n.TypeKind == TypeKind.Delegate)
            return MapDelegate(n, fc, true);
        if (n.TypeKind == TypeKind.Error) return "uc::Object /* unresolved " + n.ToDisplayString() + " */";

        var def = n.OriginalDefinition;
        if (Infos.TryGetValue(def, out var ti)) return MapSource(ti, n, u, fc);

        var key = def.ToDisplayString();
        string Args(int i) => Map(n.TypeArguments[i], Use.Inner, fc);
        if (VecLike.Contains(key))
        {
            var v = $"Vec<{Args(0)}>";
            if (u == Use.Param) return ReadOnlySeq.Contains(key) ? $"&[{Args(0)}]" : $"&mut {v}";
            return v;
        }
        if (DictLike.Contains(key) || key == "System.Collections.Generic.SortedList<TKey, TValue>")
        {
            var d = $"uc::Dictionary<{Args(0)}, {Args(1)}>";
            return u == Use.Param ? "&mut " + d : d;
        }
        if (key == "System.Collections.Generic.SortedDictionary<TKey, TValue>")
        {
            var d = $"std::collections::BTreeMap<{Args(0)}, {Args(1)}>";
            return u == Use.Param ? "&mut " + d : d;
        }
        if (key is "System.Collections.Generic.HashSet<T>" or "System.Collections.Generic.ISet<T>")
        {
            var d = $"uc::HashSet<{Args(0)}>";
            return u == Use.Param ? "&mut " + d : d;
        }
        if (key == "System.Collections.Generic.Queue<T>")
        {
            var d = $"std::collections::VecDeque<{Args(0)}>";
            return u == Use.Param ? "&mut " + d : d;
        }
        if (key == "System.Collections.Generic.KeyValuePair<TKey, TValue>") return $"({Args(0)}, {Args(1)})";
        if (key.StartsWith("System.Tuple<")) return "(" + string.Join(", ", n.TypeArguments.Select(x => Map(x, Use.Inner, fc))) + ")";
        if (key is "System.Collections.Generic.IEnumerator<T>") return "uc::IEnumerator";
        if (key is "System.Collections.IEnumerable" or "System.Collections.IList" or "System.Collections.ICollection" or "System.Collections.ArrayList")
            return u == Use.Param ? "&mut Vec<uc::Object>" : "Vec<uc::Object>";
        if (Table.TryGetValue(key, out var ext))
        {
            var p = ext.Path.StartsWith("crate::") ? RefPath(ext.Path, fc) : ext.Path;
            switch (ext.Store)
            {
                case Store.Val: return p;
                case Store.Ref: return $"Option<{fc.Ref(E + "Gc")}<{p}>>";
                case Store.Slot: return $"Option<{p}>";
                case Store.Opt:
                    if (u == Use.Param) return "&" + p;
                    if (u == Use.Inner) return p;
                    return $"Option<{p}>";
            }
        }
        // stub
        var sn = "uc::" + StubName(n);
        StubUses[key] = StubUses.GetValueOrDefault(key) + 1;
        var gargs = n.TypeArguments.Length > 0 ? "<" + string.Join(", ", n.TypeArguments.Select(x => Map(x, Use.Inner, fc))) + ">" : "";
        if (n.TypeKind is TypeKind.Enum or TypeKind.Struct) return sn + gargs;
        return $"Option<{fc.Ref(E + "Gc")}<{sn}{gargs}>>";
    }

    /// `crate::engine::ui::UnityEvent<()>` style paths: import the base name, keep the generic suffix.
    public string RefPath(string path, FileCtx fc)
    {
        int lt = path.IndexOf('<');
        if (lt < 0) return fc.Ref(path);
        return fc.Ref(path[..lt]) + path[lt..];
    }

    public string MapSource(TypeInfo ti, INamedTypeSymbol n, Use u, FileCtx fc)
    {
        if (ti.AliasTo != null) return fc.Ref(ti.AliasTo);
        fc.RefFiles.Add(ti.File.Module);
        var name = fc.Ref(ti.FullPath);
        var args = n.TypeArguments.Length > 0 ? "<" + string.Join(", ", n.TypeArguments.Select(x => Map(x, Use.Inner, fc))) + ">" : "";
        switch (ti.Kind)
        {
            case TKind.Enum:
            case TKind.Struct:
                return name + args;
            case TKind.Delegate:
                return name + args;
            case TKind.Interface:
                return $"Option<{fc.Ref(E + "Gc")}<dyn {name}{args}>>";
            default:
                if (ti.IsPoly) return $"Option<{fc.Ref(E + "Gc")}<dyn {fc.Ref(ti.Module + "::" + ti.VirtTrait)}{args}>>";
                return $"Option<{fc.Ref(E + "Gc")}<{name}{args}>>";
        }
    }

    /// Delegate -> `Option<Rc<dyn Fn(..) -> R>>` (outer) or `Rc<dyn Fn(..) -> R>` (inner, for events).
    public string MapDelegate(INamedTypeSymbol n, FileCtx fc, bool outer)
    {
        var inv = n.DelegateInvokeMethod!;
        if (Infos.TryGetValue(n.OriginalDefinition, out var ti))
        {
            fc.RefFiles.Add(ti.File.Module);
            var nm = fc.Ref(ti.FullPath + (outer ? "" : "_Fn"));
            var args = n.TypeArguments.Length > 0 ? "<" + string.Join(", ", n.TypeArguments.Select(x => Map(x, Use.Inner, fc))) + ">" : "";
            return nm + args;
        }
        var ps = string.Join(", ", inv.Parameters.Select(p => p.RefKind != RefKind.None ? "&mut " + Map(p.Type, Use.Inner, fc) : Map(p.Type, Use.Field, fc)));
        var ret = inv.ReturnsVoid ? "" : " -> " + Map(inv.ReturnType, Use.Ret, fc);
        var inner = $"std::rc::Rc<dyn Fn({ps}){ret}>";
        return outer ? $"Option<{inner}>" : inner;
    }
}
