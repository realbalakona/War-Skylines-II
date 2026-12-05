// ModelLod: reduces the triangle count of War Skylines II runtime ground models (model.json + meshes.bin).
// Usage:
//   ModelLod stats <modelDir>
//   ModelLod reduce <inModelDir> <outModelDir> <lod0Target> <lod1Target>
//   ModelLod render <modelDir> <lod> <out.png> [modelDir2 lod2]   (flat-shaded preview, side and 3/4 views)
using System.IO.Compression;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

static class Program
{
    static int Main(string[] a)
    {
        try
        {
            switch (a[0])
            {
                case "stats": Stats(a[1]); return 0;
                case "reduce": Reduce(a[1], a[2], int.Parse(a[3]), int.Parse(a[4])); return 0;
                case "render": Render.Run(a); return 0;
            }
            Console.Error.WriteLine("unknown command");
            return 2;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static void Stats(string dir)
    {
        var m = Model.Load(dir);
        foreach (var p in m.Parts)
        {
            var w = new Welded(p);
            Console.WriteLine($"L{p.Lod} {p.Name,-18} {p.Animation,-10} tris {p.Indices.Length / 3,6} verts {p.Pos.Length,6} uniquePos {w.PosCount,6} attrVerts {w.AttrCount,6} openEdges {w.OpenEdges}");
        }
        foreach (var g in m.Parts.GroupBy(p => p.Lod)) Console.WriteLine($"LOD{g.Key}: {g.Sum(p => p.Indices.Length / 3)} tris, {g.Sum(p => p.Pos.Length)} verts");
    }

    static void Reduce(string inDir, string outDir, int lod0Target, int lod1Target)
    {
        var m = Model.Load(inDir);
        foreach (int lod in new[] { 0, 1 })
        {
            int target = lod == 0 ? lod0Target : lod1Target;
            var parts = m.Parts.Where(p => p.Lod == lod).ToList();
            int total = parts.Sum(p => p.Tris);
            if (total <= target) { Console.WriteLine($"LOD{lod}: {total} tris already within {target}"); continue; }
            // Animated track shoes are deformed vertex by vertex along the track path: left as they are.
            var fixedParts = parts.Where(p => p.Animation == "trackshoe").ToList();
            var free = parts.Except(fixedParts).ToList();
            int fixedTris = fixedParts.Sum(p => p.Tris);
            int budget = Math.Max(target - fixedTris, free.Count * 12);
            int freeTris = free.Sum(p => p.Tris);
            double ratio = Math.Min(1.0, budget / (double)freeTris);
            foreach (var p in free)
            {
                int min = p.Animation == "wheel" ? 20 : 12;
                int t = Math.Max(min, (int)Math.Round(p.Tris * ratio));
                if (t >= p.Tris) { p.Compact(); continue; }
                var s = new Simplifier(p);
                s.Run(t);
                s.WriteBack(p);
            }
            Console.WriteLine($"LOD{lod}: {total} -> {parts.Sum(p => p.Tris)} tris (track shoes kept: {fixedTris}), verts {parts.Sum(p => p.Pos.Length)}");
        }
        m.Save(outDir);
    }
}

sealed class Part
{
    public string Name = "", Animation = "";
    public int Lod;
    public Vector3[] Pos = Array.Empty<Vector3>(), Nrm = Array.Empty<Vector3>();
    public Vector2[] Uv = Array.Empty<Vector2>();
    public int[] Indices = Array.Empty<int>();
    public int Tris => Indices.Length / 3;

    // Merges identical vertices (same position, normal and uv) without changing the surface.
    public void Compact()
    {
        var map = new Dictionary<(Vector3, Vector3, Vector2), int>();
        var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>();
        var idx = new int[Indices.Length];
        for (int i = 0; i < Indices.Length; i++)
        {
            int v = Indices[i];
            var k = (Pos[v], Nrm[v], Uv[v]);
            if (!map.TryGetValue(k, out int n)) { n = pos.Count; map[k] = n; pos.Add(Pos[v]); nrm.Add(Nrm[v]); uv.Add(Uv[v]); }
            idx[i] = n;
        }
        Pos = pos.ToArray(); Nrm = nrm.ToArray(); Uv = uv.ToArray(); Indices = idx;
    }
}

sealed class Model
{
    public JsonNode Json = null!;
    public List<Part> Parts = new();
    public string Dir = "";

    public static Model Load(string dir)
    {
        var m = new Model { Dir = dir, Json = JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "model.json")))! };
        var meshes = m.Json["meshes"]!.AsArray();
        using var br = new BinaryReader(File.OpenRead(Path.Combine(dir, "meshes.bin")));
        if (br.ReadUInt32() != 827148615 || br.ReadInt32() != 1 || br.ReadInt32() != meshes.Count) throw new InvalidDataException("header");
        foreach (var j in meshes)
        {
            int vc = br.ReadInt32(), ic = br.ReadInt32();
            if (vc != (int)j!["vertexCount"]! || ic != (int)j["indexCount"]!) throw new InvalidDataException("counts");
            var p = new Part { Name = (string)j["name"]!, Animation = (string?)j["animation"] ?? "", Lod = (int)j["lod"]!, Pos = new Vector3[vc], Nrm = new Vector3[vc], Uv = new Vector2[vc], Indices = new int[ic] };
            for (int i = 0; i < vc; i++)
            {
                p.Pos[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                p.Nrm[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                p.Uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
            }
            for (int i = 0; i < ic; i++) p.Indices[i] = br.ReadInt32();
            m.Parts.Add(p);
        }
        if (br.BaseStream.Position != br.BaseStream.Length) throw new InvalidDataException("trailing");
        return m;
    }

    public void Save(string outDir)
    {
        Directory.CreateDirectory(outDir);
        var meshes = Json["meshes"]!.AsArray();
        using (var bw = new BinaryWriter(File.Create(Path.Combine(outDir, "meshes.bin"))))
        {
            bw.Write(827148615u); bw.Write(1); bw.Write(Parts.Count);
            for (int k = 0; k < Parts.Count; k++)
            {
                var p = Parts[k];
                if (p.Pos.Length < 3 || p.Indices.Length < 3) throw new InvalidDataException("part " + p.Name + " became empty");
                bw.Write(p.Pos.Length); bw.Write(p.Indices.Length);
                for (int i = 0; i < p.Pos.Length; i++)
                {
                    bw.Write(p.Pos[i].X); bw.Write(p.Pos[i].Y); bw.Write(p.Pos[i].Z);
                    bw.Write(p.Nrm[i].X); bw.Write(p.Nrm[i].Y); bw.Write(p.Nrm[i].Z);
                    bw.Write(p.Uv[i].X); bw.Write(p.Uv[i].Y);
                }
                foreach (int i in p.Indices) bw.Write(i);
                meshes[k]!["vertexCount"] = p.Pos.Length;
                meshes[k]!["indexCount"] = p.Indices.Length;
            }
        }
        File.WriteAllText(Path.Combine(outDir, "model.json"), Json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }
}

// Topology: corners welded by position; attribute vertices = distinct (position, normal, uv).
sealed class Welded
{
    public int PosCount, AttrCount, OpenEdges;
    public int[] CornerPid, CornerAid;
    public List<Vector3> PidPos = new();
    public List<int> AidSource = new(); // original vertex index carrying the attributes
    public List<int> AidPid = new();

    public Welded(Part p)
    {
        var pmap = new Dictionary<(int, int, int), int>();
        var amap = new Dictionary<(int, Vector3, Vector2), int>();
        CornerPid = new int[p.Indices.Length]; CornerAid = new int[p.Indices.Length];
        for (int c = 0; c < p.Indices.Length; c++)
        {
            int v = p.Indices[c];
            var q = p.Pos[v] * 20000f; // 0.05 mm
            var pk = ((int)MathF.Round(q.X), (int)MathF.Round(q.Y), (int)MathF.Round(q.Z));
            if (!pmap.TryGetValue(pk, out int pid)) { pid = PidPos.Count; pmap[pk] = pid; PidPos.Add(p.Pos[v]); }
            var ak = (pid, p.Nrm[v], p.Uv[v]);
            if (!amap.TryGetValue(ak, out int aid)) { aid = AidSource.Count; amap[ak] = aid; AidSource.Add(v); AidPid.Add(pid); }
            CornerPid[c] = pid; CornerAid[c] = aid;
        }
        PosCount = PidPos.Count; AttrCount = AidSource.Count;
        var edges = new Dictionary<(int, int), int>();
        for (int t = 0; t < p.Indices.Length / 3; t++)
            for (int e = 0; e < 3; e++)
            {
                int x = CornerPid[t * 3 + e], y = CornerPid[t * 3 + (e + 1) % 3];
                var k = x < y ? (x, y) : (y, x);
                edges[k] = edges.GetValueOrDefault(k) + 1;
            }
        OpenEdges = edges.Values.Count(n => n == 1);
    }
}

struct Quadric
{
    public double A2, AB, AC, AD, B2, BC, BD, C2, CD, D2;
    public static Quadric Plane(Vector3 n, float d, double w)
    {
        double a = n.X, b = n.Y, c = n.Z, dd = d;
        return new Quadric { A2 = w * a * a, AB = w * a * b, AC = w * a * c, AD = w * a * dd, B2 = w * b * b, BC = w * b * c, BD = w * b * dd, C2 = w * c * c, CD = w * c * dd, D2 = w * dd * dd };
    }
    public static Quadric operator +(Quadric x, Quadric y) => new Quadric { A2 = x.A2 + y.A2, AB = x.AB + y.AB, AC = x.AC + y.AC, AD = x.AD + y.AD, B2 = x.B2 + y.B2, BC = x.BC + y.BC, BD = x.BD + y.BD, C2 = x.C2 + y.C2, CD = x.CD + y.CD, D2 = x.D2 + y.D2 };
    public double Eval(Vector3 v)
    {
        double x = v.X, y = v.Y, z = v.Z;
        return A2 * x * x + 2 * AB * x * y + 2 * AC * x * z + 2 * AD * x + B2 * y * y + 2 * BC * y * z + 2 * BD * y + C2 * z * z + 2 * CD * z + D2;
    }
}

// Half-edge-collapse quadric simplifier. Surviving vertices keep their original position, normal and uv, so
// textures and shading stay exact; a collapse is refused when it would tear a uv seam or hard edge, open a hole,
// or flip a triangle.
sealed class Simplifier
{
    readonly Part part;
    readonly Welded w;
    readonly int[] tp, ta; // per triangle corner: pid, aid
    readonly bool[] dead;
    readonly List<int>[] vt; // pid -> triangles
    readonly Quadric[] q;
    readonly int[] version;
    readonly bool[] boundary;
    int alive;

    public Simplifier(Part p)
    {
        part = p; w = new Welded(p);
        int n = p.Indices.Length / 3;
        tp = (int[])w.CornerPid.Clone(); ta = (int[])w.CornerAid.Clone();
        dead = new bool[n]; alive = n;
        vt = new List<int>[w.PosCount]; for (int i = 0; i < vt.Length; i++) vt[i] = new List<int>();
        q = new Quadric[w.PosCount]; version = new int[w.PosCount]; boundary = new bool[w.PosCount];
        var edgeTris = new Dictionary<(int, int), List<int>>();
        for (int t = 0; t < n; t++)
        {
            var a = w.PidPos[tp[t * 3]]; var b = w.PidPos[tp[t * 3 + 1]]; var c = w.PidPos[tp[t * 3 + 2]];
            var cr = Vector3.Cross(b - a, c - a);
            float area = cr.Length();
            if (tp[t * 3] == tp[t * 3 + 1] || tp[t * 3 + 1] == tp[t * 3 + 2] || tp[t * 3] == tp[t * 3 + 2]) { dead[t] = true; alive--; continue; }
            for (int k = 0; k < 3; k++) vt[tp[t * 3 + k]].Add(t);
            if (area > 1e-12f)
            {
                var nn = cr / area;
                var pl = Quadric.Plane(nn, -Vector3.Dot(nn, a), area);
                for (int k = 0; k < 3; k++) q[tp[t * 3 + k]] += pl;
            }
            for (int e = 0; e < 3; e++)
            {
                int x = tp[t * 3 + e], y = tp[t * 3 + (e + 1) % 3];
                var key = x < y ? (x, y) : (y, x);
                if (!edgeTris.TryGetValue(key, out var l)) edgeTris[key] = l = new List<int>();
                l.Add(t);
            }
        }
        // Open edges: mark ends as boundary and add a strong perpendicular plane so outlines are kept.
        foreach (var kv in edgeTris)
        {
            if (kv.Value.Count != 1) continue;
            int t = kv.Value[0];
            var (x, y) = kv.Key;
            boundary[x] = boundary[y] = true;
            var a = w.PidPos[tp[t * 3]]; var b = w.PidPos[tp[t * 3 + 1]]; var c = w.PidPos[tp[t * 3 + 2]];
            var fn = Vector3.Cross(b - a, c - a);
            if (fn.LengthSquared() < 1e-20f) continue;
            var ev = w.PidPos[y] - w.PidPos[x];
            var pn = Vector3.Cross(ev, Vector3.Normalize(fn));
            if (pn.LengthSquared() < 1e-20f) continue;
            pn = Vector3.Normalize(pn);
            var pl = Quadric.Plane(pn, -Vector3.Dot(pn, w.PidPos[x]), ev.LengthSquared() * 10);
            q[x] += pl; q[y] += pl;
        }
    }

    bool HasEdge(int u, int v) => vt[u].Any(t => !dead[t] && Has(t, v));
    bool Has(int t, int v) => tp[t * 3] == v || tp[t * 3 + 1] == v || tp[t * 3 + 2] == v;

    bool IsBoundaryEdge(int u, int v)
    {
        int c = 0;
        foreach (int t in vt[u]) if (!dead[t] && Has(t, v)) c++;
        return c == 1;
    }

    // Checks the collapse u -> v and fills the attribute map (u's attribute vertex -> v's).
    bool Valid(int u, int v, Dictionary<int, int> amap)
    {
        amap.Clear();
        bool edgeOpen = IsBoundaryEdge(u, v);
        if (boundary[u] && !edgeOpen) return false;
        foreach (int t in vt[u])
        {
            if (dead[t] || !Has(t, v)) continue;
            int au = -1, av = -1;
            for (int k = 0; k < 3; k++) { if (tp[t * 3 + k] == u) au = ta[t * 3 + k]; if (tp[t * 3 + k] == v) av = ta[t * 3 + k]; }
            if (amap.TryGetValue(au, out int ex) && ex != av) return false;
            amap[au] = av;
        }
        if (amap.Count == 0) return false;
        // Link condition: u and v may share only the neighbours of the triangles that are removed.
        var nu = new HashSet<int>(); var nv = new HashSet<int>();
        foreach (int t in vt[u]) if (!dead[t]) for (int k = 0; k < 3; k++) nu.Add(tp[t * 3 + k]);
        foreach (int t in vt[v]) if (!dead[t]) for (int k = 0; k < 3; k++) nv.Add(tp[t * 3 + k]);
        nu.Remove(u); nu.Remove(v); nv.Remove(u); nv.Remove(v);
        int shared = nu.Count(x => nv.Contains(x));
        int removed = 0; foreach (int t in vt[u]) if (!dead[t] && Has(t, v)) removed++;
        if (shared > removed) return false;
        var pv = w.PidPos[v];
        foreach (int t in vt[u])
        {
            if (dead[t] || Has(t, v)) continue;
            int au = -1;
            for (int k = 0; k < 3; k++) if (tp[t * 3 + k] == u) au = ta[t * 3 + k];
            if (!amap.ContainsKey(au)) return false; // would tear a seam or hard edge
            var a = w.PidPos[tp[t * 3]]; var b = w.PidPos[tp[t * 3 + 1]]; var c = w.PidPos[tp[t * 3 + 2]];
            var n0 = Vector3.Cross(b - a, c - a);
            if (tp[t * 3] == u) a = pv; else if (tp[t * 3 + 1] == u) b = pv; else c = pv;
            var n1 = Vector3.Cross(b - a, c - a);
            float l0 = n0.Length(), l1 = n1.Length();
            if (l1 < 1e-12f) return false;
            if (l0 > 1e-12f && Vector3.Dot(n0, n1) < .3f * l0 * l1) return false;
            // Refuse slivers.
            float e2 = MathF.Max((b - a).LengthSquared(), MathF.Max((c - b).LengthSquared(), (a - c).LengthSquared()));
            if (l1 / e2 < .02f) return false;
        }
        return true;
    }

    double Cost(int u, int v) => (q[u] + q[v]).Eval(w.PidPos[v]);

    public void Run(int target)
    {
        var heap = new PriorityQueue<(int u, int v, int vu, int vv), double>();
        void Push(int u)
        {
            var nbr = new HashSet<int>();
            foreach (int t in vt[u]) if (!dead[t]) for (int k = 0; k < 3; k++) nbr.Add(tp[t * 3 + k]);
            nbr.Remove(u);
            foreach (int v in nbr)
            {
                heap.Enqueue((u, v, version[u], version[v]), Cost(u, v));
                heap.Enqueue((v, u, version[v], version[u]), Cost(v, u));
            }
        }
        for (int i = 0; i < vt.Length; i++) Push(i);
        var amap = new Dictionary<int, int>();
        while (alive > target && heap.TryDequeue(out var e, out _))
        {
            if (version[e.u] != e.vu || version[e.v] != e.vv) continue;
            if (!HasEdge(e.u, e.v) || !Valid(e.u, e.v, amap)) continue;
            int u = e.u, v = e.v;
            foreach (int t in vt[u])
            {
                if (dead[t]) continue;
                if (Has(t, v)) { dead[t] = true; alive--; continue; }
                for (int k = 0; k < 3; k++) if (tp[t * 3 + k] == u) { tp[t * 3 + k] = v; ta[t * 3 + k] = amap[ta[t * 3 + k]]; }
                vt[v].Add(t);
            }
            vt[u].Clear();
            vt[v].RemoveAll(t => dead[t]);
            q[v] += q[u];
            if (boundary[u]) boundary[v] = true;
            version[u]++; version[v]++;
            foreach (int t in vt[v]) for (int k = 0; k < 3; k++) version[tp[t * 3 + k]]++;
            var touched = new HashSet<int>();
            foreach (int t in vt[v]) for (int k = 0; k < 3; k++) touched.Add(tp[t * 3 + k]);
            foreach (int x in touched) Push(x);
        }
    }

    public void WriteBack(Part p)
    {
        var map = new Dictionary<int, int>();
        var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
        for (int t = 0; t < dead.Length; t++)
        {
            if (dead[t]) continue;
            for (int k = 0; k < 3; k++)
            {
                int aid = ta[t * 3 + k];
                if (!map.TryGetValue(aid, out int n))
                {
                    n = pos.Count; map[aid] = n;
                    int src = w.AidSource[aid];
                    pos.Add(part.Pos[src]); nrm.Add(part.Nrm[src]); uv.Add(part.Uv[src]);
                }
                idx.Add(n);
            }
        }
        p.Pos = pos.ToArray(); p.Nrm = nrm.ToArray(); p.Uv = uv.ToArray(); p.Indices = idx.ToArray();
    }
}

// Minimal software renderer for checking shapes: flat shading, z-buffer, PNG output.
static class Render
{
    public static void Run(string[] a)
    {
        var views = new List<(Model m, int lod)> { (Model.Load(a[1]), int.Parse(a[2])) };
        string outPng = a[3];
        for (int i = 4; i + 1 < a.Length; i += 2) views.Add((Model.Load(a[i]), int.Parse(a[i + 1])));
        const int W = 520, H = 360;
        var angles = new[] { (90f, 0f), (35f, 25f), (-35f, 25f), (180f, 20f) };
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
                var a = Vector3.Transform(p.Pos[p.Indices[t]] - centre, rot);
                var b = Vector3.Transform(p.Pos[p.Indices[t + 1]] - centre, rot);
                var c = Vector3.Transform(p.Pos[p.Indices[t + 2]] - centre, rot);
                var n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-20f) continue; n = Vector3.Normalize(n);
                float shade = .25f + .75f * MathF.Abs(Vector3.Dot(n, light));
                byte col = (byte)(shade * 200);
                Tri(a, b, c, col, scale, img, stride, ox, oy, W, H, zb);
            }
    }

    static void Tri(Vector3 a, Vector3 b, Vector3 c, byte col, float s, byte[] img, int stride, int ox, int oy, int W, int H, float[] zb)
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
