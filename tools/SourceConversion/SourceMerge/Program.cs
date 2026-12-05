// Builds the single source project: the decompiled release code (with its patch hooks) plus the original fix
// source files. Decompiled copies of fix types are left out; fix types that the old patcher nested into release
// classes (for private access) are placed inside those classes with partial declarations, so every type keeps
// the full name and nesting it has in the patched DLL.
// Usage: SourceMerge <decompiled dir> <fix source dir> <nest-map.json> <output dir> <fix folder name>
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

string decompiled = Path.GetFullPath(args[0]), donorDir = Path.GetFullPath(args[1]), output = Path.GetFullPath(args[3]), folder = args[4];
var nest = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(args[2]))!;
if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any()) throw new Exception("Output folder must be new or empty: " + output);
var parse = new CSharpParseOptions(LanguageVersion.CSharp9);

static string Simple(string full) => full.Contains('/') ? full[(full.LastIndexOf('/') + 1)..] : full[(full.LastIndexOf('.') + 1)..];
static string TypeName(MemberDeclarationSyntax t) => t switch
{
    BaseTypeDeclarationSyntax b => b.Identifier.Text + (b is TypeDeclarationSyntax { TypeParameterList: { } tp } ? "`" + tp.Parameters.Count : ""),
    DelegateDeclarationSyntax d => d.Identifier.Text + (d.TypeParameterList is { } dp ? "`" + dp.Parameters.Count : ""),
    _ => throw new Exception("not a type")
};
static string PathOf(MemberDeclarationSyntax t)
{
    var types = t.AncestorsAndSelf().Where(x => x is BaseTypeDeclarationSyntax || x is DelegateDeclarationSyntax).Cast<MemberDeclarationSyntax>().Reverse().Select(TypeName);
    var ns = t.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => n.Name.ToString());
    string nsText = string.Join(".", ns), typeText = string.Join("/", types);
    return nsText.Length == 0 ? typeText : nsText + "." + typeText;
}
static IEnumerable<MemberDeclarationSyntax> TopTypes(SyntaxNode root) => root.DescendantNodes(n => n is CompilationUnitSyntax || n is BaseNamespaceDeclarationSyntax)
    .OfType<MemberDeclarationSyntax>().Where(m => (m is BaseTypeDeclarationSyntax || m is DelegateDeclarationSyntax) && m.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax);

// 1. The fix source: its top-level types.
var donorFiles = Directory.GetFiles(donorDir, "*.cs").OrderBy(x => x, StringComparer.Ordinal).ToArray();
var donorTrees = donorFiles.ToDictionary(f => f, f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), parse, f));
var donorTypes = new Dictionary<string, string>();
foreach (var (file, tree) in donorTrees) foreach (var t in TopTypes(tree.GetRoot())) donorTypes.Add(PathOf(t), file);
foreach (var key in nest.Keys) if (!donorTypes.ContainsKey(key)) throw new Exception("Nest map names a type the fix source lacks: " + key);
var dropTop = donorTypes.Keys.Where(k => !nest.ContainsKey(k)).ToHashSet();
var dropNested = nest.Select(x => x.Value + "/" + Simple(x.Key)).ToHashSet();
var hosts = nest.Values.ToHashSet();
var hostChains = new HashSet<string>(); foreach (var h in hosts) { var parts = h.Split('/'); for (int i = 1; i <= parts.Length; i++) hostChains.Add(string.Join("/", parts.Take(i))); }
var hostKinds = new Dictionary<string, (string Keyword, bool Static)>();

