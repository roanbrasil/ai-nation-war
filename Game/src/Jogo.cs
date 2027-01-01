using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
public enum Modo { Nada, Construir, Atacar, Invadir, Descer, Reparar }
/// Liga as regras à tela: relógio, rede, seleção e ordens por mouse, teclado ou toque.
public partial class Jogo : Node3D
{
    public Partida P = null!; public World W => P.W; public int Eu; public Player Meu => W.P[Eu];
    public readonly Dictionary<int, Visao> V = new(); public readonly List<int> Sel = new(); public CameraRts Cam = null!; public Efeitos Fx = null!; public Hud Hud = null!; public Terreno Ter = null!; public Nevoa Nev = null!; Node3D mundo = null!;
    public List<Command> Fila = new(); double acum, desdeTick; public bool Rodando, Pausado, Vitrine, Espectador; public int Velocidade = 1; readonly Dictionary<int, List<int>> grupos = new(); double ultAlerta = -99, ultAuto; public double UltCombate = -99; public Musica Som = null!; readonly Dictionary<int, int> donos = new();
    public Cliente? Rede; readonly Queue<string> linhas = new(); int atraso; public Servidor? Sala;
    public Modo Modo; public K Construcao; Node3D? fantasma; bool fantasmaOk; Vector2I? muroDe; readonly List<(int X, int Y)> muro = new(); readonly List<Node3D> fantMuro = new();
    public Vector2? Caixa; public Vector2 Pressao; bool apertado, arrastando; double ultDir = -9, ultClique = -9; public static bool Leve; public static bool Toque; public bool ToqueCaixa; readonly Dictionary<int, Vector2> dedos = new(); bool pinca;
    static string Teste => OS.GetEnvironment("AINW_TESTE"); static double Agora => Time.GetTicksMsec() / 1000.0;

    public override void _Ready() { try { Iniciar(); } catch (Exception e) when (Teste != "") { GD.PrintErr("ERRO ", e); GetTree().Quit(1); } }
    void Iniciar()
    {
        Opcoes.Ler(); Toque = OS.HasFeature("mobile") || OS.GetEnvironment("AINW_TOQUE") == "1"; if (Teste == "" && !OS.HasFeature("mobile")) GetWindow().Mode = Window.ModeEnum.Maximized; if (Toque) GetWindow().ContentScaleFactor = 1.3f; Opcoes.Aplicar(this); if (OS.GetEnvironment("AINW_LEVE") == "1") Leve = true;
        var m = new AudioStreamPlayer { Stream = Kit.Snd("ambiente"), VolumeDb = -22, Bus = "Musica" }; ((AudioStreamWav)m.Stream).LoopMode = AudioStreamWav.LoopModeEnum.Forward; ((AudioStreamWav)m.Stream).LoopEnd = 32 * 44100; AddChild(m); m.Play(); AddChild(Som = new Musica { J = this });
        Hud = new Hud { J = this }; AddChild(Hud); if (Teste.StartsWith("filme")) AddChild(new Filme { J = this }); else if (Teste != "") AddChild(new Autoteste { J = this }); else AbrirVitrine();
    }
    /// Batalha do computador contra ele mesmo atrás do menu.
    public void AbrirVitrine()
    {
        var g = new RandomNumberGenerator(); g.Randomize(); int planeta = g.RandiRange(0, 1); Abrir(new Partida(Partida.Comeco((uint)g.RandiRange(1, 300), planeta, 2, [g.RandiRange(0, 3), 4 + g.RandiRange(0, 3)], 0, 0))); Vitrine = true; Nev.Ligada = false; Adiantar(5200); Cam.Livre = false; Cam.Zoom = 40; Cam.Alvo = V.Values.First(v => v.E.T == K.Hq).Pos; Cam.Pular(); Rodando = true; Hud.Menu();
    }
    public void Abrir(Partida p)
    {
        mundo?.QueueFree(); V.Clear(); Sel.Clear(); Fila.Clear(); grupos.Clear(); donos.Clear(); linhas.Clear(); acum = desdeTick = 0; ultAuto = 0; Modo = Modo.Nada; fantasma = null; fantMuro.Clear(); Vitrine = Espectador = Pausado = false; atraso = 0; Velocidade = 1; P = p; Eu = p.Me; UltCombate = -99; Som.Comecou();
        mundo = new Node3D(); AddChild(mundo); Ter = new Terreno(); mundo.AddChild(Ter); Fx = Visao.Fx = new Efeitos(); mundo.AddChild(Fx); if (W.Tick == 0) W.Step([]); Ter.Montar(W, int.Parse(p.Inicio.Split('|')[2]), Leve); Cam = new CameraRts { Limite = new(W.Map.W * Terreno.T, W.Map.H * Terreno.T), Borda = Opcoes.Borda && !Toque }; mundo.AddChild(Cam); Cam.MakeCurrent(); Opcoes.Lente(Cam); if (W.Modo == World.Colonias) { Cam.Longe = 430; Cam.Far = 1500; Cam.Zoom = 110; Ter.Longe(); } Nev = new Nevoa(); mundo.AddChild(Nev); Nev.Montar(W, Eu); if (W.Modo == World.Colonias) Nev.Ligada = false; if (Hud.Cenario() is { } cen) mundo.AddChild(cen);
        Sincronizar(true); if (Base is { } b) Cam.Alvo = V[b.Id].Pos; Cam.Pular(); Hud.NovoMapa();
    }
    public void Local(int nacao, int planeta, int rivais, int nivel, uint semente = 0, int modo = 0)
    {
        Rede?.Dispose(); Rede = null; var r = new Random(); var n = new List<int> { nacao }; while (n.Count < rivais + 1) { int k = r.Next(Defs.Nations.Length - 1); if (!n.Contains(k)) n.Add(k); } Abrir(new Partida(Partida.Comeco(semente != 0 ? semente : (uint)r.Next(1, 100000), planeta, nivel, n.ToArray(), 1, 0, modo))); Rodando = true; Hud.EmJogo();
    }
    /// Testes e filme: anda sem desenhar.
    public void Adiantar(int ate) { while (W.Tick < ate && !W.Over) P.Tick([]); Sincronizar(true); foreach (var v in V.Values) { v.De = v.Para = v.Pos = new(v.E.X * Visao.M, v.E.Y * Visao.M); v.Desvio = default; } for (int i = 0; i < 60; i++) Afastar(.05f); foreach (var v in V.Values) v.Atualizar(0, 1, null); Nev.Avancar(9); }

    /// Filme: um tick acelerado; só redesenha quando pedido.
    public void Avancar1(bool mostra) { P.Tick([]); if (mostra) { Sincronizar(true); foreach (var v in V.Values) { v.De = v.Para = v.Pos = new(v.E.X * Visao.M, v.E.Y * Visao.M); } } }

