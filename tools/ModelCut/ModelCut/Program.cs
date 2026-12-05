// ModelCut (Fix59): cuts War Skylines II runtime ground models (model.json + meshes.bin) to fixed triangle budgets.
//   ModelCut cut <inModelDir> <outModelDir> [lod0 lod1 lod2]   default budgets 2600 900 260
//   ModelCut validate <modelDir>                                the loader's rules (GroundVehicleVisual.ReadAsset)
//   ModelCut compare <originalDir> <cutDir>                     model.json identical except vertexCount/indexCount
//   ModelCut render <modelDir> <lod> <out.png> [modelDir2 lod2 ...]
// Method per part: weld vertices with identical position+UV; quadric edge-collapse simplification with a UV
// attribute term (weight 0.5) that never tears a UV seam, opens a hole or flips a triangle; then normals rebuilt with
// a 38 degree crease angle. Each LOD's budget is split over its parts in proportion to their triangle count, with a
// floor of 12/8/4 triangles; a part already at or under its share is copied unchanged (bytes included).
using System.IO.Compression;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

static class Program
{
    static int Main(string[] a)
    {
        try
        {
            switch (a[0])
            {
                case "cut":
                    {
                        var budget = a.Length >= 6 ? new[] { int.Parse(a[3]), int.Parse(a[4]), int.Parse(a[5]) } : new[] { 2600, 900, 260 };
                        Cutter.Cut(a[1], a[2], budget); return 0;
                    }
                case "validate": { var e = Validator.Validate(a[1]); Console.WriteLine(e ?? "VALID"); return e == null ? 0 : 3; }
                case "compare": { var e = Validator.Compare(a[1], a[2]); Console.WriteLine(e ?? "MANIFEST OK (only vertexCount/indexCount differ)"); return e == null ? 0 : 3; }
                case "render": Render.Run(a); return 0;
                case "stats":
                    foreach (var p in Model.Load(a[1]).Parts)
                    {
                        var s = new Simplifier(p, float.MaxValue);
                        Console.WriteLine($"L{p.Lod} {p.Name,-20} {p.Animation,-9} tris {p.Tris,5} {s.Describe()}");
                    }
                    return 0;
            }
            Console.Error.WriteLine("unknown command"); return 2;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}

sealed class Part
{
    public string Name = "", Animation = "";
    public int Lod;
    public Vector3[] Pos, Nrm;
    public Vector2[] Uv;
    public int[] Indices;
    public byte[] Raw; // original bytes (vertex + index block) for unchanged parts
    public int Tris => Indices.Length / 3;
}

sealed class Model
{
    public string JsonText;
    public List<Part> Parts = new();

    public static Model Load(string dir)
    {
        var m = new Model { JsonText = File.ReadAllText(Path.Combine(dir, "model.json")) };
        var meshes = JsonNode.Parse(m.JsonText)!["meshes"]!.AsArray();
        var bytes = File.ReadAllBytes(Path.Combine(dir, "meshes.bin"));
        using var br = new BinaryReader(new MemoryStream(bytes));
        if (br.ReadUInt32() != 827148615 || br.ReadInt32() != 1 || br.ReadInt32() != meshes.Count) throw new InvalidDataException("header");
        foreach (var j in meshes)
        {
            int vc = br.ReadInt32(), ic = br.ReadInt32();
            if (vc != (int)j!["vertexCount"]! || ic != (int)j["indexCount"]!) throw new InvalidDataException("counts");
            long start = br.BaseStream.Position;
            var p = new Part { Name = (string)j["name"]!, Animation = (string)j["animation"] ?? "", Lod = (int)j["lod"]!, Pos = new Vector3[vc], Nrm = new Vector3[vc], Uv = new Vector2[vc], Indices = new int[ic] };
            for (int i = 0; i < vc; i++)
            {
                p.Pos[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                p.Nrm[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                p.Uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
            }
            for (int i = 0; i < ic; i++) p.Indices[i] = br.ReadInt32();
            p.Raw = new byte[br.BaseStream.Position - start];
            Array.Copy(bytes, start, p.Raw, 0, p.Raw.Length);
            m.Parts.Add(p);
        }
        if (br.BaseStream.Position != br.BaseStream.Length) throw new InvalidDataException("trailing");
        return m;
    }

    public void Save(string outDir)
    {
        Directory.CreateDirectory(outDir);
        using (var bw = new BinaryWriter(File.Create(Path.Combine(outDir, "meshes.bin"))))
        {
            bw.Write(827148615u); bw.Write(1); bw.Write(Parts.Count);
            foreach (var p in Parts)
            {
                bw.Write(p.Pos.Length); bw.Write(p.Indices.Length);
                if (p.Raw != null) { bw.Write(p.Raw); continue; }
                for (int i = 0; i < p.Pos.Length; i++)
                {
                    bw.Write(p.Pos[i].X); bw.Write(p.Pos[i].Y); bw.Write(p.Pos[i].Z);
                    bw.Write(p.Nrm[i].X); bw.Write(p.Nrm[i].Y); bw.Write(p.Nrm[i].Z);
                    bw.Write(p.Uv[i].X); bw.Write(p.Uv[i].Y);
                }
                foreach (int i in p.Indices) bw.Write(i);
            }
        }
        // Only the two counts change; the rest of model.json is kept byte for byte.
        int vi = 0, ii = 0;
        string text = Regex.Replace(JsonText, "(\"vertexCount\"\\s*:\\s*)(\\d+)", m => m.Groups[1].Value + Parts[vi++].Pos.Length);
        text = Regex.Replace(text, "(\"indexCount\"\\s*:\\s*)(\\d+)", m => m.Groups[1].Value + Parts[ii++].Indices.Length);
        if (vi != Parts.Count || ii != Parts.Count) throw new InvalidDataException("count fields do not match the parts");
        File.WriteAllText(Path.Combine(outDir, "model.json"), text);
    }
}

static class Cutter
{
    static readonly int[] Floor = { 12, 8, 4 };
    public static bool TrimShoes = Environment.GetEnvironmentVariable("MODELCUT_TRIM_SHOES") == "1";

    public static void Cut(string inDir, string outDir, int[] budget)
    {
        var m = Model.Load(inDir);
        Directory.CreateDirectory(outDir);
        foreach (var f in Directory.GetFiles(inDir))
        {
            var n = Path.GetFileName(f);
            if (n == "meshes.bin" || n == "model.json") continue;
            File.Copy(f, Path.Combine(outDir, n), true);
        }
        var line = new List<string>();
        foreach (int lod in new[] { 0, 1, 2 })
        {
            var parts = m.Parts.Where(p => p.Lod == lod).ToList();
            if (parts.Count == 0) continue;
            int before = parts.Sum(p => p.Tris);
            if (before <= budget[lod]) { line.Add($"LOD{lod} {before}->{before} (under budget, unchanged)"); continue; }
            if (TrimShoes)
                foreach (var p in parts.Where(p => p.Animation == "trackshoe"))
                {
                    int t0 = p.Tris, n = ShoeTrim.Run(p);
                    if (n > 0) Console.WriteLine($"  shoes L{lod} {p.Name,-20} {n} box shoes: dropped the inner face and both end caps, {t0} -> {p.Tris}");
                }
            int sumNow = parts.Sum(p => p.Tris);
            foreach (var p in parts)
            {
                int share = Math.Max(Floor[lod], (int)Math.Round(budget[lod] * (double)p.Tris / before));
                if (p.Tris <= share) { Console.WriteLine($"  keep  L{lod} {p.Name} {p.Tris} (share {share})"); continue; }
                var s = new Simplifier(p, p.Animation == "trackshoe" ? 0.45f : float.MaxValue);
                int got = s.Run(share);
                s.WriteBack(p, 38f);
                p.Raw = null;
                Console.WriteLine($"  cut   L{lod} {p.Name,-20} {p.Animation,-9} {s.SourceTris,5} -> {p.Tris,5} (share {share}){(got > share ? "  STOPPED EARLY: no further valid collapse" : "")}");
            }
            line.Add($"LOD{lod} {before}->{parts.Sum(p => p.Tris)}");
        }
        m.Save(outDir);
        Console.WriteLine("RESULT " + Path.GetFileName(outDir.TrimEnd('\\', '/')) + ": " + string.Join(" | ", line));
    }
}

struct Quadric
{
    public double A2, AB, AC, AD, B2, BC, BD, C2, CD, D2;
    public static Quadric Plane(Vector3 n, double d, double w)
    {
        double a = n.X, b = n.Y, c = n.Z;
        return new Quadric { A2 = w * a * a, AB = w * a * b, AC = w * a * c, AD = w * a * d, B2 = w * b * b, BC = w * b * c, BD = w * b * d, C2 = w * c * c, CD = w * c * d, D2 = w * d * d };
    }
    public static Quadric operator +(Quadric x, Quadric y) => new Quadric { A2 = x.A2 + y.A2, AB = x.AB + y.AB, AC = x.AC + y.AC, AD = x.AD + y.AD, B2 = x.B2 + y.B2, BC = x.BC + y.BC, BD = x.BD + y.BD, C2 = x.C2 + y.C2, CD = x.CD + y.CD, D2 = x.D2 + y.D2 };
    public double Eval(Vector3 v)
    {
        double x = v.X, y = v.Y, z = v.Z;
        return Math.Max(0, A2 * x * x + 2 * AB * x * y + 2 * AC * x * z + 2 * AD * x + B2 * y * y + 2 * BC * y * z + 2 * BD * y + C2 * z * z + 2 * CD * z + D2);
    }
}

// Half-edge collapse on a mesh welded by position (topology) with attribute vertices = (position, uv).
// Surviving vertices keep their exact original position and uv.
sealed class Simplifier
{
    const double UvWeight = 0.5;
    // Stop error, as meshoptimizer's target_error: a collapse may not move the surface more than this fraction of the
    // part's size (RMS distance, area weighted, to the original face planes merged into the vertex).
    public static float MaxError = 0.08f;
    List<Vector4>[] planes;
    double[] qw;
    // A collapse may not sweep more than this fraction of the part's bounding-box volume (keeps boxes from folding flat).
    public static float MaxVolume = 0.02f;
    double boxVolume;
    readonly Part part;
    readonly float maxEdge;
    readonly List<Vector3> pidPos = new();       // real metres
    readonly List<Vector3> pidNorm = new();      // normalised to the part's extent (for the error metric)
    readonly List<int> aidSource = new();
    readonly List<Vector2> aidUv = new();
    int[] tp, ta;
    bool[] dead;
    List<int>[] vt;
    Quadric[] q;
    int[] version;
    bool[] boundary;
    int alive;
    double totalArea;
    public int SourceTris;

    public Simplifier(Part p, float maxEdgeMetres)
    {
        part = p; maxEdge = maxEdgeMetres; SourceTris = p.Tris;
        var mn = new Vector3(float.MaxValue); var mx = new Vector3(float.MinValue);
        foreach (var v in p.Pos) { mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); }
        float ext = Math.Max(1e-4f, Math.Max(mx.X - mn.X, Math.Max(mx.Y - mn.Y, mx.Z - mn.Z)));
        var size = (mx - mn) / ext; boxVolume = Math.Max(1e-6, (double)Math.Max(size.X, .02f) * Math.Max(size.Y, .02f) * Math.Max(size.Z, .02f));
        var pmap = new Dictionary<(long, long, long), int>();
        var amap = aidLookup;
        int n = p.Indices.Length / 3;
        tp = new int[n * 3]; ta = new int[n * 3];
        for (int c = 0; c < p.Indices.Length; c++)
        {
            int v = p.Indices[c];
            var pos = p.Pos[v];
            var pk = ((long)Math.Round(pos.X * 1e5), (long)Math.Round(pos.Y * 1e5), (long)Math.Round(pos.Z * 1e5));
            if (!pmap.TryGetValue(pk, out int pid)) { pid = pidPos.Count; pmap[pk] = pid; pidPos.Add(pos); pidNorm.Add((pos - mn) / ext); }
            var ak = (pid, (long)Math.Round(p.Uv[v].X * 1e6), (long)Math.Round(p.Uv[v].Y * 1e6));
            if (!amap.TryGetValue(ak, out int aid)) { aid = aidSource.Count; amap[ak] = aid; aidSource.Add(v); aidUv.Add(p.Uv[v]); }
            tp[c] = pid; ta[c] = aid;
        }
        dead = new bool[n]; alive = n;
        vt = new List<int>[pidPos.Count]; for (int i = 0; i < vt.Length; i++) vt[i] = new List<int>();
        q = new Quadric[pidPos.Count]; version = new int[pidPos.Count]; boundary = new bool[pidPos.Count];
        qw = new double[pidPos.Count]; planes = new List<Vector4>[pidPos.Count]; for (int i = 0; i < planes.Length; i++) planes[i] = new List<Vector4>();
        for (int t = 0; t < n; t++)
        {
            var a = pidNorm[tp[t * 3]]; var b = pidNorm[tp[t * 3 + 1]]; var c = pidNorm[tp[t * 3 + 2]];
            totalArea += Vector3.Cross(b - a, c - a).Length() * .5;
        }
        totalArea = Math.Max(totalArea, 1e-12);
        var edgeTris = new Dictionary<(int, int), int>();
        for (int t = 0; t < n; t++)
        {
            if (tp[t * 3] == tp[t * 3 + 1] || tp[t * 3 + 1] == tp[t * 3 + 2] || tp[t * 3] == tp[t * 3 + 2]) { dead[t] = true; alive--; continue; }
            for (int k = 0; k < 3; k++) vt[tp[t * 3 + k]].Add(t);
            var a = pidNorm[tp[t * 3]]; var b = pidNorm[tp[t * 3 + 1]]; var c = pidNorm[tp[t * 3 + 2]];
            var cr = Vector3.Cross(b - a, c - a);
            float len = cr.Length();
            if (len > 1e-12f)
            {
                var nn = cr / len;
                var pl = Quadric.Plane(nn, -Vector3.Dot(nn, a), len * .5 / totalArea);
                for (int k = 0; k < 3; k++) { q[tp[t * 3 + k]] += pl; qw[tp[t * 3 + k]] += len * .5 / totalArea; }
            }
            for (int e = 0; e < 3; e++)
            {
                int x = tp[t * 3 + e], y = tp[t * 3 + (e + 1) % 3];
                var key = x < y ? (x, y) : (y, x);
                edgeTris[key] = edgeTris.GetValueOrDefault(key) + 1;
            }
        }
        // Open and non-manifold edges: their ends may only slide along open edges; open edges also get a
        // perpendicular plane so outlines keep their shape.
        foreach (var kv in edgeTris)
        {
            if (kv.Value == 2) continue;
            var (x, y) = kv.Key;
            boundary[x] = boundary[y] = true;
            if (kv.Value != 1) continue;
            int t = vt[x].First(tt => !dead[tt] && Has(tt, y));
            var a = pidNorm[tp[t * 3]]; var b = pidNorm[tp[t * 3 + 1]]; var c = pidNorm[tp[t * 3 + 2]];
            var fn = Vector3.Cross(b - a, c - a);
            if (fn.LengthSquared() < 1e-24f) continue;
            var ev = pidNorm[y] - pidNorm[x];
            var pn = Vector3.Cross(ev, Vector3.Normalize(fn));
            if (pn.LengthSquared() < 1e-24f) continue;
            pn = Vector3.Normalize(pn);
            var pl = Quadric.Plane(pn, -Vector3.Dot(pn, pidNorm[x]), ev.LengthSquared() * 4);
            q[x] += pl; q[y] += pl; qw[x] += ev.LengthSquared() * 4; qw[y] += ev.LengthSquared() * 4;
        }
    }

    public string Describe()
    {
        int b = boundary.Count(x => x);
        var e = new Dictionary<(int, int), int>();
        for (int t = 0; t < dead.Length; t++) if (!dead[t]) for (int k = 0; k < 3; k++) { int x = tp[t * 3 + k], y = tp[t * 3 + (k + 1) % 3]; var key = x < y ? (x, y) : (y, x); e[key] = e.GetValueOrDefault(key) + 1; }
        int seamCorners = 0; var perPid = new Dictionary<int, HashSet<int>>();
        for (int c = 0; c < ta.Length; c++) { if (!perPid.TryGetValue(tp[c], out var s)) perPid[tp[c]] = s = new HashSet<int>(); s.Add(ta[c]); }
        seamCorners = perPid.Values.Count(s => s.Count > 1);
        var spreads = perPid.Values.Where(s => s.Count > 1).Select(s => { float m = 0; foreach (int x in s) foreach (int y in s) m = Math.Max(m, (aidUv[x] - aidUv[y]).Length()); return m; }).OrderBy(x => x).ToList();
        var lens = e.Keys.Select(k => Vector3.Distance(pidPos[k.Item1], pidPos[k.Item2])).OrderBy(x => x).ToList();
        if (lens.Count > 0) Console.Write($"edge m p50 {lens[lens.Count / 2]:F3} p90 {lens[lens.Count * 9 / 10]:F3} max {lens[^1]:F3} | ");
        if (spreads.Count > 0) Console.Write($"uvSpread p10 {spreads[spreads.Count / 10]:F5} p50 {spreads[spreads.Count / 2]:F5} p90 {spreads[spreads.Count * 9 / 10]:F5} | ");
        return $"pos {pidPos.Count,5} attr {aidSource.Count,5} boundaryVerts {b,5} open {e.Values.Count(x => x == 1),5} nonManifold {e.Values.Count(x => x > 2),4} seamVerts {seamCorners,5} deadAtStart {dead.Count(x => x)}";
    }

    bool Has(int t, int v) => tp[t * 3] == v || tp[t * 3 + 1] == v || tp[t * 3 + 2] == v;
    bool HasEdge(int u, int v) { foreach (int t in vt[u]) if (!dead[t] && Has(t, v)) return true; return false; }

    // These models are atlas-mapped with a UV island almost per face (nearly every vertex is a UV seam), so a strictly
    // seam-preserving collapse cannot remove anything. A corner whose island continues across the collapsed edge takes
    // v's uv (exact continuity); any other corner gets the uv its own triangle's affine mapping gives at v's position
    // (the texture on that face is extended, not re-sampled elsewhere). The UV term charges how far such a corner is
    // pushed outside its face's uv triangle, weighted 0.5 like meshoptimizer's attribute weight.
    readonly Dictionary<int, int> ambiguous = new();
    readonly List<(int t, int k, Vector2 uv)> pendingUv = new();
    readonly Dictionary<(int, long, long), int> aidLookup = new();

    int AidFor(int pid, Vector2 uv)
    {
        var key = (pid, (long)Math.Round(uv.X * 1e6), (long)Math.Round(uv.Y * 1e6));
        if (aidLookup.TryGetValue(key, out int aid)) return aid;
        aid = aidUv.Count; aidUv.Add(uv); aidSource.Add(-1); aidLookup[key] = aid;
        return aid;
    }

    // Checks the collapse u -> v and fills the attribute map (u's attribute vertex -> v's) and pendingUv. Returns the cost or NaN.
    double Evaluate(int u, int v, Dictionary<int, int> amap)
    {
        amap.Clear(); ambiguous.Clear(); pendingUv.Clear();
        int shared = 0, removed = 0, open = 0;
        foreach (int t in vt[u])
        {
            if (dead[t] || !Has(t, v)) continue;
            removed++;
            int au = -1, av = -1;
            for (int k = 0; k < 3; k++) { if (tp[t * 3 + k] == u) au = ta[t * 3 + k]; if (tp[t * 3 + k] == v) av = ta[t * 3 + k]; }
            if (amap.TryGetValue(au, out int ex) && ex != av) ambiguous[au] = 1;
            amap[au] = av;
        }
        foreach (int x in ambiguous.Keys) amap.Remove(x);
        if (removed == 0) return double.NaN;
        open = removed == 1 ? 1 : 0;
        if (boundary[u] && open == 0) return double.NaN;
        if (removed > 2) return double.NaN;
        var nu = new HashSet<int>();
        foreach (int t in vt[u]) if (!dead[t]) for (int k = 0; k < 3; k++) nu.Add(tp[t * 3 + k]);
        nu.Remove(u); nu.Remove(v);
        foreach (int t in vt[v]) if (!dead[t]) for (int k = 0; k < 3; k++) { int x = tp[t * 3 + k]; if (x != u && x != v && nu.Remove(x)) shared++; }
        if (shared > removed) return double.NaN; // link condition
        var pv = pidNorm[v];
        double uvErr = 0;
        foreach (int t in vt[u])
        {
            if (dead[t] || Has(t, v)) continue;
            int ku = tp[t * 3] == u ? 0 : tp[t * 3 + 1] == u ? 1 : 2;
            int au = ta[t * 3 + ku];
            bool continued = amap.TryGetValue(au, out int av);
            var a = pidNorm[tp[t * 3]]; var b = pidNorm[tp[t * 3 + 1]]; var c = pidNorm[tp[t * 3 + 2]];
            var n0 = Vector3.Cross(b - a, c - a);
            var a1 = ku == 0 ? pv : a; var b1 = ku == 1 ? pv : b; var c1 = ku == 2 ? pv : c;
            var n1 = Vector3.Cross(b1 - a1, c1 - a1);
            float l0 = n0.Length(), l1 = n1.Length();
            if (l1 < 1e-10f) return double.NaN;
            if (l0 > 1e-10f && Vector3.Dot(n0, n1) < .2f * l0 * l1) return double.NaN; // flip / fold
            float e2 = MathF.Max((b1 - a1).LengthSquared(), MathF.Max((c1 - b1).LengthSquared(), (a1 - c1).LengthSquared()));
            if (l1 / e2 < .01f) return double.NaN; // sliver
            if (maxEdge < float.MaxValue)
            {
                var rv = pidPos[v];
                for (int k = 0; k < 3; k++) if (k != ku && Vector3.Distance(pidPos[tp[t * 3 + k]], rv) > maxEdge) return double.NaN;
            }
            var ua = aidUv[ta[t * 3]]; var ub = aidUv[ta[t * 3 + 1]]; var uc = aidUv[ta[t * 3 + 2]];
            var bc = l0 > 1e-10f ? Bary(a, b, c, pv) : new Vector3(ku == 0 ? 1 : 0, ku == 1 ? 1 : 0, ku == 2 ? 1 : 0);
            var pred = ua * bc.X + ub * bc.Y + uc * bc.Z;
            double w = l0 * .5 / totalArea;
            if (continued)
                uvErr += (pred - aidUv[av]).LengthSquared() * w;
            else
            {
                // Outside amount in uv units: the most negative barycentric weight times the face's uv size.
                float outside = MathF.Max(0, -MathF.Min(bc.X, MathF.Min(bc.Y, bc.Z)));
                float uvSize = MathF.Max((ub - ua).Length(), MathF.Max((uc - ub).Length(), (ua - uc).Length()));
                uvErr += (outside * uvSize) * (outside * uvSize) * w + 1e-9;
                pendingUv.Add((t, ku, pred));
            }
        }
        double swept = 0; var pu = pidNorm[u];
        foreach (int t in vt[u])
        {
            if (dead[t] || Has(t, v)) continue;
            int ku = tp[t * 3] == u ? 0 : tp[t * 3 + 1] == u ? 1 : 2;
            var b = pidNorm[tp[t * 3 + (ku + 1) % 3]] - pu; var c = pidNorm[tp[t * 3 + (ku + 2) % 3]] - pu;
            swept += Vector3.Dot(pv - pu, Vector3.Cross(b, c)) / 6.0;
        }
        if (Math.Abs(swept) > MaxVolume * boxVolume) return double.NaN;
        var qs = q[u] + q[v]; double ws = qw[u] + qw[v];
        if (ws > 0 && Math.Sqrt(qs.Eval(pv) / ws) > MaxError) return double.NaN;
        return (q[u] + q[v]).Eval(pv) + UvWeight * uvErr;
    }

    static Vector3 Bary(Vector3 a, Vector3 b, Vector3 c, Vector3 p)
    {
        var v0 = b - a; var v1 = c - a; var v2 = p - a;
        float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d11 = Vector3.Dot(v1, v1), d20 = Vector3.Dot(v2, v0), d21 = Vector3.Dot(v2, v1);
        float den = d00 * d11 - d01 * d01;
        if (Math.Abs(den) < 1e-20f) return new Vector3(1, 0, 0);
        float y = (d11 * d20 - d01 * d21) / den, z = (d00 * d21 - d01 * d20) / den;
        return new Vector3(1 - y - z, y, z);
    }

    public int Run(int target)
    {
        var heap = new PriorityQueue<(int u, int v, int vu, int vv), double>();
        var amap = new Dictionary<int, int>();
        void Push(int u)
        {
            var nbr = new HashSet<int>();
            foreach (int t in vt[u]) if (!dead[t]) for (int k = 0; k < 3; k++) nbr.Add(tp[t * 3 + k]);
            nbr.Remove(u);
            foreach (int v in nbr)
            {
                double c1 = Evaluate(u, v, amap); if (!double.IsNaN(c1)) heap.Enqueue((u, v, version[u], version[v]), c1);
                double c2 = Evaluate(v, u, amap); if (!double.IsNaN(c2)) heap.Enqueue((v, u, version[v], version[u]), c2);
            }
        }
        for (int i = 0; i < vt.Length; i++) Push(i);
        while (alive > target && heap.TryDequeue(out var e, out _))
        {
            if (version[e.u] != e.vu || version[e.v] != e.vv) continue;
            if (!HasEdge(e.u, e.v) || double.IsNaN(Evaluate(e.u, e.v, amap))) continue;
            int u = e.u, v = e.v;
            var extrapolated = new Dictionary<int, Vector2>();
            foreach (var pu in pendingUv) extrapolated[pu.t] = pu.uv;
            foreach (int t in vt[u])
            {
                if (dead[t]) continue;
                if (Has(t, v)) { dead[t] = true; alive--; continue; }
                for (int k = 0; k < 3; k++) if (tp[t * 3 + k] == u)
                {
                    tp[t * 3 + k] = v;
                    ta[t * 3 + k] = extrapolated.TryGetValue(t, out var nuv) ? AidFor(v, nuv) : amap[ta[t * 3 + k]];
                }
                vt[v].Add(t);
            }
            vt[u].Clear();
            vt[v].RemoveAll(t => dead[t]);
            q[v] += q[u]; qw[v] += qw[u];
            foreach (var pl in planes[u]) if (!planes[v].Contains(pl)) planes[v].Add(pl);
            planes[u].Clear();
            if (boundary[u]) boundary[v] = true;
            var touched = new HashSet<int>();
            foreach (int t in vt[v]) for (int k = 0; k < 3; k++) touched.Add(tp[t * 3 + k]);
            version[u]++;
            foreach (int x in touched) version[x]++;
            foreach (int x in touched) Push(x);
        }
        return alive;
    }

    // Rebuilds normals with a crease angle: a corner averages the (area-weighted) normals of the faces around its
    // position that are within creaseDegrees of its own face; vertices are split where that differs.
    public void WriteBack(Part p, float creaseDegrees)
    {
        float cos = MathF.Cos(creaseDegrees * MathF.PI / 180);
        var live = new List<int>();
        for (int t = 0; t < dead.Length; t++) if (!dead[t]) live.Add(t);
        var fn = new Dictionary<int, Vector3>();
        var around = new Dictionary<int, List<int>>();
        foreach (int t in live)
        {
            var a = pidPos[tp[t * 3]]; var b = pidPos[tp[t * 3 + 1]]; var c = pidPos[tp[t * 3 + 2]];
            fn[t] = Vector3.Cross(b - a, c - a);
            for (int k = 0; k < 3; k++) { int x = tp[t * 3 + k]; if (!around.TryGetValue(x, out var l)) around[x] = l = new List<int>(); l.Add(t); }
        }
        var map = new Dictionary<(int, int, int, int), int>();
        var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
        foreach (int t in live)
        {
            var own = fn[t]; float ol = own.Length();
            var ownU = ol > 1e-12f ? own / ol : Vector3.Zero;
            for (int k = 0; k < 3; k++)
            {
                int pid = tp[t * 3 + k], aid = ta[t * 3 + k];
                var sum = Vector3.Zero;
                foreach (int o in around[pid])
                {
                    var f = fn[o]; float fl = f.Length();
                    if (fl < 1e-12f) continue;
                    if (ol < 1e-12f || Vector3.Dot(ownU, f / fl) >= cos) sum += f;
                }
                if (sum.LengthSquared() < 1e-20f) sum = ol > 1e-12f ? own : Vector3.UnitY;
                var n = Vector3.Normalize(sum);
                var key = (aid, (int)MathF.Round(n.X * 2000), (int)MathF.Round(n.Y * 2000), (int)MathF.Round(n.Z * 2000));
                if (!map.TryGetValue(key, out int vi))
                {
                    vi = pos.Count; map[key] = vi;
                    pos.Add(pidPos[pid]); nrm.Add(n); uv.Add(aidUv[aid]);
                }
                idx.Add(vi);
            }
        }
        p.Pos = pos.ToArray(); p.Nrm = nrm.ToArray(); p.Uv = uv.ToArray(); p.Indices = idx.ToArray();
    }
}

static class Validator
{
    // The same checks GroundVehicleVisual.ReadAsset makes, plus normals of unit length.
    public static string Validate(string dir)
    {
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "model.json")))!;
        if ((int)json["schema"]! != 1 || (string)json["units"] != "metres" || (string)json["forward"] != "+Z" || (string)json["up"] != "+Y") return "schema/convention";
        var meshes = json["meshes"]!.AsArray();
        if (meshes.Count < 3 || meshes.Count > 256) return "mesh count";
        using var fs = File.OpenRead(Path.Combine(dir, "meshes.bin"));
        using var br = new BinaryReader(fs);
        if (br.ReadUInt32() != 827148615 || br.ReadInt32() != 1 || br.ReadInt32() != meshes.Count) return "header";
        int total = 0;
        for (int i = 0; i < meshes.Count; i++)
        {
            var j = meshes[i]!;
            int vc = br.ReadInt32(), ic = br.ReadInt32(), lod = (int)j["lod"]!;
            if (vc < 3 || vc > 60000 || ic < 3 || ic > 60000 || ic % 3 != 0 || vc != (int)j["vertexCount"]! || ic != (int)j["indexCount"]! || lod < 0 || lod > 2) return "part " + i + " counts/metadata";
            total += vc;
            if (total > 150000) return "vertex budget";
            for (int k = 0; k < vc; k++)
            {
                var f = new float[8]; for (int x = 0; x < 8; x++) { f[x] = br.ReadSingle(); if (!float.IsFinite(f[x])) return "nonfinite vertex part " + i; }
                float nl = MathF.Sqrt(f[3] * f[3] + f[4] * f[4] + f[5] * f[5]);
                if (MathF.Abs(nl - 1) > .02f) return "normal not unit length in part " + i;
            }
            for (int k = 0; k < ic; k++) { int x = br.ReadInt32(); if (x < 0 || x >= vc) return "index out of range part " + i; }
        }
        if (fs.Position != fs.Length) return "trailing data";
        foreach (var n in new[] { "BaseColor.png", "Normal.png", "MaskMap.png" }) if (!File.Exists(Path.Combine(dir, n))) return "missing " + n;
        return null;
    }

