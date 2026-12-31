using Cinzas.Core; using Xunit;
public class WorldTests
{
    static World Vazio(int lados = 2) { var w = new World(new Map(40, 30), Enumerable.Range(0, lados).Select(_ => 3).ToArray()); foreach (var p in w.P) { for (int i = 0; i < 11; i++) p.Res[i] = 1000; p.Era = 3; Array.Fill(p.Vis, (byte)1); } w.Add(0, K.Hq, 2, 2); w.Add(1, K.Hq, 34, 24); return w; }
    static void Roda(World w, int n, params Command[] c) { w.Step(c); for (int i = 1; i < n; i++) w.Step([]); }
    static List<ulong> Joga(uint s, int n, int ticks = 4000) { var w = MapGen.Create(s, Enumerable.Range(0, n).ToArray()); var b = Enumerable.Range(0, n).Select(i => new Bot(i, s)).ToArray(); var h = new List<ulong>(); while (w.Tick < ticks) { w.Step(b.SelectMany(x => x.Think(w)).ToList()); if (w.Tick % 50 == 0) h.Add(w.Hash()); } return h; }
    /// Vida que um tiro de tanque tira do alvo, com cada lado numa era.
    static int Tiro(K alvo, int eraAtaca, int eraDefende)
    {
        var w = Vazio(); w.P[0].Era = eraAtaca; w.P[1].Era = eraDefende; var a = w.Add(0, K.Tank, 14, 14); var b = w.Add(1, alvo, 17, 14); int hp = b.Hp; w.Step([new Command(0, Cmd.Attack, a.Id, b.Id)]); for (int i = 0; i < 40 && b.Hp == hp; i++) w.Step([]); return hp - b.Hp;
    }
    [Fact]
    public void Era_do_dono_deixa_a_construcao_mais_resistente()
    {
        for (int e = 1; e < 4; e++) Assert.True(Tiro(K.Barracks, 0, e) < Tiro(K.Barracks, 0, e - 1), $"era {e}"); int cheio = Defs.Of(K.Tank).Dmg * Defs.Of(K.Tank).VsBld / 100;
        Assert.Equal(cheio, Tiro(K.Barracks, 0, 0)); Assert.Equal(cheio * 100 / (100 + Defs.EraWall[3]), Tiro(K.Barracks, 0, 3)); Assert.Equal(cheio * 100 / (100 + Defs.EraWall[3]), Tiro(K.Wall, 0, 3));
    }
    [Fact] public void Era_de_quem_ataca_pesa_contra_construcao() { for (int e = 1; e < 4; e++) Assert.True(Tiro(K.Barracks, e, 0) > Tiro(K.Barracks, e - 1, 0), $"era {e}"); }
    [Fact] public void Era_nao_muda_o_dano_entre_unidades() { Assert.Equal(Tiro(K.HeavyBot, 0, 0), Tiro(K.HeavyBot, 3, 0)); Assert.Equal(Tiro(K.HeavyBot, 0, 0), Tiro(K.HeavyBot, 0, 3)); }
    [Fact] public void Rebelde_nao_ganha_bonus_de_era() { var w = Vazio(); w.P[1].Era = 0; var r = w.Add(w.Rebel, K.Tank, 10, 10); var q = w.Add(1, K.House, 14, 14); Assert.Equal(60, w.Siege(r, q, 60)); }