    // ---------- salvar ----------
    public const string Pasta = "user://salvos";
    public bool Salvar(string nome) { if (Rede != null || Vitrine || !Rodando) return false; DirAccess.MakeDirRecursiveAbsolute(Pasta); using var f = FileAccess.Open($"{Pasta}/{nome}.ainw", FileAccess.ModeFlags.Write); if (f == null) return false; f.StoreString(P.Salvar()); return true; }
    public void Carregar(string nome) { using var f = FileAccess.Open($"{Pasta}/{nome}.ainw", FileAccess.ModeFlags.Read); try { var p = Partida.Carregar(f.GetAsText()); Rede?.Dispose(); Rede = null; Abrir(p); Rodando = true; Hud.EmJogo(); Hud.Aviso("Partida carregada"); } catch (Exception e) { GD.PrintErr(e); Hud.Aviso("Este arquivo não abre nesta versão", true); } }

    // ---------- tempo ----------
    public double TRegras, TSinc, TAnim, TResto, THud; static double Rel => System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency; // ms gastos em cada parte, para o teste de velocidade
    void Passo(List<Command> c, bool mudo = false) { double r0 = Rel; P.Tick(c); double r1 = Rel; TRegras += r1 - r0; desdeTick = 0; Sincronizar(mudo); TSinc += Rel - r1; if (Rede != null && W.Tick % 100 == 0) Rede.Mandar($"H|{W.Tick}|{W.Hash()}"); }
    void Sincronizar(bool mudo)
    {
        foreach (var l in new[] { W.Units, W.Builds }) foreach (var e in l) Um(e, mudo); foreach (var e in W.Nodes) if (e.T is K.City or K.OilSpring or K.Carcass) Um(e, mudo);
        foreach (int id in V.Keys.Where(k => W.Get(k) == null).ToList()) { var v = V[id]; V.Remove(id); Sel.Remove(id); donos.Remove(id); if (v.E.T is K.Wall or K.Gate) MudouMuro(v.E); if (mudo || !v.Visible || v.E.Inside != 0) v.QueueFree(); else { if (v.Restava > 0 && !v.E.D.IsNode && !v.E.D.IsWorker) Hud.Dano(v, -v.Restava); if (v.E.T == K.Colony && W.Builds.Find(b => b.T == K.Metropolis && b.X == v.E.X && b.Y == v.E.Y) is { } nova) { v.QueueFree(); Fx.Evoluir(v.Position, Visao.Cor(W, nova.Owner), 6, true); if (v.Selecionada) Sel.Add(nova.Id); continue; } if (v.Predio && v.E.D.Size > 1) Cam.Tremer(v.Position, .8f); v.Morrer(Fx); } }
        foreach (var (x, y, _) in W.Blasts) if (!mudo) { var p = Terreno.Chao(x * Visao.M, y * Visao.M); Fx.Atomica(p); Cam.Tremer(p, 2.5f); }
        Virada(mudo); if (mudo) return; foreach (var s in W.Log) { int i = s.IndexOf(':'); if (int.Parse(s[..i]) != Eu || Vitrine) continue; string t = s[(i + 1)..]; bool ruim = t.Contains("inimigo") || t.Contains("foi invadida") || t.Contains("bloqueada") || t == "caiu" || Hud.Alarme(t); Hud.Mensagem(t == "caiu" ? "Sua nação caiu" : t, ruim); if (t.EndsWith("pronto")) Hud.Tocar("pronto"); }
        if (!Vitrine && Rodando && (W.Over || !Espectador && !Meu.Alive)) { Rodando = !W.Over && (Rede != null || W.Modo == World.Controle && W.P.Any(p => p.Index != W.Rebel && p.Alive)); Hud.Fim(W.Venceu(Eu)); Som.Fim(W.Venceu(Eu)); }
    }
    bool EhMuro(int x, int y) => W.Builds.Exists(b => b.T is K.Wall or K.Gate && b.Cx == x && b.Cy == y);
    void MudouMuro(Entity e) { foreach (var v in V.Values) if (v.E.T is K.Wall or K.Gate && Math.Abs(v.E.Cx - e.Cx) + Math.Abs(v.E.Cy - e.Cy) <= 1) v.Vizinhos(EhMuro); }
    void Um(Entity e, bool mudo)
    {
        if (!V.TryGetValue(e.Id, out var v)) { V[e.Id] = v = Visao.Criar(W, e, mundo); if (e.T is K.Wall or K.Gate) MudouMuro(e); if (!mudo && e.D.IsBuilding && !e.Done && e.Owner == Eu) Fx.Poeira(v.Position, e.D.Size); } v.Tick(); int dv = v.Mudou(); if (!mudo && v.Visible && e.Inside == 0) Hud.Dano(v, dv);
        if (donos.TryGetValue(e.Id, out int d) && d != e.Owner) { if (!mudo) Fx.Invasao(v.Centro - Vector3.Up, Visao.Cor(W, e.Owner)); Sel.Remove(e.Id); } donos[e.Id] = e.Owner;
        bool ve = Vitrine || Espectador || W.Sees(Eu, e); if (ve) v.JaVista = true; if (ve && !v.Trocando && Visao.Evolui(e.T)) Era(v, mudo); v.Mostrar(e.Inside == 0 && (ve || v.Predio && v.JaVista)); if (!e.Fired || mudo) return; v.Recuar(); if (!V.TryGetValue(e.ShotAt, out var t) || !v.Visible && !t.Visible) return; bool perto = e.D.Range <= 2;
        if (!perto) { Fx.Tiro(v.Boca(), t.Centro + (t.Predio ? new Vector3(GD.Randf() * 3 - 1.5f, GD.Randf() * 2, GD.Randf() * 3 - 1.5f) : default), Visao.Cor(W, e.Owner), e.T switch { K.Tank or K.Artillery or K.Destroyer => 2, K.Rocket or K.AntiAir or K.Fighter or K.Gunship => 3, K.Siege => 4, K.Humanoid or K.Spider or K.Laser or K.Drone or K.Commando => 1, _ => 0 }); if (e.T is K.Artillery or K.Destroyer) Cam.Tremer(v.Position, .1f); } else Fx.Lascas(t.Centro, new(.45f, .12f, .08f));
        if (t.E.Owner == Eu && e.Owner != Eu && !Vitrine) Alerta(t);
    }
    /// Troca a cara das construções uma a uma, do centro de comando para fora. A base inimiga só muda aos olhos de quem a está vendo.
    void Era(Visao v, bool mudo)
    {
        int era = Visao.EraDe(W, v.E); if (era == v.EraVista) return; if (mudo || !v.Visible || era < v.EraVista || !v.E.Done && v.Predio || v.E.Inside != 0) { v.Evoluir(era); return; }
        var hq = W.Builds.Find(b => b.Owner == v.E.Owner && b.T == K.Hq); float d = hq == null ? 0 : new Vector2(v.E.X - hq.X, v.E.Y - hq.Y).Length() * Visao.M; var cor = Visao.Cor(W, v.E.Owner);
        v.Evoluir(era, .25f + Mathf.Min(3.5f, d * .07f), () => { if (v.E.T == K.Wall) Fx.Poeira(v.Position, .8f); else if (v.Predio) Fx.Evoluir(v.Position, cor, v.E.D.Size * 1.5f, v.E.T == K.Hq); else Fx.Vestir(v.Position, cor); });
    }
    int minhaEra = -1; World? eraDe;
    void Virada(bool mudo)
    {
        if (Vitrine || Espectador) return; int q = Meu.Era; bool nova = eraDe == W && minhaEra >= 0 && q > minhaEra; eraDe = W; minhaEra = q; if (mudo || !nova) return; Hud.Virada(q); Hud.Tocar("era");
    }
    void Alerta(Visao t) { double a = UltCombate = Agora; if (a - ultAlerta < 14 || Sel.Contains(t.E.Id)) return; ultAlerta = a; Hud.Ping(t.Pos); Hud.Mensagem(t.E.T == K.Hq ? "Seu centro de comando está sob ataque!" : t.Predio ? $"Ataque: {t.E.D.Name}" : t.E.D.IsWorker ? "Seus operários estão sob ataque" : "Suas tropas estão em combate", true); Hud.Tocar("alerta"); }

