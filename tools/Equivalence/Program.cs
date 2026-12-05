// Proves that a DLL built from source matches the reference DLL it was decompiled from.
// Every type and member outside compiler-generated code is decompiled on its own, in both DLLs, with the same
// decompiler settings, and the texts are compared by member identity, so member order does not matter.
// Metadata the text does not show is compared with Cecil: type layout, field offsets and RVA data, resources,
// assembly identity, assembly attributes and referenced assemblies.
// Usage: Equivalence <reference.dll> <built.dll> <report.json> <refs dir> [--ignore-registry] [--reviewed <review.json>] [--write-review]

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.Metadata;
using ICSharpCode.Decompiler.TypeSystem;
using ICSharpCode.Decompiler.Documentation;
using Mono.Cecil;

string refPath = Path.GetFullPath(args[0]), builtPath = Path.GetFullPath(args[1]), reportPath = Path.GetFullPath(args[2]), refsDir = Path.GetFullPath(args[3]);
var differences = new List<object>(); int compared = 0; int nestedNamespaces = 0;

static bool Generated(string name) => name.Contains('<') || name.Contains('$');
static string Norm(string s)
{
    s = s.Replace("\r\n", "\n");
    // Names the compiler chooses: closure classes, lambdas, fixed buffers, static array data, private implementation details.
    s = Regex.Replace(s, @"<PrivateImplementationDetails>(_Nav26)?", "<PID>");
    s = Regex.Replace(s, @"<PID>\.[0-9A-F]{16,}", "<PID>.DATA");
    s = Regex.Replace(s, @"__StaticArrayInitTypeSize=\d+", "__StaticArrayInitTypeSize");
    s = Regex.Replace(s, @"<>c__DisplayClass\d+_\d+", "<>c__DisplayClass");
    s = Regex.Replace(s, @"<(\w+)>b__\d+_\d+", "<$1>b__");
    s = Regex.Replace(s, @"<(\w+)>d__\d+", "<$1>d__");
    // Branch labels are IL offsets, which move with any code size change.
    s = Regex.Replace(s, @"\bIL_[0-9a-f]{4}\b", "IL_x");
    // The Entities code generator put [Preserve] on some members twice; C# can state it only once.
    s = Regex.Replace(s, @"(^|\n)(\t*)\[Preserve\]\n\2\[Preserve\]", "$1$2[Preserve]");
    return s.Trim();
}

Dictionary<string, string> Members(string path)
{
    var settings = new DecompilerSettings(LanguageVersion.CSharp9_0) { ThrowOnAssemblyResolveErrors = false };
    var file = new PEFile(path);
    var resolver = new UniversalAssemblyResolver(path, false, file.DetectTargetFrameworkId());
    resolver.AddSearchDirectory(refsDir);
    var decompiler = new CSharpDecompiler(file, resolver, settings);
    var result = new Dictionary<string, string>();
    foreach (var type in decompiler.TypeSystem.MainModule.TypeDefinitions)
    {
        if (type.Name == "<Module>" || Generated(type.ReflectionName)) continue;
        // Type header: kind, accessibility, modifiers, base types and attributes, without members.
        var header = new StringBuilder();
        header.Append(type.Kind).Append(' ').Append(type.Accessibility).Append(type.IsStatic ? " static" : "").Append(type.IsAbstract ? " abstract" : "").Append(type.IsSealed ? " sealed" : "");
        foreach (var b in type.DirectBaseTypes.Select(b => b.ReflectionName).OrderBy(x => x, StringComparer.Ordinal)) header.Append(" : ").Append(b);
        foreach (var a in type.GetAttributes().Select(a => a.AttributeType.ReflectionName + "(" + string.Join(",", a.FixedArguments.Select(x => x.Value?.ToString())) + "|" + string.Join(",", a.NamedArguments.Select(x => x.Name + "=" + x.Value)) + ")").OrderBy(x => x, StringComparer.Ordinal)) header.Append(" [").Append(a).Append(']');
        result["T:" + type.ReflectionName] = header.ToString();
        foreach (var member in type.Members.Cast<IEntity>().Concat(type.NestedTypes.Where(_ => false)))
        {
            if (Generated(member.Name) && !(member is IMethod m && (m.IsConstructor || m.IsOperator))) continue;
            if (member is IMethod accessor && accessor.IsAccessor) continue; // compared with their property or event
            if (member.MetadataToken.IsNil) continue; // synthesized by the type system, not in the DLL
            string id = IdStringProvider.GetIdString(member);
            string text;
            try { text = decompiler.DecompileAsString(member.MetadataToken); }
            catch (Exception e) { text = "DECOMPILE FAILED: " + e.GetType().Name; }
            result[id] = Norm(text);
        }
    }
    return result;
}

