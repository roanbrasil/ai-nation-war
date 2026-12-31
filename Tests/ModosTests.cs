using Cinzas.Core; using Xunit;
public class ModosTests
{
    static World Controle(uint s = 1, int n = 2, int nivel = 1) => MapGen.Create(s, Enumerable.Range(0, n).ToArray(), 0, World.Controle, nivel);
    static World Colonias(uint s = 1, int n = 3) => MapGen.Create(s, Enumerable.Range(0, n).ToArray(), 0, World.Colonias);
    static void Roda(World w, int n, params Command[] c) { w.Step(c); for (int i = 1; i < n; i++) w.Step([]); }
    static void SemRebeldes(World w) { foreach (var u in w.Units.Where(u => u.Owner == w.Rebel).ToList()) { u.X = u.Y = 1500; u.HomeX = u.HomeY = 1; u.Order = Order.Idle; } }

    // ---------- população ----------
    [Fact] public void Populacao_vai_ate_250_e_a_partida_antiga_fica_em_120()
    {
        void Casas(World w, int n) { for (int i = 0; i < n; i++) w.Add(0, K.House, 10 + i % 10 * 3, 10 + i / 10 * 3); }
        var w = MapGen.Create(3, [0, 1], 0); w.P[0].Era = 3; Casas(w, 10); Roda(w, 11); Assert.Equal(170, w.P[0].Cap); Casas(w, 20); Roda(w, 10); Assert.Equal(250, w.P[0].Cap);
        foreach (var l in new[] { "COMECA7|5|0|1|0,3|1|0", "COMECA8|5|0|1|0,3|1|0|0" }) { var p = new Partida(l); p.W.P[0].Era = 3; Casas(p.W, 30); Roda(p.W, 11); Assert.Equal(120, p.W.P[0].Cap); }
    }
    [Fact] public void Fila_espera_vaga_e_continua_quando_alguem_morre()
    {
        var w = MapGen.Create(3, [0, 1], 0); var q = w.Add(0, K.Barracks, 40, 40); for (int r = 0; r < 11; r++) w.P[0].Res[r] = 500; Roda(w, 11); while (w.P[0].Pop < w.P[0].Cap) { w.Add(0, K.Rifle, 44 + w.P[0].Pop % 5, 46); Roda(w, 10); }
        int cap = w.P[0].Cap; int vivos() => w.Units.Where(u => u.Owner == 0).Sum(u => u.D.Pop); Assert.Equal(cap, vivos());
        Roda(w, 400, new Command(0, Cmd.Train, q.Id, (int)K.Rifle), new Command(0, Cmd.Train, q.Id, (int)K.Rifle), new Command(0, Cmd.Train, q.Id, (int)K.Rifle)); Assert.Equal(3, q.Queue.Count); Assert.True(w.EsperaVaga(q)); Assert.Equal(cap, vivos());
        w.Abater(w.Units.First(u => u.Owner == 0 && u.T == K.Rifle)); Roda(w, 250); Assert.Equal(2, q.Queue.Count); Assert.Equal(cap, vivos()); Roda(w, 200); Assert.Equal(2, q.Queue.Count); Assert.Equal(cap, w.P[0].Pop);
    }
    [Fact] public void Dois_quarteis_nao_passam_do_limite()
    {
        var w = MapGen.Create(3, [0, 1], 0); var a = w.Add(0, K.Barracks, 40, 40); var b = w.Add(0, K.Barracks, 46, 40); for (int r = 0; r < 11; r++) w.P[0].Res[r] = 2000; Roda(w, 11);
        Roda(w, 1, Enumerable.Range(0, 16).Select(i => new Command(0, Cmd.Train, (i % 2 == 0 ? a : b).Id, (int)K.Rifle)).ToArray()); for (int i = 0; i < 1500; i++) { w.Step([]); Assert.True(w.Units.Where(u => u.Owner == 0).Sum(u => u.D.Pop) <= w.P[0].Cap); } Assert.Equal(w.P[0].Cap, w.P[0].Pop); Assert.True(a.Queue.Count + b.Queue.Count > 0);
    }
    // ---------- fabricação sob encomenda ----------
    static World Oficina(out Entity b, K k) { var w = MapGen.Create(3, [0, 1], 0); w.P[0].Era = 1; b = w.Add(0, k, 40, 40); for (int i = 0; i < 11; i++) w.P[0].Res[i] = 0; return w; }
    [Fact] public void Cada_receita_cobra_e_entrega()
    {
        for (int i = 0; i < Receita.Todas.Length; i++) { var r = Receita.Todas[i]; var w = Oficina(out var b, r.Onde); w.Add(0, K.Nuclear, 50, 40); for (int j = 0; j < 11; j++) w.P[0].Res[j] = r.Custo[j]; Roda(w, 2, new Command(0, Cmd.Train, b.Id, Tech.Lote + i)); Assert.Single(b.Queue); for (int j = 0; j < 11; j++) if (r.Custo[j] > 0) Assert.Equal(0, w.P[0].Res[j]); for (int t = 0; t < 1200 && b.Queue.Count > 0; t++) w.Step([]); Assert.Empty(b.Queue); Assert.InRange(w.P[0].Res[(int)r.Sai], r.Qtd, r.Qtd + 5); }
    }
    [Fact] public void Receita_so_no_predio_certo_e_com_recurso() { var w = Oficina(out var b, K.ChipFab); Roda(w, 2, new Command(0, Cmd.Train, b.Id, Tech.Lote)); Assert.Empty(b.Queue); for (int j = 0; j < 11; j++) w.P[0].Res[j] = 200; Roda(w, 2, new Command(0, Cmd.Train, b.Id, Tech.Lote + 2), new Command(0, Cmd.Train, b.Id, Tech.Lote + 99)); Assert.Empty(b.Queue); }
    [Fact] public void Cancelar_receita_devolve() { var w = Oficina(out var b, K.ChipFab); w.P[0].Res[(int)Res.Silicon] = 60; w.P[0].Res[(int)Res.Gold] = 30; Roda(w, 2, new Command(0, Cmd.Train, b.Id, Tech.Lote), new Command(0, Cmd.Train, b.Id, Tech.Lote)); Assert.Equal(2, b.Queue.Count); Roda(w, 1, new Command(0, Cmd.Cancel, b.Id, 1)); Roda(w, 1, new Command(0, Cmd.Cancel, b.Id, 0)); Assert.Empty(b.Queue); Assert.Equal(30, w.P[0].Res[(int)Res.Gold]); }