    public override void _Process(double dd)
    {
        if (P == null) return; float dt = (float)dd; desdeTick += dd * Velocidade; if (Rede != null) LerRede();
        else if (Rodando && !Pausado) { acum += Math.Min(dd, .25) * Velocidade; while (acum >= .1 && Rodando) { acum -= .1; var c = Fila; Fila = new(); Passo(c); } if (!Vitrine && (ultAuto += dd) > 180) { ultAuto = 0; Salvar("automatico"); } }
        if (Vitrine) { Cam.Yaw += dt * .035f; if (W.Tick > 15000 || W.Over) { AbrirVitrine(); return; } if (W.Tick % 200 == 0) { var l = V.Values.Where(v => v.E.Fired).ToList(); if (l.Count > 0) Cam.Alvo = l[l.Count / 2].Pos; } }
        double r0 = Rel; Afastar(dt); float a = Rede != null ? Mathf.Min(1, (float)(desdeTick / .1)) : (float)(acum / .1); float vd = Pausado ? .0001f : dt * (Rodando ? Velocidade : 1); Sons(dt); Ter.Atualizar(dt); Nev.Avancar(dt); double r1 = Rel; TResto += r1 - r0;
        var fr = Cam.GetFrustum(); if (pl.Length != fr.Count) pl = new Plane[fr.Count]; for (int i = 0; i < pl.Length; i++) pl[i] = fr[i]; quadro++; if (quadro % 20 == 0) Visao.Aquecer();
        foreach (var v in V.Values) { if (!v.Visible) continue; v.NaTela = v.Aparece(pl); v.Atraso += vd; if (!v.NaTela && (quadro + v.E.Id) % 6 != 0) continue; float vdt = v.Atraso; v.Atraso = 0; Vector2? mira = null; // fora da tela, anima um quadro em cada seis
            var e = v.E; if (e.Cool > 0 && e.ShotAt != 0 && e.D.Dmg > 0 && e.Order != Order.Gather && V.TryGetValue(e.ShotAt, out var t)) mira = t.Pos; else if (e.D.IsWorker && e.Order is Order.Gather or Order.Build && e.Cool > 0 && W.Get(e.Target) is { } q) mira = new(q.X * Visao.M, q.Y * Visao.M); v.Selecionada = Sel.Contains(e.Id); v.Atualizar(vdt, a, mira); }
        TAnim += Rel - r1; Fantasma();
    }
    Plane[] pl = []; int quadro;
    float tSom; void Sons(float dt) { if ((tSom += dt) < .55f || Pausado) return; tSom = 0; foreach (var v in V.Values) if (v.Visible && v.E.T == K.Worker && v.E.Order == Order.Gather && v.E.Cool > 0 && W.Get(v.E.Target) is { } n && v.Pos.DistanceTo(Cam.Alvo) < 45 && GD.Randf() < .4f) { bool m = n.T == K.Tree; if (n.D.IsNode && n.T != K.Carcass) { Fx.Som(m ? "machado" : "picareta", v.Position, -13); Fx.Lascas(Terreno.Chao(n.X * Visao.M, n.Y * Visao.M) + Vector3.Up * .9f, m ? new(.35f, .22f, .12f) : new(.4f, .39f, .37f)); } } }
    void LerRede()
    {
        while (Rede!.Chegou.TryDequeue(out var l)) { var a = l.Split('|'); switch (a[0]) { case Partida.Marca: Abrir(new Partida(l)); Rodando = true; Hud.EmJogo(); break; case "T": case "F": case "V": linhas.Enqueue(l); break; case "ATRASO": atraso = int.Parse(a[1]); Hud.Aviso("Voltando para a partida…"); break; case "DESSINC": Hud.Mensagem("As máquinas saíram de sincronia. Avise os outros jogadores.", true); break; case "FALA": Hud.Mensagem($"{a[1]}: {a[2]}"); break; default: Hud.DaRede(a); break; } }
        if (Fila.Count > 0) { Rede.Ordens(Fila); Fila.Clear(); } if (!Rodando) { if (!Rede.Vivo) Hud.DaRede(["CAIU"]); return; }
        ulong t0 = Time.GetTicksMsec(); int n = linhas.Count > 2 ? linhas.Count : desdeTick >= .085 ? 1 : 0; while (n-- > 0 && linhas.Count > 0 && Rodando) // se atrasou, corre para alcançar
        {
            var l = linhas.Dequeue(); if (l[0] == 'T') { bool mudo = W.Tick < atraso - 5; if (mudo) P.Linha(l); else Passo(Partida.Ler(l.Split('|')[2])); if (mudo && (linhas.Count == 0 || W.Tick >= atraso - 5)) Sincronizar(true); } else { P.Linha(l); var a = l.Split('|'); int s = int.Parse(a[1]); if (s != Eu) Hud.Mensagem(l[0] == 'F' ? $"{W.P[s].N.Name}: o jogador saiu, o computador assumiu" : $"{W.P[s].N.Name}: o jogador voltou"); } if (Time.GetTicksMsec() - t0 > 25) break;
        }
        if (!Rede.Vivo && linhas.Count == 0) { Rodando = false; Hud.DaRede(["CAIU"]); }
    }
    public void Sair() { Rede?.Dispose(); Rede = null; Sala?.Dispose(); Sala = null; AbrirVitrine(); }
    public override void _ExitTree()
    {
        Opcoes.SoltarLente(Cam);
        // Vigia de saída: raramente o motor não termina de desligar e a última imagem fica presa na tela. A partida já foi salva aqui; em 6 s o processo se encerra.
        new System.Threading.Thread(() => { System.Threading.Thread.Sleep(6000); Console.Error.WriteLine("VIGIA o motor não fechou em 6 s"); System.Diagnostics.Process.GetCurrentProcess().Kill(); }) { IsBackground = true }.Start();
        if (Teste == "trava") System.Threading.Thread.Sleep(-1);
    }
    public override void _Notification(int w) { if (w == NotificationWMCloseRequest || w == NotificationApplicationPaused) { if (P != null && Rodando && !Vitrine) Salvar("automatico"); } if (w == NotificationWMGoBackRequest && P != null) Escapar(); if (w == NotificationExitTree) { Rede?.Dispose(); Sala?.Dispose(); } }

