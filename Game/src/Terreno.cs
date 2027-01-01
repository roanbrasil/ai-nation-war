using Godot; using Cinzas.Core;
namespace Cinzas;
/// Chão, água, vegetação, minas, cenário fora do mapa, luz e céu do planeta.
public partial class Terreno : Node3D
{
    public const float T = 3f; // metros por ladrilho
    static readonly FastNoiseLite noise = new() { Seed = 5, Frequency = .035f, NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin };
    static float W, H; static float[] fundo = []; static int fw, fh; public const float Nivel = -.55f; // superfície da água
    public Image Mask = null!; public ImageTexture Margem = null!; World w = null!; int planeta;
    sealed class Lote { public MultiMesh M = null!; public readonly List<int> Id = new(); }
    readonly Dictionary<string, Lote> lotes = new(); readonly Dictionary<int, (Lote L, int I, Transform3D X)> natureza = new(); public readonly Dictionary<int, Entity> PorQuadro = new();
    sealed record Clima(Color Folha, Color Folha2, Vector3 Solo, Color MatoA, Color MatoB, float Mato, Color Praia, float Frio, Color Raso, Color Fundo, Color Espuma, float Brilho, Color Sol, float ForcaSol, Color Topo, Color Horizonte, Color Neblina, float Amb, Color Via);
    static readonly Clima[] climas =
    {
        new(new(.17f,.30f,.09f), new(.33f,.36f,.12f), new(1,.96f,.90f), new(.10f,.225f,.07f), new(.225f,.32f,.105f), 1, new(.62f,.54f,.40f), 0, new(.10f,.34f,.36f), new(.012f,.07f,.115f), new(.75f,.85f,.86f), 0, new(1,.87f,.68f), 3.5f, new(.20f,.38f,.66f), new(.74f,.74f,.70f), new(.56f,.59f,.60f), .62f, new(.0f,.62f,1)),
        new(new(.42f,.18f,.16f), new(.52f,.30f,.16f), new(1.75f,.86f,.52f), new(.5f,.24f,.13f), new(.42f,.2f,.12f), .25f, new(.62f,.33f,.2f), 0, new(.42f,.22f,.13f), new(.16f,.07f,.05f), new(.8f,.56f,.42f), 0, new(1,.80f,.62f), 3.2f, new(.52f,.32f,.22f), new(.86f,.60f,.42f), new(.66f,.42f,.30f), .8f, new(.0f,.70f,.95f)),
        new(new(.30f,.44f,.48f), new(.62f,.72f,.76f), new(.85f,.98f,1.15f), new(.42f,.52f,.56f), new(.62f,.70f,.74f), .5f, new(.72f,.79f,.85f), 1, new(.22f,.50f,.60f), new(.03f,.16f,.27f), new(.93f,.97f,1), 0, new(.86f,.92f,1), 2.7f, new(.05f,.08f,.17f), new(.45f,.57f,.70f), new(.46f,.55f,.64f), .95f, new(.30f,.30f,1)),
        new(new(.13f,.11f,.10f), new(.30f,.14f,.08f), new(.36f,.37f,.42f), new(.12f,.10f,.09f), new(.2f,.13f,.09f), .35f, new(.10f,.075f,.07f), 0, new(.85f,.23f,.04f), new(.50f,.07f,.01f), new(1,.62f,.14f), 2.0f, new(1,.82f,.68f), 2.7f, new(.18f,.10f,.10f), new(.55f,.27f,.18f), new(.36f,.21f,.18f), .75f, new(1,.33f,.02f)),
    };

