namespace Mini;

/// As regras inteiras do jogo. Só números inteiros, nenhum motor gráfico, nenhum relógio.
public sealed class Mundo
{
    public const int Casa = 1000, Lado = 32, TicksPorSegundo = 10, CargaMaxima = 10, Neutro = -1;

    public readonly List<Peca> Pecas = new();
    public readonly int[] Madeira = { 100, 100 };
    public readonly bool[][] Visto = { new bool[Lado * Lado], new bool[Lado * Lado] };
    public int Tick, Vencedor = Neutro;
    int proximo = 1;

    public Mundo(uint semente)
    {
        var sorte = new Sorte(semente);
        Por(Tipo.Centro, 0, 4, 4); Por(Tipo.Centro, 1, Lado - 5, Lado - 5);
        for (int i = 0; i < 70; i++)
        {
            int x = sorte.Ate(Lado), y = sorte.Ate(Lado);
            if (Perto(x, y, 4, 4, 3) || Perto(x, y, Lado - 5, Lado - 5, 3)) continue;
            if (Em(x, y) != null || Em(Lado - 1 - x, Lado - 1 - y) != null) continue;
            var t = i % 5 == 0 ? Tipo.Pedra : Tipo.Arvore;
            Por(t, Neutro, x, y);                                  // cada peça do mapa tem um par
            if (Em(Lado - 1 - x, Lado - 1 - y) == null)            // do outro lado: ninguém nasce
                Por(t, Neutro, Lado - 1 - x, Lado - 1 - y);        // com mais madeira que o outro
        }
        Por(Tipo.Operario, 0, 6, 4); Por(Tipo.Soldado, 0, 4, 6);
        Por(Tipo.Operario, 1, Lado - 7, Lado - 5); Por(Tipo.Soldado, 1, Lado - 5, Lado - 7);
        Olhar();
    }

    static bool Perto(int x, int y, int cx, int cy, int r) => Math.Abs(x - cx) <= r && Math.Abs(y - cy) <= r;
    public Peca Por(Tipo t, int lado, int cx, int cy)
    {
        var p = new Peca { Id = proximo++, Tipo = t, Lado = lado, X = cx * Casa + Casa / 2, Y = cy * Casa + Casa / 2, Vida = Fichas.De(t).Vida };
        Pecas.Add(p); return p;
    }
    public Peca? Achar(int id) => Pecas.Find(p => p.Id == id);
    public Peca? Em(int cx, int cy) => Pecas.Find(p => !p.Anda && p.Cx == cx && p.Cy == cy);
    public Peca? Centro(int lado) => Pecas.Find(p => p.Tipo == Tipo.Centro && p.Lado == lado);
    public bool Livre(int cx, int cy) => cx >= 0 && cy >= 0 && cx < Lado && cy < Lado && Em(cx, cy) == null;

    /// Um décimo de segundo de jogo. Mesmas ordens, mesma ordem, mesmo resultado.
    public void Passo(IEnumerable<Comando> comandos)
    {
        if (Vencedor != Neutro) return;
        foreach (var c in comandos) Obedecer(c);
        var dano = new Dictionary<int, int>();
        foreach (var p in Pecas.ToArray()) Agir(p, dano);
        foreach (var (id, d) in dano) if (Achar(id) is { } alvo) alvo.Vida -= d;   // todos atiram, depois todos caem
        Pecas.RemoveAll(p => p.Vida <= 0);
        if (Centro(0) == null) Vencedor = 1; else if (Centro(1) == null) Vencedor = 0;
        Olhar(); Tick++;
    }

    void Obedecer(Comando c)
    {
        var p = Achar(c.Peca); if (p == null || p.Lado != c.Lado) return;          // ninguém comanda peça alheia
        if (c.Ordem == Ordem.Treinar)
        {
            var t = (Tipo)c.A; if (p.Tipo != Tipo.Centro || p.Ordem == Ordem.Treinar) return;
            if (t is not (Tipo.Operario or Tipo.Soldado) || Madeira[c.Lado] < Fichas.De(t).Custo) return;
            Madeira[c.Lado] -= Fichas.De(t).Custo; p.Ordem = Ordem.Treinar; p.Alvo = c.A; p.Espera = Fichas.De(t).Preparo; return;
        }
        if (!p.Anda) return;
        if (c.Ordem == Ordem.Andar) { if (c.A < 0 || c.B < 0 || c.A >= Lado || c.B >= Lado) return; p.DestX = c.A; p.DestY = c.B; }
        else if (c.Ordem == Ordem.Coletar) { if (p.Tipo != Tipo.Operario || Achar(c.A)?.Tipo != Tipo.Arvore) return; p.Alvo = c.A; }
        else if (c.Ordem == Ordem.Atacar) { if (p.F.Dano == 0 || Achar(c.A) is not { } a || a.Lado == p.Lado || a.Lado == Neutro) return; p.Alvo = c.A; }
        else return;
        p.Ordem = c.Ordem; p.Espera = 0;
    }