    /// Só na tela: abre espaço entre unidades que as regras deixam no mesmo ponto e contorna prédios.
    void Afastar(float dt)
    {
        var u = V.Values.Where(v => !v.Predio && v.Visible).ToList(); u.Sort((p, q) => p.Pos.X.CompareTo(q.Pos.X)); float k = Mathf.Min(1, dt * 8);
        for (int i = 0; i < u.Count; i++) for (int j = i + 1; j < u.Count && u[j].Pos.X - u[i].Pos.X < 9; j++)
        {
            if (u[i].E.D.Layer != u[j].E.D.Layer) continue; var d = u[i].Pos - u[j].Pos; float r = u[i].Raio + u[j].Raio, l = d.Length(); if (l >= r) continue; if (l < .01f) { d = Vector2.FromAngle(u[i].E.Id * 2.4f + u[j].E.Id); l = 1; r = Mathf.Min(r, 1.6f); } var e = d / l * (r - Mathf.Min(l, r)) * k; float p = u[j].Raio / (u[i].Raio + u[j].Raio); u[i].Desvio += e * p; u[j].Desvio -= e * (1 - p);
        }
        foreach (var v in u)
        {
            v.Desvio *= Mathf.Exp(-dt * .9f); if (v.Voo > 5) continue; var q = v.De.Lerp(v.Para, .5f) + v.Desvio; int tx = (int)(q.X / Terreno.T), ty = (int)(q.Y / Terreno.T); for (int y = ty - 1; y <= ty + 1; y++) for (int x = tx - 1; x <= tx + 1; x++) if (!W.Map.Pass(x, y, v.E.D.Layer, v.E.Owner)) { var c = new Vector2((x + .5f) * Terreno.T, (y + .5f) * Terreno.T); var d = q - c; float r = 1.5f + v.Raio * .45f, l = d.Length(); if (l < r && l > .05f) v.Desvio += d / l * (r - l) * Mathf.Min(1, dt * 7); } if (v.Desvio.Length() > 4) v.Desvio = v.Desvio.Normalized() * 4;
        }
    }

    // ---------- o que está sob o mouse ----------
    public Vector2 NoChao(Vector2 tela) { var o = Cam.ProjectRayOrigin(tela); var d = Cam.ProjectRayNormal(tela); float t = d.Y < -.01f ? -o.Y / d.Y : 200; var p = o + d * t; return new(p.X, p.Z); }
    public Entity? SobMouse(Vector2 tela)
    {
        Visao? m = null; float bd = 1; foreach (var v in V.Values) { if (v.Predio || !v.Visible) continue; var meio = v.Voo > 0 ? v.Centro : v.Position + Vector3.Up * v.AlturaTotal * .5f; if (Cam.IsPositionBehind(meio)) continue; var c = Cam.UnprojectPosition(meio); float r = Mathf.Max(Toque ? 34 : 20, Cam.UnprojectPosition(meio + Cam.Basis.X * (v.Raio + .3f)).DistanceTo(c)), d = c.DistanceTo(tela) / r; if (d < bd) { bd = d; m = v; } } if (m != null) return m.E;
        var g = NoChao(tela); Visao? b = null; foreach (var v in V.Values) if (v.Predio && v.Visible) { float h = v.E.D.Size * Terreno.T / 2; if (Mathf.Abs(g.X - v.Pos.X) < h && Mathf.Abs(g.Y - v.Pos.Y) < h) return v.E; if (v.E.D.Size < 2 || Cam.IsPositionBehind(v.Position)) continue; var topo = Cam.UnprojectPosition(v.Position + Vector3.Up * v.AlturaTotal * .6f); var pe = Cam.UnprojectPosition(v.Position); float larg = Cam.UnprojectPosition(v.Position + Cam.Basis.X * v.Raio).DistanceTo(pe); if (Geometry2D.GetClosestPointToSegment(tela, pe, topo).DistanceTo(tela) < larg * .5f) b = v; }
        for (float h = 0; h < 2.5f; h += .8f) { var o = Cam.ProjectRayOrigin(tela); var d = Cam.ProjectRayNormal(tela); float t = (h - o.Y) / Mathf.Min(d.Y, -.01f); var p = o + d * t; var n = Ter.NoQuadro(new(p.X, p.Z)); if (n != null && (W.See(Eu, n.Cx, n.Cy) > 0 || Vitrine)) return n; } return b?.E;
    }
    public IEnumerable<Entity> Selecao => Sel.Select(i => W.Get(i)).Where(e => e != null)!; public IEnumerable<Entity> Minhas => Selecao.Where(e => e.Owner == Eu); public Entity? Base => W.Builds.Find(e => e.T == K.Hq && e.Owner == Eu) ?? (W.Modo == World.Colonias ? W.Builds.Find(e => e.Owner == Eu && e.T is K.Colony or K.Metropolis) : null);
    public void Escolher(IEnumerable<int> ids, bool soma) { if (!soma) Sel.Clear(); foreach (int i in ids) if (!Sel.Contains(i)) Sel.Add(i); if (Sel.Count > 0) Hud.Tocar("clique"); Hud.Pagina = 0; if (Modo != Modo.Nada) Cancelar(); }
    public void Ir(Entity e) { Cam.Alvo = new(e.X * Visao.M, e.Y * Visao.M); }

