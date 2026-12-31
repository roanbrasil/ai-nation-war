// Partidas automáticas: dotnet run -c Release -- <partidas> <jogadores> [primeira semente]; "linha <semente> <jogadores>" mostra uma partida passo a passo.
using Cinzas.Core;
const int Limit = 27000; // 45 minutos de jogo
int N = Defs.Nations.Length - 1;
World Play(uint seed, int[] nat, Action<World>? each = null, int[]? lv = null) { var w = MapGen.Create(seed, nat); var b = nat.Select((_, i) => new Bot(i, seed, lv?[i] ?? 1)).ToArray(); while (!w.Over && w.Tick < Limit) { w.Step(b.SelectMany(x => x.Think(w)).ToList()); each?.Invoke(w); } return w; }
string Line(World w, int i) { var p = w.P[i]; return $"  {p.N.Name,-14} era {p.Era + 1} pop {p.Pop}/{p.Cap} op {w.Units.Count(u => u.Owner == i && u.D.IsWorker)} trop {w.Units.Count(u => u.Owner == i && !u.D.IsWorker)} en {p.Made}/{p.Used} [{string.Join(" ", p.Res)}] mortes {p.Lost}  {string.Join(" ", w.Builds.Where(b => b.Owner == i).GroupBy(b => b.T).Select(g => $"{g.Key}{g.Count()}"))}"; }
if (args.Length > 0 && args[0] == "linha") { int k = int.Parse(args[2]); var w = Play(uint.Parse(args[1]), Enumerable.Range(0, k).ToArray(), w => { if (w.Tick % 1500 == 0) { Console.WriteLine($"{w.Tick / 600.0:F1} min"); for (int i = 0; i < k; i++) if (w.P[i].Alive) Console.WriteLine(Line(w, i)); } }); Console.WriteLine($"fim {w.Tick / 600.0:F1} min vencedor {(w.Winner < 0 ? "-" : w.P[w.Winner].N.Name)}"); return; }
if (args.Length > 0 && args[0] == "olhar") { int at = int.Parse(args[2]); var w = MapGen.Create(uint.Parse(args[1]), [0, 1]); Bot a = new(0, 1), b = new(1, 1); while (w.Tick < at) w.Step(a.Think(w).Concat(b.Think(w)).ToList()); foreach (var u in w.Units.Where(u => u.Owner == 0)) { var t = w.Get(u.Target); Console.WriteLine($"{u.T} {u.Cx},{u.Cy} {u.Order} leva {u.Carry} {u.CarryRes} alvo {t?.T} {t?.Cx},{t?.Cy} {t?.Amount}"); }
    for (int y = 60; y < 112; y++) { for (int x = 0; x < 60; x++) { var e = w.Nodes.Find(n => n.Cx == x && n.Cy == y)?.T; var h = w.Builds.Find(n => x >= n.Ox && y >= n.Oy && x < n.Ox + n.D.Size && y < n.Oy + n.D.Size); Console.Write(h != null ? h.T.ToString()[0] : w.Map.Water[y * 112 + x] ? '~' : e == null ? '.' : e == K.Tree ? 't' : '$'); } Console.WriteLine(); } return; }