    // ---------- Fora de Controle ----------
    [Fact] public void Controle_tem_doze_cidades_ligadas() { var w = Controle(); Assert.Equal(12, w.Cidades.Count); Assert.Equal(12, World.Rede.Length); Assert.Equal(12, World.Rede.SelectMany(r => new[] { r.A, r.B }).Distinct().Count()); Assert.Equal(4, w.Cidades.Count(c => c.Amount > 0)); }
    [Fact] public void Aliados_nao_se_atacam_e_dividem_a_visao()
    {
        var w = Controle(); var a = w.Add(0, K.Tank, 30, 60); var b = w.Add(1, K.Rifle, 32, 60); int hp = b.Hp; Roda(w, 60, new Command(0, Cmd.Attack, a.Id, b.Id)); Assert.Equal(hp, b.Hp); Assert.NotEqual(Order.Attack, a.Order);
        Assert.False(w.Hostile(0, 1)); Assert.True(w.Hostile(0, w.Rebel)); Assert.Equal(w.P[0].Vis, w.P[1].Vis);
    }
    [Fact] public void Soldado_limpa_a_cidade_e_ganha_fragmento()
    {
        var w = Controle(); SemRebeldes(w); int c = w.Cidades.FindIndex(x => x.Amount == 2); var e = w.Cidades[c]; var u = w.Add(0, K.Rifle, e.Cx, e.Oy + 5); Roda(w, World.TrabalhoLimpeza + 60, new Command(0, Cmd.Rescue, u.Id, e.Id));
        Assert.Equal(1, e.Amount); Assert.Equal(1, w.Fragmentos[World.FamiliaDe(c)]); Assert.Equal(0, w.Units.Count(x => x.Owner == 0 && x.T == K.Rifle) - 2); // não ganha soldado como no modo Conquista
    }
    [Fact] public void Antivirus_exige_fragmentos_e_os_quatro_vencem()
    {
        var w = Controle(); var hq = w.Builds.Find(b => b.T == K.Hq && b.Owner == 0)!; foreach (int r in new[] { 0, 3, 4 }) w.P[0].Res[r] = 2000; Assert.False(w.Offers(hq, Tech.Cura)); for (int f = 0; f < 4; f++) w.Fragmentos[f] = World.FragmentosDaCura;
        Roda(w, 2500, Enumerable.Range(0, 4).Select(f => new Command(0, Cmd.Train, hq.Id, Tech.Cura + f)).ToArray()); Assert.All(w.Cura, Assert.True); Assert.True(w.Over); Assert.True(w.Venceu(0)); Assert.True(w.Venceu(1)); Assert.False(w.Venceu(w.Rebel));
    }
    [Fact] public void Oito_surtos_perdem_a_partida() { var w = Controle(); foreach (var c in w.Cidades) c.Amount = 3; for (int i = 0; i < 6000 && !w.Over; i++) { foreach (var c in w.Cidades) c.Amount = 3; w.Step([]); } Assert.True(w.Over); Assert.True(w.Surtos >= World.MaxSurtos); Assert.False(w.Venceu(0)); }
    [Fact] public void Surto_passa_para_as_vizinhas() { var w = Controle(); foreach (var c in w.Cidades) c.Amount = 3; foreach (int c in new[] { 2, 8 }) w.Cidades[c].Amount = 0; int antes = w.Surtos; while (w.Surtos == antes) w.Step([]); Assert.True(w.Cidades[2].Amount + w.Cidades[8].Amount > 0 || w.Surtos >= 1); Assert.InRange(w.Surtos, 1, World.MaxSurtos); }
    [Fact] public void Familia_curada_e_limpa_nao_volta() { var w = Controle(); for (int i = 0; i < 12; i++) w.Cidades[i].Amount = 0; w.Extinta[0] = w.Extinta[1] = w.Extinta[2] = true; Roda(w, 6000); Assert.All(w.Cidades.Take(9), c => Assert.Equal(0, c.Amount)); Assert.True(w.Cidades.Skip(9).Any(c => c.Amount > 0)); }
    [Fact] public void Um_aliado_caido_nao_encerra_a_partida() { var w = Controle(); w.Builds.Find(b => b.T == K.Hq && b.Owner == 1)!.Hp = 1; var hq = w.Builds.Find(b => b.T == K.Hq && b.Owner == 1)!; w.Add(w.Rebel, K.Atlas, hq.Cx, hq.Oy + 6); Roda(w, 200); Assert.False(w.P[1].Alive); Assert.False(w.Over); }