    public static string Compare(string a, string b)
    {
        var ja = JsonNode.Parse(File.ReadAllText(Path.Combine(a, "model.json")))!.AsObject();
        var jb = JsonNode.Parse(File.ReadAllText(Path.Combine(b, "model.json")))!.AsObject();
        foreach (var kv in ja)
        {
            if (kv.Key == "meshes") continue;
            if (!JsonNode.DeepEquals(kv.Value, jb[kv.Key])) return "top-level field differs: " + kv.Key;
        }
        if (ja.Count != jb.Count) return "top-level field count differs";
        var ma = ja["meshes"]!.AsArray(); var mb = jb["meshes"]!.AsArray();
        if (ma.Count != mb.Count) return "part count differs";
        for (int i = 0; i < ma.Count; i++)
        {
            var pa = ma[i]!.AsObject(); var pb = mb[i]!.AsObject();
            if (pa.Count != pb.Count) return "part " + i + " field count differs";
            foreach (var kv in pa)
                if (kv.Key != "vertexCount" && kv.Key != "indexCount" && !JsonNode.DeepEquals(kv.Value, pb[kv.Key])) return "part " + i + " field differs: " + kv.Key;
        }
        return null;
    }
}

// Minimal software renderer for checking shapes: smooth shading from the stored normals, z-buffer, PNG output.
static class Render
{
    public static void Run(string[] a)
    {
        var views = new List<(Model m, int lod)> { (Model.Load(a[1]), int.Parse(a[2])) };
        string outPng = a[3];
        for (int i = 4; i + 1 < a.Length; i += 2) views.Add((Model.Load(a[i]), int.Parse(a[i + 1])));
        const int W = 480, H = 320;
        var angles = new[] { (90f, 0f), (35f, -25f), (-145f, -25f) };
        int cols = angles.Length, rows = views.Count;
        var img = new byte[W * cols * H * rows * 3];
        Array.Fill(img, (byte)235);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                Draw(views[r].m, views[r].lod, angles[c].Item1, angles[c].Item2, img, W * cols, c * W, r * H, W, H);
        Png.Write(outPng, img, W * cols, H * rows);
    }

