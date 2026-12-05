// Copies the Unity-generated ECS type registry (Unity.Entities.CodeGeneratedRegistry.AssemblyTypeRegistry)
// from the release DLL into a DLL compiled from source. Unity writes this class with its IL post-processor;
// its IL (unbox, raw pointers into packed constant data) has no C# form, so it is carried over as IL.
// Usage: RegistryInjector <release.dll> <compiled.dll> <output.dll> [reference dirs...]
//        RegistryInjector --resources <release.dll> <resource dir>
using Mono.Cecil;
using Mono.Cecil.Cil;

const string RegistryName = "Unity.Entities.CodeGeneratedRegistry.AssemblyTypeRegistry";
if (args.Length > 0 && args[0] == "--resources")
{
    // Writes the release DLL's embedded resources (sirens, UI sounds, effect textures) as project files.
    using var releaseDll = AssemblyDefinition.ReadAssembly(Path.GetFullPath(args[1]));
    var dir = Path.GetFullPath(args[2]); Directory.CreateDirectory(dir);
    int written = 0, same = 0;
    foreach (var r in releaseDll.MainModule.Resources.OfType<EmbeddedResource>())
    {
        var file = Path.Combine(dir, r.Name); var data = r.GetResourceData();
        if (File.Exists(file)) { if (File.ReadAllBytes(file).AsSpan().SequenceEqual(data)) { same++; continue; } throw new Exception("A different file already exists: " + file); }
        File.WriteAllBytes(file, data); written++;
    }
    Console.WriteLine("{\"resourcesWritten\":" + written + ",\"resourcesAlreadyPresent\":" + same + "}");
    return;
}
var releasePath = Path.GetFullPath(args[0]); var compiledPath = Path.GetFullPath(args[1]); var outputPath = Path.GetFullPath(args[2]);
var resolver = new DefaultAssemblyResolver(); resolver.AddSearchDirectory(Path.GetDirectoryName(compiledPath)!);
foreach (var extra in args.Skip(3)) resolver.AddSearchDirectory(Path.GetFullPath(extra));
using var release = AssemblyDefinition.ReadAssembly(releasePath, new ReaderParameters { AssemblyResolver = resolver });
using var compiled = AssemblyDefinition.ReadAssembly(compiledPath, new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = File.Exists(Path.ChangeExtension(compiledPath, ".pdb")) });
var from = release.MainModule; var to = compiled.MainModule;

IEnumerable<TypeDefinition> Flat(IEnumerable<TypeDefinition> ts) => ts.SelectMany(t => new[] { t }.Concat(Flat(t.NestedTypes)));
if (Flat(to.Types).Any(t => t.FullName == RegistryName)) throw new Exception("The compiled DLL already has " + RegistryName);
var source = from.Types.Single(t => t.FullName == RegistryName);
var own = Flat(to.Types).ToDictionary(t => t.FullName);

var types = new Dictionary<TypeDefinition, TypeDefinition>();
TypeDefinition Shell(TypeDefinition t, TypeDefinition? parent)
{
    var n = new TypeDefinition(t.Namespace, t.Name, t.Attributes);
    if (t.HasLayoutInfo) { n.PackingSize = t.PackingSize; n.ClassSize = t.ClassSize; }
    if (parent == null) to.Types.Add(n); else parent.NestedTypes.Add(n);
    types[t] = n; foreach (var x in t.NestedTypes) Shell(x, n); return n;
}
Shell(source, null);