    static float Fundo(float x, float z) // 1 dentro da água, 0 em terra, suavizado
    {
        float fx = x / T - .5f, fz = z / T - .5f; int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz); float a = fx - ix, b = fz - iz; float V(int i, int j) => i < 0 || j < 0 || i >= fw || j >= fh ? 0 : fundo[j * fw + i];
        return Mathf.Lerp(Mathf.Lerp(V(ix, iz), V(ix + 1, iz), a), Mathf.Lerp(V(ix, iz + 1), V(ix + 1, iz + 1), a), b);
    }
    static bool ilha; // no tabuleiro, tudo em volta é mar
    public static float Altura(float x, float z)
    {
        float o = Mathf.Max(Mathf.Max(-x, x - W), Mathf.Max(-z, z - H)), h = noise.GetNoise2D(x, z) * .14f; if (o > 0 && ilha) return h - 2.6f; if (o > 0) return h + Mathf.SmoothStep(0, 60, o) * (9 + 16 * noise.GetNoise2D(x * .4f + 90, z * .4f));
        float f = Fundo(x, z); return h - 2.6f * Mathf.SmoothStep(.12f, .9f, f);
    }
    public static Vector3 Chao(float x, float z) => new(x, Altura(x, z), z);

    public void Montar(World mundo, int planeta, bool leve)
    {
        w = mundo; ilha = w.Modo == World.Colonias; this.planeta = planeta; var rng = new RandomNumberGenerator { Seed = 77 }; W = w.Map.W * T; H = w.Map.H * T; fw = w.Map.W; fh = w.Map.H; var c = climas[planeta]; Kit.Vegetacao(c.Folha, c.Folha2);
        fundo = w.Map.Water.Select(b => b ? 1f : 0f).ToArray(); for (int k = 0; k < 2; k++) { var q = (float[])fundo.Clone(); for (int y = 1; y < fh - 1; y++) for (int x = 1; x < fw - 1; x++) { float s = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) s += q[(y + j) * fw + x + i]; fundo[y * fw + x] = s / 9; } }
        Margens(); Pintar(); Malha(c); Natureza(rng); if (!leve && c.Mato > .2f) Capim(rng, c); Equipar(rng); if (!ilha) Fora(rng, leve); Luz(c, leve);
    }
    /// R: distância da margem dentro da água; G: proximidade da água em terra.
    void Margens()
    {
        const int A = 6; int n = fw * fh; var px = new byte[n * 3]; for (int y = 0; y < fh; y++) for (int x = 0; x < fw; x++) // distância reta até a outra margem
        {
            bool ag = w.Map.Water[y * fw + x]; float m = A + 1; for (int j = -A; j <= A; j++) for (int i = -A; i <= A; i++) { int u = x + i, v = y + j; if (u >= 0 && v >= 0 && u < fw && v < fh && w.Map.Water[v * fw + u] != ag) m = Mathf.Min(m, Mathf.Sqrt(i * i + j * j)); } px[(y * fw + x) * 3 + (ag ? 0 : 1)] = (byte)(ag ? Mathf.Min(255, m * 42) : Mathf.Max(0, 255 - m * 62)); if (ag) px[(y * fw + x) * 3 + 1] = 255;
        }
        var im = Image.CreateFromData(fw, fh, false, Image.Format.Rgb8, px); im.Resize(fw * 4, fh * 4, Image.Interpolation.Cubic); Margem = ImageTexture.CreateFromImage(im);
    }
    void Pintar()
    {
        const int Q = 6; int iw = fw * Q, ih = fh * Q; var r = new float[iw * ih]; var b = new float[iw * ih]; var f = new float[iw * ih]; // f: chão de mata
        void Blob(float[] a, float cx, float cy, float rad, float v) { for (int y = (int)(cy - rad); y <= cy + rad; y++) for (int x = (int)(cx - rad); x <= cx + rad; x++) if (x >= 0 && y >= 0 && x < iw && y < ih) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / rad; if (d < 1) a[y * iw + x] = Mathf.Max(a[y * iw + x], v * (1 - Mathf.SmoothStep(.5f, 1f, d))); } }
        // placa: 1,6 m de rampa em volta do contorno, para o sombreador desenhar o filete de luz a uma distância exata da borda
        void Placa(float cx, float cy, float rad, bool praca) { for (int y = (int)(cy - rad - 3); y <= cy + rad + 3; y++) for (int x = (int)(cx - rad - 3); x <= cx + rad + 3; x++) if (x >= 0 && y >= 0 && x < iw && y < ih) { float dx = Mathf.Abs(x + .5f - cx), dy = Mathf.Abs(y + .5f - cy), d = praca ? Mathf.Max(Mathf.Max(dx, dy), (dx + dy) * .74f) : Mathf.Sqrt(dx * dx + dy * dy); r[y * iw + x] = Mathf.Max(r[y * iw + x], Mathf.Clamp(.5f + (rad - d) / 3.2f, 0, 1)); } }
        foreach (var h in w.Builds.Where(e => e.T == Core.K.Hq)) Placa(h.X * Q / 1000f, h.Y * Q / 1000f, 31, true);
        var cid = w.Nodes.Where(e => e.T == Core.K.City).ToList(); foreach (var h in w.Builds.Where(e => e.T == Core.K.Hq)) foreach (var c in cid.OrderBy(c => World.Dist2(c, h)).Take(2)) // vias iluminadas ligam as bases às cidades
        {
            int x = h.Cx, y = h.Oy > fh / 2 ? h.Oy - 1 : h.Oy + 4; var pts = new List<Vector2> { new(x, y) }; int guarda = 0; while (guarda++ < 300 && w.Map.Next(x, y, c.Ox, c.Oy, 4, Layer.Ground, 0, out int nx, out int ny)) { x = nx; y = ny; pts.Add(new(x, y)); }
            for (int k = 0; k < 5; k++) for (int i = 1; i < pts.Count - 1; i++) pts[i] = (pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4; for (int i = 1; i < pts.Count; i++) for (float t = 0; t < 1; t += .25f) { var p = pts[i - 1].Lerp(pts[i], t); Placa((p.X + .5f) * Q, (p.Y + .5f) * Q, 5, false); } vias.Add(pts);
        }
        if (w.Modo == World.Controle) foreach (var (ra, rb) in World.Rede) // a rede por onde a IA se espalha
        {
            Entity p = w.Cidades[ra], q = w.Cidades[rb]; int x = p.Cx, y = p.Oy + 4; var pts = new List<Vector2> { new(x, y) }; int guarda = 0; while (guarda++ < 400 && w.Map.Next(x, y, q.Ox, q.Oy, 4, Layer.Ground, 0, out int nx, out int ny)) { x = nx; y = ny; pts.Add(new(x, y)); }
            for (int k = 0; k < 5; k++) for (int i = 1; i < pts.Count - 1; i++) pts[i] = (pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4; for (int i = 1; i < pts.Count; i++) for (float t = 0; t < 1; t += .25f) { var v = pts[i - 1].Lerp(pts[i], t); Placa((v.X + .5f) * Q, (v.Y + .5f) * Q, 4, false); } vias.Add(pts);
        }
        foreach (var n in w.Nodes) if (n.T == Core.K.Tree) Blob(f, n.X * Q / 1000f, n.Y * Q / 1000f, 10, .8f); foreach (var n in w.Nodes) if (n.T is not (Core.K.Tree or Core.K.Carcass)) Blob(b, n.X * Q / 1000f, n.Y * Q / 1000f, n.D.Size * 4 + 3, n.T == Core.K.OilSpring ? .9f : .35f); foreach (var h in w.Builds) Blob(b, h.X * Q / 1000f, h.Y * Q / 1000f, 26, .25f);
        var rn = new RandomNumberGenerator { Seed = 9 }; for (int i = 0; i < 60; i++) Blob(b, rn.RandfRange(0, iw), rn.RandfRange(0, ih), rn.RandfRange(4, 12), rn.RandfRange(.2f, .55f));
        var data = new byte[iw * ih * 3]; for (int i = 0; i < iw * ih; i++) { data[i * 3] = (byte)(r[i] * 255); data[i * 3 + 1] = (byte)(f[i] * 255); data[i * 3 + 2] = (byte)(b[i] * 255); } Mask = Image.CreateFromData(iw, ih, false, Image.Format.Rgb8, data);
    }
    /// No tabuleiro, estradas e colônias ficam nas linhas: ali não nasce enfeite.
    bool PertoDeLado(int x, int y) { foreach (var (a, b) in w.Lados) { var p = new Vector2(x, y); var q = Geometry2D.GetClosestPointToSegment(p, new(w.Cantos[a].X, w.Cantos[a].Y), new(w.Cantos[b].X, w.Cantos[b].Y)); if (p.DistanceTo(q) < 3) return true; } return false; }
    /// Vista de longe: a neblina começa depois do tabuleiro.
    public void Longe() { foreach (var e in GetChildren().OfType<WorldEnvironment>()) { e.Environment.FogDepthBegin = 800; e.Environment.FogDepthEnd = 1700; } }
    readonly List<List<Vector2>> vias = new(); readonly List<(MultiMesh M, int I, int Quadro, Transform3D X)> pecas = new(); bool[] some = [];
    /// Luminárias nas vias e equipamentos pelo mapa. É só enfeite: some quando alguém constrói em cima.
    void Equipar(RandomNumberGenerator g)
    {
        var por = new Dictionary<string, List<(int Q, Transform3D X)>>(); var usado = new HashSet<int>();
        bool Livre(int x, int y, int r) { for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) if (!w.Map.In(x + i, y + j) || !w.Map.Free(x + i, y + j) || w.Map.Water[(y + j) * fw + x + i]) return false; return true; }
        void Poe(string f, float x, float z, float giro, float s) { int tx = (int)(x / T), ty = (int)(z / T), q = ty * fw + tx; if (!usado.Add(q) || PertoDeLado(tx, ty)) return; string k = $"{f}|{tx / 32}|{ty / 32}"; if (!por.TryGetValue(k, out var l)) por[k] = l = new(); l.Add((q, new(Basis.FromEuler(new(0, giro, 0)).Scaled(Vector3.One * s), Chao(x, z)))); }
        float Pista(float x, float z) => Mask.GetPixel(Mathf.Clamp((int)(x / T * 6), 0, fw * 6 - 1), Mathf.Clamp((int)(z / T * 6), 0, fh * 6 - 1)).R;
        foreach (var v in vias) for (int i = 6, n = 0; i < v.Count - 2; i += 3, n++) foreach (int lado in new[] { -1, 1 })
        {
            var d = (v[i + 1] - v[i - 1]).Normalized(); var nr = new Vector2(-d.Y, d.X) * lado; var p = (v[i] + Vector2.One * .5f) * T + nr * 3.1f; bool poste = n % 3 == 0 && (n / 3 % 2 == 0) == lado > 0; if (Pista(p.X, p.Y) > .3f || !Livre((int)(p.X / T), (int)(p.Y / T), 0)) continue;
            Poe(poste ? "luminaria" : "baliza", p.X, p.Y, Mathf.Atan2(-nr.X, -nr.Y) + Mathf.Pi, 1);
        }
        var hq = w.Builds.Where(e => e.T == Core.K.Hq).ToList(); for (int k = 0, n = 0; k < 900 && n < 90; k++)
        {
            int x = g.RandiRange(3, fw - 4), y = g.RandiRange(3, fh - 4); if (!Livre(x, y, 1) || hq.Any(h => Math.Abs(h.Cx - x) + Math.Abs(h.Cy - y) < 13)) continue; float px = (x + .5f) * T, pz = (y + .5f) * T; if (Pista(px, pz) > .05f) continue; n++; Poe(n % 5 < 3 ? "obelisco" : "sensor", px, pz, g.Randf() * 6.3f, g.RandfRange(.9f, 1.25f));
        }
        foreach (var (k, l) in por) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Kit.Model(k[..k.IndexOf('|')])[0].Mesh, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) { mm.SetInstanceTransform(i, l[i].X); pecas.Add((mm, i, l[i].Q, l[i].X)); } AddChild(new MultiMeshInstance3D { Multimesh = mm }); }
        some = new bool[pecas.Count];
    }
    void Malha(Clima c)
    {
        const float S = 1.5f, B = 78; int nx = (int)((W + 2 * B) / S), nz = (int)((H + 2 * B) / S); var v = new Vector3[(nx + 1) * (nz + 1)]; var n = new Vector3[v.Length]; var ix = new int[nx * nz * 6]; int k = 0;
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) v[j * (nx + 1) + i] = Chao(i * S - B, j * S - B);
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float l = v[j * (nx + 1) + Math.Max(0, i - 1)].Y, r = v[j * (nx + 1) + Math.Min(nx, i + 1)].Y, u = v[Math.Max(0, j - 1) * (nx + 1) + i].Y, d = v[Math.Min(nz, j + 1) * (nx + 1) + i].Y; n[j * (nx + 1) + i] = new Vector3(l - r, 2 * S, u - d).Normalized(); }
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i; ix[k++] = a; ix[k++] = a + 1; ix[k++] = a + nx + 1; ix[k++] = a + 1; ix[k++] = a + nx + 2; ix[k++] = a + nx + 1; }
        var ar = new Godot.Collections.Array(); ar.Resize((int)Mesh.ArrayType.Max); ar[(int)Mesh.ArrayType.Vertex] = v; ar[(int)Mesh.ArrayType.Normal] = n; ar[(int)Mesh.ArrayType.Index] = ix;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar); var mat = Kit.Shader("terreno");
        foreach (var (p, t) in new[] { ("dirt_a", "terra_a"), ("dirt_n", "terra_n"), ("dirt_h", "terra_h"), ("asf_a", "asfalto_a"), ("asf_n", "asfalto_n"), ("asf_h", "asfalto_h"), ("noise_t", "ruido") }) mat.SetShaderParameter(p, Kit.Tex(t));
        foreach (var (p, x) in new (string, Variant)[] { ("mask", ImageTexture.CreateFromImage(Mask)), ("map_size", new Vector2(W, H)), ("margem", Margem), ("solo", c.Solo), ("mato_a", c.MatoA), ("mato_b", c.MatoB), ("mato", c.Mato), ("praia", c.Praia), ("frio", c.Frio), ("via", c.Via) }) mat.SetShaderParameter(p, x); m.SurfaceSetMaterial(0, mat); AddChild(new MeshInstance3D { Mesh = m });
        var ag = agua = Kit.Shader("agua"); foreach (var (p, x) in new (string, Variant)[] { ("raso", c.Raso), ("fundo", c.Fundo), ("espuma", c.Espuma), ("brilho", c.Brilho), ("margem", Margem), ("noise_t", Kit.Tex("ruido")), ("map_size", new Vector2(W, H)) }) ag.SetShaderParameter(p, x); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = ilha ? new(W * 6, H * 6) : new(W * .5f, H * .5f), Material = ag }, Position = new(W / 2, Nivel, H / 2), Layers = Reflexo.SemReflexo, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // ---------- árvores e minas: desenhadas em lote, apagadas uma a uma ----------
    void Natureza(RandomNumberGenerator g)
    {
        var por = new Dictionary<string, List<(Entity E, Transform3D X)>>(); foreach (var e in w.Nodes)
        {
            if (e.T is Core.K.City or Core.K.OilSpring or Core.K.Carcass) continue; PorQuadro[e.Cy * fw + e.Cx] = e; string f = e.T switch { Core.K.Tree => (e.HomeX / 7 * 5 + e.HomeY / 7 * 3) % 5 < (planeta == 0 ? 2 : 3) ? g.Randf() < .6f ? "arvore4" : "arvore5" : planeta switch { 0 => new[] { "arvore0", "arvore1", "arvore2", "arvore2" }[(e.HomeX / 9 + e.HomeY / 11 + (g.Randf() < .2f ? 1 : 0)) % 4], 2 => g.Randf() < .7f ? "arvore0" : "arvore3", 3 => "arvore3", _ => g.Randf() < .55f ? "arvore2" : "arvore3" }, Core.K.StoneMine => "mina_pedra", Core.K.IronMine => "mina_ferro", Core.K.GoldMine => "mina_ouro", Core.K.SiliconMine => "mina_silicio", Core.K.GraphiteMine => "mina_grafite", _ => "mina_uranio" };
            bool arv = e.T == Core.K.Tree; float s = arv ? g.RandfRange(.75f, 1.2f) : g.RandfRange(1.15f, 1.4f), dx = arv ? g.RandfRange(-.7f, .7f) : 0, dz = arv ? g.RandfRange(-.7f, .7f) : 0; string lote = $"{f}|{e.Cx / 16}|{e.Cy / 16}"; if (!por.TryGetValue(lote, out var l)) por[lote] = l = new(); l.Add((e, new(Basis.FromEuler(new(0, g.Randf() * 6.3f, 0)).Scaled(new(s, s * g.RandfRange(.9f, 1.15f), s)), Chao(e.X * T / 1000 + dx, e.Y * T / 1000 + dz) - new Vector3(0, .08f, 0))));
        }
        foreach (var (f, l) in por) // um lote por região de 16 ladrilhos: a placa só desenha as que aparecem
        { var lo = new Lote { M = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Kit.Model(f[..f.IndexOf('|')])[0].Mesh, InstanceCount = l.Count } }; for (int i = 0; i < l.Count; i++) { lo.M.SetInstanceTransform(i, l[i].X); natureza[l[i].E.Id] = (lo, i, l[i].X); } lotes[f] = lo; AddChild(new MultiMeshInstance3D { Multimesh = lo.M }); }
        for (int k = 0; k < 3; k++) // pedrinhas
        {
            var l = new List<Transform3D>(); for (int i = 0; i < 1300; i++) { float x = g.RandfRange(-12, W + 12), z = g.RandfRange(-12, H + 12), s = Mathf.Pow(g.Randf(), 4) * .7f + .09f; if (Fundo(x, z) > .05f) continue; l.Add(new(Basis.FromEuler(new(g.RandfRange(-.4f, .4f), g.Randf() * 6.3f, g.RandfRange(-.4f, .4f))).Scaled(Vector3.One * s), Chao(x, z))); }
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Kit.Part($"pedra{k}", "pedra"), InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) mm.SetInstanceTransform(i, l[i]); AddChild(new MultiMeshInstance3D { Multimesh = mm });
        }
    }
    /// Tufos de capim em blocos, para a placa desenhar só os que aparecem.
    void Capim(RandomNumberGenerator g, Clima c)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .04f + .30f * i / 9f, h = .30f + .24f * ((i * 7) % 5) / 5f; var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); var l = new Vector3(Mathf.Cos(a + 1.3f), 0, Mathf.Sin(a + 1.3f)) * .035f; var t = p * 1.75f + Vector3.Up * h; var n = new Vector3(Mathf.Cos(a), 1, Mathf.Sin(a)).Normalized(); foreach (var (v, u) in new[] { (p - l, 0f), (p + l, 0f), (t, 1f) }) { st.SetNormal(n); st.SetUV(new(0, u)); st.AddVertex(v); } }
        var mesh = st.Commit(); var mat = Kit.Shader("capim"); mat.SetShaderParameter("a", c.MatoA); mat.SetShaderParameter("b", c.MatoB); mat.SetShaderParameter("noise_t", Kit.Tex("ruido")); mesh.SurfaceSetMaterial(0, mat); const float B = 28; var ruido = new FastNoiseLite { Seed = 3, Frequency = .045f };
        for (float bz = -28; bz < H + 28; bz += B) for (float bx = -28; bx < W + 28; bx += B)
        {
            var l = new List<Transform3D>(); int n = (int)(820 * Mathf.Min(1, c.Mato)); for (int i = 0; i < n; i++) { float x = bx + g.Randf() * B, z = bz + g.Randf() * B; if (Fundo(x, z) > .02f || ruido.GetNoise2D(x, z) < -.12f + g.Randf() * .3f - .15f) continue; int tx = (int)(x / T), tz = (int)(z / T); if (x > 0 && z > 0 && tx < fw && tz < fh && Mask.GetPixel((int)(x / T * 6), (int)(z / T * 6)) is var m && (m.R > .2f || m.G > .35f || m.B > .3f)) continue; float s = g.RandfRange(.6f, 1.25f); l.Add(new(Basis.FromEuler(new(0, g.Randf() * 6.3f, 0)).Scaled(new(s, s * g.RandfRange(.7f, 1.3f), s)), Chao(x, z) - new Vector3(0, .03f, 0))); }
            if (l.Count == 0) continue; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) { mm.SetInstanceTransform(i, l[i]); mm.SetInstanceCustomData(i, new(g.Randf(), 0, 0)); } AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 150, Layers = Reflexo.SemReflexo });
        }
    }
    public Entity? NoQuadro(Vector2 p) { int x = (int)(p.X / T), y = (int)(p.Y / T); return x >= 0 && y >= 0 && x < fw && y < fh && PorQuadro.TryGetValue(y * fw + x, out var e) && w.Get(e.Id) != null ? e : null; }
    readonly List<int> mortos = new(); float relogio;
    /// Mina que esgota diminui; árvore cortada cai.
    public void Atualizar(float dt)
    {
        relogio += dt; if (relogio < .4f) return; relogio = 0; mortos.Clear(); for (int i = 0; i < pecas.Count; i++) { var p = pecas[i]; bool s = !w.Map.Free(p.Quadro % fw, p.Quadro / fw); if (s == some[i]) continue; some[i] = s; p.M.SetInstanceTransform(p.I, s ? new(Basis.Identity.Scaled(Vector3.One * .0001f), p.X.Origin - Vector3.Up * 20) : p.X); } foreach (var (id, n) in natureza) { var e = w.Get(id); if (e == null) mortos.Add(id); }
        foreach (int id in mortos) { var (l, i, x) = natureza[id]; natureza.Remove(id); l.M.SetInstanceTransform(i, new(Basis.Identity.Scaled(Vector3.One * .0001f), x.Origin - Vector3.Up * 20)); }
    }
    void Fora(RandomNumberGenerator g, bool leve)
    {
        void Put(string f, float x, float z, float s, float sink) { var m = new MeshInstance3D { Mesh = Kit.Model(f)[0].Mesh, Position = Chao(x, z) - new Vector3(0, sink, 0), Rotation = new(0, g.Randf() * 6.3f, 0), Scale = Vector3.One * s }; AddChild(m); }
        for (float a = 0; a < 2 * (W + H); a += g.RandfRange(9, 14) * (leve ? 2 : 1)) for (int row = 0; row < 2; row++)
        {
            float d = 9 + row * 17 + g.RandfRange(-2, 5), q = a + row * 5; var (x, z) = q < W ? (q, -d) : q < W + H ? (W + d, q - W) : q < 2 * W + H ? (q - W - H, H + d + 3) : (-d, q - 2 * W - H); if (g.Randf() < .2f) continue; bool perto = z > H;
            if (g.Randf() < .5f) Put(perto ? g.Randf() < .6f ? "domo" : "gerador" : g.Randf() < .75f ? $"torre{g.RandiRange(0, 2)}" : "domo", x, z, g.RandfRange(.85f, 1.25f), .3f); else if (g.Randf() < .5f) Put($"pedra{g.RandiRange(0, 2)}", x, z, g.RandfRange(5, perto ? 8 : 15), 1.2f); else for (int k = 0; k < 3; k++) Put(planeta is 0 ? "arvore0" : planeta == 2 ? "arvore1" : "arvore3", x + g.RandfRange(-4, 4), z + g.RandfRange(-4, 4), g.RandfRange(.9f, 1.5f), .1f);
        }
    }

    Godot.Environment amb = null!; ShaderMaterial agua = null!;
    void Luz(Clima c, bool leve)
    {
        AddChild(new DirectionalLight3D { RotationDegrees = new(-34, -52, 0), LightColor = c.Sol, LightEnergy = c.ForcaSol, LightAngularDistance = .6f, ShadowEnabled = true, DirectionalShadowMaxDistance = leve ? 150 : 215, DirectionalShadowMode = leve ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits, ShadowBlur = 1.2f, LightVolumetricFogEnergy = 1.2f });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-42, 140, 0), LightColor = new(.5f, .66f, 1), LightEnergy = .32f, LightSpecular = 0 });
        var mc = Kit.Shader("ceu"); mc.SetShaderParameter("topo", c.Topo); mc.SetShaderParameter("horizonte", c.Horizonte); mc.SetShaderParameter("noise_t", Kit.Tex("ruido")); mc.SetShaderParameter("nuvens", planeta switch { 1 => .25f, 2 => .6f, 3 => .8f, _ => .5f }); var sky = new Sky { SkyMaterial = mc, RadianceSize = Sky.RadianceSizeEnum.Size256, ProcessMode = Sky.ProcessModeEnum.Quality };
        // correção de cor: sombra puxa para o frio do céu, luz puxa para o sol do planeta
        Color Tom(float v, Color t, float k) => new(Mathf.Lerp(v, v * t.R, k), Mathf.Lerp(v, v * t.G, k), Mathf.Lerp(v, v * t.B, k)); Color fria = new(.86f, .98f, 1.16f), sol = c.Sol / Mathf.Max(.01f, c.Sol.Luminance); var gr = new Gradient(); gr.Offsets = [0, .22f, .55f, .82f, 1]; gr.Colors = [new(.004f, .007f, .012f), Tom(.205f, fria, .55f), new(.55f, .55f, .55f), Tom(.835f, sol, .30f), new(1, 1, 1)];
        amb = new Godot.Environment {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = c.Amb, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, AdjustmentEnabled = true, AdjustmentContrast = 1.18f, AdjustmentSaturation = 1.16f, AdjustmentColorCorrection = new GradientTexture1D { Gradient = gr, Width = 256 },
            SsaoEnabled = !leve, SsaoRadius = 1.6f, SsaoIntensity = 2.4f, SsaoPower = 1.4f, SsilEnabled = !leve, SsilIntensity = .7f, SsilRadius = 4,
            GlowEnabled = true, GlowIntensity = .7f, GlowBloom = .03f, GlowHdrThreshold = 1.15f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogDepthBegin = 140, FogDepthEnd = 460, FogDepthCurve = 1.2f, FogDensity = .7f, FogLightColor = c.Neblina, FogSunScatter = .22f, FogAerialPerspective = .35f };
        if (!leve && !ilha) // luz volumétrica: só perto do chão, onde há o que atravessar
        {
            amb.VolumetricFogEnabled = true; amb.VolumetricFogDensity = .0006f; amb.VolumetricFogAlbedo = c.Sol.Lightened(.2f); amb.VolumetricFogAnisotropy = .35f; amb.VolumetricFogLength = 190; amb.VolumetricFogDetailSpread = 1.2f; amb.VolumetricFogAmbientInject = 0; amb.VolumetricFogSkyAffect = .2f;
            var b = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/bruma.gdshader") }; b.SetShaderParameter("noise_t", Kit.Tex("ruido")); b.SetShaderParameter("cor", c.Sol.Lightened(.2f)); b.SetShaderParameter("forca", planeta == 3 ? .022f : .016f); AddChild(new FogVolume { Shape = RenderingServer.FogVolumeShape.Box, Size = new(W + 120, 16, H + 120), Position = new(W / 2, 6, H / 2), Material = b });
        }
        AddChild(new WorldEnvironment { Environment = amb }); if (!leve) AddChild(Ar.Novo(planeta));
        if (Opcoes.Qualidade == 2 && !leve && (ilha || w.Map.Water.Any(x => x))) AddChild(new Reflexo { Agua = agua, TemAgua = p => { int x = Mathf.FloorToInt(p.X / T), y = Mathf.FloorToInt(p.Y / T); return x < 0 || y < 0 || x >= fw || y >= fh ? ilha : w.Map.Water[y * fw + x]; }, Ceu = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = c.Amb, TonemapMode = Godot.Environment.ToneMapper.Linear } });
    }
}
/// Escuridão do que não foi explorado e penumbra do que não está à vista.
public partial class Nevoa : MeshInstance3D
{
    float[] atual = []; byte[] px = []; ImageTexture t = null!; Image im = null!; World w = null!; int lado; public bool Ligada = true; ShaderMaterial m = null!; int q; public ImageTexture Textura => t;
    public void Montar(World mundo, int lado)
    {
        w = mundo; this.lado = lado; int n = w.Map.W * w.Map.H; atual = new float[n]; px = new byte[n]; im = Image.CreateFromData(w.Map.W, w.Map.H, false, Image.Format.R8, px); t = ImageTexture.CreateFromImage(im); m = Kit.Shader("nevoa"); m.SetShaderParameter("visao", t); m.SetShaderParameter("noise_t", Kit.Tex("ruido")); m.SetShaderParameter("map_size", new Vector2(w.Map.W, w.Map.H) * Terreno.T); m.RenderPriority = 127;
        Mesh = new QuadMesh(); MaterialOverride = m; ExtraCullMargin = 16384; CastShadow = ShadowCastingSetting.Off; Layers = Reflexo.SemReflexo; CustomAabb = new(new(-5000, -5000, -5000), new(10000, 10000, 10000)); SortingOffset = 10000; Avancar(9);
    }
    public void Avancar(float dt) { if (++q % 2 != 0 && dt < 1) return; var v = w.P[lado].Vis; float k = Mathf.Min(1, dt * 7); for (int i = 0; i < px.Length; i++) { float a = !Ligada || v[i] == 2 ? 1 : v[i] == 1 ? .5f : 0; atual[i] += (a - atual[i]) * k; px[i] = (byte)(atual[i] * 255); } im.SetData(w.Map.W, w.Map.H, false, Image.Format.R8, px); t.Update(im); }
}