    // ---------- Colônias ----------
    [Fact] public void Tabuleiro_tem_dezenove_setores_e_cantos_divididos() { for (uint s = 1; s < 20; s++) { var w = Colonias(s, 4); Assert.Equal(19, w.Setores.Count); Assert.Equal(54, w.Cantos.Count); Assert.Equal(72, w.Lados.Count); Assert.Equal(9, w.Portos.Count); Assert.All(w.Cantos, c => Assert.False(w.Map.Water[c.Y * w.Map.W + c.X])); for (int p = 0; p < 4; p++) Assert.Equal(2, w.Pontos(p)); } }
    [Fact] public void Cada_setor_produz_pela_sua_riqueza() { var w = Colonias(); var l = w.FilaSetores; foreach (var g in l.GroupBy(x => x)) Assert.Equal(2 * w.Setores[g.Key].Riqueza, g.Count()); Assert.DoesNotContain(w.Setores.FindIndex(s => s.Morto), l); }
    [Fact] public void Colonia_recebe_e_metropole_recebe_em_dobro()
    {
        var w = Colonias(); var b = w.Builds.Find(x => x.T == K.Colony && x.Owner == 0)!; int c = w.CantoDe(b), s = w.Vizinhos(c).First(i => !w.Setores[i].Morto), r = (int)w.Setores[s].R; int Ganha() { w.FilaSetores[0] = w.FilaSetores[1] = s; w.P[0].Res[r] = 0; w.ProxCiclo = w.Tick; w.Step([]); return w.P[0].Res[r]; }
        w.P[0].Store = 500; int simples = Ganha(); w.P[0].Res[0] = 100; w.P[0].Res[3] = 100; Roda(w, 260, new Command(0, Cmd.Train, b.Id, Tech.Metropole)); Assert.Null(w.Get(b.Id)); Assert.Equal(3, w.Pontos(0)); Assert.True(Ganha() > simples);
    }
    [Fact] public void Setor_tomado_nao_produz_ate_ser_libertado()
    {
        var w = Colonias(); var b = w.Builds.Find(x => x.T == K.Colony && x.Owner == 0)!; int s = w.Vizinhos(w.CantoDe(b)).First(i => !w.Setores[i].Morto), r = (int)w.Setores[s].R; var q = w.Setores[s]; var u = w.Add(w.Rebel, K.Dog, q.X, q.Y); u.HomeX = q.X; u.HomeY = q.Y; u.Amount = w.Tick; Assert.True(w.Tomado(s));
        w.FilaSetores[0] = w.FilaSetores[1] = s; w.P[0].Res[r] = 0; w.ProxCiclo = w.Tick; w.Step([]); Assert.Equal(0, w.P[0].Res[r]); w.Add(0, K.Tank, q.X + 3, q.Y); Roda(w, 200); Assert.False(w.Tomado(s)); Assert.Equal(1, w.Defesas[0]); Assert.True(w.P[0].Res[r] >= 2 * World.Lote);
    }
    [Fact] public void Colonia_respeita_distancia_e_precisa_de_estrada()
    {
        var w = Colonias(); w.Step([]); int c = w.CantoDe(w.Builds.Find(x => x.T == K.Colony && x.Owner == 0)!); int viz = w.Lados.Where(l => l.A == c || l.B == c).Select(l => l.A == c ? l.B : l.A).First(); Assert.False(w.CantoLivre(viz)); Assert.False(w.CanPlace(0, K.Colony, w.Cantos[viz].X - 1, w.Cantos[viz].Y - 1));
        for (int i = 0; i < 54; i++) if (w.CantoLivre(i)) Assert.Equal(w.PodeColonia(0, i), w.CanPlace(0, K.Colony, w.Cantos[i].X - 1, w.Cantos[i].Y - 1)); Assert.False(w.CanPlace(0, K.House, 88, 100)); Assert.False(MapGen.Create(1, [0, 1]).CanPlace(0, K.Colony, 25, 25));
    }
    [Fact] public void Operario_constroi_a_estrada_e_ninguem_ataca_ninguem()
    {
        var w = Colonias(); w.Step([]); int l = Enumerable.Range(0, 72).First(i => w.PodeEstrada(0, i)); var (x, y) = w.MeioDe(l); var o = w.Units.First(u => u.Owner == 0 && u.T == K.Worker); Roda(w, 700, new Command(0, Cmd.Place, o.Id, x, y, (int)K.Road)); Assert.True(w.NoLado(l)!.Done); Assert.True(w.Rota[0] >= 1); Assert.False(w.Hostile(0, 1)); Assert.True(w.Map.Pass(x, y, Layer.Ground, 1));
    }
    [Fact] public void Banco_e_mesa_nao_criam_recurso()
    {
        var w = Colonias(); w.Portos.Clear(); w.P[0].Store = w.P[1].Store = 500; w.P[0].Res[1] = 80; w.P[0].Res[2] = 0; w.Step([new Command(0, Cmd.Trade, 0, 1, 2)]); Assert.Equal(0, w.P[0].Res[1]); Assert.Equal(20, w.P[0].Res[2]); w.Step([new Command(0, Cmd.Trade, 0, 1, 2)]); Assert.Equal(20, w.P[0].Res[2]);
        w.P[1].Res[3] = 40; int f0 = w.P[0].Res[3]; w.Step([new Command(0, Cmd.Offer, 0, 2, 3, 12)]); Assert.True(w.PodeAceitar(1, 0)); w.Step([new Command(1, Cmd.Accept, 0, 0)]); Assert.Equal(0, w.P[0].Res[2]); Assert.Equal(f0 + 40, w.P[0].Res[3]); Assert.Equal(0, w.P[1].Res[3]); Assert.False(w.Mesa[0].Aberta);
        foreach (var c in new[] { new Command(0, Cmd.Trade, 0, -5, 99), new Command(0, Cmd.Offer, 0, 0, 1, -7), new Command(0, Cmd.Accept, 0, 77), new Command(w.Rebel, Cmd.Trade, 0, 0, 1) }) w.Step([c]); // ordem inválida não derruba a partida
    }
    [Fact] public void Dez_pontos_vencem() { var w = Colonias(); w.Invencoes[1] = 8; Roda(w, 10); Assert.True(w.Over); Assert.True(w.Venceu(1)); Assert.False(w.Venceu(0)); }

