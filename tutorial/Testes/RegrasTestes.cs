using Mini;
using Xunit;

public class RegrasTestes
{
    static Peca Meu(Mundo m, Tipo t, int lado = 0) => m.Pecas.First(p => p.Tipo == t && p.Lado == lado);
    static void Roda(Mundo m, int ticks, params Comando[] c) { m.Passo(c); for (int i = 1; i < ticks; i++) m.Passo([]); }
    static List<ulong> Joga(uint semente, int ticks)
    {
        var p = new Partida(semente, new Robo(0), new Robo(1)); var h = new List<ulong>();
        for (int i = 0; i < ticks; i++) { p.Passo(); if (i % 50 == 0) h.Add(p.M.Digital()); }
        return h;
    }

    [Fact]
    public void Comeca_com_um_operario_um_soldado_e_mapa_escuro()
    {
        var m = new Mundo(1);
        Assert.Equal([Tipo.Operario, Tipo.Soldado], m.Pecas.Where(p => p.Lado == 0 && p.Anda).Select(p => p.Tipo).Order());
        Assert.InRange(m.Visto[0].Count(v => v), 50, 300);         // 1.024 casas no mapa
    }

    [Theory, InlineData(1u), InlineData(2u), InlineData(99u)]
    public void Mesma_semente_da_a_mesma_partida(uint s) => Assert.Equal(Joga(s, 1500), Joga(s, 1500));

    [Fact]
    public void Mapa_e_justo_para_os_dois_lados()
    {
        for (uint s = 1; s <= 50; s++)
        {
            var m = new Mundo(s);
            foreach (var p in m.Pecas.Where(p => p.Lado == Mundo.Neutro)) Assert.Equal(p.Tipo, m.Em(Mundo.Lado - 1 - p.Cx, Mundo.Lado - 1 - p.Cy)?.Tipo);
        }
    }

    [Fact]
    public void Operario_corta_e_entrega_madeira()
    {
        var m = new Mundo(1); var o = Meu(m, Tipo.Operario); var a = m.Pecas.Where(p => p.Tipo == Tipo.Arvore).MinBy(p => Mundo.Dist(o, p))!;
        int antes = m.Madeira[0] + a.Vida; Roda(m, 600, new Comando(0, Ordem.Coletar, o.Id, a.Id));
        Assert.True(m.Madeira[0] > 100); Assert.Equal(antes, m.Madeira[0] + a.Vida + o.Carga);   // madeira não some nem brota
    }

    [Fact]
    public void Ninguem_comanda_a_peca_do_outro()
    {
        var m = new Mundo(1); var dele = Meu(m, Tipo.Soldado, 1); int x = dele.X;
        Roda(m, 50, new Comando(0, Ordem.Andar, dele.Id, 1, 1)); Assert.Equal(x, dele.X);
    }

    [Fact]
    public void Operario_nao_ataca()
    {
        var m = new Mundo(1); var o = Meu(m, Tipo.Operario);
        Roda(m, 5, new Comando(0, Ordem.Atacar, o.Id, m.Centro(1)!.Id)); Assert.Equal(Ordem.Nada, o.Ordem);
    }

    [Fact]
    public void Sem_madeira_nao_treina()
    {
        var m = new Mundo(1); m.Madeira[0] = 49; int n = m.Pecas.Count;
        Roda(m, 200, new Comando(0, Ordem.Treinar, m.Centro(0)!.Id, (int)Tipo.Operario)); Assert.Equal(n, m.Pecas.Count); Assert.Equal(49, m.Madeira[0]);
    }

    [Fact]
    public void Desvia_de_uma_parede()
    {
        var m = new Mundo(1); m.Pecas.RemoveAll(p => p.Lado == Mundo.Neutro); var s = Meu(m, Tipo.Soldado);
        for (int y = 0; y < Mundo.Lado - 1; y++) m.Por(Tipo.Pedra, Mundo.Neutro, 10, y);   // só passa pela última linha
        Roda(m, 600, new Comando(0, Ordem.Andar, s.Id, 14, 6)); Assert.Equal((14, 6), (s.Cx, s.Cy));
    }

    [Fact]
    public void Robo_derruba_quem_nao_se_defende()
    {
        var p = new Partida(3, new Robo(0)); while (p.M.Vencedor == Mundo.Neutro && p.M.Tick < 12000) p.Passo();
        Assert.Equal(0, p.M.Vencedor);
    }

    [Fact]
    public void Partida_salva_abre_igual()
    {
        var p = new Partida(7, new Robo(0), new Robo(1)); for (int i = 0; i < 2000; i++) p.Passo();
        Assert.Equal(p.M.Digital(), Partida.Rever(p.Salvar()).Digital());
        Assert.Throws<InvalidDataException>(() => Partida.Rever(p.Salvar().Replace(Partida.Marca, "MINI0")));
    }
}
