global using FileAccess = Godot.FileAccess;
using Godot;
namespace Cinzas;
/// Carrega modelos, texturas e sons direto dos arquivos e monta os materiais.
public static class Kit
{
    static readonly Dictionary<string, List<(string Part, Mesh Mesh)>> models = new();
    static readonly Dictionary<string, ImageTexture> tex = new();
    static readonly Dictionary<string, Material> mats = new();
    static readonly Dictionary<string, AudioStreamWav> snd = new();
    /// No computador de desenvolvimento lê a pasta; no jogo exportado (celular, Mac, Windows) lê os mesmos bytes empacotados em dados/.
    public static byte[] Bytes(string n) { foreach (var p in new[] { $"res://dados/{n.Replace('/', '_')}.bin", $"res://{n}" }) if (FileAccess.FileExists(p)) return FileAccess.GetFileAsBytes(p); throw new Exception($"falta o arquivo {n}"); }
    static readonly Dictionary<string, ImageTexture> icos = new();
    public static ImageTexture? Ico(string n) { if (icos.TryGetValue(n, out var t)) return t; var i = new Image(); try { i.LoadPngFromBuffer(Bytes($"ico/{n}.png")); } catch (Exception) { return null; } i.GenerateMipmaps(); return icos[n] = ImageTexture.CreateFromImage(i); }
    /// Cor da nação: vale para as peças "time" (pintura) e "luz" (neon) de cada unidade.
    public static readonly StringName Time = "team";

    public static ImageTexture Tex(string n)
    {
        if (tex.TryGetValue(n, out var t)) return t;
        var i = new Image(); i.LoadPngFromBuffer(Bytes($"tex/{n}.png")); i.GenerateMipmaps(n.EndsWith("_n")); return tex[n] = ImageTexture.CreateFromImage(i);
    }
    public static AudioStreamWav Snd(string n) => snd.TryGetValue(n, out var s) ? s : snd[n] = AudioStreamWav.LoadFromBuffer(Bytes($"snd/{n}.wav"));
    public static ShaderMaterial Shader(string n) => new() { Shader = GD.Load<Shader>($"res://shaders/{n}.gdshader") };
    static Color C(float r, float g, float b) => new Color(r, g, b).LinearToSrgb();