    static void Draw(Model m, int lod, float yaw, float pitch, byte[] img, int stride, int ox, int oy, int W, int H)
    {
        var parts = m.Parts.Where(p => p.Lod == lod).ToList();
        var mn = new Vector3(float.MaxValue); var mx = new Vector3(float.MinValue);
        foreach (var p in parts) foreach (var v in p.Pos) { mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); }
        var centre = (mn + mx) / 2; float size = (mx - mn).Length();
        var rot = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateRotationX(pitch * MathF.PI / 180);
        float scale = Math.Min(W, H) * .95f / size;
        var zb = new float[W * H]; Array.Fill(zb, float.MaxValue);
        var light = Vector3.Normalize(new Vector3(-.4f, .8f, -.5f));
        foreach (var p in parts)
            for (int t = 0; t < p.Indices.Length; t += 3)
            {
                int i0 = p.Indices[t], i1 = p.Indices[t + 1], i2 = p.Indices[t + 2];
                var a = Vector3.Transform(p.Pos[i0] - centre, rot); var b = Vector3.Transform(p.Pos[i1] - centre, rot); var c = Vector3.Transform(p.Pos[i2] - centre, rot);
                float S(int i) { var n = Vector3.TransformNormal(p.Nrm[i], rot); return .25f + .75f * MathF.Abs(Vector3.Dot(Vector3.Normalize(n), light)); }
                Tri(a, b, c, S(i0), S(i1), S(i2), scale, img, stride, ox, oy, W, H, zb);
            }
    }

    static void Tri(Vector3 a, Vector3 b, Vector3 c, float sa, float sb, float sc, float s, byte[] img, int stride, int ox, int oy, int W, int H, float[] zb)
    {
        Vector2 P(Vector3 v) => new(W / 2f + v.X * s, H / 2f - v.Y * s);
        var pa = P(a); var pb = P(b); var pc = P(c);
        int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(pa.X, MathF.Min(pb.X, pc.X)))), x1 = Math.Min(W - 1, (int)MathF.Ceiling(MathF.Max(pa.X, MathF.Max(pb.X, pc.X))));
        int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y)))), y1 = Math.Min(H - 1, (int)MathF.Ceiling(MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y))));
        float area = (pb.X - pa.X) * (pc.Y - pa.Y) - (pb.Y - pa.Y) * (pc.X - pa.X);
        if (MathF.Abs(area) < 1e-6f) return;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + .5f, py = y + .5f;
                float w0 = ((pb.X - px) * (pc.Y - py) - (pb.Y - py) * (pc.X - px)) / area;
                float w1 = ((pc.X - px) * (pa.Y - py) - (pc.Y - py) * (pa.X - px)) / area;
                float w2 = 1 - w0 - w1;
                if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                float z = w0 * a.Z + w1 * b.Z + w2 * c.Z;
                int zi = y * W + x;
                if (z >= zb[zi]) continue;
                zb[zi] = z;
                byte col = (byte)(Math.Clamp(w0 * sa + w1 * sb + w2 * sc, 0, 1) * 220);
                int o = ((oy + y) * stride + ox + x) * 3;
                img[o] = col; img[o + 1] = (byte)(col * .95f); img[o + 2] = (byte)(col * .85f);
            }
    }
}

