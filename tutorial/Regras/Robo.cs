namespace Mini;

/// O adversário. Olha o mundo e devolve ordens, como uma pessoa faria: sem acesso a nada além de Comando.
public sealed class Robo
{
    readonly int lado, tropa, operarios;
    public Robo(int lado, int operarios = 5, int tropa = 6) { this.lado = lado; this.operarios = operarios; this.tropa = tropa; }

    public IEnumerable<Comando> Pensar(Mundo m)
    {
        if (m.Tick % 10 != lado) yield break;                      // pensa uma vez por segundo
        var centro = m.Centro(lado); if (centro == null) yield break;
        var gente = m.Pecas.Where(p => p.Lado == lado && p.Anda).ToList();
        var ops = gente.Where(p => p.Tipo == Tipo.Operario).ToList();
        var sold = gente.Where(p => p.Tipo == Tipo.Soldado).ToList();

        foreach (var o in ops.Where(o => o.Ordem == Ordem.Nada))
        {
            var a = m.Pecas.Where(p => p.Tipo == Tipo.Arvore).OrderBy(p => Mundo.Dist(o, p)).ThenBy(p => p.Id).FirstOrDefault();
            if (a != null) yield return new(lado, Ordem.Coletar, o.Id, a.Id);
        }
        if (centro.Ordem == Ordem.Nada)
            yield return new(lado, Ordem.Treinar, centro.Id, (int)(ops.Count < operarios ? Tipo.Operario : Tipo.Soldado));

        var invasor = m.Pecas.Where(p => p.Lado == 1 - lado && p.Anda && Mundo.Dist(p, centro) <= 8).OrderBy(p => Mundo.Dist(p, centro)).ThenBy(p => p.Id).FirstOrDefault();
        var alvo = invasor ?? (sold.Count >= tropa ? m.Centro(1 - lado) : null);
        if (alvo != null) foreach (var s in sold.Where(s => s.Ordem == Ordem.Nada || invasor != null && s.Alvo != alvo.Id)) yield return new(lado, Ordem.Atacar, s.Id, alvo.Id);
    }
}
