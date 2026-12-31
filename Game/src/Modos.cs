using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Tabuleiro do modo Colônias no chão: setores tingidos pela cor do recurso, linhas dos lados e barcos nos portos.
public partial class Tabuleiro3D : Node3D
{
    World w = null!; readonly List<StandardMaterial3D> cor = new(); int[] visto = []; float[] brilho = [];
    public static Color CorDe(Res r) => r switch { Res.Food => new(.62f, .92f, .30f), Res.Wood => new(.10f, .62f, .30f), Res.Stone => new(.72f, .78f, .86f), Res.Iron => new(.95f, .46f, .26f), Res.Gold => new(1, .80f, .22f), _ => new(.4f, .4f, .44f) };
    public static Vector2 No((int X, int Y) c) => new((c.X + .5f) * Terreno.T, (c.Y + .5f) * Terreno.T);
    static StandardMaterial3D Mat(Color c, int ordem) => new() { AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = ordem };
    /// Fita que acompanha o relevo entre dois pontos do chão.
    public static ArrayMesh Fita(IEnumerable<(Vector2 A, Vector2 B)> l, float larg, float alt, Vector3 origem = default)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); void V(Vector2 p) { st.SetNormal(Vector3.Up); st.AddVertex(Terreno.Chao(p.X, p.Y) + Vector3.Up * alt - origem); }
        foreach (var (a, b) in l) { var d = (b - a).Normalized(); var n = new Vector2(-d.Y, d.X) * larg / 2; int q = Math.Max(1, (int)(a.DistanceTo(b) / 2)); for (int i = 0; i < q; i++) { Vector2 x = a.Lerp(b, (float)i / q), y = a.Lerp(b, (i + 1f) / q); V(x - n); V(y - n); V(y + n); V(x - n); V(y + n); V(x + n); } }
        return st.Commit();
    }
    public void Montar(World mundo)
    {
        w = mundo; visto = w.UltimaVez.ToArray(); brilho = new float[w.Setores.Count];
        foreach (var s in w.Setores)
        {
            var c = No((s.X, s.Y)); var q = s.Cantos.Select(i => c + (No(w.Cantos[i]) - c) * .965f).ToArray(); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int N = 10; void V(Vector2 p) { st.SetNormal(Vector3.Up); st.AddVertex(Terreno.Chao(p.X, p.Y) + Vector3.Up * .07f); }
            for (int k = 0; k < 6; k++) { Vector2 a = q[k] - c, b = q[(k + 1) % 6] - c; Vector2 At(int i, int j) => c + a * i / N + b * j / N; for (int i = 0; i < N; i++) for (int j = 0; i + j < N; j++) { V(At(i, j)); V(At(i + 1, j)); V(At(i, j + 1)); if (i + j < N - 1) { V(At(i + 1, j)); V(At(i + 1, j + 1)); V(At(i, j + 1)); } } }
            var m = Mat(new(CorDe(s.R), s.Morto ? .30f : .13f), -2); if (s.Morto) m.AlbedoColor = new(.06f, .05f, .07f, .5f); cor.Add(m); AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        AddChild(new MeshInstance3D { Mesh = Fita(w.Lados.Select(l => (No(w.Cantos[l.A]), No(w.Cantos[l.B]))), .5f, .1f), MaterialOverride = Mat(new(.75f, .95f, 1, .5f), -1), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (var p in w.Portos)
        {
            var (m, f) = Cais(p); var d = m; for (int i = 0; i < 40; i++) { d += f * Terreno.T; int x = (int)(d.X / Terreno.T), y = (int)(d.Y / Terreno.T); if (w.Map.In(x, y) && w.Map.Water[y * w.Map.W + x]) break; } d += f * 15; // o barco espera na água, de frente para o porto
            var b = new Node3D { Position = new(d.X, Terreno.Nivel + .1f, d.Y), Rotation = new(0, Mathf.Atan2(f.X, f.Y) + Mathf.Pi, 0) }; AddChild(b); foreach (var (_, me) in Kit.Model("barco")) b.AddChild(new MeshInstance3D { Mesh = me });
            AddChild(new MeshInstance3D { Mesh = Fita([(m, d - f * 13)], 1.6f, .12f), MaterialOverride = Mat(new(1, .82f, .4f, .34f), -1), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }
    /// Meio do lado do porto e a direção do mar.
    public (Vector2 P, Vector2 Fora) Cais(Porto p) { var m = (No(w.Cantos[p.A]) + No(w.Cantos[p.B])) / 2; var c = new Vector2(w.Map.W, w.Map.H) * Terreno.T / 2; var ab = (No(w.Cantos[p.B]) - No(w.Cantos[p.A])).Normalized(); var f = new Vector2(-ab.Y, ab.X); return (m, f.Dot(m - c) < 0 ? -f : f); }
    public override void _Process(double dt)
    {
        for (int i = 0; i < cor.Count; i++)
        {
            var s = w.Setores[i]; if (s.Morto) continue; if (visto[i] != w.UltimaVez[i]) { visto[i] = w.UltimaVez[i]; brilho[i] = 1; } brilho[i] = Mathf.Max(0, brilho[i] - (float)dt * .55f); bool t = Engine.GetProcessFrames() % 10 == 0 ? (tomado[i] = w.Tomado(i)) : tomado[i];
            cor[i].AlbedoColor = t ? new(1, .10f, .08f, .26f + .10f * Mathf.Sin(Time.GetTicksMsec() * .004f)) : new(CorDe(s.R).Lerp(Colors.White, brilho[i] * .4f), .13f + .36f * brilho[i]);
        }
    }
    readonly bool[] tomado = new bool[19];
}

public partial class Visao
{
    /// Estrada entre dois cantos: pista escura com dois filetes na cor da nação.
    void Estrada()
    {
        tipo = 'p'; miolo = new Node3D(); AddChild(miolo); AlturaTotal = 1.2f; Raio = 1.6f; int l = W.LadoDe(E); var c = new Vector2(E.X * M, E.Y * M); Vector2 a = c + new Vector2(0, -20), b = c + new Vector2(0, 20); if (l >= 0) { a = Tabuleiro3D.No(W.Cantos[W.Lados[l].A]); b = Tabuleiro3D.No(W.Cantos[W.Lados[l].B]); }
        var d = (b - a).Normalized(); a += d * 3.2f; b -= d * 3.2f; var n = new Vector2(-d.Y, d.X) * 1.25f; var o = Terreno.Chao(c.X, c.Y); void Peca(IEnumerable<(Vector2, Vector2)> q, float larg, float alt, string mat) => miolo.AddChild(new MeshInstance3D { Mesh = Tabuleiro3D.Fita(q, larg, alt, o), MaterialOverride = Kit.Mat(mat), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Peca([(a, b)], 3.1f, .16f, "dark"); Peca([(a + n, b + n), (a - n, b - n)], .34f, .2f, "luz"); if (!E.Done) Obra();
    }
    /// Metrópole: quatro prédios sobre a mesma praça.
    void Metropole() { foreach (var (m, x, z, g, s) in new[] { ("laboratorio", -2.7f, -2.7f, 0f, .62f), ("alojamento_e3", 3f, -2.9f, 0f, 1f), ("alojamento_e3", -3f, 3f, Mathf.Pi / 2, 1f), ("alojamento", 3f, 3f, 0f, 1f) }) { var n = Kit.Inst(m, "base", miolo!, new(x, 0, z)); n.Rotation = new(0, g, 0); n.Scale = Vector3.One * s; } }
}

/// Telas dos modos Fora de Controle e Colônias: painel do modo, mercado, dicas, ajuda e fim de partida.
public partial class Hud
{
    int modo; PanelContainer painelModo = null!, mercado = null!; Desenho quadro = null!; Button bMercado = null!; VBoxContainer ofertas = null!; Label taxa = null!; Button bBanco = null!; readonly Button[] bDou = new Button[5], bQuero = new Button[5], bPropor = new Button[3]; int dou = 1, quero = 3; string sigMesa = ""; Tabuleiro3D? tab3;
    readonly List<(Rect2 R, Vector2 P)> cliques = new(); static readonly Color[] CorNivel = [new(.4f, 1, .6f), new(1, .86f, .35f), new(1, .56f, .2f), new(1, .24f, .18f)];
    bool Coop => J.P != null && J.W.Modo == World.Controle; bool Colono => J.P != null && J.W.Modo == World.Colonias;

    void CriarModos()
    {
        painelModo = Painel(jogo, Control.LayoutPreset.TopRight, new(280, 0), new(-8, 58)); var v = Coluna(painelModo, 6); quadro = new Desenho { F = QuadroModo, Cada = .15, CustomMinimumSize = new(262, 200) }; v.AddChild(quadro); quadro.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) foreach (var (r, p) in cliques) if (r.HasPoint(b.Position)) { J.Cam.Alvo = p; Tocar("clique"); break; } };
        bMercado = Bot(v, "Mercado (M)", Mercado, 15); bMercado.Icon = Kit.Ico("mercado"); bMercado.ExpandIcon = true; bMercado.CustomMinimumSize = new(0, 34);
        mercado = Painel(jogo, Control.LayoutPreset.TopRight, new(300, 0), new(-296, 58)); mercado.Visible = false; var m = Coluna(mercado, 7); Txt(m, "MERCADO", 14, Ciano);
        void Fila5(string t, Button[] b, Action<int> f) { Txt(m, t, 13, Cinza); var h = Linha(m, 5); for (int i = 0; i < 5; i++) { int n = i, r = (int)World.Bens[i]; b[i] = Bot(h, "", () => { f(n); sigMesa = ""; Tocar("clique"); }, 13); b[i].Icon = Kit.Ico($"rec{r}"); b[i].ExpandIcon = true; b[i].CustomMinimumSize = new(51, 42); b[i].TooltipText = Defs.ResNames[r]; } }
        Fila5("Eu dou", bDou, i => { dou = i; if (quero == i) quero = (i + 1) % 5; }); Fila5("Eu recebo", bQuero, i => { quero = i; if (dou == i) dou = (i + 1) % 5; }); taxa = Txt(m, "", 13); taxa.AutowrapMode = TextServer.AutowrapMode.WordSmart; taxa.CustomMinimumSize = new(276, 0);
        bBanco = Bot(m, "", () => { J.Fila.Add(new(J.Eu, Cmd.Trade, 0, (int)World.Bens[dou], (int)World.Bens[quero])); Tocar("ordem"); }, 15); Txt(m, "Propor aos outros jogadores", 13, Cinza); var p = Linha(m, 5); foreach (var (i, t, q) in new[] { (0, "20 por 20", 11), (1, "40 por 20", 21), (2, "20 por 40", 12) }) { bPropor[i] = Bot(p, t, () => { J.Fila.Add(new(J.Eu, Cmd.Offer, 0, (int)World.Bens[dou], (int)World.Bens[quero], q)); Tocar("ordem"); Aviso("Proposta aberta por 45 segundos"); }, 13); bPropor[i].CustomMinimumSize = new(88, 30); }
        ofertas = Coluna(m, 4);
    }
    void Mercado() { mercado.Visible = !mercado.Visible; sigMesa = ""; }
    void ModoNovo()
    {
        var w = J.W; modo = w.Modo; painelModo.Visible = modo != World.Conquista; mercado.Visible = false; bMercado.Visible = Colono; bUnidades.Visible = !Colono; quadro.CustomMinimumSize = new(262, Coop ? 250 : 92 + 32 * w.Rebel); painelModo.ResetSize(); sigMesa = ""; livresEm = -1; var bens = World.Bens.Select(r => (int)r).ToHashSet();
        for (int i = 0; i < 11; i++) ((Control)rec[i].GetParent()).Visible = !Colono || bens.Contains(i); ((Control)rec[0].GetParent().GetParent().GetParent()).ResetSize(); ((Control)energia.GetParent()).Visible = !Colono;
    }
    /// Chamado quando o mundo é montado.
    public Node3D? Cenario() { if (!Colono) return null; tab3 = new Tabuleiro3D(); tab3.Montar(J.W); return tab3; }

    // ---------- painel ----------
    static string Tempo(int ticks) { int s = Math.Max(0, ticks) / 10; return $"{s / 60}:{s % 60:00}"; }
    void QuadroModo(Control c)
    {
        if (J.P == null || modo == World.Conquista) return; cliques.Clear(); var f = ThemeDB.FallbackFont; void S(string t, float x, float y, int tam, Color cor, bool dir = false) => c.DrawString(f, new(x, y), Idioma.T(t), dir ? HorizontalAlignment.Right : HorizontalAlignment.Left, dir ? c.Size.X - x : -1, tam, cor); if (Coop) Rede(c, S); else Placar(c, S);
    }
    delegate void Escreve(string t, float x, float y, int tam, Color cor, bool dir = false);
    void Rede(Control c, Escreve S)
    {
        var w = J.W; S("FORA DE CONTROLE", 0, 13, 13, Ciano); S($"Surtos {w.Surtos}/{World.MaxSurtos}", 0, 13, 14, w.Surtos >= 6 ? Rubro : w.Surtos >= 3 ? Ouro : Colors.White, true);
        for (int i = 0; i < World.MaxSurtos; i++) { var r = new Rect2(i * 33, 21, 29, 7); c.DrawRect(r, i < w.Surtos ? CorNivel[3] : new(1, 1, 1, .13f)); }
        S("Próxima infecção", 0, 48, 13, Cinza); S(Tempo(w.ProxInfeccao - w.Tick), 0, 48, 14, w.ProxInfeccao - w.Tick < 100 ? Rubro : Colors.White, true); S("Próxima crise", 0, 66, 13, Cinza); S(Tempo(w.ProxCrise - w.Tick), 0, 66, 14, w.ProxCrise - w.Tick < 200 ? Rubro : Colors.White, true);
        for (int k = 0; k < World.Familias; k++)
        {
            float y = 80 + k * 42; c.DrawLine(new(0, y - 3), new(c.Size.X, y - 3), new(.3f, .55f, .62f, .35f)); if (Kit.Ico($"cura{k}") is { } ic) c.DrawTextureRect(ic, new(0, y + 2, 32, 32), false, w.Cura[k] ? Colors.White : new(1, 1, 1, .45f)); S(World.NomesFamilia[k], 40, y + 15, 14, Colors.White);
            if (w.Extinta[k]) S("Extinta", 40, y + 32, 13, Verde); else if (w.Cura[k]) S("Antivírus pronto", 40, y + 32, 13, Verde); else { for (int i = 0; i < World.FragmentosDaCura; i++) c.DrawRect(new(40 + i * 15, y + 23, 12, 8), i < w.Fragmentos[k] ? Ciano : new(1, 1, 1, .15f)); S($"{Math.Min(w.Fragmentos[k], World.FragmentosDaCura)}/{World.FragmentosDaCura}", 118, y + 32, 13, Cinza); }
            for (int j = 0; j < 3; j++) { var e = w.Cidades[3 * k + j]; var r = new Rect2(166 + j * 33, y + 4, 28, 28); int n = Math.Clamp(e.Amount, 0, 3); c.DrawRect(r, new(CorNivel[n], n == 0 ? .16f : .34f)); c.DrawRect(r, CorNivel[n], false, 1.5f); c.DrawString(ThemeDB.FallbackFont, r.Position + new Vector2(0, 20), n == 0 ? "OK" : $"{n}", HorizontalAlignment.Center, 28, n == 0 ? 11 : 16, Colors.White); cliques.Add((r, new(e.X * Visao.M, e.Y * Visao.M))); }
        }
    }
    void Placar(Control c, Escreve S)
    {
        var w = J.W; S("COLÔNIAS", 0, 13, 13, Ciano); S($"Vence quem fizer {World.PontosParaVencer} pontos", 0, 13, 12, Cinza, true); float y = 22;
        foreach (var p in w.P.Where(p => p.Index != w.Rebel).OrderByDescending(p => w.Pontos(p.Index)).ThenBy(p => p.Index))
        {
            int i = p.Index; if (i == J.Eu) c.DrawRect(new(-3, y, c.Size.X + 6, 30), new(.3f, .8f, 1, .13f)); if (Kit.Ico($"nacao{p.Nation}") is { } b) c.DrawTextureRect(b, new(2, y + 6, 27, 18), false); c.DrawRect(new(33, y + 5, 4, 20), Visao.Cor(w, i)); S(p.N.Name, 42, y + 14, 13, i == J.Eu ? Colors.White : new(.8f, .86f, .9f));
            S($"rota {w.Rota[i]}", 42, y + 27, 11, w.DonoRota == i ? Ouro : Cinza); S($"guarda {w.Defesas[i]}", 92, y + 27, 11, w.DonoGuarda == i ? Ouro : Cinza); S($"invenções {w.Invencoes[i]}", 154, y + 27, 11, w.Invencoes[i] > 0 ? Ouro : Cinza); c.DrawString(ThemeDB.FallbackFont, new(0, y + 22), $"{w.Pontos(i)}", HorizontalAlignment.Right, c.Size.X - 2, 20, Colors.White); y += 32;
        }
        S($"Produção em {Tempo(w.ProxCiclo - w.Tick)}, depois:", 0, y + 16, 13, Cinza); y += 24; for (int k = 0; k < 8 && k < w.FilaSetores.Count; k++)
        {
            int s = w.FilaSetores[k]; var q = w.Setores[s]; var r = new Rect2(k * 31 + k / 2 * 5, y, 28, 28); if (r.End.X > c.Size.X + 6) break; bool meu = q.Cantos.Any(a => w.NoCanto(a) is { } b && b.Owner == J.Eu); c.DrawRect(r, new(Tabuleiro3D.CorDe(q.R), k < 2 ? .35f : .16f)); c.DrawRect(r, meu ? Verde : new(1, 1, 1, .25f), false, meu ? 2 : 1); if (Kit.Ico($"rec{(int)q.R}") is { } ic) c.DrawTextureRect(ic, new(r.Position + Vector2.One * 3, new(22, 22)), false, w.Tomado(s) ? new(1, .3f, .3f, .6f) : Colors.White); cliques.Add((r, Tabuleiro3D.No((q.X, q.Y))));
        }
    }
    void AtualizarModo(World w, Player p)
    {
        if (!Colono) return; era.Text = $"{w.Pontos(J.Eu)}/{World.PontosParaVencer} pontos"; int abertas = Enumerable.Range(0, w.Rebel).Count(i => i != J.Eu && w.Mesa[i].Aberta); bMercado.Text = abertas > 0 ? $"Mercado (M): {abertas} na mesa" : "Mercado (M)"; bMercado.Modulate = Enumerable.Range(0, w.Rebel).Any(i => w.PodeAceitar(J.Eu, i)) ? new(1, .95f, .6f) : Colors.White; if (!mercado.Visible) return;
        Res a = World.Bens[dou], b = World.Bens[quero]; int t = w.Taxa(J.Eu, a); taxa.Text = t == 4 ? "O banco pede 4 por 1. Uma colônia num porto melhora a troca." : $"Seu porto troca por {t} para 1."; bBanco.Text = $"Banco: {t * World.Lote} por {World.Lote}"; bBanco.Disabled = p.Res[(int)a] < t * World.Lote; for (int i = 0; i < 3; i++) bPropor[i].Disabled = p.Res[(int)a] < (i == 1 ? 2 : 1) * World.Lote; bPropor[0].GetParent<Control>().Modulate = Colors.White;
        string sig = $"{dou}{quero}|" + string.Join(";", Enumerable.Range(0, w.Rebel).Select(i => { var o = w.Mesa[i]; return o.Aberta ? $"{i},{(int)o.Da},{(int)o.Pede},{o.Qd},{o.Qp},{w.PodeAceitar(J.Eu, i)}" : ""; })); if (sig == sigMesa) return; sigMesa = sig; for (int i = 0; i < 5; i++) foreach (var (x, on) in new[] { (bDou[i], i == dou), (bQuero[i], i == quero) }) { foreach (var s in new[] { "normal", "hover", "pressed" }) x.RemoveThemeStyleboxOverride(s); Marca(x, on); }
        foreach (var c in ofertas.GetChildren()) { ofertas.RemoveChild(c); c.QueueFree(); }
        for (int i = 0; i < w.Rebel; i++)
        {
            var o = w.Mesa[i]; if (!o.Aberta) continue; int n = i; if (ofertas.GetChildCount() == 0) Txt(ofertas, "PROPOSTAS NA MESA", 12, Ciano); var h = Linha(ofertas, 5); Img(h, $"nacao{w.P[i].Nation}", 27, 18); if (i == J.Eu) { Txt(h, "dou", 12, Cinza); Img(h, $"rec{(int)o.Da}", 18); Txt(h, $"{o.Qd * World.Lote}", 13); Txt(h, "por", 12, Cinza); Img(h, $"rec{(int)o.Pede}", 18); Txt(h, $"{o.Qp * World.Lote}", 13); Bot(h, "Retirar", () => J.Fila.Add(new(J.Eu, Cmd.Offer, 0, 0, 0, 0)), 12); continue; }
            Txt(h, "recebo", 12, Cinza); Img(h, $"rec{(int)o.Da}", 18); Txt(h, $"{o.Qd * World.Lote}", 13); Txt(h, "dou", 12, Cinza); Img(h, $"rec{(int)o.Pede}", 18); Txt(h, $"{o.Qp * World.Lote}", 13); var ac = Bot(h, "Aceitar", () => { J.Fila.Add(new(J.Eu, Cmd.Accept, 0, n)); Tocar("ordem"); }, 12); ac.Disabled = !w.PodeAceitar(J.Eu, i);
        }
        mercado.ResetSize();
    }

    // ---------- lugares livres no tabuleiro ----------
    int livresEm = -1; readonly List<int> cantos = new(), lados = new();
    void Livres() { var w = J.W; if (livresEm >= 0 && w.Tick - livresEm < 5 && w.Tick >= livresEm) return; livresEm = w.Tick; cantos.Clear(); lados.Clear(); for (int i = 0; i < w.Cantos.Count; i++) if (w.PodeColonia(J.Eu, i)) cantos.Add(i); for (int i = 0; i < w.Lados.Count; i++) if (w.PodeEstrada(J.Eu, i)) lados.Add(i); }
    /// Perto do mouse, a obra encaixa no canto ou no lado mais próximo.
    public Vector2I? Encaixe(K k, Vector2 g)
    {
        if (!Colono || k is not (K.Colony or K.Road)) return null; var w = J.W; Livres(); Vector2I? m = null; float d = 24; void Ve((int X, int Y) q, int o) { float x = Tabuleiro3D.No(q).DistanceTo(g); if (x < d) { d = x; m = new(q.X - o, q.Y - o); } } if (k == K.Colony) foreach (int c in cantos) Ve(w.Cantos[c], 1); else foreach (int l in lados) Ve(w.MeioDe(l), 0); return m;
    }
    void SobreModo(Control c, Font fonte)
    {
        bool Na(Vector2 p, float alt, out Vector2 q) { var x = Terreno.Chao(p.X, p.Y) + Vector3.Up * alt; q = default; if (J.Cam.IsPositionBehind(x)) return false; q = J.Cam.UnprojectPosition(x); return q.X > -80 && q.Y > -80 && q.X < c.Size.X + 80 && q.Y < c.Size.Y + 80; } void S(Vector2 p, string t, int tam, Color cor) { c.DrawStringOutline(fonte, p + new Vector2(-90, 0), t, HorizontalAlignment.Center, 180, tam, 6, new(0, 0, 0, .8f)); c.DrawString(fonte, p + new Vector2(-90, 0), t, HorizontalAlignment.Center, 180, tam, cor); }
        var w = J.W; if (!Colono) return; for (int i = 0; i < w.Setores.Count; i++)
        {
            var s = w.Setores[i]; if (!Na(Tabuleiro3D.No((s.X, s.Y)), .5f, out var q)) continue; if (s.Morto) { S(q, Idioma.T("Zona morta"), 13, Cinza); continue; } bool vez = w.FilaSetores.Count > 1 && (w.FilaSetores[0] == i || w.FilaSetores[1] == i), t = w.Tomado(i); c.DrawCircle(q, 19, new(.02f, .03f, .05f, .74f)); c.DrawArc(q, 19, 0, Mathf.Tau, 36, t ? Rubro : vez ? Ouro : Tabuleiro3D.CorDe(s.R), vez || t ? 3 : 1.6f, true);
            if (Kit.Ico($"rec{(int)s.R}") is { } ic) c.DrawTextureRect(ic, new(q - Vector2.One * 12, Vector2.One * 24), false); for (int k = 0; k < s.Riqueza; k++) c.DrawCircle(q + new Vector2((k - (s.Riqueza - 1) / 2f) * 11, 28), 4, t ? Rubro : Colors.White); if (t) S(q + new Vector2(0, -26), Idioma.T("TOMADO PELA IA"), 13, Rubro);
        }
        foreach (var p in w.Portos) if (tab3 != null && IsInstanceValid(tab3)) { var (m, f) = tab3.Cais(p); if (!Na(m + f * 7, .5f, out var q)) continue; bool meu = w.NoCanto(p.A) is { } a && a.Owner == J.Eu || w.NoCanto(p.B) is { } b && b.Owner == J.Eu; c.DrawRect(new(q - new Vector2(25, 12), new(50, 24)), new(.02f, .03f, .05f, .74f)); c.DrawRect(new(q - new Vector2(25, 12), new(50, 24)), meu ? Verde : Ouro, false, meu ? 2.5f : 1.2f); if (p.R is { } r && Kit.Ico($"rec{(int)r}") is { } ic) c.DrawTextureRect(ic, new(q + new Vector2(-22, -9), new(18, 18)), false); c.DrawString(fonte, q + new Vector2(p.R == null ? -25 : -5, 5), p.R == null ? "3:1" : "2:1", HorizontalAlignment.Center, p.R == null ? 50 : 28, 14, Colors.White); }
        if (J.Modo != Modo.Construir || J.Construcao is not (K.Colony or K.Road)) return; Livres(); float r0 = 9 + 2 * Mathf.Sin((float)agora * 5); foreach (var g in J.Construcao == K.Colony ? cantos.Select(i => Tabuleiro3D.No(w.Cantos[i])) : lados.Select(i => Tabuleiro3D.No(w.MeioDe(i)))) if (Na(g, .4f, out var q)) { c.DrawCircle(q, r0, new(.3f, 1, .5f, .3f)); c.DrawArc(q, r0, 0, Mathf.Tau, 28, Verde, 2.5f, true); }
    }
    void MiniModo(Control c, Vector2 k)
    {
        var w = J.W; if (Coop) foreach (var (a, b) in World.Rede) { Entity x = w.Cidades[a], y = w.Cidades[b]; int n = Math.Max(x.Amount, y.Amount); c.DrawLine(new Vector2(x.X, x.Y) * Visao.M * k, new Vector2(y.X, y.Y) * Visao.M * k, new(CorNivel[Math.Clamp(n, 0, 3)], .5f), 1.4f); }
        if (!Colono) return; for (int i = 0; i < w.Setores.Count; i++) { var s = w.Setores[i]; var q = s.Cantos.Select(a => Tabuleiro3D.No(w.Cantos[a]) * k).ToArray(); c.DrawColoredPolygon(q, w.Tomado(i) ? new(1, .15f, .1f, .55f) : new(s.Morto ? new(.1f, .1f, .12f) : Tabuleiro3D.CorDe(s.R), .42f)); }
        foreach (var (a, b) in w.Lados) c.DrawLine(Tabuleiro3D.No(w.Cantos[a]) * k, Tabuleiro3D.No(w.Cantos[b]) * k, new(1, 1, 1, .22f), 1); foreach (var b in w.Builds) if (b.T == K.Road && w.LadoDe(b) is >= 0 and var l) c.DrawLine(Tabuleiro3D.No(w.Cantos[w.Lados[l].A]) * k, Tabuleiro3D.No(w.Cantos[w.Lados[l].B]) * k, Visao.Cor(w, b.Owner), 2.6f);
    }

    // ---------- botões e motivos ----------
    List<Acao> AcoesColonias(List<Entity> s)
    {
        var r = new List<Acao>(); var e = s[0]; if (s.Exists(x => x.D.IsWorker)) { foreach (var k in new[] { K.Colony, K.Road }) { var d = Defs.Of(k); r.Add(new(Ico(k), d.Name, d.Info, J.Meu.Cost(k), () => Falta(k) ?? Lugar(k), () => J.Preparar(k))); } r.Add(new("parar", "Parar", "", null, () => null, J.Parar)); return r; } if (!e.D.IsBuilding || e.T == K.Road) { if (e.D.IsUnit) { r.Add(new("atacar", "Avançar atacando", "Vai até o ponto e enfrenta quem aparecer. O botão direito no chão faz o mesmo; clique duplo corre sem atirar.", null, () => null, () => { J.Cancelar(); J.Modo = Modo.Atacar; })); r.Add(new("parar", "Parar", "Fica onde está e atira em quem chegar perto.", null, () => null, J.Parar)); } return r; }
        void P(int q, string ico, string nome, string info) => r.Add(new(ico, nome, info, J.Meu.ItemCost(q), () => Falta(q, e), () => J.Pedir(e, q), q)); P((int)K.Worker, Ico(K.Worker), "Operário", "Constrói colônias e estradas."); P((int)K.Rifle, Ico(K.Rifle), Defs.Of(K.Rifle).Name, "Liberta setores tomados pela IA. Cada robô derrubado conta para a melhor guarda.");
        if (e.T == K.Colony) P(Tech.Metropole, Ico(K.Metropolis), "Promover a metrópole", "Passa a valer 2 pontos e recebe em dobro dos setores vizinhos."); P(Tech.Invencao, "invencao", "Invenção", $"Vale 1 ponto. Cada nação pode criar até {World.MaxInvencoes}."); return r;
    }
    string? Lugar(K k) { Livres(); return k == K.Colony ? cantos.Count > 0 ? null : "Nenhum canto livre ao alcance: estenda a estrada" : lados.Count > 0 ? null : "Nenhum lugar livre para estrada"; }
    string? FaltaModo(int q, Entity b)
    {
        if (q < Tech.Cura) return null; var w = J.W; if (q < Tech.Metropole) { int f = q - Tech.Cura; return w.Cura[f] ? "Antivírus já criado" : w.Builds.Exists(x => x.Queue.Contains(q)) ? "Já está em andamento" : w.Fragmentos[f] < World.FragmentosDaCura ? $"Fragmentos: {w.Fragmentos[f]}/{World.FragmentosDaCura}. Limpe cidades de {World.NomesFamilia[f]}" : null; }
        return q == Tech.Invencao && w.Invencoes[J.Eu] >= World.MaxInvencoes ? "Você já criou todas as invenções" : null;
    }
    void Antivirus(Action<int, string, string, string> P) { for (int f = 0; f < World.Familias; f++) if (!J.W.Cura[f]) P(Tech.Cura + f, $"cura{f}", $"Antivírus: {World.NomesFamilia[f]}", $"Precisa de {World.FragmentosDaCura} fragmentos desta família. Depois, limpar as cidades dela leva metade do tempo. Os quatro antivírus vencem a partida."); }
    static string IcoFila(int q) => Receita.De(q) is { } rc ? rc.Ico : q >= Tech.Cura && q < Tech.Metropole ? $"cura{q - Tech.Cura}" : q == Tech.Metropole ? "bastiao_e1" : q == Tech.Invencao ? "invencao" : new[] { "era", "arma", "escudo", "coleta", "chave" }[q - 100];
    string TextoCidade(Entity e) { int i = J.W.Cidades.IndexOf(e); if (i < 0) return ""; int f = World.FamiliaDe(i); return (e.Amount == 0 ? "Cidade limpa." : $"Infecção nível {e.Amount} de 3. Mande soldados com o botão direito para limpar.") + $"\nVizinhas: {string.Join(", ", World.Rede.Where(r => r.A == i || r.B == i).Select(r => World.NomeCidade(r.A == i ? r.B : r.A)))}." + (J.W.Cura[f] ? "\nCom o antivírus, a limpeza leva metade do tempo." : ""); }
    string TextoColonia(Entity b) { var w = J.W; int c = w.CantoDe(b); return c < 0 ? "" : "\nRecebe: " + string.Join(", ", w.Vizinhos(c).Where(s => !w.Setores[s].Morto).Select(s => $"{Defs.ResNames[(int)w.Setores[s].R].ToLower()} {w.Setores[s].Riqueza}x")) + "."; }
    public bool Alarme(string t) => t.StartsWith("Infecção") || t.StartsWith("SURTO") || t.StartsWith("CRISE") || t.StartsWith("IA rebelde");

    // ---------- dicas ----------
    /// Verdadeiro quando o modo já tem a sua dica e o guia comum não precisa falar.
    bool PassosModo(World w, Player p)
    {
        string dir = Jogo.Toque ? "toque" : "clique com o botão direito"; if (Coop)
        {
            if (treinados.Count < 4 && w.Tick < 6000 && w.Cura.All(x => !x)) return false; for (int f = 0; f < World.Familias; f++) if (!w.Cura[f] && w.Fragmentos[f] >= World.FragmentosDaCura) { Dica = w.Builds.Exists(b => b.Queue.Contains(Tech.Cura + f)) ? $"Antivírus de {World.NomesFamilia[f]} em produção. Proteja o centro de comando." : $"Antivírus de {World.NomesFamilia[f]} liberado: pesquise no centro de comando."; return true; }
            if (w.Fragmentos.Sum() == 0) { Dica = $"Leve os soldados até uma cidade infectada e {dir} nela. Cada nível limpo dá 1 fragmento de antivírus."; return true; } int m = Enumerable.Range(0, World.Familias).Where(f => !w.Cura[f]).DefaultIfEmpty(0).MaxBy(f => w.Fragmentos[f]); Dica = $"Limpe cidades de {World.NomesFamilia[m]}: faltam {World.FragmentosDaCura - w.Fragmentos[m]} fragmentos. Uma cidade no nível 3 que piora causa um surto."; return true;
        }
        if (!Colono) return false; Livres(); bool Pode(int[] c) => p.Can(c); var minhas = w.Builds.Where(b => b.Owner == J.Eu && b.T is K.Colony or K.Metropolis).ToList(); bool tomado = w.Setores.Where((s, i) => w.Tomado(i)).Any(s => s.Cantos.Any(c => minhas.Exists(b => w.CantoDe(b) == c)));
        Dica = w.Builds.Exists(b => b.Owner == J.Eu && !b.Done) ? "Obra em andamento." : tomado ? "A IA tomou um setor seu e ele parou de produzir. Mande soldados para lá." : cantos.Count > 0 && Pode(p.Cost(K.Colony)) ? "Dá para fundar uma colônia: escolha um operário e Colônia. Os cantos livres piscam em verde." : minhas.Exists(b => b.T == K.Colony && b.Done) && Pode(p.ItemCost(Tech.Metropole)) ? "Escolha uma colônia e promova a metrópole: 2 pontos e produção em dobro." : cantos.Count == 0 && lados.Count > 0 && Pode(p.Cost(K.Road)) ? "Construa uma estrada para alcançar um canto novo." : w.Tick < 500 ? "Suas colônias recebem sozinhas quando um setor vizinho aparece na fila, à direita. Os pontos brancos mostram quantas vezes ele vem por volta." : "Falta algum recurso? Troque no Mercado com o banco ou com os outros."; return true;
    }

    // ---------- menus ----------
    static readonly string[] FotoModo = ["bastiao", "cura3", "alojamento_e3"];
    static readonly (string T, string I, string D)[] TextoModo = [("CONQUISTA", "Você contra as outras nações. Construa a base, avance de era e destrua os centros de comando inimigos.", "1 a 4 jogadores"), ("FORA DE CONTROLE", "Todos juntos contra a IA rebelde. Ela infecta cidades e se espalha pela rede. Criem os quatro antivírus antes do oitavo surto.", "1 a 4 jogadores no mesmo time, 15 a 30 min"), ("COLÔNIAS", "Corrida por 10 pontos num tabuleiro de setores. Funde colônias, abra estradas e negocie. A produção segue uma fila à vista de todos.", "1 a 4 jogadores, 15 a 25 min")];
    public void EscolherModo()
    {
        var v = Tela("ESCOLHA O MODO DE JOGO", "", Ciano, true, 36); var h = Linha(v, 14); h.Alignment = BoxContainer.AlignmentMode.Center; for (int i = 0; i < 3; i++)
        {
            int n = i; var b = Bot(h, "", () => { modoNovo = n; Nova(); }); b.CustomMinimumSize = new(340, 330); Marca(b, n == modoNovo); var c = Coluna(b, 10); c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize, 16); var im = Img(c, FotoModo[i], 120, 120); im.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; Txt(c, TextoModo[i].T, 22, Ciano).HorizontalAlignment = HorizontalAlignment.Center; foreach (var (t, s, cor) in new[] { (TextoModo[i].I, 15, new Color(.9f, .94f, .96f)), (TextoModo[i].D, 13, Ouro) }) { var l = Txt(c, t, s, cor); l.HorizontalAlignment = HorizontalAlignment.Center; l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(300, 0); }
        }
        Op(v, "Voltar", Menu, 200);
    }
    int modoNovo; static (string, string)[] Modos3 => TextoModo.Select(t => (World.NomesModo[Array.IndexOf(TextoModo, t)], "")).ToArray();
    public void AjudaModos(Action volta)
    {
        var v = Tela("MODOS DE JOGO", "", Ciano, true, 36); var h = Linha(v, 26); void Bloco(string t, string x) { var c = Coluna(h, 6); Txt(c, t, 17, Ciano); var l = Txt(c, x, 15); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(370, 0); }
        Bloco("CONQUISTA", "O modo clássico. Vence quem destruir o centro de comando dos outros."); Bloco("FORA DE CONTROLE", "Todas as nações são aliadas e enxergam juntas.\nA IA tem quatro famílias, com três cidades cada.\nDe tempos em tempos uma cidade piora, do nível 1 ao 3.\nSe já estava no 3, acontece um surto: as vizinhas pioram e uma tropa ataca a base mais próxima.\nSoldados na cerca limpam a cidade. Cada nível limpo dá 1 fragmento ao time.\nCom 5 fragmentos de uma família, o centro de comando pesquisa o antivírus dela.\nA família com antivírus e as três cidades limpas é extinta.\nVitória: quatro antivírus. Derrota: oito surtos ou todas as bases destruídas."); Bloco("COLÔNIAS", "Ninguém ataca ninguém: vence quem fizer 10 pontos.\nColônia vale 1, metrópole vale 2, cada invenção vale 1.\nMaior rota, a partir de 5 estradas: 2 pontos.\nMelhor guarda, a partir de 5 robôs derrubados: 2 pontos.\nColônias ficam nos cantos dos setores, ligadas às suas estradas e nunca em cantos vizinhos.\nA fila à direita mostra quais setores produzem a seguir.\nTroque com o banco, com os portos ou com os outros jogadores.\nA IA rebelde toma setores: eles param até alguém derrotar os robôs."); Op(v, "Voltar", () => Ajuda(volta));
    }
    void TabelaFim(GridContainer t)
    {
        var w = J.W; string[] cab = Colono ? ["", "Nação", "Pontos", "Rota", "Guarda", "Invenções"] : ["", "Nação", "Era", "Abates", "Perdas", "Cidades limpas"]; foreach (var x in cab) Txt(t, x, 15, Ciano); foreach (var p in w.P) { if (p.Index == w.Rebel) continue; int i = p.Index; Img(t, $"nacao{p.Nation}", 42, 28); foreach (var x in Colono ? new[] { p.N.Name, $"{w.Pontos(i)}", $"{w.Rota[i]}", $"{w.Defesas[i]}", $"{w.Invencoes[i]}" } : [p.N.Name, $"{p.Era + 1}", $"{p.Killed}", $"{p.Lost}", $"{p.Rescued}"]) Txt(t, x, 17, i == J.Eu ? Colors.White : Cinza); }
    }
    string TextoFim(bool g) { var w = J.W; return Coop ? g ? "Os quatro antivírus funcionaram. A IA voltou ao controle." : w.Over ? w.Surtos >= World.MaxSurtos ? "Foram surtos demais. A IA tomou a rede." : "Todas as bases caíram. A IA tomou a rede." : "Seu centro de comando caiu, mas os aliados continuam lutando." : g ? "Sua rede de colônias chegou primeiro aos 10 pontos." : w.Winner >= 0 && w.Winner < w.P.Length ? $"{w.P[w.Winner].N.Name} chegou primeiro aos 10 pontos." : ""; }
}