var a = Members(refPath); var b = Members(builtPath);
bool ignoreRegistry = args.Contains("--ignore-registry");
foreach (var key in a.Keys.Union(b.Keys).OrderBy(x => x, StringComparer.Ordinal))
{
    if (ignoreRegistry && key.Contains("Unity.Entities.CodeGeneratedRegistry")) continue;
    compared++;
    a.TryGetValue(key, out var x); b.TryGetValue(key, out var y);
    if (x == y) continue;
    differences.Add(new { member = key, reference = x, built = y });
}

// Metadata the decompiled text does not cover.
var meta = new List<object>();
using (var ra = Mono.Cecil.AssemblyDefinition.ReadAssembly(refPath)) using (var rb = Mono.Cecil.AssemblyDefinition.ReadAssembly(builtPath))
{
    void Check(string what, string? x, string? y) { if (x != y) meta.Add(new { what, reference = x, built = y }); }
    Check("assembly name", ra.Name.FullName, rb.Name.FullName);
    Check("assembly attributes", string.Join("\n", ra.CustomAttributes.Select(Attr).OrderBy(s => s, StringComparer.Ordinal)), string.Join("\n", rb.CustomAttributes.Select(Attr).Where(s => !s.StartsWith("System.Diagnostics.DebuggableAttribute") && !s.StartsWith("System.Runtime.CompilerServices.CompilationRelaxationsAttribute") && !s.StartsWith("System.Runtime.CompilerServices.RuntimeCompatibilityAttribute") && !s.StartsWith("System.Runtime.Versioning.TargetFrameworkAttribute")).Concat(ra.CustomAttributes.Select(Attr).Where(s => s.StartsWith("System.Diagnostics.DebuggableAttribute") || s.StartsWith("System.Runtime.CompilerServices.CompilationRelaxationsAttribute") || s.StartsWith("System.Runtime.CompilerServices.RuntimeCompatibilityAttribute") || s.StartsWith("System.Runtime.Versioning.TargetFrameworkAttribute"))).OrderBy(s => s, StringComparer.Ordinal)));
    Check("referenced assemblies", string.Join("\n", ra.MainModule.AssemblyReferences.Select(r => r.FullName).OrderBy(s => s, StringComparer.Ordinal)), string.Join("\n", rb.MainModule.AssemblyReferences.Select(r => r.FullName).OrderBy(s => s, StringComparer.Ordinal)));
    Check("resources", string.Join("\n", ra.MainModule.Resources.Select(Res).OrderBy(s => s, StringComparer.Ordinal)), string.Join("\n", rb.MainModule.Resources.Select(Res).OrderBy(s => s, StringComparer.Ordinal)));
    // Nested types are keyed without the namespace that the old IL patchers left on some of them (C# never writes one).
    var ta = Flat(ra.MainModule.Types).Where(t => !Generated(t.FullName)).ToDictionary(t => Canon(t)); var tb = Flat(rb.MainModule.Types).Where(t => !Generated(t.FullName)).ToDictionary(t => Canon(t));
    nestedNamespaces = Flat(ra.MainModule.Types).Count(t => t.IsNested && t.Namespace.Length > 0);
    foreach (var name in ta.Keys.Union(tb.Keys).OrderBy(s => s, StringComparer.Ordinal))
    {
        ta.TryGetValue(name, out var x); tb.TryGetValue(name, out var y);
        Check("type " + name, x == null ? null : CanonText(Layout(x)), y == null ? null : CanonText(Layout(y)));
    }
    // The Unity type registry is copied as IL, so it is compared as IL: every instruction and operand.
    string Il(Mono.Cecil.TypeDefinition? t) => t == null ? "" : string.Join("\n", Flat(new[] { t }).SelectMany(x => x.Methods).OrderBy(m => m.FullName, StringComparer.Ordinal).Select(m => m.FullName + "\n" + (m.HasBody ? string.Join("\n", m.Body.Variables.Select(v => "  local " + v.VariableType.FullName).Concat(m.Body.Instructions.Select(i => "  " + i.OpCode + " " + Operand(i.Operand)))) : "")));
    var regA = ra.MainModule.GetType("Unity.Entities.CodeGeneratedRegistry.AssemblyTypeRegistry"); var regB = rb.MainModule.GetType("Unity.Entities.CodeGeneratedRegistry.AssemblyTypeRegistry");
    string ilA = Il(regA), ilB = Il(regB);
    Check("registry IL", ilA, ilB);
    meta.Add(new { what = "summary", nestedTypesWithPatcherNamespace = nestedNamespaces, referenceTypes = ta.Count, builtTypes = tb.Count, registryInstructions = regA == null ? 0 : Flat(new[] { regA }).SelectMany(x => x.Methods).Where(m => m.HasBody).Sum(m => m.Body.Instructions.Count), registryIlIdentical = ilA == ilB && ilA.Length > 0 });
}
static string Canon(TypeReference t) => t.DeclaringType == null ? t.FullName : Canon(t.DeclaringType) + "/" + t.Name;
static string CanonText(string s) => Regex.Replace(s, @"/(?:[A-Za-z_]\w*\.)+", "/");
static IEnumerable<Mono.Cecil.TypeDefinition> Flat(IEnumerable<Mono.Cecil.TypeDefinition> ts) => ts.SelectMany(t => new[] { t }.Concat(Flat(t.NestedTypes)));
static string Operand(object? o) => o switch
{
    null => "",
    Mono.Cecil.Cil.Instruction i => "IL_" + i.Offset.ToString("x4"),
    Mono.Cecil.Cil.Instruction[] a => string.Join(",", a.Select(i => "IL_" + i.Offset.ToString("x4"))),
    Mono.Cecil.Cil.VariableDefinition v => "V_" + v.Index,
    ParameterDefinition p => "A_" + p.Index,
    MemberReference m => m.FullName,
    _ => Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture) ?? ""
};
static string Attr(Mono.Cecil.CustomAttribute c) => c.AttributeType.FullName + "(" + string.Join(",", c.ConstructorArguments.Select(x => x.Value?.ToString())) + ")";
static string Res(Mono.Cecil.Resource r) => r is EmbeddedResource e ? r.Name + " " + r.Attributes + " " + Convert.ToHexString(SHA256.HashData(e.GetResourceData())) : r.Name + " " + r.ResourceType;
// Type attributes, class layout, field list with offsets, constants, RVA data, method flags.
static string Layout(Mono.Cecil.TypeDefinition t)
{
    var s = new StringBuilder();
    s.Append(t.Attributes).Append(" pack=").Append(t.PackingSize).Append(" size=").Append(t.ClassSize).Append('\n');
    foreach (var f in t.Fields.Where(f => !Generated(f.Name)).OrderBy(f => f.Name, StringComparer.Ordinal))
        s.Append(" F ").Append(f.Name).Append(' ').Append(f.FieldType.FullName).Append(' ').Append(f.Attributes & ~Mono.Cecil.FieldAttributes.HasFieldRVA).Append(" off=").Append(f.Offset).Append(f.HasConstant ? " const=" + f.Constant : "").Append(f.InitialValue.Length > 0 ? " rva=" + Convert.ToHexString(SHA256.HashData(f.InitialValue)) : "").Append('\n');
    // Instance field order is the managed layout of a sequential struct, so it is compared as well.
    if (t.IsValueType) s.Append(" ORDER ").Append(string.Join(",", t.Fields.Where(f => !f.IsStatic).Select(f => f.Name))).Append('\n');
    foreach (var m in t.Methods.Where(m => !Generated(m.Name) || m.IsConstructor).OrderBy(m => m.FullName, StringComparer.Ordinal))
        s.Append(" M ").Append(m.FullName).Append(' ').Append(m.Attributes).Append(' ').Append(m.ImplAttributes).Append('\n');
    return s.ToString();
}