    [Theory, InlineData(1u, 2), InlineData(2u, 4)] public void Mesma_semente_da_a_mesma_partida(uint s, int n) => Assert.Equal(Joga(s, n), Joga(s, n));
    [Fact] public void Mapa_e_igual_para_todos_os_cantos()
    {
        for (uint s = 1; s < 30; s++) { var w = MapGen.Create(s, [0, 1, 2, 3]); const int S = MapGen.Size; for (int i = 0; i < S * S; i++) { int x = i % S, y = i / S; Assert.Equal(w.Map.Water[i], w.Map.Water[y * S + S - 1 - x]); Assert.Equal(w.Map.Free(x, y), w.Map.Free(S - 1 - x, y)); Assert.Equal(w.Map.Free(x, y), w.Map.Free(x, S - 1 - y)); } Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(3, w.Units.Count(u => u.Owner == p))); }
    }
    [Fact] public void Comeca_com_tres_e_mapa_escuro() { var w = MapGen.Create(1, [0, 1]); w.Step([]); Assert.Equal(new[] { K.Worker, K.Scout, K.Rifle }, w.Units.Where(u => u.Owner == 0).Select(u => u.T).OrderBy(t => t)); Assert.InRange(w.P[0].Vis.Count(v => v > 0), 100, 1500); }
    [Fact] public void Operario_coleta_e_entrega() { var w = Vazio(); w.P[0].Res[1] = 0; var t = w.Add(-1, K.Tree, 10, 4); var u = w.Add(0, K.Worker, 8, 4); Roda(w, 500, new Command(0, Cmd.Gather, u.Id, t.Id)); Assert.True(w.P[0].Res[1] >= 20); Assert.Equal(90, t.Amount + w.P[0].Res[1] + u.Carry); }
    [Fact] public void Humano_custa_comida_e_robo_custa_chips() { foreach (var k in Enum.GetValues<K>()) { var d = Defs.Of(k); if (!d.IsUnit) continue; if (d.Class == Kls.Infantry) Assert.True(d.Cost[(int)Res.Food] > 0, d.Name); if (d.Class == Kls.Robot) { Assert.True(d.Cost[(int)Res.Chips] > 0, d.Name); Assert.True(d.Energy < 0, d.Name); } } }
    [Fact] public void Armazem_aumenta_o_estoque() { var w = Vazio(); Roda(w, 11); int a = w.P[0].Store; w.Add(0, K.Depot, 10, 10); Roda(w, 11); Assert.Equal(a + 400, w.P[0].Store); w.P[0].Res[0] = 0; w.P[0].Add(Res.Food, 99999); Assert.Equal(a + 400, w.P[0].Res[0]); }
    [Fact] public void So_uma_fabrica_de_chips_por_nacao() { var w = Vazio(); Assert.True(w.CanPlace(0, K.ChipFab, 10, 10)); w.Add(0, K.ChipFab, 10, 10); Assert.False(w.CanPlace(0, K.ChipFab, 20, 10)); Assert.True(w.CanPlace(1, K.ChipFab, 20, 10)); }
    [Fact] public void Falta_de_energia_derruba_a_eficiencia() { var w = Vazio(); Roda(w, 11); Assert.Equal(100, w.P[0].Eff); for (int i = 0; i < 4; i++) w.Add(0, K.Laser, 10 + i * 3, 10); Roda(w, 11); Assert.True(w.P[0].Eff < 60); }
    [Fact] public void Caca_da_carne() { var w = Vazio(); w.P[0].Res[0] = 0; var a = w.Add(-1, K.Deer, 9, 5); var u = w.Add(0, K.Worker, 8, 5); Roda(w, 2700, new Command(0, Cmd.Gather, u.Id, a.Id)); Assert.True(w.P[0].Res[0] >= 100, $"{w.P[0].Res[0]}"); }
    [Fact] public void Muro_fecha_e_portao_so_abre_para_o_dono()
    {
        var w = Vazio(); for (int y = 0; y < 30; y++) if (y != 15) w.Add(0, K.Wall, 20, y); w.Add(0, K.Gate, 20, 15); var a = w.Add(0, K.Worker, 15, 15); var b = w.Add(1, K.Worker, 15, 14); Roda(w, 300, new(0, Cmd.Move, a.Id, 26, 15), new(1, Cmd.Move, b.Id, 26, 15)); Assert.Equal(26, a.Cx); Assert.True(b.Cx < 20);
    }
    [Fact] public void Constroi_uma_casa() { var w = Vazio(); var u = w.Add(0, K.Worker, 8, 8); Roda(w, 400, new Command(0, Cmd.Place, u.Id, 10, 8, (int)K.House)); var b = w.Builds.Find(x => x.T == K.House)!; Assert.True(b.Done); Assert.Equal(940, w.P[0].Res[1] + (1000 - 940 - 60)); Assert.Equal(26, w.P[0].Cap); }
    [Fact] public void Patente_sobe_com_abates() { var w = Vazio(); var t = w.Add(0, K.Tank, 15, 15); for (int i = 0; i < 6; i++) w.Add(1, K.Worker, 17, 13 + i); int hp = w.MaxHp(t); Roda(w, 400, new Command(0, Cmd.March, t.Id, 18, 15)); Assert.True(t.Rank >= 2, $"{t.Kills}"); Assert.True(w.MaxHp(t) > hp); }
    [Theory]
    [InlineData(K.Truck)] [InlineData(K.Ferry)] [InlineData(K.Airliner)]
    [InlineData(K.Shuttle)] [InlineData(K.HoverBus)] [InlineData(K.AirLift)]
    [InlineData(K.SeaLift)] [InlineData(K.Apc)]
    public void Transporte_entrega_e_sobe_de_nivel(K tipo)
    {
        var w = Vazio();
        var t = w.Add(0, tipo, 12, 12);
        var a = w.Add(0, K.Rifle, 13, 12);
        var b = w.Add(0, K.Worker, 12, 13);
        Assert.False(w.Fits(w.Add(1, K.Rifle, 13, 13), t));
        Assert.Equal(tipo is K.SeaLift or K.Shuttle, w.Fits(w.Add(0,K.Tank,14,12),t));
        Roda(w, 2, new(0, Cmd.Board,a.Id,t.Id), new(0, Cmd.Board,b.Id,t.Id));
        Assert.Equal(2,t.Load);
        Assert.Equal(0,t.Rank);
        t.X += 10*World.Tile;
        if(t.D.Layer==Layer.Water) w.Map.Water[t.Cy*w.Map.W+t.Cx]=true;
        Roda(w,3,new Command(0,Cmd.Unload,t.Id,t.Cx,t.Cy));
        Assert.Equal(0,t.Load);
        Assert.Equal(0,a.Inside);
        Assert.Equal(0,b.Inside);
        Assert.Equal(1,t.Rank);
        Assert.Equal(t.D.Hp*112/100,w.MaxHp(t));
    }
    [Fact] public void Frota_treinavel_e_limites()
    {
        foreach (var k in Enum.GetValues<K>())
        {
            var def=Defs.Of(k);
            if(!def.IsUnit) continue;
            Assert.Contains(k,Defs.TrainedAt(def.At));
            if(def.Class is Kls.Air or Kls.Vehicle or Kls.Ship)
                Assert.Equal("Nível 5/5",Defs.Rank(k,4));
            Assert.True((int)k<Tech.Era);
        }
    }
    [Theory]
    [InlineData(0,0)]
    [InlineData(6,4)]
    public void Aviao_respeita_lotacao_e_distancia_para_promocao(int distancia, int patente)
    {
        var w=Vazio();
        var t=w.Add(0,K.Airliner,12,12);
        var comandos=new Command[17];
        for(int i=0;i<comandos.Length;i++)
            comandos[i]=new Command(0,Cmd.Board,w.Add(0,K.Rifle,13,12).Id,t.Id);
        Roda(w,2,comandos);
        Assert.Equal(16,t.Load);
        t.X+=distancia*World.Tile;
        Roda(w,3,new Command(0,Cmd.Unload,t.Id,t.Cx,t.Cy));
        Assert.Equal(0,t.Load);
        Assert.Equal(patente,t.Rank);
        Assert.Equal(distancia==0 ? 0 : 16,t.Kills);
        Assert.Equal(t.D.Hp*(100+12*patente)/100,w.MaxHp(t));
    }
    [Theory, InlineData(K.Worker, K.Boar, 1), InlineData(K.Worker, K.Wolf, 2), InlineData(K.Rifle, K.Boar, 1), InlineData(K.Rifle, K.Wolf, 3)]
    public void Bicho_nao_mata_quem_revida(K quem, K bicho, int quantos)
    {
        var w = Vazio(); var u = w.Add(0, quem, 20, 14); var b = Enumerable.Range(0, quantos).Select(i => w.Add(-1, bicho, 21, 14 + i)).ToList();
        foreach (var x in b) { for (int t = 0; t < 600 && x.Hp > 0; t += 10) Roda(w, 10, new Command(0, Cmd.Attack, u.Id, x.Id)); Assert.True(x.Hp <= 0); }
        Assert.True(u.Hp > 0); if (quem == K.Rifle) Assert.True(u.Hp > w.MaxHp(u) * (quantos == 1 ? 7 : 5) / 10, $"vida {u.Hp}");
    }
    [Fact] public void Transporte_embarca_e_desembarca() { var w = Vazio(); var h = w.Add(0, K.AirLift, 12, 12); var s = w.Add(0, K.Rifle, 13, 12); var t = w.Add(0, K.Tank, 14, 12); Roda(w, 30, new(0, Cmd.Board, s.Id, h.Id), new(0, Cmd.Board, t.Id, h.Id)); Assert.Equal(h.Id, s.Inside); Assert.Equal(0, t.Inside); Roda(w, 200, new Command(0, Cmd.Unload, h.Id, 25, 20)); Assert.Equal(0, s.Inside); Assert.InRange(s.Cx, 23, 27); }
    [Fact] public void Transporte_destruido_leva_a_carga() { var w = Vazio(); var h = w.Add(0, K.Apc, 12, 12); var s = w.Add(0, K.Rifle, 13, 12); Roda(w, 20, new Command(0, Cmd.Board, s.Id, h.Id)); h.Hp = 1; w.Add(1, K.Tank, 14, 12); Roda(w, 60); Assert.Null(w.Get(h.Id)); Assert.Null(w.Get(s.Id)); }
    [Fact] public void Usina_nuclear_destruida_explode() { var w = Vazio(); var n = w.Add(1, K.Nuclear, 15, 12); n.Amount = 1; n.Hp = 1; var perto = w.Add(1, K.Rifle, 20, 13); var c = w.Add(0, K.Artillery, 6, 13); Roda(w, 120, new Command(0, Cmd.Attack, c.Id, n.Id)); Assert.Null(w.Get(n.Id)); Assert.Null(w.Get(perto.Id)); }
    [Fact] public void Invasao_toma_no_maximo_dez_pontos_por_inimigo()
    {
        var w = Vazio(); w.Add(0, K.Cyber, 8, 2); w.Add(0, K.Radar, 20, 14); var r = Enumerable.Range(0, 14).Select(i => w.Add(1, K.Humanoid, 18 + i % 7, 10 + i / 7)).ToList(); foreach (var x in r) { w.P[0].Keys = 40; while (x.Owner == 1 && w.P[0].Hacked[1] < 10) { w.P[0].Keys = 40; Roda(w, 1, new Command(0, Cmd.Hack, 0, x.Id)); if (w.Get(x.Id) == null) break; } }
        Assert.Equal(10, w.P[0].Hacked[1]); var alvo = w.Units.FirstOrDefault(u => u.Owner == 1); if (alvo != null) Assert.False(w.Hackable(0, alvo));
    }
    [Fact] public void Base_invadida_implode_e_sede_nao_pode() { var w = Vazio(); w.Add(0, K.Cyber, 8, 2); w.Add(0, K.Radar, 20, 14); var f = w.Add(1, K.Factory, 24, 14); w.P[0].Keys = 99; Roda(w, 6); while (f.Doom == 0) Roda(w, 1, new Command(0, Cmd.Hack, 0, f.Id)); Assert.Equal(5, w.P[0].Hacked[1]); Roda(w, 60); Assert.Null(w.Get(f.Id)); Assert.False(w.Hackable(0, w.Builds.Find(b => b.T == K.Hq && b.Owner == 1)!)); }
    [Fact] public void Firewall_protege_so_com_energia() { var w = Vazio(); var h = w.Add(1, K.Humanoid, 22, 14); Roda(w, 11); Assert.Equal(90, w.HackChance(0, h)); w.Add(1, K.Firewall, 24, 14); Roda(w, 11); Assert.Equal(10, w.HackChance(0, h)); for (int i = 0; i < 5; i++) w.Add(1, K.Laser, 10 + i * 3, 20); Roda(w, 11); Assert.Equal(90, w.HackChance(0, h)); }
    [Fact] public void Soldado_humano_nao_pode_ser_invadido() { var w = Vazio(); w.Add(0, K.Radar, 20, 14); var s = w.Add(1, K.Rifle, 23, 14); Roda(w, 1); Assert.False(w.Hackable(0, s)); }
    [Fact] public void Comando_fica_invisivel_de_longe() { var w = Vazio(); var c = w.Add(1, K.Commando, 20, 10); var s = w.Add(0, K.Rifle, 14, 10); Roda(w, 6); Assert.False(w.Sees(0, c)); w.Add(0, K.Rifle, 18, 10); Roda(w, 6); Assert.True(w.Sees(0, c) || w.Get(c.Id) == null); }
    [Fact] public void Salvar_e_carregar_da_o_mesmo_estado()
    {
        var p = new Partida(Partida.Comeco(5, 1, 1, [0, 1, 2], 1, 0)); var u = p.W.Units.First(x => x.Owner == 0); for (int i = 0; i < 3000; i++) { if (i == 1500) p.Linha("F|0"); if (i == 2200) p.Linha("V|0"); p.Tick(i % 200 == 7 ? [new Command(0, Cmd.Move, u.Id, 20 + i / 100, 80)] : []); } Assert.Equal(p.W.Hash(), Partida.Carregar(p.Salvar()).W.Hash());
    }
    [Fact] public void Perder_o_centro_de_comando_encerra() { var w = Vazio(); var h = w.Builds.Find(b => b.Owner == 1)!; h.Hp = 1; var c = w.Add(0, K.Artillery, 25, 25); Roda(w, 60, new Command(0, Cmd.Attack, c.Id, h.Id)); Assert.True(w.Over); Assert.Equal(0, w.Winner); }
    [Theory, InlineData(K.Tank), InlineData(K.Humanoid), InlineData(K.Gunship), InlineData(K.Truck), InlineData(K.House)] public void Operario_conserta_maquina_e_predio(K k)
    {
        var w = Vazio(); var u = w.Add(0, K.Worker, 10, 12); var t = w.Add(0, k, 16, 12); t.Hp = w.MaxHp(t) / 2; Roda(w, 900, new Command(0, Cmd.Work, u.Id, t.Id)); Assert.Equal(w.MaxHp(t), t.Hp); Assert.Equal(Order.Idle, u.Order);
    }
    [Fact] public void Operario_segue_para_a_proxima_maquina_danificada() { var w = Vazio(); var u = w.Add(0, K.Worker, 10, 12); var a = w.Add(0, K.Tank, 13, 12); var b = w.Add(0, K.Tank, 17, 12); a.Hp -= 40; b.Hp -= 40; Roda(w, 400, new Command(0, Cmd.Work, u.Id, a.Id)); Assert.Equal(w.MaxHp(a), a.Hp); Assert.Equal(w.MaxHp(b), b.Hp); }
    [Fact] public void Operario_nao_conserta_inimigo_nem_cura_gente() { var w = Vazio(); var u = w.Add(0, K.Worker, 10, 12); var a = w.Add(1, K.Truck, 11, 12); var b = w.Add(0, K.Rifle, 30, 5); a.Hp = b.Hp = 20; Roda(w, 100, new Command(0, Cmd.Work, u.Id, a.Id)); Roda(w, 100, new Command(0, Cmd.Work, u.Id, b.Id)); Assert.Equal(20, a.Hp); Assert.Equal(20, b.Hp); }
    [Fact] public void Medico_vai_ate_o_ferido_e_cura() { var w = Vazio(); var m = w.Add(0, K.Medic, 8, 12); var s = w.Add(0, K.Rifle, 24, 12); s.Hp = 10; Roda(w, 500, new Command(0, Cmd.Work, m.Id, s.Id)); Assert.Equal(w.MaxHp(s), s.Hp); Assert.Equal(Order.Idle, m.Order); }
    [Fact] public void Medico_parado_procura_ferido_perto() { var w = Vazio(); w.Add(0, K.Medic, 10, 12); var s = w.Add(0, K.Rifle, 17, 12); s.Hp = 10; Roda(w, 400); Assert.Equal(w.MaxHp(s), s.Hp); }
    [Fact] public void Medico_nao_conserta_tanque() { var w = Vazio(); var m = w.Add(0, K.Medic, 10, 12); var t = w.Add(0, K.Tank, 12, 12); t.Hp = 50; Roda(w, 200, new Command(0, Cmd.Work, m.Id, t.Id)); Assert.Equal(50, t.Hp); }
    static double Perto(IEnumerable<Entity> l) { var a = l.ToList(); double m = 1e9; for (int i = 0; i < a.Count; i++) for (int j = i + 1; j < a.Count; j++) m = Math.Min(m, Math.Sqrt(Math.Pow(a[i].X - a[j].X, 2) + Math.Pow(a[i].Y - a[j].Y, 2))); return m; }
    [Theory, InlineData(K.Tank, 9), InlineData(K.HeavyBot, 6), InlineData(K.Rifle, 14), InlineData(K.Gunship, 6)] public void Tropa_no_mesmo_destino_nao_se_amontoa(K k, int n)
    {
        var w = Vazio(); var l = Enumerable.Range(0, n).Select(i => w.Add(0, k, 12 + i % 3, 10 + i / 3)).ToList(); Roda(w, 500, l.Select(e => new Command(0, Cmd.March, e.Id, 26, 16)).ToArray());
        Assert.All(l, e => Assert.Equal(Order.Idle, e.Order)); Assert.True(Perto(l) >= World.Body(l[0].D) * 2 * 85 / 100, $"distância {Perto(l)}"); Assert.All(l, e => Assert.True(Math.Abs(e.Cx - 26) + Math.Abs(e.Cy - 16) <= 10, $"{e.Cx},{e.Cy}"));
    }
    [Fact] public void Tanques_atacando_o_mesmo_alvo_mantem_distancia()
    {
        var w = Vazio(); var a = w.Add(1, K.Hq, 28, 12); a.Hp = 1 << 26; var l = Enumerable.Range(0, 8).Select(i => w.Add(0, K.Tank, 10 + i % 2, 10 + i / 2)).ToList(); Roda(w, 400, l.Select(e => new Command(0, Cmd.Attack, e.Id, a.Id)).ToArray()); Assert.True(Perto(l) >= 1300, $"distância {Perto(l)}"); Assert.True(a.Hp < 1 << 26);
    }
    [Fact] public void Tanques_se_cruzam_em_passagem_estreita()
    {
        var w = Vazio(); for (int y = 0; y < 30; y++) if (y != 15) w.Add(0, K.Wall, 20, y); var a = Enumerable.Range(0, 3).Select(i => w.Add(0, K.Tank, 13, 13 + i * 2)).ToList(); var b = Enumerable.Range(0, 3).Select(i => w.Add(0, K.Tank, 27, 13 + i * 2)).ToList();
        Roda(w, 700, a.Select(e => new Command(0, Cmd.Move, e.Id, 30, 15)).Concat(b.Select(e => new Command(0, Cmd.Move, e.Id, 10, 15))).ToArray()); Assert.All(a, e => Assert.True(e.Cx > 21, $"{e.Cx}")); Assert.All(b, e => Assert.True(e.Cx < 19, $"{e.Cx}"));
        Assert.All(w.Units, e => Assert.True(w.Map.Pass(e.Cx, e.Cy, e.D.Layer, e.Owner)));
    }
}
public class RedeTests
{
    static async Task<string> Espera(Cliente c, string pre) { for (int i = 0; i < 600; i++) { while (c.Chegou.TryDequeue(out var l)) if (l.StartsWith(pre)) return l; await Task.Delay(10); } throw new Exception($"não chegou {pre}"); }
    [Fact] public async Task Quatro_pessoas_jogam_em_sincronia_e_uma_volta()
    {
        using var s = new Servidor(0) { IntervaloMs = 4 }; var c = new List<Cliente>(); for (int i = 0; i < 4; i++) { c.Add(new Cliente("127.0.0.1", s.PortaReal, $"P{i}", $"chave{i}")); await Espera(c[i], "SALA"); } using (var quinto = new Cliente("127.0.0.1", s.PortaReal, "P5", "x")) Assert.Contains("cheia", await Espera(quinto, "NAO"));
        foreach (var x in c) x.Mandar("PRONTO|1"); var p = new List<Partida>(); foreach (var x in c) p.Add(new Partida(await Espera(x, "COMECA"))); Assert.Equal([0, 1, 2, 3], p.Select(x => x.Me)); Assert.Equal(4, p[0].Nations.Distinct().Count());
        async Task Ate(int i, int t) { for (int k = 0; k < 4000 && p[i].W.Tick < t; k++) { while (p[i].W.Tick < t && c[i].Chegou.TryDequeue(out var l)) { Assert.False(l.StartsWith("DESSINC")); if (l[0] is 'T' or 'F' or 'V') p[i].Linha(l); if (p[i].W.Tick % 60 == 5) { var u = p[i].W.Units.Find(q => q.Owner == i); if (u != null) c[i].Ordens([new Command(0, Cmd.Move, u.Id, 50 + i, 20 + p[i].W.Tick % 9)]); } } await Task.Delay(2); } }
        await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Ate(i, 600)))); Assert.Single(p.Select(x => x.W.Hash()).Distinct()); Assert.Contains(p[0].Historia, h => h.Contains("|3,") || h.Contains(";3,")); // a ordem de cada um chega com o lado certo
        c[3].Dispose(); await Task.WhenAll(Enumerable.Range(0, 3).Select(i => Task.Run(() => Ate(i, 1000)))); Assert.Contains("F|3", p[0].Historia[..].Select(h => h[..3])); c[3] = new Cliente("127.0.0.1", s.PortaReal, "P3", "chave3"); p[3] = new Partida(await Espera(c[3], "COMECA")); Assert.Equal(3, p[3].Me);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Ate(i, 1400)))); Assert.Single(p.Select(x => x.W.Hash()).Distinct()); foreach (var x in c) x.Dispose();
    }
    [Fact] public async Task Lixo_na_rede_nao_derruba_o_servidor() { using var s = new Servidor(0) { IntervaloMs = 5 }; using var a = new Cliente("127.0.0.1", s.PortaReal, "A|;:", "k"); a.Mandar("O|1,2"); a.Mandar("NACAO"); a.Mandar("NACAO|999"); a.Mandar("PLANETA|-4"); a.Mandar(new string('z', 300000)); await Task.Delay(200); using var b = new Cliente("127.0.0.1", s.PortaReal, "B", "k2"); Assert.StartsWith("SALA|0", await Espera(b, "SALA")); }
    [Fact] public void OrdemDeLadoInexistenteNaoDerruba() { var w = MapGen.Create(1, [0, 1]); w.Step([new Command(-1, Cmd.Move, 1, 5, 5), new Command(99, Cmd.Move, 1, 5, 5)]); Assert.Equal(1, w.Tick); }
    [Fact] public void TodoMundoQueAtiraTemArmaComNome() { for (var k = K.Worker; k <= K.Cyber; k++) { var d = Defs.Of(k); if (d.Dmg > 0) Assert.NotEqual("", d.Weapon); } }
    [Fact] public void CadaTiroTiraODanoDaArma()
    {
        var w = MapGen.Create(1, [0, 1]); var a = w.Add(0, K.Tank, 30, 72); var b = w.Add(1, K.HeavyBot, 33, 72); int hp = b.Hp; w.Step([new Command(0, Cmd.Attack, a.Id, b.Id)]); for (int i = 0; i < 40 && b.Hp == hp; i++) w.Step([]); Assert.Equal(Defs.Of(K.Tank).Dmg * Defs.Of(K.Tank).VsVeh / 100, hp - b.Hp);
    }

    [Fact]
    public void Adversario_conserta_o_tanque_ferido_perto_da_base()
    {
        var w = MapGen.Create(7, new[] { 0, 1 }); var hq = w.Builds.First(b => b.T == K.Hq && b.Owner == 1); var bot = new Bot(1, 7); w.P[1].Res[0] = 0; int s = hq.Cy > w.Map.H / 2 ? -1 : 1;
        for (int i = 0; i < 3; i++) w.Add(1, K.Worker, hq.Cx + 3 + i, hq.Cy + 4 * s); var tq = w.Add(1, K.Tank, hq.Cx, hq.Cy + 6 * s); tq.Hp = 60; int melhor = 60;
        for (int i = 0; i < 600; i++) { w.Step(bot.Think(w)); melhor = Math.Max(melhor, tq.Hp); }
        Assert.True(melhor > 60, "o tanque não recebeu conserto");
    }

    [Fact]
    public void Adversario_reune_a_tropa_antes_de_atacar()
    {
        var w = MapGen.Create(7, new[] { 0, 1 }); var hq = w.Builds.First(b => b.T == K.Hq && b.Owner == 1); var bot = new Bot(1, 7); int s = hq.Cy > w.Map.H / 2 ? -1 : 1; var t = new List<Entity>();
        for (int i = 0; i < 4; i++) { t.Add(w.Add(1, K.Rifle, hq.Cx - 6 + i, hq.Cy + 5 * s)); t.Add(w.Add(1, K.Tank, hq.Cx + 4 + i, hq.Cy - 4 * s)); }
        for (int i = 0; i < 500; i++) w.Step(bot.Think(w));
        Assert.All(t, a => Assert.True(World.Dist2(a, t[0]) < 14L * 14 * 1000000, $"{a.T} ficou longe do grupo")); Assert.All(t, a => Assert.True(World.Dist2(a, hq) < 25L * 25 * 1000000, "saiu antes da hora"));
    }
    [Fact]
    public void Adversario_derruba_a_base_de_quem_nao_se_defende()
    {
        var w = MapGen.Create(3, new[] { 0, 1 }); var bot = new Bot(1, 3); while (!w.Over && w.Tick < 15000) w.Step(bot.Think(w)); Assert.Equal(1, w.Winner);
    }

    [Fact]
    public void Adversario_facil_tambem_avanca_de_era()
    {
        var w = MapGen.Create(3, new[] { 0, 1 }); var bot = new Bot(1, 3, 0); while (w.P[1].Era == 0 && w.Tick < 12000 && !w.Over) w.Step(bot.Think(w)); Assert.True(w.P[1].Era > 0, "ficou na primeira era");
    }
}