TypeReference T(TypeReference t)
{
    switch (t)
    {
        case GenericInstanceType gi: { var n = new GenericInstanceType(T(gi.ElementType)); foreach (var a in gi.GenericArguments) n.GenericArguments.Add(T(a)); return n; }
        case ByReferenceType br: return new ByReferenceType(T(br.ElementType));
        case PointerType p: return new PointerType(T(p.ElementType));
        case ArrayType a: return a.IsVector ? new ArrayType(T(a.ElementType)) : new ArrayType(T(a.ElementType), a.Rank);
        case PinnedType pt: return new PinnedType(T(pt.ElementType));
        case RequiredModifierType rm: return new RequiredModifierType(T(rm.ModifierType), T(rm.ElementType));
        case OptionalModifierType om: return new OptionalModifierType(T(om.ModifierType), T(om.ElementType));
        case GenericParameter: throw new Exception("Generic parameters are not expected in the registry: " + t.FullName);
    }
    if (t is TypeDefinition td && types.TryGetValue(td, out var copied)) return copied;
    // A type of the mod itself: use the same type of the compiled DLL.
    if (t.Scope == from || t.Module == from && t.Scope is ModuleDefinition || t.Scope.MetadataScopeType == MetadataScopeType.ModuleDefinition)
    {
        if (!own.TryGetValue(t.FullName, out var mine)) throw new Exception("The compiled DLL lacks the registered type " + t.FullName);
        return mine;
    }
    return to.ImportReference(t);
}
MethodReference M(MethodReference m)
{
    if (m is GenericInstanceMethod gi) { var n = new GenericInstanceMethod(M(gi.ElementMethod)); foreach (var a in gi.GenericArguments) n.GenericArguments.Add(T(a)); return n; }
    if (m is MethodDefinition md && types.TryGetValue(md.DeclaringType, out var ownerCopy)) return ownerCopy.Methods.Single(x => x.Name == md.Name && Sig(x) == Sig(md));
    var declaring = T(m.DeclaringType);
    var copy = new MethodReference(m.Name, m.ReturnType, declaring) { HasThis = m.HasThis, ExplicitThis = m.ExplicitThis, CallingConvention = m.CallingConvention };
    foreach (var gp in m.GenericParameters) copy.GenericParameters.Add(new GenericParameter(gp.Name, copy));
    copy.ReturnType = MapSig(m.ReturnType, copy);
    foreach (var p in m.Parameters) copy.Parameters.Add(new ParameterDefinition(MapSig(p.ParameterType, copy)));
    if (declaring is TypeDefinition local) return local.Methods.Single(x => x.Name == m.Name && Sig(x) == SigOf(m));
    return to.ImportReference(copy);
}
// Signature types may hold the method's or the declaring type's generic parameters; keep those as they are.
TypeReference MapSig(TypeReference t, MethodReference owner) => t switch
{
    GenericParameter gp => gp.Type == GenericParameterType.Method ? owner.GenericParameters[gp.Position] : gp,
    GenericInstanceType gi => Rebuild(gi, owner),
    ByReferenceType br => new ByReferenceType(MapSig(br.ElementType, owner)),
    PointerType p => new PointerType(MapSig(p.ElementType, owner)),
    ArrayType a => a.IsVector ? new ArrayType(MapSig(a.ElementType, owner)) : new ArrayType(MapSig(a.ElementType, owner), a.Rank),
    RequiredModifierType rm => new RequiredModifierType(T(rm.ModifierType), MapSig(rm.ElementType, owner)),
    OptionalModifierType om => new OptionalModifierType(T(om.ModifierType), MapSig(om.ElementType, owner)),
    _ => T(t)
};
TypeReference Rebuild(GenericInstanceType gi, MethodReference owner) { var n = new GenericInstanceType(T(gi.ElementType)); foreach (var a in gi.GenericArguments) n.GenericArguments.Add(MapSig(a, owner)); return n; }
string Sig(MethodDefinition m) => m.ReturnType.FullName + "(" + string.Join(",", m.Parameters.Select(p => p.ParameterType.FullName)) + ")";
string SigOf(MethodReference m) => m.ReturnType.FullName + "(" + string.Join(",", m.Parameters.Select(p => p.ParameterType.FullName)) + ")";
FieldReference F(FieldReference f)
{
    if (f is FieldDefinition fd && types.TryGetValue(fd.DeclaringType, out var ownerCopy)) return ownerCopy.Fields.Single(x => x.Name == fd.Name);
    var declaring = T(f.DeclaringType);
    if (declaring is TypeDefinition local) return local.Fields.Single(x => x.Name == f.Name);
    return to.ImportReference(new FieldReference(f.Name, T(f.FieldType), declaring));
}
CustomAttribute A(CustomAttribute a)
{
    var n = new CustomAttribute(M(a.Constructor));
    foreach (var x in a.ConstructorArguments) n.ConstructorArguments.Add(new CustomAttributeArgument(T(x.Type), x.Value is TypeReference tr ? T(tr) : x.Value));
    foreach (var x in a.Fields) n.Fields.Add(new CustomAttributeNamedArgument(x.Name, new CustomAttributeArgument(T(x.Argument.Type), x.Argument.Value is TypeReference tr ? T(tr) : x.Argument.Value)));
    foreach (var x in a.Properties) n.Properties.Add(new CustomAttributeNamedArgument(x.Name, new CustomAttributeArgument(T(x.Argument.Type), x.Argument.Value is TypeReference tr ? T(tr) : x.Argument.Value)));
    return n;
}

