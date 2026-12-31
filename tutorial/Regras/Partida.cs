namespace Mini;

/// Uma partida é a semente mais as ordens de cada tick. Isso basta para salvar, rever e jogar em rede.
public sealed class Partida
{
    public const string Marca = "MINI1";                           // mudou regra, mapa ou robô? mude aqui
    public readonly Mundo M; readonly uint semente; readonly Robo[] robos; readonly List<string> linhas = new();
    public Partida(uint semente, params Robo[] robos) { this.semente = semente; this.robos = robos; M = new Mundo(semente); }

    public void Passo(params Comando[] pessoa)
    {
        var tudo = pessoa.Concat(robos.SelectMany(r => r.Pensar(M))).ToList();
        if (tudo.Count > 0) linhas.Add($"{M.Tick}|" + string.Join(";", tudo.Select(c => $"{c.Lado},{(int)c.Ordem},{c.Peca},{c.A},{c.B}")));
        M.Passo(tudo);
    }
    public string Salvar() => $"{Marca}|{semente}|{M.Tick}\n" + string.Join("\n", linhas);

    public static Mundo Rever(string texto)
    {
        var l = texto.Split('\n', StringSplitOptions.RemoveEmptyEntries); var a = l[0].Split('|');
        if (a[0] != Marca) throw new InvalidDataException($"partida da versão {a[0]}; esta é a {Marca}");
        var ordens = l.Skip(1).Select(x => x.Split('|')).ToDictionary(x => int.Parse(x[0]), x => x[1].Split(';').Select(c => c.Split(',').Select(int.Parse).ToArray()).Select(v => new Comando(v[0], (Ordem)v[1], v[2], v[3], v[4])).ToList());
        var m = new Mundo(uint.Parse(a[1])); int fim = int.Parse(a[2]);
        while (m.Tick < fim && m.Vencedor == Mundo.Neutro) m.Passo(ordens.GetValueOrDefault(m.Tick) ?? new());
        return m;
    }
}
