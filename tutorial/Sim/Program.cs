using Mini;
// dotnet run -c Release --project Sim -- <semente inicial> <mapas> <operários A> <tropa A> <operários B> <tropa B>
int[] a = args.Select(int.Parse).ToArray(); int ini = a.ElementAtOrDefault(0), n = a.ElementAtOrDefault(1); if (n == 0) { ini = 1; n = 40; }
int oa = a.Length > 2 ? a[2] : 5, ta = a.Length > 3 ? a[3] : 6, ob = a.Length > 4 ? a[4] : 5, tb = a.Length > 5 ? a[5] : 6;
var fim = new (int Dono, int Tick)[n * 2];
Parallel.For(0, n * 2, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
{
    bool troca = i % 2 == 1; int A = troca ? 1 : 0;                // cada mapa é jogado duas vezes, trocando de canto
    var p = new Partida((uint)(ini + i / 2), new Robo(A, oa, ta), new Robo(1 - A, ob, tb));
    while (p.M.Vencedor == Mundo.Neutro && p.M.Tick < 18000) p.Passo();
    fim[i] = (p.M.Vencedor == Mundo.Neutro ? -1 : p.M.Vencedor == A ? 0 : 1, p.M.Tick);
});
Console.WriteLine($"A {fim.Count(f => f.Dono == 0)} x {fim.Count(f => f.Dono == 1)} B, sem fim {fim.Count(f => f.Dono < 0)}, média {fim.Average(f => f.Tick) / 600.0:0.0} min");