// Members: types first, then fields and method signatures, then bodies (bodies may call any of them).
foreach (var (s, d) in types)
{
    if (s.BaseType != null) d.BaseType = T(s.BaseType);
    foreach (var i in s.Interfaces) d.Interfaces.Add(new InterfaceImplementation(T(i.InterfaceType)));
    foreach (var a in s.CustomAttributes) d.CustomAttributes.Add(A(a));
    foreach (var f in s.Fields)
    {
        var n = new FieldDefinition(f.Name, f.Attributes, T(f.FieldType));
        if (f.HasConstant) n.Constant = f.Constant; if (f.HasLayoutInfo) n.Offset = f.Offset;
        if (f.InitialValue.Length > 0) n.InitialValue = f.InitialValue.ToArray();
        foreach (var a in f.CustomAttributes) n.CustomAttributes.Add(A(a));
        d.Fields.Add(n);
    }
    foreach (var m in s.Methods)
    {
        if (m.HasGenericParameters) throw new Exception("Generic registry methods are not expected: " + m.FullName);
        var n = new MethodDefinition(m.Name, m.Attributes, T(m.ReturnType)) { ImplAttributes = m.ImplAttributes };
        foreach (var p in m.Parameters) { var q = new ParameterDefinition(p.Name, p.Attributes, T(p.ParameterType)); if (p.HasConstant) q.Constant = p.Constant; foreach (var a in p.CustomAttributes) q.CustomAttributes.Add(A(a)); n.Parameters.Add(q); }
        foreach (var a in m.CustomAttributes) n.CustomAttributes.Add(A(a));
        d.Methods.Add(n);
    }
}
int instructions = 0;
foreach (var (s, d) in types)
    foreach (var m in s.Methods.Where(m => m.HasBody))
    {
        var copy = d.Methods.Single(x => x.Name == m.Name && Sig(x) == Sig(m));
        var body = copy.Body = new MethodBody(copy) { InitLocals = m.Body.InitLocals, MaxStackSize = m.Body.MaxStackSize };
        foreach (var v in m.Body.Variables) body.Variables.Add(new VariableDefinition(T(v.VariableType)));
        var map = m.Body.Instructions.ToDictionary(i => i, i => { var n = Instruction.Create(OpCodes.Nop); n.OpCode = i.OpCode; return n; });
        foreach (var i in m.Body.Instructions)
        {
            var n = map[i];
            n.Operand = i.Operand switch
            {
                Instruction b => map[b], Instruction[] bs => bs.Select(x => map[x]).ToArray(),
                VariableDefinition v => body.Variables[v.Index],
                ParameterDefinition p => p.Index < 0 ? body.ThisParameter : copy.Parameters[p.Index],
                TypeReference tr => T(tr), MethodReference mr => M(mr), FieldReference fr => F(fr),
                CallSite => throw new Exception("calli is not expected in the registry"),
                _ => i.Operand
            };
            body.Instructions.Add(n); instructions++;
        }
        foreach (var e in m.Body.ExceptionHandlers)
            body.ExceptionHandlers.Add(new ExceptionHandler(e.HandlerType) { TryStart = e.TryStart == null ? null : map[e.TryStart], TryEnd = e.TryEnd == null ? null : map[e.TryEnd], HandlerStart = e.HandlerStart == null ? null : map[e.HandlerStart], HandlerEnd = e.HandlerEnd == null ? null : map[e.HandlerEnd], FilterStart = e.FilterStart == null ? null : map[e.FilterStart], CatchType = e.CatchType == null ? null : T(e.CatchType) });
    }