// 2. The decompiled release code, without the decompiled copies of fix types; hosts become partial.
int keptFiles = 0, droppedFiles = 0, droppedTypes = 0, partials = 0;
var seenDrops = new HashSet<string>();
foreach (var file in Directory.EnumerateFiles(decompiled, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
{
    var rel = Path.GetRelativePath(decompiled, file);
    if (rel.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj")) continue;
    var target = Path.Combine(output, rel); Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    if (!file.EndsWith(".cs")) { File.Copy(file, target); continue; }
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), parse, file);
    var root = tree.GetRoot();
    var all = root.DescendantNodes().OfType<MemberDeclarationSyntax>().Where(m => m is BaseTypeDeclarationSyntax || m is DelegateDeclarationSyntax).ToList();
    var remove = all.Where(t => { var p = PathOf(t); bool top = t.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax; return top ? dropTop.Contains(p) : dropNested.Contains(p); }).ToList();
    foreach (var r in remove) seenDrops.Add(PathOf(r));
    var makePartial = all.OfType<TypeDeclarationSyntax>().Where(t => hostChains.Contains(PathOf(t))).ToList();
    foreach (var t in makePartial) hostKinds[PathOf(t)] = (t.Keyword.Text, t.Modifiers.Any(SyntaxKind.StaticKeyword));
    if (remove.Count == 0 && makePartial.Count == 0) { File.Copy(file, target); keptFiles++; continue; }
    var newRoot = root.ReplaceNodes(makePartial.Cast<SyntaxNode>().Concat(remove), (orig, rewritten) =>
    {
        if (remove.Contains(orig)) return rewritten;
        var t = (TypeDeclarationSyntax)rewritten;
        if (t.Modifiers.Any(SyntaxKind.PartialKeyword)) return t;
        partials++;
        var partial = SyntaxFactory.Token(SyntaxKind.PartialKeyword).WithTrailingTrivia(SyntaxFactory.Space);
        if (t.Modifiers.Count == 0) { partial = partial.WithLeadingTrivia(t.Keyword.LeadingTrivia); t = t.WithKeyword(t.Keyword.WithLeadingTrivia()); }
        return t.WithModifiers(t.Modifiers.Add(partial));
    });
    // Remove after the partial rewrite (the removed nodes are tracked by annotation-free identity through ReplaceNodes).
    var stillThere = newRoot.DescendantNodes().OfType<MemberDeclarationSyntax>().Where(m => (m is BaseTypeDeclarationSyntax || m is DelegateDeclarationSyntax) && (m.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax ? dropTop.Contains(PathOf(m)) : dropNested.Contains(PathOf(m)))).ToList();
    droppedTypes += stillThere.Count;
    newRoot = newRoot.RemoveNodes(stillThere, SyntaxRemoveOptions.KeepNoTrivia)!;
    if (!TopTypes(newRoot).Any() && !newRoot.DescendantNodes().OfType<AttributeListSyntax>().Any(a => a.Target != null)) { droppedFiles++; continue; }
    File.WriteAllText(target, newRoot.ToFullString(), new UTF8Encoding(false)); keptFiles++;
}
var missing = dropTop.Concat(dropNested).Where(p => !seenDrops.Contains(p)).ToList();
// A fix type that is new (not a replacement of a release type) still has a decompiled copy, so every one must be found.
if (missing.Count > 0) throw new Exception("Decompiled copies not found for: " + string.Join(", ", missing));
foreach (var h in hostChains) if (!hostKinds.ContainsKey(h)) throw new Exception("Host type not found in the decompiled code: " + h);

// 3. The fix source files, with nested types placed in their hosts.
var nestedNames = nest.ToDictionary(x => Simple(x.Key), x => x.Value);
var outDir = Path.Combine(output, folder); Directory.CreateDirectory(outDir);
int moved = 0;
foreach (var (file, tree) in donorTrees)
{
    var root = (CompilationUnitSyntax)tree.GetRoot();
    var text = root.ToFullString();
    var movers = TopTypes(root).Where(t => nest.ContainsKey(PathOf(t))).ToList();
    var identifiers = root.DescendantTokens().Where(t => t.IsKind(SyntaxKind.IdentifierToken)).Select(t => t.ValueText).ToHashSet();
    var usingStatic = nestedNames.Where(x => identifiers.Contains(x.Key)).Select(x => x.Value.Replace('/', '.')).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    var extraUsings = new List<string>();
    var blocks = new StringBuilder();
    foreach (var t in movers)
    {
        string full = PathOf(t), host = nest[full];
        string originalNs = string.Join(".", t.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => n.Name.ToString()));
        if (originalNs.Length > 0) extraUsings.Add(originalNs);
        int slash = host.IndexOf('/'); string hostTop = slash < 0 ? host : host[..slash];
        string hostNs = hostTop[..hostTop.LastIndexOf('.')];
        var chain = new List<string> { hostTop }; if (slash >= 0) foreach (var part in host[(slash + 1)..].Split('/')) chain.Add(chain[^1] + "/" + part);
        // The type: accessibility becomes internal, as the patcher made it.
        var mods = t.Modifiers.Where(m => !m.IsKind(SyntaxKind.PublicKeyword) && !m.IsKind(SyntaxKind.InternalKeyword) && !m.IsKind(SyntaxKind.PrivateKeyword) && !m.IsKind(SyntaxKind.ProtectedKeyword)).ToList();
        var lead = t.Modifiers.Count > 0 ? t.Modifiers[0].LeadingTrivia : t.GetFirstToken().LeadingTrivia;
        var declText = t.ToFullString();
        var firstMod = t.Modifiers.Count > 0 ? t.Modifiers[0] : (t as BaseTypeDeclarationSyntax)?.GetFirstToken() ?? default;
        // Rebuild "modifiers keyword" text: attributes and trivia stay as written.
        int modStart = (t.Modifiers.Count > 0 ? t.Modifiers[0].SpanStart : ((TypeDeclarationSyntax)t).Keyword.SpanStart) - t.FullSpan.Start;
        int modEnd = ((TypeDeclarationSyntax)t).Keyword.SpanStart - t.FullSpan.Start;
        declText = declText[..modStart] + "internal " + string.Concat(mods.Select(m => m.Text + " ")) + declText[modEnd..];
        int depth = chain.Count + 1;
        string indent = new string(' ', 4 * chain.Count);
        bool multilineString = t.DescendantTokens().Any(k => k.IsKind(SyntaxKind.StringLiteralToken) && k.Text.Contains('\n'));
        string body = multilineString ? declText : string.Join("\n", declText.Replace("\r\n", "\n").Split('\n').Select(l => l.Length == 0 ? l : indent + l));
        blocks.Append("\nnamespace ").Append(hostNs).Append("\n{\n");
        for (int i = 0; i < chain.Count; i++)
        {
            var (kw, st) = hostKinds[chain[i]];
            blocks.Append(new string(' ', 4 * i + 4)).Append(st ? "static " : "").Append("partial ").Append(kw).Append(' ').Append(Simple(chain[i].Contains('/') ? chain[i] : chain[i])).Append("\n").Append(new string(' ', 4 * i + 4)).Append("{\n");
        }
        blocks.Append(body.TrimEnd()).Append('\n');
        for (int i = chain.Count - 1; i >= 0; i--) blocks.Append(new string(' ', 4 * i + 4)).Append("}\n");
        blocks.Append("}\n");
        moved++;
    }
    // Remove the moved declarations, then any namespace left empty.
    var stripped = root.RemoveNodes(movers, SyntaxRemoveOptions.KeepNoTrivia)!;
    stripped = stripped.RemoveNodes(stripped.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().Where(n => n.Members.Count == 0), SyntaxRemoveOptions.KeepNoTrivia)!;
    var have = root.Usings.Select(u => u.ToString()).ToHashSet();
    var add = extraUsings.Distinct().Select(n => "using " + n + ";").Concat(usingStatic.Select(h => "using static " + h + ";")).Where(u => !have.Contains(u)).ToList();
    var result = stripped.ToFullString();
    if (add.Count > 0)
    {
        int at = root.Usings.Count > 0 ? ((CompilationUnitSyntax)stripped).Usings.Last().FullSpan.End : 0;
        string insert = string.Join("\n", add) + "\n";
        if (at > 0 && result[at - 1] != '\n') insert = "\n" + insert;
        result = result[..at] + insert + result[at..];
    }
    result = result.TrimEnd() + "\n" + blocks.ToString();
    File.WriteAllText(Path.Combine(outDir, Path.GetFileName(file)), result, new UTF8Encoding(false));
}
Console.WriteLine($"{{\"decompiledFiles\":{keptFiles},\"filesLeftOut\":{droppedFiles},\"decompiledTypesLeftOut\":{droppedTypes},\"partialHosts\":{partials},\"fixFiles\":{donorFiles.Length},\"nestedFixTypes\":{moved}}}");
