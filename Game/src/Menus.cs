using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Menus: início, nova partida, online, opções, ajuda, pausa e fim.
public partial class Hud
{
    int nacao = -1, planeta, rivais = 1, nivel; string[] sala = []; bool pronto; Action? redesenhar;
    VBoxContainer Tela(string t, string sub, Color c, bool escuro = true, int tam = 46)
    {
        tela?.QueueFree(); redesenhar = null; jogo.Visible = false; var f = new ColorRect { Color = new(.01f, .014f, .02f, escuro ? .72f : .30f) }; tela = f; raiz.AddChild(f); f.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); var cc = new CenterContainer(); f.AddChild(cc); cc.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); var v = Coluna(cc, 10);
        var a = Txt(v, t, tam, c); a.HorizontalAlignment = HorizontalAlignment.Center; a.AddThemeConstantOverride("outline_size", 10); a.AddThemeColorOverride("font_outline_color", new(0, .05f, .08f, .8f)); if (sub != "") { var b = Txt(v, sub, 18, new(.85f, .9f, .93f)); b.HorizontalAlignment = HorizontalAlignment.Center; b.CustomMinimumSize = new(780, 0); b.AutowrapMode = TextServer.AutowrapMode.WordSmart; } v.AddChild(new Control { CustomMinimumSize = new(0, 8) }); return v;
    }
    static Button Op(Control v, string t, Action a, float w = 380) { var b = Bot(v, t, a, 21); b.CustomMinimumSize = new(w, 50); b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; return b; }
    void Fechar() { tela?.QueueFree(); tela = null; redesenhar = null; }
    public void EmJogo() { Fechar(); jogo.Visible = true; assinatura = ""; Pagina = 0; }
    public void Menu()
    {
        var v = Tela("AI NATION WAR", "Oito nações, máquinas que pensam e um mundo com pouca energia. Construa, invente e conquiste.", Ciano, false, 76); if (FileAccess.FileExists($"{Jogo.Pasta}/automatico.ainw")) Op(v, "Continuar última partida", () => Espera("Carregando…", () => J.Carregar("automatico")));
        Op(v, "Jogar contra o computador", Nova); Op(v, "Jogar online", Online); if (Salvos().Count > 0) Op(v, "Carregar partida", Carregar); Op(v, "Como jogar", () => Ajuda(Menu)); Op(v, "Opções", () => Opc(Menu)); if (!OS.HasFeature("mobile")) Op(v, "Sair", () => GetTree().Quit());
    }
    async void Espera(string t, Action a) { Tela(t, "", Ciano); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); a(); }
    static void Marca(Button b, bool on) { if (!on) return; foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) b.AddThemeStyleboxOverride(s, Caixa(new(.10f, .26f, .32f, .98f), Ciano, 2)); }
    void Nacoes(Control v, int atual, Func<int, bool> livre, Action<int> f)
    {
        var g = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter }; g.AddThemeConstantOverride("h_separation", 8); g.AddThemeConstantOverride("v_separation", 8); v.AddChild(g); for (int i = 0; i < 8; i++) { int n = i; var b = Bot(g, "", () => f(n)); b.CustomMinimumSize = new(262, 80); b.Disabled = !livre(n); Marca(b, n == atual); b.Modulate = b.Disabled ? new(1, 1, 1, .4f) : Colors.White; var h = Linha(b, 10); h.Position = new(10, 9); Img(h, $"nacao{i}", 78, 54); var c = Coluna(h, 1); Txt(c, Defs.Nations[i].Name, 18); var t = Txt(c, Defs.Nations[i].Bonus, 12, Cinza); t.AutowrapMode = TextServer.AutowrapMode.WordSmart; t.CustomMinimumSize = new(156, 0); }
    }
    static HBoxContainer Escolha(Control v, string t, (string N, string I)[] o, int atual, Action<int> f, bool pode = true) { Txt(v, t, 15, Ciano).HorizontalAlignment = HorizontalAlignment.Center; var h = Linha(v, 8); h.Alignment = BoxContainer.AlignmentMode.Center; for (int i = 0; i < o.Length; i++) { int n = i; var b = Bot(h, o[i].N + (o[i].I == "" ? "" : "\n" + o[i].I), () => f(n), 14); b.CustomMinimumSize = new(1072f / o.Length - 8, o[i].I == "" ? 38 : 54); b.Disabled = !pode; Marca(b, n == atual); } return h; }
    static (string, string)[] Planetas => Defs.Planets.Select(p => (p.Name, p.Info)).ToArray(); static readonly (string, string)[] Niveis = [("Fácil", "para aprender"), ("Normal", ""), ("Difícil", "")];
    public void Nova()
    {
        if (nacao < 0) nacao = Opcoes.Nacao; var v = Tela("ESCOLHA SUA NAÇÃO", "", Ciano, true, 34); Nacoes(v, nacao, _ => true, n => { nacao = n; Nova(); }); Escolha(v, "PLANETA", Planetas, planeta, n => { planeta = n; Nova(); }); Escolha(v, "ADVERSÁRIOS", [("1 nação", ""), ("2 nações", ""), ("3 nações", "")], rivais - 1, n => { rivais = n + 1; Nova(); }); Escolha(v, "DIFICULDADE", Niveis, nivel, n => { nivel = n; Nova(); });
        var h = Linha(v, 14); h.Alignment = BoxContainer.AlignmentMode.Center; Op(h, "Voltar", Menu, 200); Op(h, "COMEÇAR", () => { Opcoes.Nacao = nacao; Opcoes.Gravar(); Espera("Preparando o mundo…", () => J.Local(nacao, planeta, rivais, nivel)); }, 380);
    }

    // ---------- online ----------
    static string Ips() { try { return string.Join(" ou ", System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()).Concat(System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(a => a.Address)).Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && (a.ToString().StartsWith("192.168.") || a.ToString().StartsWith("10."))).Select(a => a.ToString()).Distinct().Take(2)); } catch (Exception) { return ""; } }
    public void Online()
    {
        var v = Tela("JOGAR ONLINE", "Até 4 pessoas. Uma cria a sala e passa o endereço; as outras entram. Vagas podem ser completadas pelo computador.", Ciano, true, 40); LineEdit Campo(string t, string x, string dica) { var h = Linha(v, 10); h.Alignment = BoxContainer.AlignmentMode.Center; Txt(h, t, 18).CustomMinimumSize = new(170, 0); var e = new LineEdit { Text = x, PlaceholderText = dica, CustomMinimumSize = new(380, 42), MaxLength = 60 }; e.AddThemeFontSizeOverride("font_size", 18); h.AddChild(e); return e; }
        var nome = Campo("Seu nome", Opcoes.Nome, ""); var end = Campo("Endereço", Opcoes.Endereco, "exemplo: 192.168.0.10"); void Guardar() { Opcoes.Nome = nome.Text.Trim() == "" ? "Jogador" : nome.Text.Trim(); Opcoes.Endereco = end.Text.Trim(); Opcoes.Gravar(); }
        Op(v, "Criar sala neste aparelho", () => { Guardar(); try { J.Sala?.Dispose(); J.Sala = new Servidor(); Conectar("127.0.0.1", Servidor.Porta); } catch (Exception) { Aviso2("Não consegui abrir a sala. Já existe uma aberta neste aparelho?"); } }); Op(v, "Entrar no endereço", () => { Guardar(); var a = Opcoes.Endereco.Split(':'); if (a[0] == "") { Aviso2("Escreva o endereço de quem criou a sala"); return; } Conectar(a[0], a.Length > 1 && int.TryParse(a[1], out int p) ? p : Servidor.Porta); }); Op(v, "Voltar", Menu);
    }
    void Aviso2(string t) { var v = Tela("ATENÇÃO", t, Rubro, true, 34); Op(v, "Voltar", () => { if (J.Vitrine) Online(); else J.Sair(); }); }
    void Conectar(string h, int p) => Espera("Conectando…", () => { try { J.Rede?.Dispose(); J.Rede = new Cliente(h, p, Opcoes.Nome, Opcoes.Chave); pronto = false; sala = []; } catch (Exception) { J.Rede = null; Aviso2("Não consegui conectar. Confira o endereço e se a sala está aberta."); } });
    public void DaRede(string[] a)
    {
        if (a[0] == "SALA") { sala = a; VerSala(); } if (a[0] == "NAO") { J.Rede?.Dispose(); J.Rede = null; Aviso2(a[1]); } if (a[0] == "CAIU") { bool em = !J.Vitrine; J.Rede?.Dispose(); J.Rede = null; if (em) { var v = Tela("CONEXÃO PERDIDA", "Seu lugar fica guardado. Enquanto isso, o computador joga por você.", Rubro, true, 40); Op(v, "Voltar para a partida", () => Conectar(J.Sala != null ? "127.0.0.1" : Opcoes.Endereco.Split(':')[0], Servidor.Porta)); Op(v, "Menu", J.Sair); } else Aviso2("A conexão caiu"); }
    }
    void VerSala()
    {
        int eu = int.Parse(sala[1]), pl = int.Parse(sala[2]), bots = int.Parse(sala[3]), nv = int.Parse(sala[4]); var g = sala[5].Split(';').Select(x => x.Split(':')).ToArray(); int minha = int.Parse(g[eu][1]); bool dono = eu == 0; string ip = Ips(); var v = Tela("SALA", J.Sala != null ? $"Endereço desta sala: {ip}. Quem estiver na mesma rede entra com ele." : "", Ciano, true, 34); void M(string s) => J.Rede?.Mandar(s);
        var h = Linha(v, 10); h.Alignment = BoxContainer.AlignmentMode.Center; for (int i = 0; i < 4; i++) { var p = new PanelContainer { CustomMinimumSize = new(258, 74) }; h.AddChild(p); var l = Linha(p, 10); if (i < g.Length) { Img(l, $"nacao{g[i][1]}", 60, 42); var c = Coluna(l, 1); Txt(c, g[i][0] + (i == eu ? " (você)" : ""), 17); Txt(c, g[i][2] == "1" ? "Pronto" : "Escolhendo…", 14, g[i][2] == "1" ? Verde : Cinza); } else Txt(l, i < g.Length + bots ? "Computador" : "Vaga livre", 17, Cinza); }
        Nacoes(v, minha, n => n == minha || g.All(x => int.Parse(x[1]) != n), n => M($"NACAO|{n}")); Escolha(v, "PLANETA", Planetas, pl, n => M($"PLANETA|{n}"), dono); Escolha(v, "COMPLETAR COM O COMPUTADOR", [("Nenhum", ""), ("1", ""), ("2", ""), ("3", "")], bots, n => M($"BOTS|{n}"), dono); Escolha(v, "DIFICULDADE DO COMPUTADOR", Niveis, nv, n => M($"NIVEL|{n}"), dono);
        var q = Linha(v, 14); q.Alignment = BoxContainer.AlignmentMode.Center; Op(q, "Sair da sala", () => { J.Rede?.Dispose(); J.Rede = null; J.Sala?.Dispose(); J.Sala = null; Online(); }, 200); pronto = g[eu][2] == "1"; Op(q, pronto ? "Esperando os outros… (desfazer)" : "ESTOU PRONTO", () => M($"PRONTO|{(pronto ? 0 : 1)}"), 380); if (g.Length + bots < 2) Txt(v, "Falta alguém: espere outra pessoa entrar ou complete com o computador.", 15, Ouro).HorizontalAlignment = HorizontalAlignment.Center;
    }
    void ProcessoMenu(double dt) { }

    // ---------- salvar, opções, ajuda ----------
    static List<string> Salvos() { using var d = DirAccess.Open(Jogo.Pasta); return d == null ? [] : d.GetFiles().Where(f => f.EndsWith(".ainw")).Select(f => f[..^5]).OrderByDescending(f => FileAccess.GetModifiedTime($"{Jogo.Pasta}/{f}.ainw")).Take(9).ToList(); }
    void Carregar() { var v = Tela("CARREGAR PARTIDA", "", Ciano, true, 40); foreach (var s in Salvos()) { var d = Time.GetDatetimeDictFromUnixTime((long)FileAccess.GetModifiedTime($"{Jogo.Pasta}/{s}.ainw") + (long)Time.GetTimeZoneFromSystem()["bias"] * 60); Op(v, $"{(s == "automatico" ? "Salvo automático" : s == "rapido" ? "Salvo rápido" : s.Replace('-', ' '))}   {d["day"]}/{d["month"]} {(int)d["hour"]:00}:{(int)d["minute"]:00}", () => Espera("Carregando…", () => J.Carregar(s)), 520); } Op(v, "Voltar", () => { if (J.Vitrine) Menu(); else Pausa(); }); }
    void Opc(Action volta)
    {
        var v = Tela("OPÇÕES", "", Ciano, true, 40); void Vol(string t, float x, Action<float> f) { var h = Linha(v, 14); h.Alignment = BoxContainer.AlignmentMode.Center; Txt(h, t, 18).CustomMinimumSize = new(150, 0); var s = new HSlider { MinValue = 0, MaxValue = 1, Step = .05, Value = x, CustomMinimumSize = new(380, 34) }; s.ValueChanged += q => { f((float)q); Opcoes.Aplicar(J); Opcoes.Gravar(); }; h.AddChild(s); }
        Vol("Música", Opcoes.Musica, x => Opcoes.Musica = x); Vol("Efeitos", Opcoes.Efeitos, x => Opcoes.Efeitos = x); Escolha(v, "QUALIDADE DOS GRÁFICOS (vale por inteiro na próxima partida)", [("Leve", ""), ("Média", ""), ("Alta", "")], Opcoes.Qualidade, n => { Opcoes.Qualidade = n; Opcoes.Aplicar(J); Opcoes.Gravar(); Opc(volta); }); if (!Jogo.Toque) { Escolha(v, "MOVER O MAPA COM O MOUSE NA BORDA", [("Não", ""), ("Sim", "")], Opcoes.Borda ? 1 : 0, n => { Opcoes.Borda = n == 1; J.Cam.Borda = Opcoes.Borda; Opcoes.Gravar(); Opc(volta); }); Op(v, "Tela cheia (F11)", TelaCheia); } Op(v, "Voltar", volta);
    }
    void Ajuda(Action volta)
    {
        var v = Tela("COMO JOGAR", "", Ciano, true, 36); var h = Linha(v, 26); void Bloco(string t, string x) { var c = Coluna(h, 6); Txt(c, t, 17, Ciano); var l = Txt(c, x, 15); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(370, 0); }
        Bloco("CONTROLES", Jogo.Toque ? "Toque curto: escolher ou dar a ordem\nArrastar: mover o mapa\nDois dedos: zoom\nToque duplo na unidade: todas iguais\nLaçar tropa: arraste para cercar\nToque duplo no chão: correr sem atirar\nSegure um botão para ver o custo" : "Botão esquerdo: escolher, arrastar para vários\nBotão direito: ordem (coletar, atacar, construir, embarcar)\nDireito duas vezes: correr sem atirar\nQ W E R T, A S D F G, Z X C V B: botões do painel\nSetas ou borda da tela: mover. Roda: zoom\nCtrl + 1 a 9: salvar grupo. 1 a 9: chamar\nPonto: operário parado. P: tropa. H: base\nEspaço: pausar. F5: salvar. Esc: menu");
        Bloco("ECONOMIA", "Comida: caça e plantação. Treina humanos.\nMadeira e pedra: casas, muros e torres.\nFerro: quase tudo de guerra.\nSilício vira chips na fábrica de chips, uma só por nação. Chips fazem robôs.\nGrafite vira grafeno na refinaria. Grafeno faz aviões e lasers.\nPetróleo move veículos e a termelétrica.\nUrânio alimenta a usina nuclear.\nArmazéns aumentam quanto você guarda.\nSem energia, robôs e lasers param."); Bloco("GUERRA", "Vence quem destruir o centro de comando dos outros.\nLança-foguetes contra tanques, fuzileiros e cães contra soldados, artilharia contra prédios, antiaérea contra aviões.\nQuem abate sobe de patente e fica mais forte.\nCidades-prisão: leve soldados à cerca e ganhe reforços.\nAI Security: fabrique uma chave e invada até 10 máquinas ou 2 bases de cada inimigo. Firewall com energia protege as suas.\nUsina nuclear destruída explode tudo em volta."); Op(v, "Voltar", volta);
    }
    public void Pausa() { if (J.Vitrine) return; if (J.Rede == null) J.Pausado = true; var v = Tela(J.Rede == null ? "PAUSA" : "MENU", J.Rede == null ? "" : "A partida online continua enquanto este menu está aberto.", Ciano, true); Op(v, "Continuar", () => { J.Pausado = false; EmJogo(); }); if (J.Rede == null && J.Rodando) { Op(v, "Salvar partida", () => { var d = Time.GetDatetimeDictFromSystem(); bool ok = J.Salvar($"{J.Meu.N.Name}-{(int)d["day"]:00}-{(int)d["month"]:00}-{(int)d["hour"]:00}h{(int)d["minute"]:00}"); J.Pausado = false; EmJogo(); Aviso(ok ? "Partida salva" : "Não consegui salvar", !ok); }); Op(v, "Carregar partida", Carregar); } Op(v, "Como jogar", () => Ajuda(Pausa)); Op(v, "Opções", () => Opc(Pausa)); Op(v, "Sair para o menu", J.Sair); }
    public void Fim(bool g)
    {
        var w = J.W; var v = Tela(g ? "VITÓRIA" : "DERROTA", $"{J.Meu.N.Name}, {w.Tick / 600} min {w.Tick / 10 % 60} s de guerra.", g ? Verde : Rubro, true, 64); var t = new GridContainer { Columns = 6, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter }; t.AddThemeConstantOverride("h_separation", 30); v.AddChild(t); foreach (var x in new[] { "", "Nação", "Era", "Abates", "Perdas", "Reféns livres" }) Txt(t, x, 15, Ciano); foreach (var p in w.P) { if (p.Index == w.Rebel) continue; Img(t, $"nacao{p.Nation}", 42, 28); foreach (var x in new[] { p.N.Name, $"{p.Era + 1}", $"{p.Killed}", $"{p.Lost}", $"{p.Rescued}" }) Txt(t, x, 17, p.Index == J.Eu ? Colors.White : Cinza); }
        v.AddChild(new Control { CustomMinimumSize = new(0, 10) }); if (J.Rede != null && !g && !w.Over) Op(v, "Continuar assistindo", () => { J.Espectador = true; J.Nev.Ligada = false; EmJogo(); }); if (J.Rede == null) Op(v, "Jogar de novo", Nova); Op(v, "Menu principal", J.Sair); Tocar(g ? "resgate" : "alerta");
    }
}