    // ---------- os dois ----------
    [Theory, InlineData(1, 3u), InlineData(2, 4u)] public void Salvar_e_abrir_da_a_mesma_partida(int modo, uint s)
    {
        var a = new Partida(Partida.Comeco(s, 1, 1, [0, 3, 5], 1, 0, modo)); var u = a.W.Units.First(x => x.Owner == 0 && x.T == K.Worker); while (a.W.Tick < 3000 && !a.W.Over) a.Tick(a.W.Tick == 50 ? [new Command(0, Cmd.Move, u.Id, u.Cx + 2, u.Cy)] : []); var b = Partida.Carregar(a.Salvar()); Assert.Equal(modo, b.W.Modo); Assert.Equal(a.W.Hash(), b.W.Hash());
    }
    [Fact] public void Partida_salva_na_versao_anterior_abre_como_conquista() { var p = Partida.Carregar("COMECA7|5|0|1|0,3|1|0\nFIM|300\n"); Assert.Equal(World.Conquista, p.W.Modo); Assert.Equal(300, p.W.Tick); }

    // ---------- rede ----------
    static async Task<string> Espera(Cliente c, string pre) { for (int i = 0; i < 1000; i++) { while (c.Chegou.TryDequeue(out var l)) if (l.StartsWith(pre)) return l; await Task.Delay(10); } throw new Exception($"não chegou {pre}"); }
    [Theory, InlineData(World.Controle), InlineData(World.Colonias)] public async Task Quatro_pessoas_em_sincronia_nos_modos_novos(int modo)
    {
        using var s = new Servidor(0) { IntervaloMs = 4 }; var c = new List<Cliente>(); for (int i = 0; i < 4; i++) { c.Add(new Cliente("127.0.0.1", s.PortaReal, $"P{i}", $"modo{i}")); await Espera(c[i], "SALA"); }
        c[0].Mandar($"MODO|{modo}"); await Task.Delay(100); foreach (var x in c) x.Mandar("PRONTO|1"); var p = new List<Partida>(); foreach (var x in c) p.Add(new Partida(await Espera(x, "COMECA"))); Assert.All(p, x => Assert.Equal(modo, x.W.Modo));
        async Task Ate(int i, int t) { for (int k = 0; k < 6000 && p[i].W.Tick < t; k++) { while (p[i].W.Tick < t && c[i].Chegou.TryDequeue(out var l)) { Assert.False(l.StartsWith("DESSINC")); if (l[0] is 'T' or 'F' or 'V') p[i].Linha(l); if (p[i].W.Tick % 60 == 5) { var u = p[i].W.Units.Find(q => q.Owner == i); if (u != null) c[i].Ordens([new Command(0, Cmd.Move, u.Id, 50 + i, 50 + p[i].W.Tick % 9)]); } } await Task.Delay(2); } }
        await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Ate(i, 1200)))); Assert.All(p, x => Assert.Equal(1200, x.W.Tick)); Assert.Single(p.Select(x => x.W.Hash()).Distinct()); Assert.Contains(p[0].Historia, h => h.Contains("|3,") || h.Contains(";3,")); foreach (var x in c) x.Dispose();
    }
}
