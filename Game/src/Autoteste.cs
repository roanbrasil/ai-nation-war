using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Testes na tela. AINW_TESTE=foto:<semente>:<planeta>:<tick>:<x|base|luta>:<z>:<zoom>:<arquivo>[…]
public partial class Autoteste : Node
{
    public Jogo J = null!; int falhas; public override void _Ready() => _ = Rodar();
    async Task Quadros(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    void Foto(string f) { GetViewport().GetTexture().GetImage().SavePng(f); GD.Print($"foto {f} tick {J.P?.W.Tick}"); }
    async Task Rodar()
    {
        try { var a = OS.GetEnvironment("AINW_TESTE").Split(':'); await Quadros(2); switch (a[0]) { case "catalogo": Catalogo(); break; case "trava": break; case "musica": await TesteMusica(); break; case "cinema": await TesteCinema(a[1]); break; case "foto": await Fotos(a); break; case "paineis": await Paineis(a[1]); break; case "desfile": await Desfile(a); break; case "perto": await Perto(a); break; case "bases": await Bases(a[1]); break; case "passo": await PassoLado(a); break; case "combate": await Combate(a[1]); break; case "conserto": await Conserto(a[1]); break; case "vida": await Vida(a[1]); break; case "frota": await Frota(a[1]); break; case "defesa": await Defesa(a[1]); break; case "eras": await Eras(a[1]); break; case "unidades": J.Local(0, 0, 1, 1, 5); await Ticks(10); J.Meu.Era = 1; J.W.Add(0, K.Factory, J.Base!.Cx + 6, J.Base!.Cy - 8); await Ticks(5); J.Hud.Tecla(Key.U); await Quadros(4); Foto(a[1] + "/u1.png"); Certo(J.Pausado && J.Hud.Aberto, "U abre a tela e pausa"); foreach (var b in J.Hud.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.Text == "Voltar" && b.IsVisibleInTree()).Take(1)) b.EmitSignal(BaseButton.SignalName.Pressed); await Quadros(4); Certo(!J.Pausado && !J.Hud.Aberto, "voltar retoma a partida"); { var op = J.W.Units.First(u => u.Owner == 0 && u.T == K.Worker); J.Escolher([op.Id], false); await Quadros(10); J.Hud.Pagina = 2; await Quadros(20); GetViewport().PushInput(new InputEventMouseMotion { Position = new(1190, 690), GlobalPosition = new(1190, 690) }, true); await Quadros(20); Foto(a[1] + "/u2.png"); } break; case "fabricar": J.Local(0, 0, 1, 1, 5); await Ticks(10); J.Meu.Era = 1; { var cf = J.W.Add(0, K.ChipFab, J.Base!.Cx + 6, J.Base!.Cy - 8); J.W.Add(0, K.Solar, J.Base!.Cx - 8, J.Base!.Cy - 8); foreach (var x in new[] { Res.Silicon, Res.Gold, Res.Iron }) J.Meu.Res[(int)x] = 90; await Ticks(5); int antes = J.Meu.Res[(int)Res.Chips]; J.Escolher([cf.Id], false); await Quadros(12); J.Hud.Tecla(Key.Q); await Ticks(4); await Quadros(8); Foto(a[1] + "/f1.png"); Certo(cf.Queue.Count == 1, "Q encomenda um lote de chips"); for (int i = 0; i < 40 && cf.Queue.Count > 0; i++) await Ticks(20); Certo(J.Meu.Res[(int)Res.Chips] >= antes + 20, "o lote entrega 20 chips"); } break; case "fila": J.Local(0, 0, 1, 1, 5); await Ticks(10); { var q = J.W.Add(0, K.Barracks, J.Base!.Cx + 6, J.Base!.Cy - 8); foreach (var x in new[] { Res.Food, Res.Iron }) J.Meu.Res[(int)x] = 500; while (J.Meu.Pop < J.Meu.Cap) { J.W.Add(0, K.Rifle, J.Base!.Cx + J.Meu.Pop % 4, J.Base!.Cy + 6); await Ticks(10); } J.Escolher([q.Id], false); await Quadros(12); for (int i = 0; i < 3; i++) J.Hud.Tecla(Key.Q); await Ticks(30); await Quadros(12); Foto(a[1] + "/fila.png"); Certo(q.Queue.Count == 3 && J.W.EsperaVaga(q), "com a população cheia, três soldados esperam na fila"); J.W.Abater(J.W.Units.First(u => u.Owner == 0 && u.T == K.Rifle)); await Ticks(260); Certo(q.Queue.Count == 2, "morreu um, nasceu o próximo da fila"); } break; case "modos": await Modos(a[1], a.Length > 2 ? a[2] : ""); break; case "menus": await Menus(a[1]); break; case "fps": await Fps(int.Parse(a[1])); break; default: await Comandos(); break; } } catch (Exception e) { GD.PrintErr("ERRO ", e); falhas++; }
        GD.Print("FIM"); GetTree().Quit(falhas > 0 ? 1 : 0);
    }
    void Catalogo()
    {
        var w = MapGen.Create(1, [0,6]);
        foreach (var k in Enum.GetValues<K>().Where(k => k >= K.Truck))
        {
            var e = w.Add(0,k,20,20);
            var v = Visao.Criar(w,e,this);
            if (Kit.Ico(v.Modelo) == null || v.FindChildren("*","MeshInstance3D",true,false).Count < 2)
                throw new InvalidOperationException($"Modelo incompleto: {k}");
            v.Atualizar(.1f,1,null);
            GD.Print($"Modelo OK {k}");
            v.QueueFree();
        }
    }
    async Task Fotos(string[] a)
    {
        int t = int.Parse(a[3]); J.Abrir(new Partida(Partida.Comeco(uint.Parse(a[1]), int.Parse(a[2]), 2, [0, 6, 3, 1], 0, 0))); J.Rodando = true; J.Hud.EmJogo(); if (OS.GetEnvironment("AINW_NEVOA") != "1") J.Nev.Ligada = false; J.Vitrine = OS.GetEnvironment("AINW_NEVOA") != "1"; J.Adiantar(t); J.Cam.Livre = false;
        for (int i = 4; i + 3 < a.Length; i += 4) { if (a[i] == "centro") J.Cam.Alvo = J.Cam.Limite / 2; else if (a[i] == "luta") { var l = J.W.Units.Where(e => e.Owner >= 0 && e.Cool > 0 && !e.D.IsWorker).ToList(); if (l.Count > 0) J.Cam.Alvo = J.V[l.MaxBy(e => l.Count(o => World.Dist2(e, o) < 60_000_000L))!.Id].Pos; } else if (a[i].StartsWith("base")) { int s = a[i].Length > 4 ? a[i][4] - '0' : 0; J.Cam.Alvo = J.V[(J.W.Builds.Find(b => b.T == K.Hq && b.Owner == s) ?? J.W.Builds.Find(b => b.T == K.Hq)!).Id].Pos + new Vector2(0, 4); } else J.Cam.Alvo = new(float.Parse(a[i]), float.Parse(a[i + 1])); J.Cam.Zoom = float.Parse(a[i + 2]); J.Cam.Pular(); J.Pausado = false; await Quadros(i == 4 ? 6 : 3); Foto(a[i + 3]); }
    }
    async Task Paineis(string pasta)
    {
        J.Local(0, 0, 1, 1, 5); await Ticks(30); J.Cam.Livre = false; await Foco(J.Base!, 34); var op = J.W.Units.First(u => u.Owner == 0 && u.T == K.Worker); J.Escolher([op.Id], false); await Quadros(20); Foto(pasta + "/p1.png"); J.Hud.Pagina = 1; await Quadros(20); Rico(); GetViewport().PushInput(new InputEventMouseMotion { Position = new(1330, 710), GlobalPosition = new(1330, 710) }, true); await Quadros(30); Foto(pasta + "/p2.png");
        J.Meu.Era = 3; var b = J.Base!; var c = J.W.Add(0, K.Cyber, b.Cx - 7, b.Cy - 9); var r = J.W.Add(0, K.Robotics, b.Cx + 4, b.Cy - 9); for (int i = 0; i < 9; i++) { var t = J.W.Add(0, new[] { K.Rifle, K.Humanoid, K.Tank }[i % 3], b.Cx - 5 + i, b.Cy - 4); t.Rank = i % 5; } J.Meu.Keys = 2; Rico(); await Ticks(12); J.Escolher([r.Id], false); J.Fila.Add(new(0, Cmd.Train, r.Id, (int)K.Humanoid)); J.Fila.Add(new(0, Cmd.Train, r.Id, (int)K.Spider)); await Ticks(25); GD.Print("AVANÇAR: " + string.Join(" / ", Enumerable.Range(1, 3).Select(e => Idioma.T($"Construções resistem {Defs.EraWall[e]}% a mais.\nTropas batem {Defs.EraSiege[e]}% mais forte em construções.").Replace("\n", " ")))); Foto(pasta + "/p3.png"); J.Tropa(); await Quadros(20); Foto(pasta + "/p4.png");
        var inim = J.W.Add(1, K.HeavyBot, b.Cx + 9, b.Cy - 3); J.Escolher([c.Id], false); await Ticks(6); J.Modo = Modo.Invadir; await Foco(inim, 26); var q = Tela(inim); GetViewport().PushInput(new InputEventMouseMotion { Position = q, GlobalPosition = q }, true); await Quadros(20); Foto(pasta + "/p5.png"); J.Hud.Pausa(); await Quadros(3); Foto(pasta + "/p6.png");
    }
    /// Todas as unidades e prédios lado a lado, para inspeção.
    async Task Desfile(string[] a)
    {
        J.Abrir(new Partida(Partida.Comeco(4, 0, 0, [int.Parse(a[1]), 6], 0, 0))); J.Vitrine = true; J.Nev.Ligada = false; J.Hud.EmJogo(); var w = J.W; J.Cam.Livre = false; int bx = 14, by = 34; var u = Enumerable.Range((int)K.Worker, (int)K.SeaLift + 1).Select(i => (K)i).ToList(); for (int i = 0; i < u.Count; i++) { var e = w.Add(0, u[i], bx + i % 8 * 3, by + i / 8 * 4); e.X += 500; }
        var pr = Enumerable.Range((int)K.Hq, (int)K.Cyber - (int)K.Hq + 1).Select(i => (K)i).ToList(); int x = 60, y = 72; foreach (var k in pr) { if (x + 5 > 96) { x = 60; y += 6; } w.Add(0, k, x, y); x += Defs.Of(k).Size + 1; } foreach (var k in new[] { K.Deer, K.Boar, K.Wolf }) w.Add(-1, k, bx + 24 + (int)k % 3 * 2, by + 8);
        J.Adiantar(1); foreach (var v in J.V.Values) if (!v.Predio) v.Giro = .5f; J.Rodando = false; J.Cam.Alvo = new((bx + 5) * 3, (by + 3) * 3); J.Cam.Zoom = 26; J.Cam.Pular(); await Quadros(5); Foto(a[2] + "/d1.png"); J.Cam.Alvo = new((bx + 17) * 3, (by + 4) * 3); J.Cam.Pular(); await Quadros(4); Foto(a[2] + "/d2.png"); J.Cam.Alvo = new((bx + 7) * 3, (by + 10) * 3); J.Cam.Pular(); await Quadros(4); Foto(a[2] + "/d3.png"); J.Cam.Alvo = new(84 * 3, 84 * 3); J.Cam.Zoom = 45; J.Cam.Pular(); await Quadros(4); Foto(a[2] + "/d4.png");
    }
    /// Fotos de perto: perto:<pasta>[:grupo]. Cada grupo parado e andando.
    async Task Perto(string[] a)
    {
        J.Abrir(new Partida(Partida.Comeco(1, 0, 0, [0, 6], 0, 0))); J.Espectador = true; J.Nev.Visible = false; J.Hud.EmJogo(); J.Hud.Visible = false; J.Cam.Livre = false; var w = J.W; foreach (var p in w.P) { p.Era = 3; for (int i = 0; i < 11; i++) p.Res[i] = 900; } var cam = new Camera3D { Near = .1f, Far = 600 }; AddChild(cam);
        async Task Grupo(string nome, K[] ks, int x, int y, int passo, float dist, float alto, float fov, int lado = 0)
        {
            if (a.Length > 2 && a[2] != nome) return; var l = ks.Select((k, i) => w.Add(lado, k, x + (i % 5) * passo, y + i / 5 * passo)).ToList(); J.Adiantar(w.Tick + 1); foreach (var e in l) J.V[e.Id].Giro = .35f; J.Rodando = true; var c = new Vector3((x + (Math.Min(5, l.Count) - 1) * passo / 2f + .5f) * 3, 0, (y + (l.Count - 1) / 5 * passo / 2f + .5f) * 3);
            async Task Tira(string n, Vector3 q) { cam.LookAtFromPosition(q + new Vector3(dist * .25f, alto, dist), q + new Vector3(0, alto * .28f, 0), Vector3.Up); cam.Fov = fov; cam.MakeCurrent(); J.Cam.Alvo = new(q.X, q.Z); await Quadros(4); Foto($"{a[1]}/{nome}-{n}.png"); }
            J.Rodando = false; await Quadros(6); await Tira("parado", c); J.Rodando = true; foreach (var e in l) J.Fila.Add(new(e.Owner, Cmd.Move, e.Id, e.Cx, e.Cy + 7)); double t0 = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t0 < 1500) await Quadros(1); var vs = l.Where(e => J.V.ContainsKey(e.Id)).Select(e => J.V[e.Id].Position).ToList(); var m = vs.Aggregate((p, q) => p + q) / vs.Count; await Tira("andando", m with { Y = 0 }); foreach (var e in l) if (w.Get(e.Id) != null) { e.X = 5000; e.Y = 5000; e.Hp = 0; }
        }
        await Grupo("ciborgues", [K.Aurora, K.Atlas, K.VectorBot], 30, 66, 2, 11, 4, 42);
        await Grupo("frota", [K.Truck, K.HoverBus, K.HoverTank, K.Ferry], 28, 72, 3, 22, 9, 42);
        await Grupo("naves", [K.Airliner, K.Shuttle, K.Interceptor], 28, 78, 5, 30, 17, 44);
        var bi = new[] { K.Worker, K.Rifle, K.Rocket, K.Sniper, K.Medic, K.Commando, K.Humanoid, K.HeavyBot, K.Dog, K.Scout }; int cx = w.Map.W / 2; await Grupo("robos", [K.Humanoid, K.Humanoid, K.Humanoid, K.HeavyBot, K.Dog], 30, 66, 1, 7.5f, 3.2f, 40, 1); await Grupo("povo", [K.Worker, K.Rifle, K.Sniper, K.Medic, K.Rocket], 30, 66, 1, 7f, 3f, 38); await Grupo("bichos", [K.Deer, K.Deer, K.Wolf, K.Boar], 30, 66, 1, 7.5f, 3.2f, 38, -1); await Grupo("gente", bi, 30, 66, 1, 9.5f, 4.2f, 38); await Grupo("carros", [K.Tank, K.Artillery, K.Apc, K.Spider, K.Siege], 28, 72, 3, 21, 9, 42); await Grupo("ar", [K.Gunship, K.Fighter, K.AirLift, K.Drone, K.Collector], 28, 78, 3, 24, 13, 42); int by = cx; while (w.Map.Pass(cx, by, Layer.Water, 0)) by--; await Grupo("mar", [K.Patrol, K.Destroyer, K.SeaLift], cx - 5, cx + 8, 4, 22, 8, 42);
    }
    /// Uma base de cada nação, para ver cores e bandeiras.
    async Task Bases(string pasta)
    {
        foreach (var (n, ns) in new[] { ("a", new[] { 0, 1, 4, 6 }), ("b", new[] { 2, 3, 5, 7 }) })
        {
            J.Abrir(new Partida(Partida.Comeco(1, 0, 0, ns, 0, 0))); J.Espectador = true; J.Nev.Visible = false; J.Hud.EmJogo(); J.Hud.Visible = false; J.Cam.Livre = false; var w = J.W; var cam = new Camera3D { Far = 900, Fov = 40 }; AddChild(cam); var pos = new List<Vector3>();
            for (int i = 0; i < 4; i++) { var q = w.Builds.First(e => e.Owner == i && e.T == K.Hq); int x = q.Cx, y = q.Cy; w.Add(i, K.Barracks, x + 4, y - 1); w.Add(i, K.Factory, x - 5, y - 1); foreach (var (k, dx, dy) in new[] { (K.Tank, 0, 5), (K.Rifle, 2, 5), (K.Rifle, 3, 5), (K.Humanoid, 4, 5), (K.Humanoid, 5, 5), (K.Humanoid, 6, 5), (K.Apc, -3, 5), (K.Commando, 3, 6), (K.HeavyBot, 5, 7), (K.Artillery, -6, 5), (K.Gunship, 0, 8) }) w.Add(i, k, x + dx, y + dy); pos.Add(new((x + .5f) * 3, 0, (y + 3) * 3)); }
            J.Adiantar(w.Tick + 2); foreach (var v in J.V.Values) if (v.E.D.IsUnit) v.Giro = .3f; J.Rodando = false; for (int i = 0; i < 4; i++) { var p = pos[i]; cam.LookAtFromPosition(p + new Vector3(4, 17, 27), p, Vector3.Up); cam.MakeCurrent(); J.Cam.Alvo = new(p.X, p.Z); await Quadros(5); Foto($"{pasta}/base-{n}{i}.png"); }
        }
    }
    /// Tira do passo, de lado: passo:<pasta>[:qual]. Oito quadros seguidos com a câmera acompanhando.
    async Task PassoLado(string[] a)
    {
        J.Abrir(new Partida(Partida.Comeco(1, 0, 0, [0, 6], 0, 0))); J.Espectador = true; J.Nev.Visible = false; J.Hud.EmJogo(); J.Hud.Visible = false; J.Cam.Livre = false; var w = J.W; var cam = new Camera3D { Near = .1f, Far = 400, Fov = 30 }; AddChild(cam);
        foreach (var (n, k) in new[] { ("operario", K.Worker), ("soldado", K.Rifle), ("robo", K.Humanoid), ("cervo", K.Deer), ("lobo", K.Wolf), ("carga", K.Worker) })
        {
            if (a.Length > 2 && a[2] != n) continue; var e = w.Add(k is K.Deer or K.Wolf ? -1 : 0, k, 24, 74); if (n == "carga") { e.Carry = 10; } J.Adiantar(w.Tick + 1); J.Rodando = true; if (e.Owner >= 0) J.Fila.Add(new(0, Cmd.Move, e.Id, 40, 74)); else { e.HomeX = 40; e.HomeY = 74; e.Order = Order.Move; e.TX = 40; e.TY = 74; } var v = J.V[e.Id]; double t0 = Time.GetTicksMsec(); int i = 0; var o = new Image[8];
            while (i < 8 && Time.GetTicksMsec() - t0 < 6000) { var p = v.Position + new Vector3(0, 1.25f, 0); cam.LookAtFromPosition(p + new Vector3(1.5f, .5f, 7.5f), p, Vector3.Up); cam.MakeCurrent(); J.Cam.Alvo = new(p.X, p.Z); await Quadros(1); if (Time.GetTicksMsec() - t0 > 1200 + i * 95) { var g = GetViewport().GetTexture().GetImage(); int h = g.GetHeight(), l = h * 3 / 4; o[i++] = g.GetRegion(new((g.GetWidth() - l) / 2, 0, l, h)); } }
            if (i == 8) { int l = o[0].GetWidth(), h = o[0].GetHeight(); var t = Image.CreateEmpty(l * 8, h, false, o[0].GetFormat()); for (int q = 0; q < 8; q++) t.BlitRect(o[q], new(0, 0, l, h), new(l * q, 0)); t.SavePng($"{a[1]}/passo-{n}.png"); } e.Hp = 0;
        }
    }
    /// Uma batalha pequena com a tela normal do jogo: vida, dano e arma à vista.
    async Task Combate(string pasta)
    {
        J.Abrir(new Partida(Partida.Comeco(1, 0, 0, [0, 2], 0, 0))); J.Nev.Ligada = false; J.Hud.EmJogo(); var w = J.W; J.Cam.Livre = false; int x = 26, y = 70; foreach (var (lado, dx) in new[] { (0, 0), (1, 9) }) { var ks = new[] { K.Rifle, K.Humanoid, K.Rocket, K.Rifle, K.Tank, K.HeavyBot, K.Humanoid, K.Dog }; for (int i = 0; i < ks.Length; i++) w.Add(lado, ks[i], x + dx + (i / 4) * (lado == 0 ? -2 : 2), y + i % 4 * 2); }
        J.Adiantar(w.Tick + 1); foreach (var e in w.Units.Where(e => e.Owner is 0 or 1 && e.X / 1000 > 15 && e.Y / 1000 > 60)) J.Fila.Add(new(e.Owner, Cmd.March, e.Id, e.Owner == 0 ? x + 8 : x + 1, e.Cy)); J.Rodando = true; J.Cam.Alvo = new((x + 4.5f) * 3, (y + 3.5f) * 3); J.Cam.Zoom = 17; J.Cam.Pular(); double t0 = Time.GetTicksMsec(); int n = 0; var tk = w.Units.First(u => u.T == K.Tank && u.Owner == 0); J.Escolher([tk.Id], false);
        while (Time.GetTicksMsec() - t0 < 9000 && n < 4) { await Quadros(1); if (Time.GetTicksMsec() - t0 > 2200 + n * 1100) Foto($"{pasta}/combate{n++}.png"); }
    }
    /// Conserto e cura com o mouse: conserto:<pasta>
    async Task Conserto(string pasta)
    {
        J.Local(0, 0, 1, 0, 7); await Ticks(3); var w = J.W; var b = J.Base!; int y = b.Cy + (b.Cy > w.Map.H / 2 ? -6 : 6); var op = w.Units.First(u => u.Owner == 0 && u.T == K.Worker); op.X = (b.Cx - 3) * 1000 + 500; op.Y = y * 1000 + 500;
        var tq = w.Add(0, K.Tank, b.Cx, y); var md = w.Add(0, K.Medic, b.Cx + 3, y); var so = w.Add(0, K.Rifle, b.Cx + 5, y); tq.Hp = 120; so.Hp = 15; J.Velocidade = 2; await Ticks(2); await Foco(tq, 24);
        J.Escolher([op.Id], false); await Quadros(12); await Clique(Tela(tq), MouseButton.Right); await Ticks(3); Ok(op.Order == Order.Build && op.Target == tq.Id, "botão direito manda o operário consertar o tanque"); await Ticks(45); Foto(pasta + "/conserto1.png"); Ok(tq.Hp > 120, $"tanque recupera vida ({tq.Hp})");
        so.Hp = 15; J.Escolher([md.Id], false); await Quadros(12); J.Modo = Modo.Reparar; await Quadros(3); Foto(pasta + "/conserto2.png"); await Clique(Tela(so)); await Ticks(4); Ok(J.Modo == Modo.Nada && md.Target == so.Id, "botão Curar manda o médico ao ferido"); await Ticks(12); Foto(pasta + "/conserto3.png"); Ok(so.Hp > 15, $"soldado recupera vida ({so.Hp})");
        tq.Hp = w.MaxHp(tq); J.Escolher([op.Id], false); J.Modo = Modo.Reparar; await Clique(Tela(so)); Ok(J.Modo == Modo.Reparar, "operário não cura gente"); J.Cancelar();
    }
    /// A base muda de cara a cada era; a inimiga só quando é vista.
    /// Fumaça, solda e peças que se mexem: só quando há trabalho.
    async Task Vida(string pasta)
    {
        J.Local(0, 0, 1, 0, 7); await Ticks(3); var w = J.W; var b = J.Base!; int s = b.Cy > w.Map.H / 2 ? -1 : 1, l = b.Cx > w.Map.W / 2 ? -1 : 1; J.Meu.Era = 3; J.Meu.Cap = 60;
        Entity Por(K k, int x, int y) => w.Add(0, k, b.Cx + x * l, b.Cy + y * s);
        Por(K.Nuclear, 7, -1); var termica = Por(K.Thermal, 7, 4); var refino = Por(K.Refinery, 3, 6); var robo = Por(K.Robotics, -1, 6); var fab = Por(K.Factory, 7, 9); Por(K.Cyber, 3, 10); Por(K.Radar, -1, 10); Por(K.Laser, 0, 13); Por(K.AntiAir, 3, 14); var quartel = Por(K.Barracks, 11, 2); for (int i = 0; i < 4; i++) Por(K.Solar, 11, 6 + i * 2);
        J.Hud.EmJogo(); J.Nev.Ligada = false; J.Cam.Livre = false; J.Meu.Res[(int)Res.Oil] = 0; await Ticks(45); await Quadros(12);
        async Task Olhar(Entity e, float z, string f) { J.Cam.Alvo = J.V[e.Id].Pos; J.Cam.Zoom = z; J.Cam.Pular(); await Quadros(6); Foto($"{pasta}/{f}.png"); }
        Ok(!J.V[termica.Id].Soprando, "termelétrica sem óleo não solta fumaça"); Ok(!J.V[robo.Id].Soprando && !J.V[fab.Id].Soprando, "robótica e fábrica paradas não soldam"); float g0 = J.V[robo.Id].Gesto; await Quadros(20); Ok(J.V[robo.Id].Gesto == g0, "braços parados sem produção");
        var poco = Por(K.OilRig, 6, 13); Rico(); await Ticks(5); J.Fila.Add(new(0, Cmd.Train, robo.Id, (int)K.Humanoid)); J.Fila.Add(new(0, Cmd.Train, fab.Id, (int)K.Tank)); await Ticks(45); J.Cam.Alvo = J.V[robo.Id].Pos; J.Cam.Zoom = 60; J.Cam.Pular(); await Quadros(30);
        Ok(J.V[termica.Id].Soprando, "termelétrica com óleo solta fumaça"); Ok(robo.Queue.Count > 0 && J.V[robo.Id].Soprando, "robótica produzindo solda"); Ok(J.V[robo.Id].Gesto != g0, "braços trabalham"); Ok(fab.Queue.Count > 0 && J.V[fab.Id].Soprando, "fábrica produzindo solda"); Ok(J.V[poco.Id].Soprando, "poço com chama de alívio");
        await Olhar(refino, 62, "vida1"); await Olhar(robo, 26, "vida2"); await Olhar(termica, 32, "vida3"); await Olhar(poco, 30, "vida4"); await Olhar(fab, 24, "vida5"); await Olhar(w.Builds.First(q => q.T == K.Cyber && q.Owner == 0), 26, "vida6");
    }
    /// Frota magnética, naves e barco na câmera do jogo: torre que mira, hélices que giram, casco na água.
    async Task Frota(string pasta)
    {
        J.Abrir(new Partida(Partida.Comeco(1, 0, 0, [0, 2], 0, 0))); J.Nev.Ligada = false; J.Hud.EmJogo(); J.Cam.Livre = false; var w = J.W; int m = w.Map.W / 2, x = 0, y = 0, melhor = -1;
        for (int j = 20; j < w.Map.H - 20; j++) for (int i = 20; i < w.Map.W - 20; i++) { int livre = 0; for (int r = 0; r <= 9; r++) for (int d = -4; d <= 4; d++) if (w.Map.Free(i + r, j + d) && !w.Map.Water[(j + d) * w.Map.W + i + r]) livre++; if (livre > melhor) { melhor = livre; x = i; y = j; } }
        var th = w.Add(0, K.HoverTank, x + 1, y); var bus = w.Add(0, K.HoverBus, x, y + 3); var nave = w.Add(0, K.Shuttle, x + 1, y - 3); var cac = w.Add(0, K.Interceptor, x + 5, y - 3); J.Adiantar(w.Tick + 1); J.Rodando = true; await Quadros(6);
        async Task Olhar(Entity e, float z, string f) { J.Cam.Alvo = J.V[e.Id].Pos; J.Cam.Zoom = z; J.Cam.Pular(); await Quadros(6); Foto($"{pasta}/{f}.png"); }
        Node3D Peca(Entity e, string n) => (Node3D)J.V[e.Id].FindChildren("*", "MeshInstance3D", true, false).First(q => q is MeshInstance3D g && g.Mesh == Kit.Part(J.V[e.Id].Modelo, n));
        var helice = Peca(nave, "rotor"); float h0 = helice.Rotation.Y; await Quadros(5); Ok(helice.Rotation.Y != h0, "hélices da nave giram"); await Olhar(bus, 18, "onibus"); await Olhar(nave, 26, "nave"); await Olhar(cac, 26, "interceptora");
        var ini = w.Add(1, K.Tank, x + 7, y + 1); int vida = ini.Hp; J.Fila.Add(new(0, Cmd.Attack, th.Id, ini.Id)); var torre = Peca(th, "arma"); var t0 = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t0 < 12000 && ini.Hp == vida) await Quadros(1); await Quadros(4); var frente = torre.GlobalBasis.Z; var rumo = (J.V[ini.Id].GlobalPosition - J.V[th.Id].GlobalPosition) with { Y = 0 }; Ok(ini.Hp < vida, "tanque magnético acerta o alvo"); Ok((frente with { Y = 0 }).Normalized().Dot(rumo.Normalized()) > .9f, "a torre aponta para o alvo"); await Olhar(th, 18, "tanque");
        int by = m; while (w.Map.Pass(m, by, Layer.Water, 0)) by--; var barco = w.Add(0, K.Ferry, m - 2, m + 8); await Quadros(20); J.Fila.Add(new(0, Cmd.Move, barco.Id, m + 5, m + 8)); await Ticks(12); await Olhar(barco, 18, "barco");
    }
    /// Energia e defesa de perto: painéis, eólica, firewall e uma linha de muro com quina, ponta e portão.
    async Task Defesa(string pasta)
    {
        J.Local(0, 0, 1, 0, 7); await Ticks(3); var w = J.W; var b = J.Base!; int s = b.Cy > w.Map.H / 2 ? -1 : 1, l = b.Cx > w.Map.W / 2 ? -1 : 1;
        Entity Por(K k, int x, int y) => w.Add(0, k, b.Cx + x * l, b.Cy + y * s);
        var solar = Por(K.Solar, 6, 0); Por(K.Solar, 6, 2); var vento = Por(K.Wind, 9, 1); var fw = Por(K.Firewall, 6, 5); Entity gate = null!, quina = null!; for (int x = -4; x <= 4; x++) { if (x == 0) gate = Por(K.Gate, x, 9); else if (x == 4) quina = Por(K.Wall, x, 9); else Por(K.Wall, x, 9); } for (int y = 10; y <= 12; y++) Por(K.Wall, 4, y); var so = Por(K.Rifle, 1, 12);
        J.Hud.EmJogo(); J.Nev.Ligada = false; J.Cam.Livre = false; await Ticks(25); await Quadros(12);
        async Task Olhar(Entity e, float z, string f) { J.Cam.Alvo = J.V[e.Id].Pos; J.Cam.Zoom = z; J.Cam.Pular(); await Quadros(6); Foto($"{pasta}/{f}.png"); }
        int Pecas(Entity e) => J.V[e.Id].FindChildren("*", "MeshInstance3D", true, false).Count; Ok(Pecas(quina) > 0 && Pecas(gate) > 1, "muro e portão têm peças"); Ok(Kit.Ico("firewall") != null && Kit.Ico("muro") != null, "ícones de defesa");
        await Olhar(solar, 20, "solar"); await Olhar(vento, 34, "eolica"); await Olhar(fw, 20, "firewall"); await Olhar(gate, 20, "portao"); await Olhar(quina, 20, "quina"); await Olhar(gate, 46, "geral");
        so.X = gate.X; so.Y = gate.Y + 1200 * s; await Ticks(20); await Olhar(gate, 20, "portao_aberto"); so.Y = gate.Y + 6000 * s; await Ticks(12);
        for (int e = 0; e < 4; e++) // a muralha acompanha a era
        {
            J.Meu.Era = e; var t0 = Time.GetTicksMsec(); await Ticks(2); while ((J.V[quina.Id].EraVista != e || J.V[gate.Id].EraVista != e || J.V[quina.Id].Trocando || J.V[gate.Id].Trocando || Time.GetTicksMsec() - t0 < 6000) && Time.GetTicksMsec() - t0 < 15000) await Quadros(1);
            Ok(J.V[quina.Id].Modelo == new[] { "muro_e0", "muro_e1", "muro", "muro_e3" }[e] && J.V[gate.Id].Modelo == new[] { "portao_e0", "portao_e1", "portao", "portao_e3" }[e], $"muralha na {Defs.EraNames[e]}"); await Olhar(gate, 20, $"muralha{e}"); await Olhar(quina, 20, $"quina{e}");
        }
    }
    async Task Eras(string pasta)
    {
        var tropa = new List<Entity>(); J.Local(0, 0, 1, 0, 7); await Ticks(3); var w = J.W; var b = J.Base!; var ini = w.Builds.First(q => q.T == K.Hq && q.Owner == 1); int s = b.Cy > w.Map.H / 2 ? -1 : 1, l = b.Cx > w.Map.W / 2 ? -1 : 1;
        foreach (var (k, x, y) in new[] { (K.House, 5, -2), (K.House, 5, 1), (K.Barracks, 6, 5), (K.Farm, 1, 6), (K.Depot, -3, 5), (K.Turret, 4, 4), (K.Turret, -5, 2) }) w.Add(0, k, b.Cx + x * l, b.Cy + y * s);
        int fila = 0; foreach (var k in new[] { K.Worker, K.Rifle, K.Rocket, K.Sniper, K.Medic, K.Commando }) { var u = w.Add(0, k, b.Cx, b.Cy + 5 * s); u.X = (int)((b.Cx - 2 + fila++ * 1.1f) * 1000); u.Y = (b.Cy + 9 * s) * 1000 + 500; tropa.Add(u); }
        await Ticks(3); J.Hud.EmJogo(); var olho = new Vector2(b.Cx + 2 * l + .5f, b.Cy + 2.5f * s) * Terreno.T; J.Cam.Alvo = olho; J.Cam.Zoom = 48; J.Cam.Pular(); await Quadros(8); Foto($"{pasta}/era0.png"); Ok(J.V[b.Id].EraVista == 0 && J.V[b.Id].Modelo == "bastiao_e0", "a base começa de lona e madeira");
        async Task Retrato(int e) { J.Cam.Alvo = new((float)tropa.Average(u => u.X) / 1000f * Terreno.T, (float)tropa.Average(u => u.Y) / 1000f * Terreno.T); J.Cam.Zoom = 17; J.Cam.Pular(); await Quadros(8); Foto($"{pasta}/tropa{e}.png"); J.Cam.Alvo = olho; J.Cam.Zoom = 48; J.Cam.Pular(); }
        await Retrato(0); Ok(J.V[tropa[1].Id].Modelo == "soldado_e0", "o fuzileiro começa com sucata");
        for (int e = 1; e <= 3; e++)
        {
            w.P[0].Era = w.P[1].Era = e; var t0 = Time.GetTicksMsec(); await Ticks(2); while (Time.GetTicksMsec() - t0 < 1500) await Quadros(1); Foto($"{pasta}/virada{e}.png"); bool Falta() => J.V.Values.Any(v => v.E.Owner == 0 && Visao.Evolui(v.E.T) && (v.EraVista != e || v.Trocando)); while (Falta() && Time.GetTicksMsec() - t0 < 25000) await Quadros(1); await Quadros(30); Foto($"{pasta}/era{e}.png");
            Ok(J.V.Values.Where(v => v.E.Owner == 0 && Visao.Evolui(v.E.T)).All(v => v.EraVista == e && !v.Trocando), $"construções e tropas chegaram à {Defs.EraNames[e]}"); await Retrato(e); Ok(J.V[ini.Id].EraVista == 0, "a base inimiga não muda aos olhos de quem não a vê");
        }
        w.Add(0, K.Scout, ini.Cx + 5, ini.Cy + 5); await Ticks(12); await Quadros(4); Ok(J.V[ini.Id].EraVista == 3 || J.V[ini.Id].Trocando, "vista de perto, a base inimiga mostra a era certa");
        foreach (var k in new[] { K.Hq, K.House, K.Depot, K.Farm, K.Barracks, K.Turret, K.Wall, K.Gate, K.Worker, K.Rifle, K.Rocket, K.Sniper, K.Medic, K.Commando }) for (int e = 0; e < 4; e++) { w.P[0].Era = e; Ok(Kit.Ico(Visao.Icone(w, k, 0)) != null, $"ícone de {k} na era {e}"); }
    }
    void Certo(bool ok, string t) { GD.Print((ok ? "OK    " : "FALHA ") + t); if (!ok) falhas++; }
    async Task Clicar(Vector2 p, bool dir = false) { foreach (bool b in new[] { true, false }) { GetViewport().PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p }, true); GetViewport().PushInput(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = dir ? MouseButton.Right : MouseButton.Left, Pressed = b }, true); await Quadros(2); } }
    /// Os dois modos novos: telas, e uma jogada completa de cada um com mouse e teclado de verdade.
    async Task Modos(string pasta, string so)
    {
        if (so is "" or "menu")
        {
            J.AbrirVitrine(); await Quadros(3); J.Hud.AjudaModos(J.Hud.Menu); await Quadros(3); Foto($"{pasta}/m4.png"); J.Hud.EscolherModo(); await Quadros(3); Foto($"{pasta}/m1.png"); foreach (var b in J.Hud.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.Text == "" && b.CustomMinimumSize.Y > 300).Skip(1).Take(1)) b.EmitSignal(BaseButton.SignalName.Pressed); await Quadros(3); Foto($"{pasta}/m2.png");
            J.Sala = new Servidor(47999); J.Rede = new Cliente("127.0.0.1", 47999, "Ana", "teste1"); for (int i = 0; i < 60; i++) await Quadros(1); J.Rede.Mandar("MODO|1"); for (int i = 0; i < 60; i++) await Quadros(1); Foto($"{pasta}/m3.png"); J.Rede.Mandar("PRONTO|1"); for (int i = 0; i < 300 && J.Vitrine; i++) await Quadros(1); Certo(!J.Vitrine && J.W.Modo == World.Controle && J.W.P.Length == 2, "uma pessoa sozinha começa o cooperativo pela sala"); J.Sair(); await Quadros(2);
        }
        if (so is "" or "controle")
        {
            J.Local(0, 0, 1, 1, 5, World.Controle); await Ticks(20); await Foco(J.Base!, 40); Foto($"{pasta}/c1.png"); int ci = J.W.Cidades.FindIndex(c => c.Amount == 2); var cid = J.W.Cidades[ci]; foreach (var u in J.W.Units.Where(u => u.Owner == J.W.Rebel).ToList()) u.Hp = 0; var t = Enumerable.Range(0, 5).Select(i => J.W.Add(0, K.Rifle, cid.Cx - 3 + i, cid.Oy + 8)).ToList(); await Ticks(6);
            await Foco(cid, 30); J.Escolher(t.Select(x => x.Id), false); await Quadros(4); await Clicar(Tela(cid), true); await Ticks(70); Foto($"{pasta}/c2.png"); Certo(t.Any(x => x.Order == Order.Rescue), "botão direito manda limpar a cidade"); await Ticks(80); Certo(J.W.Fragmentos.Sum() > 0, "limpar dá fragmento"); Foto($"{pasta}/c3.png");
            for (int f = 0; f < 4; f++) J.W.Fragmentos[f] = 5 - f; Rico(); J.Escolher([J.Base!.Id], false); await Foco(J.Base!, 34); await Quadros(20); Foto($"{pasta}/c4.png"); J.Pedir(J.Base!, Tech.Cura); J.Velocidade = 8; await Ticks(620); Certo(J.W.Cura[0], "o centro de comando pesquisa o antivírus"); J.Velocidade = 1;
            for (int f = 0; f < 3; f++) J.W.Cura[f] = true; J.W.Fragmentos[3] = 5; Rico(); J.Pedir(J.Base!, Tech.Cura + 3); J.Velocidade = 8; for (int i = 0; i < 3000 && J.Rodando; i++) await Quadros(1); J.Velocidade = 1; await Quadros(5); Certo(J.W.Over && J.W.Venceu(0), "quatro antivírus vencem"); Foto($"{pasta}/c5.png");
            J.Local(0, 0, 1, 1, 6, World.Controle); J.W.Surtos = 7; foreach (var c in J.W.Cidades) c.Amount = 3; J.W.ProxInfeccao = J.W.Tick + 5; for (int i = 0; i < 600 && J.Rodando; i++) await Quadros(1); await Quadros(5); Certo(J.W.Over && !J.W.Venceu(0), "oito surtos perdem"); Foto($"{pasta}/c6.png");
        }
        if (so is "" or "colonias")
        {
            J.Local(0, 0, 3, 1, 5, World.Colonias); await Ticks(20); await Foco(J.Base!, 60); await Quadros(10); Foto($"{pasta}/k1.png"); J.Cam.Alvo = J.Cam.Limite / 2 + new Vector2(20, 6); J.Cam.Zoom = 430; J.Cam.Pular(); await Quadros(10); Foto($"{pasta}/k2.png");
            await Foco(J.Base!, 44); var op = J.W.Units.First(u => u.Owner == 0 && u.T == K.Worker); Rico(); J.Escolher([op.Id], false); await Quadros(15); J.Preparar(K.Road); await Quadros(5); int l = Enumerable.Range(0, 72).Where(i => J.W.PodeEstrada(0, i)).OrderBy(i => Tabuleiro3D.No(J.W.MeioDe(i)).DistanceTo(J.Cam.Alvo)).First(); var g = Tabuleiro3D.No(J.W.MeioDe(l)); J.Cam.Alvo = g; J.Cam.Pular(); await Quadros(3); var q = J.Cam.UnprojectPosition(Terreno.Chao(g.X + 4, g.Y + 3)); GetViewport().PushInput(new InputEventMouseMotion { Position = q, GlobalPosition = q }, true); await Quadros(10); Foto($"{pasta}/k3.png"); await Clicar(q); J.Velocidade = 6; await Ticks(500); J.Velocidade = 1; Certo(J.W.NoLado(l) is { Done: true, Owner: 0 }, "estrada encaixa no lado e fica pronta"); await Quadros(5); Foto($"{pasta}/k4.png");
            Rico(); int f0 = J.Meu.Res[3]; GetViewport().PushInput(new InputEventKey { Keycode = Key.M, PhysicalKeycode = Key.M, Pressed = true }, true); await Quadros(20); Foto($"{pasta}/k5.png"); J.Fila.Add(new(0, Cmd.Offer, 0, (int)Res.Wood, (int)Res.Iron, 11)); await Ticks(3); Certo(J.W.Mesa[0].Aberta || J.Meu.Res[3] != f0, "proposta vai para a mesa"); await Quadros(15); Foto($"{pasta}/k6.png");
            var col = J.W.Builds.First(b => b.Owner == 0 && b.T == K.Colony); J.Escolher([col.Id], false); Rico(); await Quadros(15); Foto($"{pasta}/k7.png"); J.Pedir(col, Tech.Metropole); J.Velocidade = 6; await Ticks(230); J.Velocidade = 1; Certo(J.W.Builds.Exists(b => b.Owner == 0 && b.T == K.Metropolis), "colônia vira metrópole"); GetViewport().PushInput(new InputEventKey { Keycode = Key.M, PhysicalKeycode = Key.M, Pressed = true }, true); await Foco(J.W.Builds.First(b => b.T == K.Metropolis && b.Owner == 0), 24); await Quadros(10); Foto($"{pasta}/k8.png");
            var p = new Partida(Partida.Comeco(7, 1, 1, [0, 3, 5, 6], 0, 0, World.Colonias)); J.Abrir(p); J.Hud.EmJogo(); J.Rodando = true; J.Adiantar(5200); J.Cam.Livre = false; J.Cam.Alvo = J.Cam.Limite / 2; J.Cam.Zoom = 200; J.Cam.Pular(); await Quadros(12); Foto($"{pasta}/k9.png"); J.Velocidade = 8; for (int i = 0; i < 9000 && J.Rodando && J.W.Tick < 20000; i++) { J.Meu.Alive = true; await Quadros(1); if (i % 50 == 0 && J.W.Tick > 6500) J.W.Invencoes[2] = 6; } await Quadros(5); Certo(J.W.Over, "dez pontos encerram"); Foto($"{pasta}/k10.png");
        }
    }
    async Task Menus(string pasta) { J.AbrirVitrine(); await Quadros(3); Foto($"{pasta}/menu.png"); J.Hud.Nova(); await Quadros(2); Foto($"{pasta}/nova.png"); J.Hud.Online(); await Quadros(2); Foto($"{pasta}/online.png"); J.Hud.Opcoes0(); await Quadros(2); Foto($"{pasta}/opcoes.png"); }
    /// AINW_POP=250 no teste fps: completa o exército de cada nação até esse tamanho.
    void Encher(int pop) { var ks = new[] { K.Rifle, K.Tank, K.Rocket, K.Humanoid, K.Gunship, K.Artillery }; foreach (var h in J.W.Builds.Where(b => b.T == K.Hq).ToList()) { int n = J.W.Units.Where(u => u.Owner == h.Owner).Sum(u => u.D.Pop); for (int k = 0; n < pop; k++) { if (J.W.Spawn(h, ks[k % ks.Length]) is not { } u) break; n += u.D.Pop; } } J.Adiantar(J.W.Tick + 5); }
    async Task Fps(int t)
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); J.Abrir(new Partida(Partida.Comeco(4, 0, 2, [0, 6, 3, 1], 0, 0))); J.Espectador = true; J.Nev.Ligada = false; J.Adiantar(t); if (int.TryParse(OS.GetEnvironment("AINW_POP"), out int cheio)) Encher(cheio); J.Rodando = true; J.Hud.EmJogo(); J.Cam.Livre = false; J.Cam.Alvo = J.V[J.W.Builds.First(b => b.T == K.Hq).Id].Pos; GD.Print($"unidades {J.W.Units.Count}, prédios {J.W.Builds.Count}"); var rid = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(rid, true);
        // tempo de processador por linha de execução: não muda quando outros programas disputam a máquina
        static Dictionary<string, long> Linhas() { var r = new Dictionary<string, long>(); foreach (var d in System.IO.Directory.GetDirectories("/proc/self/task")) try { var x = System.IO.File.ReadAllText(d + "/schedstat").Split(' '); r[System.IO.Path.GetFileName(d) + " " + System.IO.File.ReadAllText(d + "/comm").Trim()] = long.Parse(x[0]); } catch (Exception) { } return r; }
        async Task Mede(string n) { await Quadros(20); J.TRegras = J.TSinc = J.TAnim = J.TResto = J.THud = 0; int t0 = J.W.Tick; var antes = Linhas(); int k = 0; double cpu = 0, gpu = 0, pr = 0; var q = new List<double>(); ulong u = Time.GetTicksUsec(), fim = u + 2_500_000; while (Time.GetTicksUsec() < fim) { await Quadros(1); ulong x = Time.GetTicksUsec(); q.Add((x - u) / 1000.0); u = x; k++; cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid); gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid); pr += Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000; } var dep = Linhas(); GD.Print($"   cpu/quadro {n}: " + string.Join(", ", dep.Select(x => (x.Key, V: (x.Value - antes.GetValueOrDefault(x.Key)) / 1e6 / k)).OrderByDescending(x => x.V).Take(5).Select(x => $"{x.Key} {x.V:F1} ms")) + $"; regras {J.TRegras / k:F1} ({J.TRegras / Math.Max(1, J.W.Tick - t0):F1} por tick), tela do tick {J.TSinc / k:F1}, animação {J.TAnim / k:F1}, resto {J.TResto / k:F1}, painel {J.THud / k:F1}"); q.Sort(); GD.Print($"quadros/s {1000 / q.Average():F0} {n}: 1% piores {1000 / q[^(k / 100 + 1)]:F0}, processo {pr / k:F1} ms, desenho cpu {cpu / k:F1} ms, placa {gpu / k:F1} ms, chamadas {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}, objetos {Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame)}, tri {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame):N0}"); }
        if (OS.GetEnvironment("AINW_MURO") == "1") // custo de uma muralha de 100 lances na tela, era por era
        {
            var hq = J.W.Builds.First(b => b.T == K.Hq); int lado = hq.Owner; J.Cam.Zoom = 80; J.Cam.Pular(); var mu = new List<Entity>(); for (int y = -9; y <= 9 && mu.Count < 100; y += 3) for (int x = -9; x <= 9 && mu.Count < 100; x++) mu.Add(J.W.Add(lado, K.Wall, hq.Cx + x, hq.Cy + y));
            await Quadros(30); J.Rodando = false; foreach (var m in mu) J.V[m.Id].Visible = false; await Mede("sem muralha"); for (int e = 0; e < 4; e++) { foreach (var m in mu) { J.V[m.Id].Evoluir(e); J.V[m.Id].Visible = true; } await Mede($"{mu.Count} lances na era {e}"); } return;
        }
        if (OS.GetEnvironment("AINW_FUMO") == "1") { J.Cam.Zoom = 80; J.Cam.Pular(); GD.Print($"prédios soprando: {J.V.Values.Count(v => v.Soprando)}"); for (int i = 0; i < 6; i++) { Visao.SemSopro = i % 2 == 1; await Quadros(20); GD.Print($"soprando agora: {J.V.Values.Count(v => v.Soprando)}"); await Mede(Visao.SemSopro ? "sem fumaça" : "com fumaça"); } return; }
        foreach (float z in new[] { 34f, 80f }) { J.Cam.Zoom = z; J.Cam.Pular(); await Mede($"zoom {z}"); } J.Rodando = false; await Mede("regras paradas"); J.Hud.Visible = false; await Mede("sem painéis"); J.SetProcess(false); await Mede("sem animação"); GetViewport().Disable3D = true; await Mede("CONTROLE sem 3D"); GetViewport().Disable3D = false; J.SetProcess(true);
    }
    void Ok(bool c, string n) { GD.Print((c ? "ok     " : "FALHOU ") + n); if (!c) falhas++; }
    void Mouse(Vector2 p, MouseButton b, bool d) => GetViewport().PushInput(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = d }, true);
    async Task Clique(Vector2 p, MouseButton b = MouseButton.Left) { GetViewport().PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p }, true); Input.WarpMouse(p); Mouse(p, b, true); Mouse(p, b, false); await Quadros(1); }
    async Task Tecla(Key k) { foreach (bool d in new[] { true, false }) GetViewport().PushInput(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = d }, true); await Quadros(1); }
    async Task Ticks(int n) { int f = J.W.Tick + n; for (int i = 0; i < 30000 && J.W.Tick < f && J.Rodando; i++) await Quadros(1); }
    Vector2 Tela(Entity e) => J.V.TryGetValue(e.Id, out var v) ? J.Cam.UnprojectPosition(v.Voo > 0 ? v.Centro : v.Position + Vector3.Up * v.AlturaTotal * .4f) : J.Cam.UnprojectPosition(Terreno.Chao(e.X * Visao.M, e.Y * Visao.M));
    async Task Foco(Entity e, float z = 30) { J.Cam.Livre = false; J.Cam.Zoom = z; J.Ir(e); J.Cam.Pular(); await Quadros(2); }
    void Rico() { foreach (var p in new[] { J.Meu }) for (int i = 0; i < 11; i++) p.Res[i] = 900; }
    async Task Comandos()
    {
        J.Local(0, 0, 1, 0, 7); J.Velocidade = 6; await Ticks(3); var w = J.W; var eu = w.Units.Where(u => u.Owner == 0).ToList(); Ok(eu.Count == 3, "começa com três"); Ok(J.Meu.Vis.Count(v => v > 0) < w.Map.W * w.Map.H / 8, "o resto do mapa está escuro"); Ok(J.V.Values.Where(v => v.E.Owner == 1).All(v => !v.Visible), "o inimigo não aparece");
        var op = eu.First(u => u.T == K.Worker); await Foco(op); await Clique(Tela(op)); Ok(J.Sel.Count == 1 && J.Sel[0] == op.Id, "clique escolhe o operário"); var arv = w.Nodes.Where(n => n.T == K.Tree && w.See(0, n.Cx, n.Cy) > 0).MinBy(n => World.Dist2(n, op))!; await Foco(arv); await Clique(Tela(arv), MouseButton.Right); await Ticks(2); Ok(op.Order == Order.Gather && w.Get(op.Target)?.T == K.Tree, $"botão direito na árvore manda coletar ({op.Order} {w.Get(op.Target)?.T})");
        int mad = J.Meu.Res[1]; await Ticks(400); Ok(J.Meu.Res[1] > mad, "a madeira chega à base"); await Tecla(Key.H); await Ticks(2); Ok(J.Selecao.First().T == K.Hq, "H escolhe a base"); int com = J.Meu.Res[0]; await Quadros(12); await Tecla(Key.Q); await Ticks(3); Ok(J.Base!.Queue.Count == 1 && J.Meu.Res[0] == com - 50, "Q treina operário e cobra comida"); await Ticks(130); Ok(w.Units.Count(u => u.Owner == 0 && u.T == K.Worker) == 2, "o operário nasce");
        Rico(); J.Escolher([op.Id], false); await Quadros(12); await Tecla(Key.Q); await Quadros(12); Ok(J.Hud.Pagina == 1, "Q abre o menu Economia"); await Tecla(Key.Q); Ok(J.Modo == Modo.Construir && J.Construcao == K.House, "Q de novo prepara o alojamento"); await Foco(J.Base!, 40); Vector2 ponto = default; for (int r = 5; r < 12 && ponto == default; r++) for (int d = 0; d < 8; d++) { var q = new Vector2I(J.Base!.Cx + (int)(r * Math.Cos(d * .785)), J.Base.Cy + (int)(r * Math.Sin(d * .785))); if (w.CanPlace(0, K.House, q.X, q.Y)) { ponto = J.Cam.UnprojectPosition(new((q.X + 1) * 3, 0, (q.Y + 1) * 3)); break; } } await Clique(ponto); await Ticks(3); var casa = w.Builds.Find(b => b.T == K.House); Ok(casa != null, "clique constrói"); Ok(op.Order == Order.Build, "o operário vai construir"); int cap = J.Meu.Cap; await Ticks(420); Ok(casa!.Done && J.Meu.Cap == cap + 8, "a casa fica pronta e aumenta o limite");
        J.Escolher([op.Id], false); await Quadros(2); J.Preparar(K.Wall); await Foco(J.Base!, 45); var a = J.Cam.UnprojectPosition(new((J.Base!.Cx + 6) * 3, 0, (J.Base.Cy - 7) * 3)); var b2 = J.Cam.UnprojectPosition(new((J.Base.Cx + 12) * 3, 0, (J.Base.Cy - 7) * 3)); Input.WarpMouse(a); await Quadros(1); Mouse(a, MouseButton.Left, true); Input.WarpMouse(b2); await Quadros(2); Mouse(b2, MouseButton.Left, false); await Ticks(3); Ok(w.Builds.Count(b => b.T == K.Wall) >= 3, $"arrastar faz uma linha de muro ({w.Builds.Count(b => b.T == K.Wall)})");
        Rico(); J.Meu.Era = 3; var ini = w.Units.First(u => u.Owner == 1 && u.D.IsWorker); var lab = w.Add(0, K.Cyber, J.Base.Cx - 8, J.Base.Cy - 9); J.Meu.Keys = 3; var alvo = w.Add(1, K.Tank, J.Base.Cx + 5, J.Base.Cy + 4); alvo.Hp = 99999; await Ticks(6); J.Escolher([lab.Id], false); await Quadros(12); await Tecla(Key.W); Ok(J.Modo == Modo.Invadir, "W no AI Security liga a mira de invasão"); for (int i = 0; i < 3 && alvo.Owner == 1; i++) { J.Modo = Modo.Invadir; await Foco(alvo, 25); await Clique(Tela(alvo)); await Ticks(3); } Ok(alvo.Owner == 0 && J.Meu.Hacked[1] == 1, "a invasão toma o tanque inimigo"); alvo.Hp = 360;
        for (int i = 0; i < 5; i++) w.Add(0, K.Rifle, J.Base.Cx - 3 + i, J.Base.Cy + (J.Base.Cy > 56 ? -5 : 5)); await Ticks(2); await Tecla(Key.P); Ok(J.Sel.Count >= 6, $"P escolhe a tropa ({J.Sel.Count})"); await Foco(J.Base!, 40); await Clique(GetViewport().GetVisibleRect().Size / 2 + new Vector2(260, -160), MouseButton.Right); await Ticks(3); Ok(J.Minhas.Count(e => e.Order == Order.March) >= 5, "botão direito no chão manda avançar"); Ok(J.Minhas.Select(e => (e.TX, e.TY)).Distinct().Count() >= 5, "cada um vai para um ponto");
        await Tecla(Key.Space); int tk = w.Tick; await Quadros(15); Ok(w.Tick == tk && J.Pausado, "espaço pausa"); ulong h = w.Hash(); Ok(J.Rodando, "jogo rodando"); J.Pausado = false; J.Local(2, 1, 3, 1, 9); J.Velocidade = 30; await Ticks(1200); h = J.W.Hash(); tk = J.W.Tick; Ok(J.Salvar("teste"), "salva"); J.Carregar("teste"); Ok(J.W.Tick == tk && J.W.Hash() == h, "carrega exatamente igual"); DirAccess.RemoveAbsolute($"{Jogo.Pasta}/teste.ainw");
        J.Hud.Pausa(); await Quadros(2); Ok(J.Hud.Aberto && J.Pausado, "menu de pausa"); J.Pausado = false; J.Hud.EmJogo(); // online: sala neste aparelho com um computador
        J.Sala = new Servidor(0) { IntervaloMs = 20 }; J.Rede = new Cliente("127.0.0.1", J.Sala.PortaReal, "Teste", "chaveteste"); var velho = J.W; for (int i = 0; i < 300 && !J.Hud.Aberto; i++) await Quadros(1); Ok(J.Hud.Aberto, "a sala aparece"); J.Rede.Mandar("BOTS|3"); J.Rede.Mandar("PRONTO|1"); for (int i = 0; i < 900 && (J.W == velho || J.W.Tick < 80); i++) await Quadros(1); Ok(J.W != velho && J.W.Tick >= 80 && J.W.P.Length == 5, $"partida online anda ({J.W.Tick})"); op = J.W.Units.First(u => u.Owner == J.Eu && u.T == K.Worker); J.Escolher([op.Id], false); J.Ordenar(new(op.X * Visao.M + 9, op.Y * Visao.M), null, false); for (int i = 0; i < 200 && op.Order != Order.Move; i++) await Quadros(1); Ok(op.Order == Order.Move, "ordem online vai e volta"); J.Rede.Dispose(); J.Sala.Dispose(); J.Rede = null; J.Sala = null;
        J.Local(0, 3, 1, 0, 11); J.W.Builds.Find(b => b.T == K.Hq && b.Owner == 1)!.Hp = 1; var ar = J.W.Builds.Find(b => b.T == K.Hq && b.Owner == 1)!; var ca = J.W.Add(0, K.Artillery, ar.Cx + (ar.Cx > 56 ? -9 : 9), ar.Cy); J.Fila.Add(new(0, Cmd.Attack, ca.Id, ar.Id)); J.Velocidade = 10; await Ticks(300); Ok(J.W.Over && J.Hud.Aberto, "destruir a base inimiga dá vitória");
    }
    async Task TesteMusica()
    {
        J.AbrirVitrine(); await Quadros(3); Certo(J.Som.Atual == "tema", "menu toca o tema"); J.Local(0, 0, 1, 1, 6); await Quadros(3); Certo(J.Som.Atual == "planicie", "partida calma"); J.UltCombate = Time.GetTicksMsec() / 1000.0; await Quadros(3); Certo(J.Som.Atual == "batalha", "batalha quando sou atacado"); J.UltCombate = -99; await Quadros(3); Certo(J.Som.Atual == "planicie", "volta a calmaria");
        J.Local(0, 0, 1, 1, 6, World.Colonias); await Quadros(3); Certo(J.Som.Atual == "colonias", "Colônias"); J.Local(0, 0, 1, 1, 6, World.Controle); await Quadros(3); Certo(J.Som.Atual == "rebelde", "Fora de Controle"); J.Som.Fim(true); await Quadros(3); Certo(J.Som.Atual == "vitoria", "vitória"); J.Som.Fim(false); await Quadros(3); Certo(J.Som.Atual == "derrota", "derrota"); J.AbrirVitrine(); await Quadros(3); Certo(J.Som.Atual == "tema", "volta ao menu");
    }
    async Task TesteCinema(string pasta)
    {
        Opcoes.Qualidade = 2; GetViewport().Msaa3D = Viewport.Msaa.Msaa4X; J.Abrir(new Partida(Partida.Comeco(4, 0, 2, [0, 6, 3, 1], 0, 0))); J.Rodando = true; J.Hud.EmJogo(); J.Nev.Ligada = false; J.Vitrine = true; J.Adiantar(3000); J.Cam.Livre = false;
        J.Cam.Alvo = J.Cam.Limite / 2 + new Vector2(0, -12); J.Cam.Zoom = 20; J.Cam.Pular(); await Quadros(20); Foto(pasta + "/agua.png"); var r = J.GetTree().Root.FindChildren("*", "SubViewport", true, false); Certo(r.Count > 0, "espelho criado"); if (r.Count > 0) ((SubViewport)r[0]).GetTexture().GetImage().SavePng(pasta + "/espelho.png");
        float f0 = Desfoque.Forca; foreach (bool on in new[] { false, true }) { Opcoes.Desfocar = on; Desfoque.Forca = 4; Opcoes.Lente(J.Cam); J.Cam.Zoom = 34; J.Cam.Alvo = J.V[J.W.Builds.First(b => b.T == K.Hq).Id].Pos + new Vector2(-6, 0); J.Cam.Pular(); await Quadros(10); for (int i = 0; i < 12; i++) { J.Cam.Alvo += new Vector2(.5f, 0); J.Cam.Pular(); await Quadros(1); } Foto(pasta + (on ? "/mov1.png" : "/mov0.png")); await Quadros(8); if (on) Foto(pasta + "/parado.png"); } Desfoque.Forca = f0; Image a0 = Image.LoadFromFile(pasta + "/mov0.png"), a1 = Image.LoadFromFile(pasta + "/mov1.png"), a2 = Image.LoadFromFile(pasta + "/parado.png"); double Nit(Image m) { double t = 0; for (int y = 200; y < 700; y += 2) for (int x = 400; x < 1200; x += 2) t += Math.Abs(m.GetPixel(x, y).Luminance - m.GetPixel(x + 1, y).Luminance); return t; } double n0 = Nit(a0), n1 = Nit(a1), n2 = Nit(a2); GD.Print($"nitidez: sem {n0:F0}, com desfoque {n1:F0}, parado {n2:F0}"); Certo(n1 < n0 * .8, "andando borra"); Certo(n2 > n0 * .9, "parado continua nítido");
    }
}