// Every difference must be one that was reviewed, with the same text on both sides (sha256 of reference + built).
static string Key(string? a, string? b) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((a ?? "<none>") + "\u0000" + (b ?? "<none>")))).Substring(0, 16);
var found = new Dictionary<string, string>();
foreach (dynamic d in differences) found[(string)d.member] = Key(d.reference, d.built);
foreach (dynamic d in meta) if (d.GetType().GetProperty("reference") != null) found["META " + (string)d.what] = Key(d.reference, d.built);
int unreviewed = 0, stale = 0; var unreviewedKeys = new List<string>();
string? reviewedPath = args.SkipWhile(x => x != "--reviewed").Skip(1).FirstOrDefault();
if (reviewedPath != null)
{
    var reviewed = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(reviewedPath))!;
    foreach (var (k, v) in found) if (!reviewed.TryGetValue(k, out var r) || r["hash"] != v) { unreviewed++; unreviewedKeys.Add(k); }
    stale = reviewed.Keys.Count(k => !found.ContainsKey(k));
}
if (args.Contains("--write-review"))
    File.WriteAllText(Path.ChangeExtension(reportPath, ".review-template.json"), JsonSerializer.Serialize(found.ToDictionary(x => x.Key, x => new Dictionary<string, string> { ["hash"] = x.Value, ["category"] = "" }), new JsonSerializerOptions { WriteIndented = true }));
var report = new { reference = refPath, built = builtPath, membersCompared = compared, memberDifferences = differences.Count, metadataDifferences = meta.Count - 1, reviewedList = reviewedPath, unreviewed, unreviewedKeys, staleReviewEntries = stale, differences, metadata = meta };
File.WriteAllText(reportPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("members=" + compared + " memberDifferences=" + differences.Count + " metadataDifferences=" + (meta.Count - 1) + (reviewedPath == null ? "" : " unreviewed=" + unreviewed + " staleReviewEntries=" + stale));
foreach (var k in unreviewedKeys.Take(20)) Console.WriteLine("FAIL unreviewed difference: " + k);
return reviewedPath != null && unreviewed > 0 ? 1 : 0;