    public static Color Folha = C(.13f, .235f, .055f), Folha2 = C(.24f, .27f, .065f);
    /// Troca a cor da vegetação conforme o planeta.
    public static void Vegetacao(Color a, Color b) { Folha = a; Folha2 = b; foreach (var (n, c) in new[] { ("leaf", a), ("leaf2", b) }) if (mats.TryGetValue(n, out var m) && m is ShaderMaterial x) { x.SetShaderParameter("base", c); x.SetShaderParameter("worn", c * .55f); } }
    public static Material Mat(string n)
    {
        if (mats.TryGetValue(n, out var m)) return m;
        if (n == "luz") return mats[n] = Shader("luz"); if (n is "vivo" or "corpo") return mats[n] = Vivo(n);
        if (n == "uran") return mats[n] = new StandardMaterial3D { AlbedoColor = new(.12f, .4f, .08f), EmissionEnabled = true, Emission = new(.3f, 1, .15f), EmissionEnergyMultiplier = 1.6f, Roughness = .25f };
        if (n == "crystal") return mats[n] = new StandardMaterial3D { AlbedoColor = new(.45f, .68f, .82f), Metallic = .5f, Roughness = .12f, EmissionEnabled = true, Emission = new(.1f, .3f, .45f), EmissionEnergyMultiplier = .5f };
        if (n == "gold") return mats[n] = new StandardMaterial3D { AlbedoColor = new(.95f, .66f, .2f), Metallic = .85f, Roughness = .32f };
        if (n is "solar" or "graph") return mats[n] = new StandardMaterial3D { AlbedoColor = n == "solar" ? new(.05f, .1f, .32f) : new(.09f, .09f, .11f), Metallic = .7f, Roughness = .22f };
        if (n is "red" or "cyan" or "warm")
        {
            var c = n == "red" ? new Color(1, .07f, .03f) : n == "cyan" ? new Color(.15f, .75f, 1) : new Color(1, .55f, .2f);
            return mats[n] = new StandardMaterial3D { AlbedoColor = c * .4f, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = n == "red" ? 5 : 3.2f, Roughness = .4f };
        }
        if (n == "glass") return mats[n] = new StandardMaterial3D { AlbedoColor = new(.05f, .15f, .19f), Metallic = .75f, Roughness = .1f, EmissionEnabled = true, Emission = new(.05f, .22f, .30f), EmissionEnergyMultiplier = .6f };
        // cor, cor gasta, metal, metal gasto, aspereza, desgaste, poeira, escala, relevo, textura
        var (b, w, me, mw, r, we, d, s, ns, t) = n switch
        {
            "wall" => (C(.47f, .50f, .525f), C(.25f, .27f, .29f), .30f, .45f, .36f, .07f, .06f, .36f, .8f, "painel"),
            "sov" => (C(.060f, .082f, .110f), C(.20f, .22f, .25f), .42f, .8f, .42f, .16f, .08f, .42f, 1.0f, "painel"),
            "plate" => (C(.052f, .078f, .112f), C(.15f, .17f, .19f), .55f, .7f, .34f, .12f, .08f, .5f, .9f, "painel"),
            "rust" => (C(.24f, .095f, .038f), C(.09f, .04f, .022f), .35f, .45f, .72f, .75f, .35f, .5f, .8f, "painel"),
            "olive" => (C(.20f, .225f, .245f), C(.10f, .11f, .12f), .40f, .7f, .40f, .14f, .10f, .4f, 1f, "painel"),
            "tan" => (C(.32f, .24f, .14f), C(.17f, .12f, .07f), 0f, 0f, .9f, .4f, .35f, .8f, .5f, "concreto"),
            "dark" => (C(.013f, .017f, .023f), C(.09f, .095f, .10f), .4f, .7f, .45f, .12f, .15f, .6f, .5f, "painel"),
            "cloth" => (C(.12f, .115f, .09f), C(.07f, .06f, .05f), 0f, 0f, .95f, .4f, .2f, 1.2f, .3f, "concreto"),
            "orange" => (C(.55f, .16f, .03f), C(.25f, .10f, .04f), 0f, 0f, .85f, .35f, .25f, 1.1f, .3f, "concreto"),
            "yellow" => (C(.62f, .38f, .03f), C(.2f, .13f, .06f), 0f, .5f, .5f, .4f, .2f, 1f, .3f, "concreto"),
            "time" => (C(.5f, .5f, .5f), C(.16f, .16f, .17f), .2f, .6f, .34f, .0f, .05f, .45f, .7f, "painel"),
            "white" => (C(.55f, .58f, .60f), C(.30f, .32f, .34f), .32f, .4f, .32f, .06f, .05f, .4f, .8f, "painel"),
            "leaf" => (Folha, Folha * .55f, 0f, 0f, .85f, .55f, .0f, .5f, .9f, "concreto"),
            "leaf2" => (Folha2, Folha2 * .6f, 0f, 0f, .85f, .55f, .0f, .5f, .9f, "concreto"),
            "bark" => (C(.13f, .085f, .05f), C(.07f, .045f, .03f), 0f, 0f, .95f, .6f, .1f, .9f, 1.2f, "concreto"),
            "fur" => (C(.30f, .18f, .09f), C(.2f, .12f, .06f), 0f, 0f, .95f, .4f, .1f, 1.2f, .4f, "concreto"),
            "fur2" => (C(.10f, .085f, .075f), C(.05f, .045f, .04f), 0f, 0f, .95f, .4f, .1f, 1.2f, .4f, "concreto"),
            "meat" => (C(.42f, .06f, .05f), C(.6f, .3f, .25f), 0f, 0f, .45f, .4f, .0f, 1.2f, .4f, "concreto"),
            "earth" => (C(.13f, .085f, .05f), C(.08f, .05f, .03f), 0f, 0f, .95f, .5f, .1f, .5f, 1.2f, "concreto"),
            "stone" => (C(.27f, .265f, .255f), C(.13f, .125f, .12f), 0f, 0f, .92f, .55f, .3f, .3f, 1.3f, "concreto"),
            "skin" => (C(.42f, .24f, .16f), C(.3f, .17f, .11f), 0f, 0f, .7f, .2f, .05f, 1f, .1f, "concreto"),
            _ => (C(.19f, .185f, .178f), C(.075f, .07f, .066f), 0f, 0f, .88f, .6f, .4f, .26f, 1.2f, "concreto"),
        };
        var x = Shader("peca");
        foreach (var (k, v) in new (string, Variant)[] { ("base", b), ("worn", w), ("metal", me), ("metal_worn", mw), ("rough", r), ("wear", we), ("dust", d), ("scale", s), ("nstr", ns), ("noise_t", Tex("ruido")), ("nrm_t", Tex(t + "_n")), ("mask_t", Tex(t + "_m")) }) x.SetShaderParameter(k, v);
        x.SetShaderParameter("use_team", n == "time"); x.SetShaderParameter("folha", n is "leaf" or "leaf2" ? .8f : 0f); return mats[n] = x;
    }

