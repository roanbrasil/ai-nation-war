using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Clipe do jogo, filmado no próprio motor: AINW_TESTE=filme[:cena] com --write-movie arquivo.avi --fixed-fps 30
public partial class Filme : Node
{
    public Jogo J = null!; Camera3D cam = null!; Label txt = null!, sub = null!; ColorRect preto = null!; CanvasLayer cl = null!; float tremor; int so = -1; const float F = 1 / 30f;
    public override void _Ready() { ProcessPriority = 100; _ = Rodar(); }
    async Task Q() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Rodar()
    {
        try
        {
            var a = OS.GetEnvironment("AINW_TESTE").Split(':'); if (a.Length > 1) so = int.Parse(a[1]); Jogo.Leve = false; GetViewport().Msaa3D = Viewport.Msaa.Msaa4X; cam = new Camera3D { Near = .15f, Far = 700, Attributes = new CameraAttributesPractical { DofBlurFarEnabled = true, DofBlurFarDistance = 48, DofBlurFarTransition = 40, DofBlurAmount = .06f } };
            AddChild(cam); cl = new CanvasLayer { Layer = 50 }; AddChild(cl); preto = new ColorRect { Color = Colors.Black }; cl.AddChild(preto); preto.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); foreach (int i in new[] { 0, 1 }) { var b = new ColorRect { Color = Colors.Black }; cl.AddChild(b); b.SetAnchorsAndOffsetsPreset(i == 0 ? Control.LayoutPreset.TopWide : Control.LayoutPreset.BottomWide); if (i == 0) b.OffsetBottom = 88; else b.OffsetTop = -88; }
            txt = Rot(72, -232, Colors.White); sub = Rot(34, -142, new(.55f, .92f, 1)); var cenas = new Func<Task>[] { Abertura, Cresce, Maquinas, ArMar, Batalha, Invade, Mundos, Usina, Fim }; for (int i = 0; i < cenas.Length; i++) if (so < 0 || so == i) await cenas[i](); GD.Print("FIM");
        }
        catch (Exception e) { GD.PrintErr("ERRO ", e); } GetTree().Quit();
    }
    Label Rot(int s, int y, Color c) { var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, Modulate = new(1, 1, 1, 0) }; l.AddThemeFontSizeOverride("font_size", s); l.AddThemeColorOverride("font_color", c); l.AddThemeColorOverride("font_outline_color", new(0, 0, 0, .75f)); l.AddThemeConstantOverride("outline_size", 10); cl.AddChild(l); l.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide); l.OffsetTop = y; l.OffsetBottom = y + 50; return l; }

    World W => J.W; void Mundo(uint sem, int planeta, int[] n, bool bots = false) { J.Abrir(new Partida(Partida.Comeco(sem, planeta, 2, n, bots ? 0 : n.Length, 0))); J.Espectador = true; J.Nev.Ligada = false; J.Hud.EmJogo(); J.Hud.Visible = false; J.Rodando = true; J.Velocidade = 1; J.Cam.Livre = false; J.Nev.Visible = false; foreach (var p in W.P) { p.Era = 3; for (int i = 0; i < 11; i++) p.Res[i] = 900; } cam.MakeCurrent(); tremor = 0; }
    static Vector3 V(float tx, float ty, float h) => new(tx * 3, h, ty * 3);
    /// Área limpa mais perto do ponto pedido.
    Vector2I Clareira(int cx, int cy, int w, int h) { for (int r = 0; r < 50; r++) for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++) { if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != r) continue; bool ok = true; for (int j = y; j < y + h && ok; j++) for (int i = x; i < x + w; i++) if (!W.Map.Pass(i, j, Layer.Ground, 0)) { ok = false; break; } if (ok) return new(x, y); } return new(cx, cy); }
    Entity Poe(int lado, K k, int x, int y, float giro = 99) { var e = W.Add(lado, k, x, y); if (giro < 90) giros[e.Id] = giro; return e; } readonly Dictionary<int, float> giros = new();
    void Pronto() { J.Adiantar(W.Tick + 1); foreach (var (i, g) in giros) if (J.V.TryGetValue(i, out var v)) v.Giro = g; giros.Clear(); } void Ordem(Entity e, int x, int y, Cmd c = Cmd.March) => J.Fila.Add(new(e.Owner, c, e.Id, x, y));
    Vector3 Meio(IEnumerable<Entity> l) { var q = l.Where(e => J.V.ContainsKey(e.Id)).Select(e => J.V[e.Id].Pos).ToList(); if (q.Count == 0) return ult; var m = q.Aggregate((a, b) => a + b) / q.Count; return ult = new(m.X, 0, m.Y); } Vector3 ult;
    /// Um plano: a câmera segue f(k), k de 0 a 1.
    async Task Plano(float dur, Func<float, (Vector3 P, Vector3 A, float Fov)> f, string t = "", string s = "", float entra = .35f, float sai = .35f, Action<float>? faz = null)
    {
        txt.Text = t; sub.Text = s; int n = (int)(dur / F); for (int i = 0; i < n; i++) { float q = i * F, k = q / dur; faz?.Invoke(q); var (p, a, fov) = f(k); tremor *= .92f; var tr = new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * tremor; p.Y = Mathf.Max(p.Y, Terreno.Altura(p.X, p.Z) + .5f); cam.LookAtFromPosition(p + tr, a + tr * .5f, Vector3.Up); cam.Fov = fov; J.Cam.Alvo = new(a.X, a.Z); J.Cam.Pular(); cam.MakeCurrent(); float al = Mathf.Clamp(Mathf.Min((q - .25f) * 3, (dur - q - .15f) * 4), 0, 1); txt.Modulate = sub.Modulate = new(1, 1, 1, al); preto.Color = new(0, 0, 0, 1 - Mathf.Clamp(Mathf.Min(entra > 0 ? q / entra : 1, sai > 0 ? (dur - q) / sai : 1), 0, 1)); await Q(); }
    }
    static float S(float k) => Mathf.SmoothStep(0f, 1f, k);

    async Task Abertura()
    {
        Mundo(1, 0, [0, 6]); var h = J.Base!; var c = V(h.Cx, h.Cy, 0); Pronto(); foreach (var u in W.Units.Where(u => u.Owner == 0)) Ordem(u, h.Cx + 9, h.Cy - 1, Cmd.Move);
        await Plano(5.5f, k => (c + new Vector3(24 - 5 * k, 3 + 3.5f * S(k), 9 - 13 * k), c + new Vector3(3, 3.4f, 0), 38), "Tudo começa com três pessoas", "", 1.4f);
    }
    async Task Cresce()
    {
        Mundo(1, 0, [0, 6], true); foreach (var p in W.P) { p.Era = 0; for (int i = 0; i < 11; i++) p.Res[i] = i < 4 ? 400 : 0; } var h = J.Base!; var c = V(h.Cx, h.Cy, 0); J.Velocidade = 1; J.Rodando = false;
        await Plano(7f, k => (c + new Vector3(Mathf.Sin(.5f + k * 1.1f) * 62, 40 - 4 * k, Mathf.Cos(.5f + k * 1.1f) * 62), c + new Vector3(4, 0, -3), 36), "Construa uma nação", "Comida, ferro, petróleo, silício e, acima de tudo, energia", .3f, .3f, _ => { for (int i = 0; i < 62 && W.Builds.Exists(b => b.T == K.Hq && b.Owner == 0); i++) J.Avancar1(i == 61); });
    }
    async Task Maquinas()
    {
        Mundo(1, 0, [0, 6]); var q = Clareira(34, 74, 26, 9); var l = new List<Entity>(); for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) l.Add(Poe(0, K.Humanoid, q.X + 8 + i, q.Y + 1 + j * 2 + i % 2, Mathf.Pi / 2)); for (int j = 0; j < 2; j++) l.Add(Poe(0, K.HeavyBot, q.X + 5, q.Y + 2 + j * 4, Mathf.Pi / 2)); for (int j = 0; j < 3; j++) l.Add(Poe(0, K.Dog, q.X + 14, q.Y + 1 + j * 2, Mathf.Pi / 2)); for (int j = 0; j < 2; j++) l.Add(Poe(0, K.Spider, q.X + 2, q.Y + 2 + j * 4, Mathf.Pi / 2)); Pronto(); foreach (var e in l) Ordem(e, q.X + 40, e.Cy, Cmd.Move); await Q();
        var hum = l.Take(15).ToList(); await Plano(4.2f, k => { var m = Meio(hum); return (m + new Vector3(13 - 2 * k, 1.5f, 7.5f - 5 * k), m + new Vector3(0, 1.7f, 0), 34); }, "Crie máquinas que pensam", "", .3f, 0);
        await Plano(3.2f, k => { var m = Meio(l.Skip(15).Take(2)); return (m + new Vector3(9, 1.1f + k, -7 + 4 * k), m + new Vector3(0, 2.6f, 0), 40); }, "", "", 0, .3f);
    }
    async Task ArMar()
    {
        Mundo(1, 0, [1, 7]); int c = W.Map.W / 2; bool Ag(int x, int y) => W.Map.Pass(x, y, Layer.Water, 0); var l = new List<Entity>(); int y0 = c + 11; while (!Ag(c - 6, y0)) y0--; y0 = Math.Min(y0, c + 11); for (int i = 0; i < 3; i++) if (Ag(c - 6 + i * 4, y0 - i % 2 * 2)) l.Add(Poe(0, i == 1 ? K.Destroyer : i == 0 ? K.Destroyer : K.Patrol, c - 6 + i * 4, y0 - i % 2 * 2, Mathf.Pi / 2)); var ar = new List<Entity>(); for (int i = 0; i < 5; i++) ar.Add(Poe(0, i < 3 ? K.Gunship : K.Fighter, c - 14 - i * 2 - (i > 2 ? 8 : 0), c + 7 + (i * 2 - 4), Mathf.Pi / 2)); Pronto(); foreach (var e in l) Ordem(e, c + 13, c + 4, Cmd.Move); foreach (var e in ar) Ordem(e, c + 40, e.Cy, Cmd.Move); await Q();
        await Plano(4.4f, k => { var m = Meio(l.Take(2)); return (m + new Vector3(16 - 6 * k, 3.2f, 13), m + new Vector3(-1, 3.4f, 0), 42); }, "Domine o mar e o ar", "", .3f, 0); await Plano(3.4f, k => { var m = Meio(ar.Take(3)); return (m + new Vector3(15 - 8 * k, 11.5f, 11 - 3 * k), m + new Vector3(0, 9.2f, 0), 40); }, "", "", 0, .3f);
    }
    (List<Entity> A, List<Entity> B, Vector2I Q) Frente(uint sem, int planeta, int na, int nb, int n = 1)
    {
        Mundo(sem, planeta, [na, nb]); var q = Clareira(36, 72, 24, 12); var r = new[] { new List<Entity>(), new List<Entity>() }; var t = new[] { K.Rifle, K.Humanoid, K.Rocket, K.Humanoid, K.Rifle, K.Tank, K.Spider, K.Tank, K.HeavyBot }; foreach (int s in new[] { 0, 1 }) { int x0 = s == 0 ? q.X + 3 : q.X + 20, d = s == 0 ? -1 : 1; for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) r[s].Add(Poe(s, t[(i + j) % 5], x0 - d * (2 - j), q.Y + 1 + i * 2, s == 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2)); for (int i = 0; i < 4; i++) r[s].Add(Poe(s, t[5 + i], x0 + d * 1, q.Y + 1 + i * 3, s == 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2)); r[s].Add(Poe(s, K.Gunship, x0 + d * 3, q.Y + 5, s == 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2)); }
        Pronto(); foreach (int s in new[] { 0, 1 }) foreach (var e in r[s]) Ordem(e, s == 0 ? q.X + 17 : q.X + 6, e.Cy); return (r[0], r[1], q);
    }
    async Task Batalha()
    {
        var (a, b, q) = Frente(1, 0, 0, 2); await Q(); var m = V(q.X + 12, q.Y + 6, 0); for (int i = 0; i < 25; i++) await Q0();
        await Plano(4.0f, k => { var p = Meio(a); return (p + new Vector3(-15, 6.5f - 2 * k, 2 - 5 * k), p + new Vector3(12, 1.2f, 0), 46); }, "Oito nações", "", .2f, 0); await Plano(3.6f, k => (m + new Vector3(Mathf.Sin(2.6f + k * .5f) * 27, 9 - 2 * k, Mathf.Cos(2.6f + k * .5f) * 27), m + new Vector3(0, 1.5f, 0), 40), "Nenhuma trégua", "", 0, 0); await Plano(3.4f, k => { var p = Meio(b.Where(e => W.Get(e.Id) != null)); return (p + new Vector3(12 - 2 * k, 2.2f, 8), p + new Vector3(-6, 1.8f, 0), 44); }, "", "", 0, .3f);
    }
    async Task Q0() { preto.Color = Colors.Black; txt.Modulate = sub.Modulate = new(1, 1, 1, 0); await Q(); }
    async Task Invade()
    {
        Mundo(1, 0, [3, 2]); var q = Clareira(36, 72, 16, 9); var t = Poe(1, K.HeavyBot, q.X + 8, q.Y + 4, .5f); var am = new List<Entity>(); for (int i = 0; i < 4; i++) am.Add(Poe(1, K.Humanoid, q.X + 5 + i * 2, q.Y + 1, .3f)); Pronto(); J.Rodando = false; foreach (var e in am.Append(t)) e.Order = Order.Idle; bool foi = false; var c = V(t.Cx + .5f, t.Cy + .5f, 2.4f);
        await Plano(4.4f, k => (c + new Vector3(Mathf.Sin(-.3f + k * .9f) * (12 - 2.5f * k), -.6f + k, Mathf.Cos(-.3f + k * .9f) * (12 - 2.5f * k)), c + new Vector3(0, .5f, 0), 40), "Invada as máquinas do inimigo", "AI Security: ataque, defesa e firewall", .3f, .3f, s => { if (s > 1.7f && !foi) { foi = true; t.Owner = 0; tremor = .25f; J.Fx.Invasao(J.V[t.Id].Centro - Vector3.Up * 2, Visao.Cor(W, 0)); J.V[t.Id].Atualizar(0, 1, null); } });
    }
    async Task Mundos()
    {
        foreach (var (p, sem, t) in new[] { (1, 3u, "Marte"), (2, 5u, "Europa"), (3, 7u, "Vulcânia") }) { Mundo(sem, p, [p, p + 3], true); foreach (var x in W.P) x.Era = 1; J.Adiantar(5200); var h = J.Base; var c = h == null ? V(56, 56, 0) : V(h.Cx, h.Cy, 0); J.Rodando = true; int d = c.X < 168 ? 1 : -1; await Plano(2.5f, k => (c + new Vector3((-30 + 8 * k) * d, 13 - 2 * k, (18 + 5 * k) * d), c + new Vector3(8 * d, 1.5f, -5 * d), 42), t, p == 1 ? "Quatro planetas" : "", .15f, .15f); }
    }
    async Task Usina()
    {
        Mundo(1, 0, [1, 6]); var q = Clareira(38, 70, 18, 14); var n = Poe(1, K.Nuclear, q.X + 7, q.Y + 5); n.Amount = 1; Poe(1, K.House, q.X + 3, q.Y + 3); Poe(1, K.House, q.X + 13, q.Y + 9); Poe(1, K.Depot, q.X + 12, q.Y + 3); Poe(1, K.Wind, q.X + 5, q.Y + 11); var g = new List<Entity>(); for (int i = 0; i < 3; i++) g.Add(Poe(0, K.Gunship, q.X - 8, q.Y + 4 + i * 3, Mathf.Pi / 2)); n.Hp = 420; Pronto(); foreach (var e in g) J.Fila.Add(new(0, Cmd.Attack, e.Id, n.Id)); var c = V(q.X + 9, q.Y + 7, 0); bool foi = false;
        await Plano(8.4f, k => (c + new Vector3(-34 + 6 * k, 6 + 9 * S(k), 40 + 14 * S(k)), c + new Vector3(-2, 6 + 7 * S(k), 0), 44), "Toda energia tem um preço", "", .3f, 1.2f, s => { if (s > 3.4f && W.Get(n.Id) != null) n.Hp = Math.Min(n.Hp, 1); if (!foi && W.Get(n.Id) == null) { foi = true; tremor = 2.4f; } });
    }
    async Task Fim()
    {
        J.Rodando = false; txt.AddThemeFontSizeOverride("font_size", 130); txt.AddThemeColorOverride("font_color", new(.45f, .9f, 1)); txt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop); txt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide); txt.OffsetTop = -120; txt.OffsetBottom = 40; sub.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide); sub.OffsetTop = 60; sub.OffsetBottom = 110; txt.Text = "AI NATION WAR"; sub.Text = "Escolha sua nação"; for (int i = 0; i < 135; i++) { preto.Color = Colors.Black; float q = i * F, al = Mathf.Clamp(Mathf.Min(q * 1.4f, (4.5f - q) * 1.6f), 0, 1); txt.Modulate = new(1, 1, 1, al); sub.Modulate = new(1, 1, 1, Mathf.Clamp(Mathf.Min((q - 1) * 1.6f, (4.5f - q) * 1.6f), 0, 1)); await Q(); }
    }
}