static class Png
{
    public static void Write(string path, byte[] rgb, int w, int h)
    {
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BE(ihdr, 0, w); BE(ihdr, 4, h); ihdr[8] = 8; ihdr[9] = 2;
        Chunk(fs, "IHDR", ihdr);
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true))
            for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgb, y * w * 3, w * 3); }
        Chunk(fs, "IDAT", ms.ToArray());
        Chunk(fs, "IEND", Array.Empty<byte>());
    }
    static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
        var td = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        s.Write(td);
        uint crc = 0xFFFFFFFF;
        foreach (byte x in td) { crc ^= x; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1; }
        var cb = new byte[4]; BE(cb, 0, (int)~crc); s.Write(cb);
    }
}






// Track shoes modelled as separate 12-triangle boxes cannot be simplified by edge collapse. This drops the three
// faces of each box that are hidden on the running track: the face toward the inside of the track loop (it faces the
// wheels) and the two end caps that face the neighbouring shoes. The outer tread face and the two side faces stay.
static class ShoeTrim
{
    public static int Run(Part p)
    {
        int nt = p.Tris;
        // components by welded position
        var key = new Dictionary<(int, int, int), int>();
        int[] pk = new int[p.Pos.Length];
        for (int i = 0; i < p.Pos.Length; i++)
        {
            var k = ((int)MathF.Round(p.Pos[i].X * 2000), (int)MathF.Round(p.Pos[i].Y * 2000), (int)MathF.Round(p.Pos[i].Z * 2000));
            if (!key.TryGetValue(k, out int id)) { id = key.Count; key[k] = id; }
            pk[i] = id;
        }
        int[] par = Enumerable.Range(0, key.Count).ToArray();
        int Find(int x) { while (par[x] != x) x = par[x] = par[par[x]]; return x; }
        for (int t = 0; t < nt; t++)
        {
            int a = Find(pk[p.Indices[3 * t]]);
            par[Find(pk[p.Indices[3 * t + 1]])] = a; par[Find(pk[p.Indices[3 * t + 2]])] = a;
        }
        var comps = new Dictionary<int, List<int>>();
        for (int t = 0; t < nt; t++)
        {
            int r = Find(pk[p.Indices[3 * t]]);
            if (!comps.TryGetValue(r, out var l)) comps[r] = l = new List<int>();
            l.Add(t);
        }
        Vector3 Cen(List<int> tris) { var c = Vector3.Zero; foreach (int t in tris) for (int k = 0; k < 3; k++) c += p.Pos[p.Indices[3 * t + k]]; return c / (3 * tris.Count); }
        var boxes = comps.Values.Where(l => l.Count == 12).ToList();
        if (boxes.Count < 8) return 0;
        var cens = boxes.Select(Cen).ToList();
        var loopC = cens.Aggregate(Vector3.Zero, (s, c) => s + c) / cens.Count;
        // loop plane normal: the axis along which the shoe centres vary least
        Vector3 ax = new Vector3(cens.Sum(c => MathF.Abs(c.X - loopC.X)), cens.Sum(c => MathF.Abs(c.Y - loopC.Y)), cens.Sum(c => MathF.Abs(c.Z - loopC.Z)));
        Vector3 lat = ax.X <= ax.Y && ax.X <= ax.Z ? Vector3.UnitX : ax.Y <= ax.Z ? Vector3.UnitY : Vector3.UnitZ;
        var drop = new HashSet<int>();
        int done = 0;
        for (int b = 0; b < boxes.Count; b++)
        {
            // six faces of two triangles each, grouped by normal
            var groups = new List<(Vector3 n, List<int> t)>();
            foreach (int t in boxes[b])
            {
                var v0 = p.Pos[p.Indices[3 * t]]; var v1 = p.Pos[p.Indices[3 * t + 1]]; var v2 = p.Pos[p.Indices[3 * t + 2]];
                var n = Vector3.Cross(v1 - v0, v2 - v0);
                if (n.LengthSquared() < 1e-14f) { groups = null; break; }
                n = Vector3.Normalize(n);
                int gi = groups.FindIndex(g => Vector3.Dot(g.n, n) > 0.98f);
                if (gi < 0) groups.Add((n, new List<int> { t })); else groups[gi].t.Add(t);
            }
            if (groups == null || groups.Count != 6 || groups.Any(g => g.t.Count != 2)) continue;
            var inward = cens[b] - loopC; inward -= lat * Vector3.Dot(inward, lat);
            if (inward.LengthSquared() < 1e-8f) continue;
            inward = -Vector3.Normalize(inward); // points from the shoe toward the loop centre
            var tangent = Vector3.Normalize(Vector3.Cross(lat, inward));
            var inner = groups.OrderByDescending(g => Vector3.Dot(g.n, inward)).First();
            var caps = groups.OrderByDescending(g => MathF.Abs(Vector3.Dot(g.n, tangent))).Take(2).ToList();
            if (Vector3.Dot(inner.n, inward) < 0.5f || caps.Any(c => MathF.Abs(Vector3.Dot(c.n, tangent)) < 0.5f) || caps.Contains(inner)
                || MathF.Abs(Vector3.Dot(inner.n, lat)) > 0.3f || caps.Any(c => MathF.Abs(Vector3.Dot(c.n, lat)) > 0.3f)) continue;
            foreach (int t in inner.t) drop.Add(t);
            foreach (var c in caps) foreach (int t in c.t) drop.Add(t);
            done++;
        }
        if (done == 0) return 0;
        Console.WriteLine($"    shoe loop lateral axis {lat}, boxes {boxes.Count}, trimmed {done}");
        var idx = new List<int>(); var remap = new Dictionary<int, int>();
        var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>();
        for (int t = 0; t < nt; t++)
        {
            if (drop.Contains(t)) continue;
            for (int k = 0; k < 3; k++)
            {
                int v = p.Indices[3 * t + k];
                if (!remap.TryGetValue(v, out int nv)) { nv = pos.Count; remap[v] = nv; pos.Add(p.Pos[v]); nrm.Add(p.Nrm[v]); uv.Add(p.Uv[v]); }
                idx.Add(nv);
            }
        }
        p.Pos = pos.ToArray(); p.Nrm = nrm.ToArray(); p.Uv = uv.ToArray(); p.Indices = idx.ToArray(); p.Raw = null;
        return done;
    }
}