    /// Material único das unidades; a tabela vem do mesmo arquivo que gera os modelos.
    static ShaderMaterial Vivo(string sh)
    {
        var x = Shader(sh); var l = Json.ParseString(System.Text.Encoding.UTF8.GetString(Bytes("models/materiais.json"))).AsGodotArray(); var t = new Vector4[5][]; for (int i = 0; i < 5; i++) t[i] = new Vector4[64];
        for (int i = 0; i < l.Count; i++) { var v = l[i].AsGodotDictionary()["v"].AsGodotArray(); Vector3 T(int k) { var a = v[k].AsFloat32Array(); return new(a[0], a[1], a[2]); } float F(int k) => v[k].AsSingle(); Vector4 J(Vector3 a, float w) => new(a.X, a.Y, a.Z, w); t[0][i] = J(T(0), F(2)); t[1][i] = J(T(1), F(3)); t[2][i] = new(F(4), F(5), F(6), F(7)); t[3][i] = J(T(8), F(9)); t[4][i] = new(F(10), F(11), F(12), 0); }
        foreach (var (k, i) in new[] { ("t_cor", 0), ("t_gasto", 1), ("t_uso", 2), ("t_camo", 3), ("t_extra", 4) }) x.SetShaderParameter(k, t[i]); foreach (var (k, n) in new[] { ("id_band", "bandeira"), ("id_nac2", "nacao2"), ("id_pele", "pele"), ("id_cabelo", "cabelo"), ("id_pelo", "pelagem") }) for (int i = 0; i < l.Count; i++) if (l[i].AsGodotDictionary()["n"].AsString() == n) x.SetShaderParameter(k, i);
        x.SetShaderParameter("band_t", Bandeiras()); x.SetShaderParameter("noise_t", Tex("ruido")); x.SetShaderParameter("nrm_t", Tex("painel_n")); x.SetShaderParameter("mask_t", Tex("painel_m")); return x;
    }
    static Texture2DArray? bands; static Texture2DArray Bandeiras() { if (bands != null) return bands; var i = new Image(); i.LoadPngFromBuffer(Bytes("tex/bandeiras.png")); var l = new Godot.Collections.Array<Image>(); for (int k = 0; k < 9; k++) { var q = i.GetRegion(new(0, 128 * k, 192, 128)); q.GenerateMipmaps(); l.Add(q); } bands = new Texture2DArray(); bands.CreateFromImages(l); return bands; }
    static ShaderMaterial? pano; static readonly Dictionary<(int, int), ArrayMesh> panos = new();
    /// Bandeira de pano no mastro, com a base do mastro na origem.
    public static MeshInstance3D Bandeira(Node pai, Vector3 p, float larg, float mastro)
    {
        if (pano == null) { pano = Shader("bandeira"); pano.SetShaderParameter("band_t", Bandeiras()); }
        var k = ((int)(larg * 100), (int)(mastro * 100)); if (!panos.TryGetValue(k, out var m))
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); int nx = 14, ny = 5; float h = larg * .66f; void V(int i, int j) { st.SetNormal(Vector3.Back); st.SetUV(new((float)i / nx, (float)j / ny)); st.SetUV2(new(larg, 0)); st.AddVertex(new(0, mastro - .04f - h * j / ny, 0)); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { V(i, j); V(i + 1, j); V(i + 1, j + 1); V(i, j); V(i + 1, j + 1); V(i, j + 1); }
            float r = Mathf.Clamp(mastro * .008f, .008f, .05f); for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6, b = (i + 1) * Mathf.Tau / 6; void W(float t, float y) { var n = new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)); st.SetNormal(n); st.SetUV(default); st.SetUV2(new(0, 1)); st.AddVertex(n * r + Vector3.Up * y); } W(a, 0); W(b, mastro); W(b, 0); W(a, 0); W(a, mastro); W(b, mastro); }
            m = panos[k] = st.Commit(); m.CustomAabb = new(new(-larg, 0, -larg), new(2 * larg, mastro + .2f, 2 * larg)); m.SurfaceSetMaterial(0, pano);
        }
        var x = new MeshInstance3D { Mesh = m, Position = p }; pai.AddChild(x); return x;
    }
    /// Corpo inteiro com ossos (NOME.corpo, feito por Art/escultura.py).
    public sealed class Molde { public Mesh Mesh = null!; public Skin? Skin; public readonly List<string> Nomes = new(); public readonly List<Transform3D> Rest = new(); }
    static readonly Dictionary<string, Molde> moldes = new();
    public static Molde Corpo(string f)
    {
        if (moldes.TryGetValue(f, out var o)) return o; var b = Bytes($"models/{f}.corpo"); int p = 0; int I() { int v = BitConverter.ToInt32(b, p); p += 4; return v; } float F() { float v = BitConverter.ToSingle(b, p); p += 4; return v; } if (I() != 0x4F505243) throw new Exception($"corpo {f} inválido"); int nv = I(), ni = I(), nb = I(); o = new Molde();
        for (int i = 0; i < nb; i++) { int l = I(); o.Nomes.Add(System.Text.Encoding.UTF8.GetString(b, p, l)); p += l; Vector3 V() => new(F(), F(), F()); o.Rest.Add(new Transform3D(new Basis(V(), V(), V()), V())); }
        var d = new float[nv * 19]; Buffer.BlockCopy(b, p, d, 0, nv * 76); p += nv * 76; var ix = new int[ni]; Buffer.BlockCopy(b, p, ix, 0, ni * 4); Vector3[] vs = new Vector3[nv], ns = new Vector3[nv]; var uv = new Vector2[nv]; var co = new Color[nv]; float[] c0 = new float[nv * 3], c1 = new float[nv * 3], we = new float[nv * 4]; var bo = new int[nv * 4];
        for (int i = 0; i < nv; i++) { int q = i * 19; vs[i] = new(d[q], d[q + 1], d[q + 2]); ns[i] = new Vector3(d[q + 3], d[q + 4], d[q + 5]).Normalized(); uv[i] = new(d[q + 6], d[q + 7]); co[i] = new(d[q + 8], d[q + 9], d[q + 10]); for (int k = 0; k < 3; k++) { c0[i * 3 + k] = d[q + k]; c1[i * 3 + k] = d[q + 3 + k]; } for (int k = 0; k < 4; k++) { bo[i * 4 + k] = (int)d[q + 11 + k]; we[i * 4 + k] = d[q + 15 + k] / 255f; } }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = vs; a[(int)Mesh.ArrayType.Normal] = ns; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Color] = co; a[(int)Mesh.ArrayType.Custom0] = c0; a[(int)Mesh.ArrayType.Custom1] = c1; a[(int)Mesh.ArrayType.Index] = ix; if (nb > 0) { a[(int)Mesh.ArrayType.Bones] = bo; a[(int)Mesh.ArrayType.Weights] = we; o.Skin = new Skin(); for (int i = 0; i < nb; i++) o.Skin.AddBind(i, o.Rest[i].AffineInverse()); }
        ulong fl = ((ulong)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift) | ((ulong)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift); var im = new ImporterMesh(); im.AddSurface(Mesh.PrimitiveType.Triangles, a, null, null, Mat("corpo"), f, fl); im.GenerateLods(25, 60, new Godot.Collections.Array()); o.Mesh = im.GetMesh(); return moldes[f] = o;
    }

    /// Os modelos de estúdio (materiais hd_, ver Art/modelos_hd.py) mantêm o acabamento próprio e ganham versões mais leves para longe.
    static ArrayMesh Niveis(Mesh m)
    {
        var im = new ImporterMesh(); for (int i = 0; i < m.GetSurfaceCount(); i++) im.AddSurface(Mesh.PrimitiveType.Triangles, m.SurfaceGetArrays(i), null, null, m.SurfaceGetMaterial(i), m.SurfaceGetMaterial(i).ResourceName);
        im.GenerateLods(25, 60, new Godot.Collections.Array()); return im.GetMesh();
    }
    /// Peças do modelo pelo nome dado no Blender (corpo, arma, coxa…).
    public static List<(string Part, Mesh Mesh)> Model(string f)
    {
        if (models.TryGetValue(f, out var l)) return l;
        var doc = new GltfDocument(); var st = new GltfState(); var err = doc.AppendFromBuffer(Bytes($"models/{f}.glb"), "", st);
        if (err != Error.Ok) throw new Exception($"modelo {f}: {err}");
        var root = doc.GenerateScene(st); l = new();
        void Walk(Node n)
        {
            if (n is MeshInstance3D mi)
            {
                bool hd = false; for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++) { string q = mi.Mesh.SurfaceGetMaterial(i).ResourceName; if (q.StartsWith("hd_")) hd = true; else mi.Mesh.SurfaceSetMaterial(i, Mat(q)); }
                if (hd) mi.Mesh = Niveis(mi.Mesh);
                l.Add((new string(((string)n.Name).TakeWhile(char.IsLetter).ToArray()), mi.Mesh));
            }
            foreach (var c in n.GetChildren()) Walk(c);
        }
        Walk(root); root.Free(); return models[f] = l;
    }
    public static Mesh Part(string f, string p) => Model(f).Find(x => x.Part == p).Mesh ?? throw new Exception($"falta a peça {p} em {f}; há: {string.Join(", ", Model(f).Select(x => x.Part))}");
    public static MeshInstance3D Inst(string f, string p, Node parent, Vector3 pos = default) { var m = new MeshInstance3D { Mesh = Part(f, p), Position = pos }; parent.AddChild(m); return m; }
}