    // ---------- entrada ----------
    public override void _UnhandledInput(InputEvent ev)
    {
        if (P == null || Vitrine || Hud.Aberto) return; if (ev is InputEventScreenTouch t) { Dedo(t); return; } if (ev is InputEventScreenDrag g) { Arrasto(g); return; }
        if (ev is InputEventMouseMotion mm) { if (mm.ButtonMask.HasFlag(MouseButtonMask.Middle)) Cam.Arrastar(mm.Relative); if (apertado) { arrastando |= mm.Position.DistanceTo(Pressao) > 7; if (arrastando && Modo == Modo.Nada) Caixa = mm.Position; } }
        if (ev is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.WheelUp && b.Pressed) Cam.Zoom = Mathf.Max(14, Cam.Zoom * .9f); if (b.ButtonIndex == MouseButton.WheelDown && b.Pressed) Cam.Zoom = Mathf.Min(Cam.Longe, Cam.Zoom * 1.11f); if (Espectador) return;
            if (b.ButtonIndex == MouseButton.Left && b.Pressed) { if (Modo == Modo.Construir) { muroDe = Quadro(b.Position, 1); if (Construcao != K.Wall) { muroDe = null; Colocar(b.Position, b.ShiftPressed); } return; } if (Modo != Modo.Nada) { Mirar(b.Position); return; } apertado = true; arrastando = false; Pressao = b.Position; }
            if (b.ButtonIndex == MouseButton.Left && !b.Pressed) { if (Modo == Modo.Construir && muroDe != null) { ColocarMuro(b.ShiftPressed); return; } if (apertado) { apertado = false; Caixa = null; Soltar(b.Position, b.ShiftPressed, arrastando); } }
            if (b.ButtonIndex == MouseButton.Right && b.Pressed) { if (Modo != Modo.Nada) { Cancelar(); return; } double a = Agora; Ordenar(NoChao(b.Position), SobMouse(b.Position), a - ultDir < .32); ultDir = a; }
        }
        if (ev is InputEventKey { Pressed: true, Echo: false } k)
        {
            int n = (int)(k.PhysicalKeycode - Key.Key0); if (n is >= 1 and <= 9) { if (k.CtrlPressed) { grupos[n] = Sel.ToList(); Hud.Aviso($"Grupo {n} salvo"); } else if (grupos.TryGetValue(n, out var gr)) { bool de_novo = Sel.Count > 0 && Sel.All(gr.Contains); Escolher(gr.Where(i => W.Get(i) is { } e && e.Owner == Eu), false); if (de_novo && Selecao.FirstOrDefault() is { } e0) Ir(e0); } return; }
            switch (k.PhysicalKeycode) { case Key.H: if (Base is { } hq) { Ir(hq); Escolher([hq.Id], false); } break; case Key.Space: if (Rede == null) Pausado = !Pausado; break; case Key.Period: Ocioso(); break; case Key.P: Tropa(); break; case Key.F5: Hud.Aviso(Salvar("rapido") ? "Partida salva" : "Não dá para salvar partidas online", Rede != null); break; case Key.F11: Hud.TelaCheia(); break; case Key.Escape: Escapar(); break; case Key.Delete: foreach (var e in Minhas.Where(e => e.D.IsBuilding && e.T != K.Hq && W.Modo != World.Colonias)) Fila.Add(new(Eu, Cmd.Demolish, e.Id)); break; default: Hud.Tecla(k.PhysicalKeycode); break; }
        }
    }
    void Escapar() { if (Vitrine) return; if (Modo != Modo.Nada) Cancelar(); else if (Hud.Pagina != 0) Hud.Pagina = 0; else if (Sel.Count > 0) Sel.Clear(); else Hud.Pausa(); }
    // Toque: um dedo arrasta o mapa, dois dão zoom, toque curto escolhe ou dá a ordem.
    void Dedo(InputEventScreenTouch t)
    {
        if (t.Pressed) { dedos[t.Index] = t.Position; if (dedos.Count == 1) { Pressao = t.Position; arrastando = false; pinca = false; if (Modo == Modo.Construir && Construcao == K.Wall) muroDe = Quadro(t.Position, 1); } else { pinca = true; Caixa = null; muroDe = null; } return; }
        dedos.Remove(t.Index); if (pinca) { if (dedos.Count == 0) pinca = false; return; } if (Espectador) return; if (Modo == Modo.Construir) { if (muroDe != null) ColocarMuro(true); else if (!arrastando) Colocar(t.Position, false); return; }
        if (Caixa != null) { Caixa = null; ToqueCaixa = false; Soltar(t.Position, false, true); return; } if (arrastando) return; if (Modo != Modo.Nada) { Mirar(t.Position); return; }
        var e = SobMouse(t.Position); bool ordem = Minhas.Any(x => x.D.IsUnit) && !(e != null && e.Owner == Eu && !(e.D.IsBuilding && Minhas.Any(x => x.D.IsWorker) && (!e.Done || e.T == K.Farm || e.Hp < e.D.Hp) || Minhas.Any(x => W.Fits(x, e)))); if (ordem) { double a = Agora; Ordenar(NoChao(t.Position), e, a - ultDir < .3); ultDir = a; } else Soltar(t.Position, false, false);
    }
    void Arrasto(InputEventScreenDrag d)
    {
        if (!dedos.ContainsKey(d.Index)) return; var ant = new Dictionary<int, Vector2>(dedos); dedos[d.Index] = d.Position; if (dedos.Count >= 2) { var i = dedos.Keys.Take(2).ToArray(); float x = ant[i[0]].DistanceTo(ant[i[1]]), y = dedos[i[0]].DistanceTo(dedos[i[1]]); if (y > 5) Cam.Zoom = Mathf.Clamp(Cam.Zoom * x / y, 14, Cam.Longe); Cam.Arrastar(d.Relative * .5f); return; }
        if (d.Position.DistanceTo(Pressao) > 14) arrastando = true; if (muroDe != null) return; if (ToqueCaixa) Caixa = d.Position; else if (arrastando) Cam.Arrastar(d.Relative);
    }
    void Soltar(Vector2 p, bool soma, bool caixa)
    {
        if (caixa) { var r = new Rect2(Pressao, p - Pressao).Abs(); var l = V.Values.Where(v => !v.Predio && v.Visible && v.E.Owner == Eu && r.HasPoint(Cam.UnprojectPosition(v.Voo > 0 ? v.Centro : v.Position + Vector3.Up))).Select(v => v.E).ToList(); if (l.Any(e => !e.D.IsWorker)) l.RemoveAll(e => e.D.IsWorker); Escolher(l.Select(e => e.Id), soma); return; }
        double a = Agora; var e0 = SobMouse(p); if (e0 != null && a - ultClique < .32 && e0.Owner == Eu) { var tela = GetViewport().GetVisibleRect(); Escolher(V.Values.Where(v => v.Visible && v.E.Owner == Eu && v.E.T == e0.T && tela.HasPoint(Cam.UnprojectPosition(v.Position))).Select(v => v.E.Id), soma); } else Escolher(e0 == null ? [] : [e0.Id], soma && e0?.Owner == Eu); ultClique = a;
    }

    // ---------- ordens ----------
    public void Ordenar(Vector2 g, Entity? t, bool correr)
    {
        if (Espectador) return; var u = Minhas.Where(e => e.D.IsUnit).ToList(); if (u.Count == 0) { foreach (var b in Minhas.Where(e => e.D.IsBuilding && (Defs.TrainedAt(e.T).Any() || e.T is K.Colony or K.Metropolis))) { Fila.Add(new(Eu, Cmd.Rally, b.Id, (int)(g.X / Terreno.T), (int)(g.Y / Terreno.T), t?.Id ?? 0)); Hud.Marca(g, new(1, .9f, .3f), false); Hud.Tocar("ordem"); } return; }
        Hud.Tocar("ordem"); var cor = Visao.Cor(W, Eu).Lerp(Colors.White, .3f); var ponto = t != null ? new Vector2(t.X * Visao.M, t.Y * Visao.M) : g; var resto = new List<Entity>(); if (t?.T == K.OilSpring && u.Any(e => e.D.IsWorker)) Hud.Aviso("Construa um poço de petróleo aqui (menu Economia)");
        foreach (var e in u)
        {
            Cmd? c = null; if (t != null)
            {
                if (World.Mends(e, t) && W.Hurt(t)) { c = Cmd.Work; cor = new(.35f, 1, .5f); } // vem antes de embarcar: transporte danificado é consertado
                else if (t.Owner == Eu && W.Fits(e, t)) { c = Cmd.Board; cor = new(.5f, .8f, 1); }
                else if (W.Modo != World.Colonias && e.D.IsWorker && (t.D.IsNode && t.T != K.OilSpring && t.T != K.City || t.T == K.Farm && t.Owner == Eu || t.D.IsAnimal && e.D.Dmg > 0)) { c = Cmd.Gather; cor = new(1, .8f, .35f); }
                else if (t.T == K.City && t.Amount > 0 && e.D.Layer == Layer.Ground) { c = Cmd.Rescue; cor = new(.3f, 1, .5f); }
                else if ((t.D.IsAnimal && W.Modo != World.Colonias || W.Hostile(Eu, t.Owner)) && W.CanHit(e, t)) { c = Cmd.Attack; cor = new(1, .25f, .15f); }
            }
            if (c is { } q) Fila.Add(new(Eu, q, e.Id, t!.Id)); else resto.Add(e);
        }
        Espalhar(resto, ponto, e => correr || e.D.IsWorker || e.T == K.Scout ? Cmd.Move : Cmd.March); Hud.Marca(ponto, cor, correr);
    }
    void Espalhar(List<Entity> u, Vector2 ponto, Func<Entity, Cmd> cmd) { foreach (var g in u.GroupBy(e => e.D.Layer)) { var l = Vagas(ponto, g.Count(), g.Key, g.Any(e => World.Body(e.D) >= 850) ? 2 : 1); int i = 0; // blindado ocupa quase dois quadros
        foreach (var e in g.OrderBy(e => new Vector2(e.X * Visao.M, e.Y * Visao.M).DistanceTo(ponto))) { if (l.Count == 0) break; var (x, y) = l[Math.Min(i++, l.Count - 1)]; Fila.Add(new(Eu, cmd(e), e.Id, x, y)); } } }
    /// Quadros livres em volta do ponto, para o grupo não ir todo para o mesmo lugar.
    List<(int, int)> Vagas(Vector2 p, int n, Layer c, int passo = 1)
    {
        int cx = Math.Clamp((int)(p.X / Terreno.T), 0, W.Map.W - 1), cy = Math.Clamp((int)(p.Y / Terreno.T), 0, W.Map.H - 1); var r = new List<(int, int)>();
        for (int d = 0; d < 40 && r.Count < Math.Max(1, n); d++) for (int y = cy - d; y <= cy + d; y++) for (int x = cx - d; x <= cx + d; x++) if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) == d && (x - cx) % passo == 0 && (y - cy) % passo == 0 && W.Map.Pass(x, y, c, Eu)) r.Add((x, y)); return r;
    }
    public void Pedir(Entity b, int q) { if (Hud.Falta(q, b) is { } f) { Hud.Aviso(f, true); return; } var pr = Minhas.Where(e => e.T == b.T && e.Done).OrderBy(e => e.Queue.Count + Fila.Count(c => c.Unit == e.Id)).FirstOrDefault() ?? b; Fila.Add(new(Eu, Cmd.Train, pr.Id, q)); Hud.Tocar("clique"); if (q < 100 && W.FilaEspera && Meu.Pop + Defs.Of((K)q).Pop > Meu.Cap) Hud.Aviso(Meu.Cap >= W.MaxPop ? "População máxima: fica na fila e nasce quando abrir vaga" : "Sem moradia: fica na fila até você construir um alojamento"); }
    public void Tropa() => Escolher(W.Units.Where(e => e.Owner == Eu && e.Inside == 0 && !e.D.IsWorker && e.T != K.Scout && e.D.Layer != Layer.Water && e.D.Capacity == 0).Select(e => e.Id), false);
    int ocioso; public List<Entity> Ociosos => W.Units.Where(e => e.Owner == Eu && e.D.IsWorker && e.Order == Order.Idle && e.Inside == 0).ToList();
    public void Ocioso() { var l = Ociosos; if (l.Count == 0) { Hud.Aviso("Todos os operários estão ocupados"); return; } var e = l[ocioso++ % l.Count]; Escolher([e.Id], false); Ir(e); }
    public void Parar() { foreach (var e in Minhas.Where(e => e.D.IsUnit)) Fila.Add(new(Eu, Cmd.Stop, e.Id)); }
    void Mirar(Vector2 tela)
    {
        var g = NoChao(tela); var t = SobMouse(tela); if (Modo == Modo.Invadir) { if (t == null || !W.Hostile(Eu, t.Owner)) { Hud.Aviso("Escolha uma máquina ou base inimiga", true); return; } if (!W.Hackable(Eu, t)) { Hud.Aviso(t.D.Class == Kls.Infantry ? "Humanos não podem ser invadidos" : t.T == K.Hq ? "O centro de comando não pode ser invadido" : W.P[Eu].Hacked[t.Owner] + World.HackPoints(t) > World.HackLimit ? "Limite atingido: 10 máquinas ou 2 bases por inimigo" : "Este alvo não pode ser invadido", true); return; } Fila.Add(new(Eu, Cmd.Hack, 0, t.Id)); Cancelar(); return; }
        if (Modo == Modo.Reparar)
        {
            var l = t == null ? [] : Minhas.Where(e => World.Mends(e, t)).ToList(); if (l.Count == 0) { Hud.Aviso(Minhas.Any(e => e.D.IsWorker) ? "Escolha um prédio, veículo, robô, aeronave ou navio seu" : "Escolha um soldado ou operário seu", true); return; }
            if (!W.Hurt(t!)) { Hud.Aviso("Este já está com a vida cheia"); return; } foreach (var e in l) Fila.Add(new(Eu, Cmd.Work, e.Id, t!.Id)); Hud.Marca(new(t!.X * Visao.M, t.Y * Visao.M), new(.35f, 1, .5f), false); Hud.Tocar("ordem"); Cancelar(); return;
        }
        if (Modo == Modo.Descer) { foreach (var e in Minhas.Where(e => e.D.Capacity > 0)) { var l = e.D.Layer == Layer.Water ? VagaAgua(g) : Vagas(g, 1, e.D.Layer); if (l.Count > 0) Fila.Add(new(Eu, Cmd.Unload, e.Id, l[0].Item1, l[0].Item2)); } Hud.Marca(g, new(.5f, .8f, 1), false); } else if (t != null && t.Owner != Eu) Ordenar(g, t, false); else { Espalhar(Minhas.Where(e => e.D.IsUnit).ToList(), g, _ => Cmd.March); Hud.Marca(g, new(1, .25f, .15f), false); } Hud.Tocar("ordem"); Cancelar();
    }
    List<(int, int)> VagaAgua(Vector2 p) => Vagas(p, 1, Layer.Water);
    public void Cancelar() { Modo = Modo.Nada; muroDe = null; fantasma?.QueueFree(); fantasma = null; foreach (var f in fantMuro) f.QueueFree(); fantMuro.Clear(); muro.Clear(); }

    // ---------- construir ----------
    static StandardMaterial3D? fOk, fNao;
    public void Preparar(K k) { if (Hud.Falta(k) is { } f) { Hud.Aviso(f, true); return; } Cancelar(); Modo = Modo.Construir; Construcao = k; fantasma = Molde(k); }
    Node3D Molde(K k) { fOk ??= new() { AlbedoColor = new(.25f, 1, .5f, .42f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel, EmissionEnabled = true, Emission = new(.05f, .3f, .12f) }; fNao ??= new() { AlbedoColor = new(1, .2f, .12f, .42f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, EmissionEnabled = true, Emission = new(.35f, .04f, .02f) }; var n = new Node3D(); mundo.AddChild(n); if (k == K.Road) { n.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(3, .5f, 30) } }); return n; } foreach (var (p, m) in Kit.Model(Visao.Icone(W, k, Eu))) if (p == "base") n.AddChild(new MeshInstance3D { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); return n; }
    static void Tingir(Node3D n, bool ok) { foreach (var c in n.GetChildren()) ((MeshInstance3D)c).MaterialOverride = ok ? fOk : fNao; }
    public Vector2I Quadro(Vector2 tela, int s) { if (Modo == Modo.Construir && Hud.Encaixe(Construcao, NoChao(tela)) is { } enc) return enc; var g = NoChao(tela) / Terreno.T - Vector2.One * (s - 1) / 2f; var q = new Vector2I(Mathf.FloorToInt(g.X), Mathf.FloorToInt(g.Y)); if (Construcao == K.OilRig && Modo == Modo.Construir) foreach (var n in W.Nodes) if (n.T == K.OilSpring && Math.Abs(n.Ox - q.X) <= 2 && Math.Abs(n.Oy - q.Y) <= 2) return new(n.Ox, n.Oy); return q; }
    Vector2 Dedo0 => Toque && dedos.Count > 0 ? dedos.Values.First() : Toque ? Pressao : GetViewport().GetMousePosition();
    void Fantasma()
    {
        if (Modo != Modo.Construir || fantasma == null) return; int s = Defs.Of(Construcao).Size; var q = Quadro(Dedo0, s); if (muroDe is { } a) { TracarMuro(a, q); fantasma.Visible = false; return; }
        fantasma.Visible = true; fantasma.Position = new((q.X + s / 2f) * Terreno.T, .1f, (q.Y + s / 2f) * Terreno.T); fantasmaOk = W.CanPlace(Eu, Construcao, q.X, q.Y); if (Construcao == K.Road) for (int i = 0; i < W.Lados.Count; i++) if (W.MeioDe(i) == (q.X, q.Y)) { var d = Tabuleiro3D.No(W.Cantos[W.Lados[i].B]) - Tabuleiro3D.No(W.Cantos[W.Lados[i].A]); fantasma.Rotation = new(0, Mathf.Atan2(d.X, d.Y), 0); break; } Tingir(fantasma, fantasmaOk);
    }
    void TracarMuro(Vector2I a, Vector2I b)
    {
        muro.Clear(); int x = a.X, y = a.Y; muro.Add((x, y)); while (x != b.X || y != b.Y) { if (Math.Abs(b.X - x) >= Math.Abs(b.Y - y)) x += Math.Sign(b.X - x); else y += Math.Sign(b.Y - y); muro.Add((x, y)); if (muro.Count > 60) break; }
        while (fantMuro.Count < muro.Count) fantMuro.Add(Molde(K.Wall)); for (int i = 0; i < fantMuro.Count; i++) { fantMuro[i].Visible = i < muro.Count; if (i >= muro.Count) continue; var (u, v) = muro[i]; fantMuro[i].Position = new((u + .5f) * Terreno.T, 0, (v + .5f) * Terreno.T); bool hor = i > 0 ? muro[i - 1].Y == v : muro.Count < 2 || muro[1].Y == v; fantMuro[i].Rotation = new(0, hor ? 0 : Mathf.Pi / 2, 0); Tingir(fantMuro[i], W.CanPlace(Eu, K.Wall, u, v)); } Hud.Dica2 = $"{muro.Count} partes de muro, {muro.Count * Defs.Of(K.Wall).Cost[(int)Res.Stone]} de pedra";
    }
    void ColocarMuro(bool mais) { if (muroDe is { } a) TracarMuro(a, Quadro(Dedo0, 1)); var o = Minhas.Where(e => e.D.IsWorker).ToList(); int i = 0; foreach (var (x, y) in muro.ToList()) if (W.CanPlace(Eu, K.Wall, x, y)) Fila.Add(new(Eu, Cmd.Place, o.Count > 0 ? o[i++ % o.Count].Id : 0, x, y, (int)K.Wall)); Hud.Tocar("ordem"); Hud.Dica2 = ""; muroDe = null; if (!mais) Cancelar(); else { foreach (var f in fantMuro) f.Visible = false; } }
    void Colocar(Vector2 tela, bool mais)
    {
        var d = Defs.Of(Construcao); var q = Quadro(tela, d.Size); if (!W.CanPlace(Eu, Construcao, q.X, q.Y)) { Hud.Aviso(Construcao == K.OilRig ? "O poço precisa ficar sobre uma nascente de petróleo" : Construcao == K.Colony ? "A colônia precisa de um canto livre ligado à sua estrada" : Construcao == K.Road ? "A estrada precisa continuar a sua rede" : Construcao == K.Port ? "O porto precisa ficar na margem, metade na água" : "Não dá para construir aqui", true); return; } if (Hud.Falta(Construcao) is { } f) { Hud.Aviso(f, true); Cancelar(); return; }
        var o = Minhas.Where(e => e.D.IsWorker).ToList(); foreach (var e in o.Skip(1)) Fila.Add(new(Eu, Cmd.Stop, e.Id)); Fila.Add(new(Eu, Cmd.Place, o.FirstOrDefault()?.Id ?? 0, q.X, q.Y, (int)Construcao)); foreach (var e in o.Skip(1)) ajuda.Add(e.Id); pedido = (Construcao, q, W.Tick); Hud.Tocar("ordem"); if (!mais) Cancelar();
    }
    readonly List<int> ajuda = new(); (K T, Vector2I Q, int Tick)? pedido;
    /// Os outros operários escolhidos ajudam na obra assim que ela aparece.
    public void Ajudar() { if (pedido is not { } p) return; var b = W.Builds.Find(b => b.T == p.T && b.Ox == p.Q.X && b.Oy == p.Q.Y); if (b != null) { foreach (int i in ajuda) Fila.Add(new(Eu, Cmd.Work, i, b.Id)); } else if (W.Tick - p.Tick < 20) return; ajuda.Clear(); pedido = null; }
}
/// Preferências guardadas entre uma partida e outra.
public static class Opcoes
{
    const string Arq = "user://opcoes.cfg"; public static float Musica = .7f, Efeitos = .9f; public static int Qualidade = OS.HasFeature("mobile") ? 0 : 2; public static bool Borda = true, Barras = true, Numeros = true; public static string Nome = "Jogador", Endereco = "", Chave = "", Lingua = "pt"; public static int Nacao; public static bool Desfocar = true;
    public static void Ler() { var c = new ConfigFile(); c.Load(Arq); T G<[MustBeVariant] T>(string k, T d) => c.GetValue("jogo", k, Variant.From(d)).As<T>(); Musica = G("musica", Musica); Efeitos = G("efeitos", Efeitos); Qualidade = G("qualidade", Qualidade); Borda = G("borda", Borda); Barras = G("barras", Barras); Numeros = G("numeros", Numeros); Desfocar = G("desfoque", Desfocar); Nome = G("nome", Nome); Endereco = G("endereco", Endereco); Nacao = Math.Clamp(G("nacao", 0), 0, 7); Lingua = G("idioma", FileAccess.FileExists(Arq) || OS.GetEnvironment("AINW_TESTE") != "" || OS.GetLocaleLanguage() == "pt" ? "pt" : "en"); Idioma.Usar(OS.GetEnvironment("AINW_IDIOMA") is { Length: > 0 } li ? li : Lingua); Chave = G("chave", ""); if (Chave == "") { Chave = Guid.NewGuid().ToString("N")[..16]; Gravar(); } }
    public static void Gravar() { var c = new ConfigFile(); foreach (var (k, v) in new (string, Variant)[] { ("musica", Musica), ("efeitos", Efeitos), ("qualidade", Qualidade), ("borda", Borda), ("barras", Barras), ("numeros", Numeros), ("desfoque", Desfocar), ("nome", Nome), ("endereco", Endereco), ("nacao", Nacao), ("chave", Chave), ("idioma", Lingua) }) c.SetValue("jogo", k, v); c.Save(Arq); }
    static Compositor? lente; static Desfoque? desf;
    /// Liga ou tira o desfoque de movimento da câmera do jogo.
    public static void Lente(Camera3D c) { bool on = Desfocar && Qualidade > 0 && !OS.HasFeature("mobile") && RenderingServer.GetRenderingDevice() != null; c.Compositor = on ? lente ??= new Compositor { CompositorEffects = [desf ??= new Desfoque()] } : null; }
    /// Ao fechar: sem isto o efeito fica preso numa variável estática e só seria solto depois de a placa desligar.
    public static void SoltarLente(Camera3D? c) { if (c != null) c.Compositor = null; if (desf is { } d) RenderingServer.CallOnRenderThread(Callable.From(d.Soltar)); lente = null; desf = null; }
    static int Canal(string n) { int i = AudioServer.GetBusIndex(n); if (i >= 0) return i; AudioServer.AddBus(); i = AudioServer.BusCount - 1; AudioServer.SetBusName(i, n); return i; }
    public static void Aplicar(Jogo j)
    {
        if (AudioServer.GetBusEffectCount(0) == 0) AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1, PreGainDb = -2 }); // muita explosão junta não distorce
        AudioServer.SetBusVolumeDb(Canal("Musica"), Mathf.LinearToDb(Mathf.Max(.0001f, Musica))); AudioServer.SetBusVolumeDb(Canal("Efeitos"), Mathf.LinearToDb(Mathf.Max(.0001f, Efeitos))); Jogo.Leve = Qualidade == 0; var v = j.GetViewport(); v.Msaa3D = Qualidade == 2 ? Viewport.Msaa.Msaa4X : Qualidade == 1 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; v.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa; v.Scaling3DScale = Qualidade == 0 && OS.HasFeature("mobile") ? .75f : 1;
        if (j.Cam != null && GodotObject.IsInstanceValid(j.Cam)) Lente(j.Cam);
        RenderingServer.DirectionalShadowAtlasSetSize(Qualidade == 0 ? 2048 : 4096, true); RenderingServer.DirectionalSoftShadowFilterSetQuality(Qualidade == 2 ? RenderingServer.ShadowQuality.SoftHigh : RenderingServer.ShadowQuality.SoftLow); if (OS.GetEnvironment("AINW_TESTE").StartsWith("foto")) v.Msaa3D = Viewport.Msaa.Disabled;
    }
}
