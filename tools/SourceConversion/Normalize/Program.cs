// Restores the compiler markers that the old IL patchers dropped when they copied compiled code into the release
// DLL: [CompilerGenerated] on closure, iterator and lambda types and members, [IteratorStateMachine] on iterator
// methods, and [DefaultMember("Item")] on types with an indexer. These attributes have no effect at run time; they
// let the decompiler show iterators, lambdas, auto-properties and indexers as C# instead of raw generated classes.
// Nothing else in the DLL changes.
// Usage: Normalize <input.dll> <output.dll> <refs dir>
using Mono.Cecil;
var resolver = new DefaultAssemblyResolver(); resolver.AddSearchDirectory(Path.GetFullPath(args[2])); resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0]))!);
using var asm = AssemblyDefinition.ReadAssembly(Path.GetFullPath(args[0]), new ReaderParameters { AssemblyResolver = resolver });
var module = asm.MainModule;
var corlib = module.AssemblyReferences.First(a => a.Name == "mscorlib");
TypeReference Corlib(string ns, string name) => new TypeReference(ns, name, module, corlib);
var cgCtor = new MethodReference(".ctor", module.TypeSystem.Void, Corlib("System.Runtime.CompilerServices", "CompilerGeneratedAttribute")) { HasThis = true };
var ismCtor = new MethodReference(".ctor", module.TypeSystem.Void, Corlib("System.Runtime.CompilerServices", "IteratorStateMachineAttribute")) { HasThis = true };
ismCtor.Parameters.Add(new ParameterDefinition(Corlib("System", "Type")));
var dmCtor = new MethodReference(".ctor", module.TypeSystem.Void, Corlib("System.Reflection", "DefaultMemberAttribute")) { HasThis = true };
dmCtor.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
var typeType = Corlib("System", "Type");
IEnumerable<TypeDefinition> Flat(IEnumerable<TypeDefinition> ts) => ts.SelectMany(t => new[] { t }.Concat(Flat(t.NestedTypes)));
bool Has(ICustomAttributeProvider p, string full) => p.CustomAttributes.Any(a => a.AttributeType.FullName == full);
const string CG = "System.Runtime.CompilerServices.CompilerGeneratedAttribute";
int types = 0, members = 0, iterators = 0, indexers = 0;
void Mark(ICustomAttributeProvider p, ref int count) { if (!Has(p, CG)) { p.CustomAttributes.Add(new CustomAttribute(cgCtor)); count++; } }
foreach (var t in Flat(module.Types).ToList())
{
    if (t.Name.StartsWith("<") && t.Name != "<Module>" && !t.Name.StartsWith("<PrivateImplementationDetails>")) Mark(t, ref types);
    foreach (var f in t.Fields) if (f.Name.StartsWith("<") && f.Name.EndsWith(">k__BackingField")) Mark(f, ref members);
    foreach (var m in t.Methods) if (m.Name.StartsWith("<") && !t.Name.StartsWith("<PrivateImplementationDetails>")) Mark(m, ref members);
    // Accessors of auto-properties (their property has a <Name>k__BackingField).
    foreach (var p in t.Properties.Where(p => t.Fields.Any(f => f.Name == "<" + p.Name + ">k__BackingField")))
        foreach (var a in new[] { p.GetMethod, p.SetMethod }) if (a != null) Mark(a, ref members);
    if (t.Properties.Any(p => p.Name == "Item" && p.HasParameters) && !Has(t, "System.Reflection.DefaultMemberAttribute"))
    { var a = new CustomAttribute(dmCtor); a.ConstructorArguments.Add(new CustomAttributeArgument(module.TypeSystem.String, "Item")); t.CustomAttributes.Add(a); indexers++; }
    // An iterator method only creates its state machine: newobj <Name>d__N(int) ... ret.
    foreach (var m in t.Methods.Where(m => m.HasBody && !m.Name.StartsWith("<")))
    {
        var created = m.Body.Instructions.Where(i => i.OpCode.Code == Mono.Cecil.Cil.Code.Newobj).Select(i => ((MethodReference)i.Operand).DeclaringType.Resolve()).ToList();
        var sm = created.FirstOrDefault(d => d != null && d.DeclaringType == t && d.Name.StartsWith("<" + m.Name + ">d__") && d.Interfaces.Any(x => x.InterfaceType.FullName == "System.Collections.IEnumerator"));
        if (sm == null || created.Count != 1 || Has(m, "System.Runtime.CompilerServices.IteratorStateMachineAttribute")) continue;
        var a = new CustomAttribute(ismCtor); a.ConstructorArguments.Add(new CustomAttributeArgument(typeType, sm)); m.CustomAttributes.Add(a); iterators++;
    }
}
asm.Write(Path.GetFullPath(args[1]));
Console.WriteLine($"{{\"compilerGeneratedTypes\":{types},\"compilerGeneratedMembers\":{members},\"iteratorMethods\":{iterators},\"indexerTypes\":{indexers}}}");