if (args.Length > 0 && args[0] == "lado") { foreach (int t in new[] { 3000, 6000 }) { var q = new double[2, 7]; Parallel.For(1, 25, new ParallelOptions { MaxDegreeOfParallelism = 4 }, s => { var w = MapGen.Create((uint)s, [5, 5]); Bot a = new(0, (uint)s), b = new(1, (uint)s); while (w.Tick < t && !w.Over) w.Step(a.Think(w).Concat(b.Think(w)).ToList()); lock (q) for (int i = 0; i < 2; i++) { q[i, 0] += w.P[i].Era; q[i, 1] += w.P[i].Pop; q[i, 2] += w.P[i].Lost; q[i, 3] += w.P[i].Killed; q[i, 4] += w.P[i].Res.Sum(); q[i, 5] += w.Builds.Count(b => b.Owner == i); q[i, 6] += w.Units.Count(u => u.Owner == i && u.D.IsWorker); } }); for (int i = 0; i < 2; i++) Console.WriteLine($"{t} lado {i}: era {q[i, 0] / 24:F2} pop {q[i, 1] / 24:F1} perdas {q[i, 2] / 24:F1} abates {q[i, 3] / 24:F1} estoque {q[i, 4] / 24:F0} prédios {q[i, 5] / 24:F1} operários {q[i, 6] / 24:F1}"); } return; }
if (args.Length > 0 && args[0] == "tropa") { var sw0 = System.Diagnostics.Stopwatch.StartNew(); Play(uint.Parse(args[1]), [0, 1], w => { if (w.Tick % 900 != 0) return; Console.Write($"{w.Tick / 600.0:F1} min {sw0.ElapsedMilliseconds} ms"); for (int i = 0; i < 2; i++) { var h = w.Builds.Find(b => b.T == K.Hq && b.Owner == 1 - i); var a = w.Units.Where(u => u.Owner == i && !u.D.IsWorker && u.T != K.Scout).ToList(); Console.Write($" | {i}: tropa {a.Count} perto {(h == null ? 0 : a.Count(u => World.Dist2(u, h) < 324_000_000))} base inimiga {h?.Hp} era {w.P[i].Era} mortes {w.P[i].Lost} {string.Join(" ", a.GroupBy(u => u.Order).Select(g => $"{g.Key}:{g.Count()}"))} fe {w.P[i].Res[3]} ouro {w.P[i].Res[4]}"); } Console.WriteLine(); }); return; }
// "eras <partidas> <linhas de execução> <defesa,cerco> [<defesa,cerco>...]": as mesmas partidas em cada variação, em % por era; uma linha por partida
if (args.Length > 0 && args[0] == "eras")
{
    int q = int.Parse(args[1]);
    foreach (var v in args.Skip(3))
    {
        var x = v.Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < 4; i++) { Defs.EraWall[i] = x[0] * i; Defs.EraSiege[i] = x[1] * i; }
        Parallel.For(1, q + 1, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(args[2]) }, s =>
        {
            int first = -1, gap = 0; var w = Play((uint)s, [s % N, (s + 1 + s / N % (N - 1)) % N], w => { if (first < 0 && Math.Max(w.P[0].Era, w.P[1].Era) >= 2) first = w.P[0].Era > w.P[1].Era ? 0 : 1; if (w.P[0].Era != w.P[1].Era) gap++; });
            Console.WriteLine($"{v} {s} {w.Tick / 600.0:F1} {(w.Over ? 1 : 0)} {(w.Winner < 0 ? -1 : w.Winner == first ? 1 : 0)} {w.Winner} {gap / 600.0:F1} {w.P[0].Era} {w.P[1].Era}");
        });
    }
    return;
}
// "duelo <1ª semente> <partidas> <linhas> [nível]": adversário novo contra o antigo, trocando de lado; "novo ...": novo contra novo; "antigo ...": antigo contra antigo; "facil ...": normal (NOVO) contra fácil (ANTIGO); "dificil ...": difícil (NOVO) contra normal (ANTIGO)
if (args.Length > 0 && args[0] is "duelo" or "novo" or "antigo" or "facil" or "dificil")
{
    bool di = args[0] == "dificil"; int d0 = int.Parse(args[1]), lv = args.Length > 4 ? int.Parse(args[4]) : di ? 2 : 1; bool fa = args[0] == "facil" || di, du = args[0] == "duelo" || fa;
    Parallel.For(d0, d0 + int.Parse(args[2]), new ParallelOptions { MaxDegreeOfParallelism = int.Parse(args[3]) }, s =>
    {
        int me = s % 2, na = s % N, nb = (s + 1 + s / N % (N - 1)) % N; var w = MapGen.Create((uint)s, [na, nb]); Bot a = new(du ? me : 0, (uint)s, lv), b = new(1, (uint)s, lv); var v = new Cinzas.Antigo.BotAntigo(1 - me, (uint)s, lv); var easy = new Bot(1 - me, (uint)s, di ? 1 : 0); var v2 = args[0] == "antigo" ? new Cinzas.Antigo.BotAntigo(me, (uint)s, lv) : null;
        while (!w.Over && w.Tick < Limit) w.Step((v2 != null ? v2.Think(w).Concat(v.Think(w)) : fa ? a.Think(w).Concat(easy.Think(w)) : du ? a.Think(w).Concat(v.Think(w)) : a.Think(w).Concat(b.Think(w))).ToList());
        int Hq(int i) => w.Builds.Find(b => b.T == K.Hq && b.Owner == i)?.Hp ?? 0;
        Console.WriteLine($"{args[0]} {s} {w.Tick / 600.0:F1} {(w.Winner < 0 ? "-" : !du ? $"lado{w.Winner}" : w.Winner == me ? "NOVO" : "ANTIGO")} perdas {w.P[me].Lost}/{w.P[1 - me].Lost} base {Hq(me)}/{Hq(1 - me)} pop {w.P[me].Pop}/{w.P[1 - me].Pop} era {w.P[me].Era}/{w.P[1 - me].Era}");
    });
    return;
}
// "parou <semente>": difícil contra normal, a cada 1,5 min o que falta a cada um para a próxima era
if (args.Length > 0 && args[0] == "parou")
{
    int s = int.Parse(args[1]), me = s % 2; var w = MapGen.Create((uint)s, [s % N, (s + 1 + s / N % (N - 1)) % N]); Bot a = new(me, (uint)s, 2), b = new(1 - me, (uint)s, 1); var lost = new int[2, 2]; var vivos = new Dictionary<int, (int, bool)>();
    while (!w.Over && w.Tick < Limit)
    {
        w.Step(a.Think(w).Concat(b.Think(w)).ToList()); var ag = w.Units.Where(u => u.Owner is 0 or 1).ToDictionary(u => u.Id, u => (u.Owner, u.D.IsWorker)); foreach (var (id, v) in vivos) if (!ag.ContainsKey(id)) lost[v.Item1, v.Item2 ? 0 : 1]++; vivos = ag;
        if (w.Tick % 900 != 0) continue; Console.WriteLine($"{w.Tick / 600.0:F1} min");
        foreach (int i in new[] { me, 1 - me }) { var p = w.P[i]; if (!p.Alive) continue; var h = w.Builds.Find(x => x.Owner == i && x.T == K.Hq); var c = p.Era < 3 ? Defs.EraCost[p.Era] : null; Console.WriteLine($"  {(i == me ? "DIF" : "nor")} era {p.Era} op {w.Units.Count(u => u.Owner == i && u.D.IsWorker)} trop {w.Units.Where(u => u.Owner == i && !u.D.IsWorker).Sum(u => u.D.Pop)} pop {p.Pop}/{p.Cap} en {p.Made}/{p.Used} mortos op/tropa {lost[i, 0]}/{lost[i, 1]} fila [{string.Join(",", h?.Queue ?? new())}] falta [{(c == null ? "-" : string.Join(" ", c.Select((q, r) => q > p.Res[r] ? $"{(Res)r}:{p.Res[r]}/{q}" : "").Where(x => x != "")))}] estoque [{string.Join(" ", p.Res)}] coleta [{string.Join(" ", w.Units.Where(u => u.Owner == i && u.D.IsWorker).GroupBy(u => u.Order == Order.Gather ? u.CarryRes.ToString() : u.Order.ToString()).Select(g => $"{g.Key}{g.Count()}"))}] {string.Join(" ", w.Builds.Where(x => x.Owner == i).GroupBy(x => (x.T, x.Done)).Select(g => $"{g.Key.T}{g.Count()}{(g.Key.Done ? "" : "(obra)")}"))}"); }
    }
    return;
}
// "trava <semente>": numa partida longa, quem derruba o quê, onde a tropa morre e o que falta no estoque
if (args.Length > 0 && args[0] == "trava")
{
    uint s = uint.Parse(args[1]); int na = (int)s % N, nb = (int)((s + 1 + s / N % (N - 1)) % N); var vivos = new Dictionary<int, (int dono, K t, int x, int y)>(); var mortos = new Dictionary<string, int>();
    Play(s, [na, nb], w =>
    {
        if (w.Tick % 5 != 0) return; var ag = w.Units.Where(u => u.Owner is 0 or 1).ToDictionary(u => u.Id, u => (u.Owner, u.T, u.Cx, u.Cy));
        foreach (var (id, v) in vivos) if (!ag.ContainsKey(id) && !Defs.Of(v.t).IsWorker) { var hs = w.Builds.Where(b => b.T == K.Hq).ToArray(); var mine = hs.FirstOrDefault(b => b.Owner == v.dono); var his = hs.FirstOrDefault(b => b.Owner == 1 - v.dono); if (mine == null || his == null) continue; double A(Entity e) => Math.Sqrt(Math.Pow(e.Cx - v.x, 2) + Math.Pow(e.Cy - v.y, 2)); string q = $"{v.dono} {(A(his) < 25 ? "porta inimiga" : A(mine) < 25 ? "em casa" : "no meio")}"; mortos[q] = mortos.GetValueOrDefault(q) + 1; }
        vivos = ag; if (w.Tick % 1800 != 0) return; Console.WriteLine($"{w.Tick / 600} min  mortes {string.Join(", ", mortos.OrderBy(m => m.Key).Select(m => m.Key + " " + m.Value))}"); mortos.Clear();
        for (int i = 0; i < 2; i++) Console.WriteLine($"   {i} era {w.P[i].Era} en {w.P[i].Made}/{w.P[i].Used} op {w.Units.Count(u => u.Owner == i && u.D.IsWorker)} [{string.Join(" ", w.P[i].Res)}] {string.Join(" ", w.Units.Where(u => u.Owner == i && !u.D.IsWorker).GroupBy(u => u.T).Select(g => $"{g.Key}{g.Count()}"))} | {string.Join(" ", w.Builds.Where(b => b.Owner == i && (b.D.Dmg > 0 || b.T is K.Barracks or K.Factory or K.Robotics or K.Airfield)).GroupBy(b => b.T).Select(g => $"{g.Key}{g.Count()}"))}");
    }); return;
}
int n = args.Length > 0 ? int.Parse(args[0]) : 40, j = args.Length > 1 ? int.Parse(args[1]) : 2; uint s0 = args.Length > 2 ? uint.Parse(args[2]) : 1;
var win = new int[N]; var played = new int[N]; var seat = new int[4]; int open = 0; double min = 0; var made = new long[80]; var era = new double[4]; var sw = System.Diagnostics.Stopwatch.StartNew(); var lk = new object();
Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, g =>
{
    var nat = Enumerable.Range(0, j).Select(i => (g + i * (1 + g / N % (N - 1))) % N).ToArray(); var seen = new HashSet<int>(); var e = new int[4]; var m = new long[80];
    var w = Play(s0 + (uint)g, nat, w => { if (w.Tick % 20 == 0) { foreach (var u in w.Units) if (u.Owner >= 0 && u.Owner != w.Rebel && seen.Add(u.Id)) m[(int)u.T]++; foreach (var b in w.Builds) if (seen.Add(b.Id)) m[(int)b.T]++; for (int q = 1; q < 4; q++) if (e[q] == 0 && w.P.Take(j).Any(p => p.Era >= q)) e[q] = w.Tick; } });
    lock (lk) { foreach (int x in nat) played[x]++; if (w.Winner >= 0) { win[nat[w.Winner]]++; seat[w.Winner]++; } else open++; min += w.Tick / 600.0; for (int q = 0; q < 80; q++) made[q] += m[q]; for (int q = 1; q < 4; q++) era[q] += (e[q] == 0 ? Limit : e[q]) / 600.0; }
});
Console.WriteLine($"{n} partidas de {j} nações, {min / n:F1} min em média, sem fim {open}, por posição {string.Join("/", seat.Take(j))}, eras aos {era[1] / n:F1} {era[2] / n:F1} {era[3] / n:F1} min  ({sw.Elapsed.TotalSeconds:F0}s)");
for (int i = 0; i < N; i++) if (played[i] > 0) Console.WriteLine($"  {Defs.Nations[i].Name,-15} {100.0 * win[i] / played[i],5:F0}% de {played[i]}");
Console.WriteLine("  média por partida: " + string.Join(", ", Enumerable.Range(0, 80).Where(i => made[i] > 0).OrderByDescending(i => made[i]).Select(i => $"{(K)i} {(double)made[i] / n:F1}")));
