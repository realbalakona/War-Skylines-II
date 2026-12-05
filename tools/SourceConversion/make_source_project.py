"""One-time conversion of the patched Fix51 DLL into the single source project (rewrite plan item 14).

  1. Normalize restores the compiler markers the old patchers dropped, then ILSpy decompiles the Fix51 candidate
     (release code with every patch hook) as C# 9.
  2. SourceMerge swaps the decompiled copies of fix types for the original fix source (GroundFixes/), nesting the
     types the patcher nested, so every type keeps the full name it has in the patched DLL.
  3. The project file is rewritten to build against the game's Managed folder, like the old donor project.
  4. Narrow, named edits make the decompiled code legal C# (each asserts it applied).
The Unity-generated ECS type registry is not C# and is left out; RegistryInjector copies it after the build.

Usage: python3 make_source_project.py <ilspycmd> <candidate.dll> <fix source dir> <nest-map.json> <refs dir> <SourceMerge.dll> <Normalize.dll> <output dir>
"""
import re, subprocess, sys, shutil
from pathlib import Path

ilspy, candidate, fixsrc, nestmap, refs, merge, normalize, out = sys.argv[1:9]
out = Path(out).resolve()
if out.exists(): raise SystemExit('output must not exist yet: %s' % out)
decomp = out.parent / (out.name + '.decompiled')
if decomp.exists(): raise SystemExit('decompile folder must not exist yet: %s' % decomp)

def run(cmd, **kw):
    r = subprocess.run(cmd, capture_output=True, text=True, **kw)
    if r.returncode: raise SystemExit('failed: %s\n%s%s' % (' '.join(map(str, cmd)), r.stdout[-3000:], r.stderr[-3000:]))
    return r.stdout

out.parent.mkdir(parents=True, exist_ok=True)
marked = out.parent / (out.name + '.normalized') / 'WarSkylinesII.dll'
if marked.exists(): raise SystemExit('normalized DLL must not exist yet: %s' % marked)
marked.parent.mkdir()
print(run(['dotnet', normalize, candidate, str(marked), refs]).strip())
run([ilspy, '-p', '-o', str(decomp), '--nested-directories', '-lv', 'CSharp9_0', '-r', refs, str(marked)])
print(run(['dotnet', merge, str(decomp), fixsrc, nestmap, str(out), 'GroundFixes']).strip())

# Fully qualified references to fix types that now live nested in their host.
import json
nest = json.load(open(nestmap))
requalified = 0
for f in sorted((out / 'GroundFixes').glob('*.cs')):
    t = f.read_text(encoding='utf-8'); u = t
    for old, host in nest.items():
        u = re.sub(r'(?<![\w.])' + re.escape(old) + r'\b', host.replace('/', '.') + '.' + old.rsplit('.', 1)[1], u)
    if u != t: requalified += 1; f.write_text(u, encoding='utf-8')
print('fix files with requalified names:', requalified)
# Inside a game system, a bare "Time" now means the system's own Time property: name UnityEngine.Time as before.
p = out / 'GroundFixes/GroundCommandsNative.cs'; t = p.read_text(encoding='utf-8')
u, n = re.subn(r'(?<![\w.])Time\.frameCount', 'UnityEngine.Time.frameCount', t)
if n != 2: raise SystemExit('expected 2 Time.frameCount reads, found %d' % n)
p.write_text(u, encoding='utf-8')

# The Unity type registry has no C# form: RegistryInjector carries it over as IL.
registry = out / 'Unity/Entities/CodeGeneratedRegistry/AssemblyTypeRegistry.cs'
registry.unlink(); registry.parent.rmdir(); registry.parent.parent.rmdir(); registry.parent.parent.parent.rmdir()

# Embedded resources move to Resources/; their manifest names stay exactly as in the release.
res = out / 'Resources'; res.mkdir()
for f in sorted(out.glob('WarSkylinesII.Assets.*')): f.rename(res / f.name)

proj = out / 'WarSkylinesII.csproj'; s = proj.read_text(encoding='utf-8')
s = re.sub(r'\s*<None Remove="[^"]*" />', '', s)
s = re.sub(r'<EmbeddedResource Include="(WarSkylinesII\.Assets\.[^"]+)" LogicalName="\1" />', r'<EmbeddedResource Include="Resources/\1" LogicalName="\1" />', s)
s = re.sub(r'<HintPath>[^<]*[\\/]([^\\/<]+\.dll)</HintPath>', r'<HintPath>$(GameManagedPath)/\1</HintPath>', s)
s = re.sub(r'<LangVersion>[^<]*</LangVersion>', '<LangVersion>9.0</LangVersion>', s)
props = ('<FrameworkPathOverride>$(GameManagedPath)</FrameworkPathOverride><NoStdLib>true</NoStdLib>'
         '<GameManagedPath Condition="\'$(GameManagedPath)\'==\'\'">E:\\SteamLibrary\\steamapps\\common\\Cities Skylines II\\Cities2_Data\\Managed</GameManagedPath>\n'
         '    <Nullable>disable</Nullable><Deterministic>true</Deterministic><DebugType>none</DebugType><Optimize>true</Optimize><EnableDefaultEmbeddedResourceItems>false</EnableDefaultEmbeddedResourceItems>\n'
         '    <!-- Warnings the decompiled release code raises by design (hidden members, unused locals, obsolete game APIs). -->\n'
         '    <NoWarn>$(NoWarn);CS0108;CS0114;CS0162;CS0168;CS0169;CS0219;CS0414;CS0649;CS0618;CS8981</NoWarn>')