// Guard: Unity's generated registry describes every ECS component and system of the release by layout. A new ECS
// type, or a changed component layout, needs Unity's code generator, which this build does not have.
bool Implements(TypeDefinition t, HashSet<string> names)
{
    for (var x = t; x != null; x = x.BaseType?.Resolve())
    {
        if (names.Contains(x.FullName)) return true;
        foreach (var i in x.Interfaces) { var r = i.InterfaceType.Resolve(); if (r != null && (names.Contains(r.FullName) || Implements(r, names))) return true; }
    }
    return false;
}
var componentInterfaces = new HashSet<string> { "Unity.Entities.IComponentData", "Unity.Entities.IBufferElementData", "Unity.Entities.ISharedComponentData", "Unity.Entities.ICleanupComponentData", "Unity.Entities.ICleanupBufferElementData", "Unity.Entities.ICleanupSharedComponentData" };
var systemRoots = new HashSet<string> { "Unity.Entities.ComponentSystemBase", "Unity.Entities.ISystem" };
var registered = new HashSet<TypeDefinition>();
foreach (var d in types.Values) foreach (var m in d.Methods.Where(m => m.HasBody)) foreach (var i in m.Body.Instructions)
    if (i.Operand is TypeReference tr && tr.Resolve() is TypeDefinition rd && rd.Module == to) registered.Add(rd);
var problems = new List<string>();
int components = 0, systems = 0;
foreach (var t in Flat(to.Types))
{
    if (types.ContainsValue(t) || t.HasGenericParameters || t.IsInterface) continue;
    bool component = Implements(t, componentInterfaces), system = !t.IsAbstract && Implements(t, systemRoots);
    if (!component && !system) continue;
    if (component) components++; else systems++;
    if (!registered.Contains(t)) { problems.Add("new ECS " + (component ? "component" : "system") + " type not in the release registry: " + t.FullName); continue; }
    if (!component) continue;
    var old = Flat(from.Types).FirstOrDefault(x => x.FullName == t.FullName);
    string Shape(TypeDefinition x) => x.ClassSize + "|" + x.PackingSize + "|" + x.Attributes + "|" + string.Join(";", x.Fields.Where(f => !f.IsStatic).Select(f => f.Name + ":" + f.FieldType.FullName + "@" + f.Offset));
    if (old == null || Shape(old) != Shape(t)) problems.Add("ECS component layout differs from the release registry: " + t.FullName);
}
if (problems.Count > 0) throw new Exception("The release ECS registry no longer matches this build:\n  " + string.Join("\n  ", problems));

compiled.Write(outputPath, new WriterParameters { WriteSymbols = compiled.MainModule.HasSymbols });
Console.WriteLine("{\"registry\":\"" + RegistryName + "\",\"ecsComponents\":" + components + ",\"ecsSystems\":" + systems + ",\"registeredTypes\":" + registered.Count + ",\"types\":" + types.Count + ",\"fields\":" + types.Keys.Sum(t => t.Fields.Count) + ",\"methods\":" + types.Keys.Sum(t => t.Methods.Count) + ",\"instructions\":" + instructions + "}");