    void Agir(Peca p, Dictionary<int, int> dano)
    {
        if (p.Espera > 0) p.Espera--;
        switch (p.Ordem)
        {
            case Ordem.Andar:
                if (Caminho.Andar(this, p, p.DestX, p.DestY, 0)) p.Ordem = Ordem.Nada; break;
            case Ordem.Treinar:
                if (p.Espera > 0) break;
                Por((Tipo)p.Alvo, p.Lado, p.Cx + (p.Lado == 0 ? 1 : -1), p.Cy + (p.Lado == 0 ? 1 : -1)); p.Ordem = Ordem.Nada; break;
            case Ordem.Coletar: Coletar(p); break;
            case Ordem.Atacar:
                var a = Achar(p.Alvo); if (a == null) { p.Ordem = Ordem.Nada; break; }
                if (!Caminho.Andar(this, p, a.Cx, a.Cy, p.F.Alcance) || p.Espera > 0) break;
                dano[a.Id] = dano.GetValueOrDefault(a.Id) + p.F.Dano; p.Espera = 8; break;
        }
    }

    void Coletar(Peca p)
    {
        var arvore = Achar(p.Alvo);
        if (p.Carga >= CargaMaxima || arvore == null && p.Carga > 0)
        {
            if (Centro(p.Lado) is { } c && Caminho.Andar(this, p, c.Cx, c.Cy, 1)) { Madeira[p.Lado] += p.Carga; p.Carga = 0; }
            return;
        }
        if (arvore == null)                                        // acabou: procura outra sozinho
        {
            var perto = Pecas.Where(q => q.Tipo == Tipo.Arvore).OrderBy(q => Dist(p, q)).ThenBy(q => q.Id).FirstOrDefault();
            if (perto == null) p.Ordem = Ordem.Nada; else p.Alvo = perto.Id; return;
        }
        if (!Caminho.Andar(this, p, arvore.Cx, arvore.Cy, 1) || p.Espera > 0) return;
        p.Carga++; p.Espera = 5; if (--arvore.Vida <= 0) Pecas.Remove(arvore);
    }

    public static int Dist(Peca a, Peca b) => Math.Max(Math.Abs(a.Cx - b.Cx), Math.Abs(a.Cy - b.Cy));

    void Olhar()
    {
        foreach (var p in Pecas)
        {
            if (p.Lado == Neutro) continue; int r = p.F.Visao;
            for (int y = Math.Max(0, p.Cy - r); y <= Math.Min(Lado - 1, p.Cy + r); y++)
                for (int x = Math.Max(0, p.Cx - r); x <= Math.Min(Lado - 1, p.Cx + r); x++)
                    if ((x - p.Cx) * (x - p.Cx) + (y - p.Cy) * (y - p.Cy) <= r * r) Visto[p.Lado][y * Lado + x] = true;
        }
    }

    /// Impressão digital da partida: se dois computadores discordarem de qualquer coisa, este número muda.
    public ulong Digital()
    {
        ulong h = 14695981039346656037; void Junta(int v) { h ^= (uint)v; h *= 1099511628211; }
        Junta(Tick); Junta(Madeira[0]); Junta(Madeira[1]);
        foreach (var p in Pecas) { Junta(p.Id); Junta(p.X); Junta(p.Y); Junta(p.Vida); Junta(p.Carga); Junta(p.Espera); Junta((int)p.Ordem); Junta(p.Alvo); }
        return h;
    }
}

/// Sorteio próprio: o mesmo em qualquer máquina e em qualquer versão do .NET.
public sealed class Sorte
{
    uint s; public Sorte(uint semente) => s = semente == 0 ? 1 : semente * 2654435769u | 1;
    public int Ate(int n) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (int)(s % (uint)n); }
}