s = s.replace('<TargetFramework>net48</TargetFramework>', '<TargetFramework>net48</TargetFramework>\n    ' + props, 1)
extra = ''.join('<Reference Include="%s"><HintPath>$(GameManagedPath)/%s.dll</HintPath><Private>false</Private></Reference>' % (n, n) for n in ['mscorlib', 'System', 'netstandard', 'Colossal.AssetPipeline'])
s = s.replace('<ItemGroup>\n    <Reference Include=', '<ItemGroup>\n    ' + extra + '\n    <Reference Include=', 1)
s = re.sub(r'(<Reference Include="[^"]+">\s*<HintPath>[^<]+</HintPath>)(\s*</Reference>)', r'\1<Private>false</Private>\2', s)
if s.count('$(GameManagedPath)/') < 20 or 'Resources/' not in s: raise SystemExit('project rewrite did not apply')
proj.write_text(s, encoding='utf-8')

def edit(rel, old, new, count=1):
    p = out / rel; t = p.read_text(encoding='utf-8'); n = t.count(old)
    if n != count: raise SystemExit('%s: expected %d of %r, found %d' % (rel, count, old, n))
    p.write_text(t.replace(old, new), encoding='utf-8')

# Attributes the Entities code generator applied twice (legal in IL, not in C#).
dups = 0
for p in out.rglob('*.cs'):
    t = p.read_text(encoding='utf-8'); u = re.sub(r'(\n(\t*)\[Preserve\])\n\2\[Preserve\]', r'\1', t)
    if u != t: dups += t.count('[Preserve]') - u.count('[Preserve]'); p.write_text(u, encoding='utf-8')
edit('Properties/AssemblyInfo.cs', '[assembly: AlwaysLinkAssembly]\n[assembly: AlwaysLinkAssembly]', '[assembly: AlwaysLinkAssembly]')
# An optional enum parameter in the middle of a private signature: C# cannot state it; callers pass it anyway.
edit('GroundInvasion/GroundSimulation.cs', '[Optional][DefaultParameterValue(0)] GroundTeam shotTeam', 'GroundTeam shotTeam')
print('duplicate [Preserve] removed:', dups)

# Private nested types that release patch helpers take as parameters become internal (IL allowed it, C# does not).
pattern = re.compile(r"^(.*?\.cs)\(\d+,\d+\): error CS005[0-4]: Inconsistent accessibility: \w+ type '([^']+)'", re.M)
widened = []
for attempt in range(40):
    r = subprocess.run(['dotnet', 'build', '-c', 'Release', '--nologo', '-v', 'q', '-p:GameManagedPath=' + refs], cwd=out, capture_output=True, text=True)
    found = set(pattern.findall(r.stdout))
    if not found: break
    for path, typename in sorted(found):
        chain = re.findall(r'([\w.]+)[>\[\]]*$', typename)[0].split('.')
        p = Path(path); t = p.read_text(encoding='utf-8')
        # Walk the declaring chain so only that one type changes (several nested types may share a name).
        at = 0
        for outer in chain[:-1]:
            m = re.compile(r'\b(?:class|struct) ' + outer + r'\b').search(t, at)
            if m: at = m.end()
        m = re.compile(r'(\n\t+)(private|internal) ((?:sealed |static |abstract |readonly )*(?:class|struct|enum) ' + chain[-1] + r'\b)').search(t, at)
        if not m: raise SystemExit('cannot widen ' + typename + ' in ' + path)
        if m.group(2) == 'internal': continue
        t = t[:m.start()] + m.group(1) + 'internal ' + m.group(3) + t[m.end():]
        p.write_text(t, encoding='utf-8'); widened.append('.'.join(chain))
print('private types made internal:', ', '.join(sorted(set(widened))))
errors = sorted(set(l for l in r.stdout.splitlines() if ' error ' in l))
print('build errors:', len(errors))
for l in errors[:40]: print(l.replace(str(out) + '/', ''))
shutil.rmtree(out / 'bin', ignore_errors=True); shutil.rmtree(out / 'obj', ignore_errors=True)
