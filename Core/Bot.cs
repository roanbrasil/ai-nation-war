using System;
using System.Collections.Generic;
using System.Linq;
namespace Cinzas.Core
{
    /// Adversário: segue uma lista de metas, distribui operários pelo que falta e ataca em ondas. Usa as mesmas regras do jogador.
    public interface IBot { IReadOnlyList<Command> Think(World w); }
    public sealed class Bot : IBot
    {
        readonly int me, peace, level; readonly Rng rng; int wave = 8; int target = -1; readonly List<Command> o = new List<Command>();
        /// level 0 fácil, 1 normal, 2 difícil
        public Bot(int side, uint seed, int level = 1) { me = side; this.level = level; peace = level == 0 ? 9000 : level == 1 ? 6000 : 3600; rng = new Rng(seed + (uint)side * 977); wave = 8 + 4 * level + rng.Next(4); }
        World w = null!; Player p = null!; Entity hq = null!; readonly int[] saved = new int[11];
        int army0; int Have(K k) { int n = 0; foreach (var b in w.Builds) if (b.Owner == me && b.T == k) n++; return n; }

        public IReadOnlyList<Command> Think(World world)
        {
            w = world; p = w.P[me]; o.Clear(); if (!p.Alive || (w.Tick + me * 3) % (level == 0 ? 20 : 10) != 0) return o; hq = w.Builds.Find(b => b.Owner == me && b.T == K.Hq)!; if (hq == null) return o; Array.Clear(saved, 0, saved.Length);
            var workers = new List<Entity>(); var army = new List<Entity>(); Entity? scout = null; foreach (var u in w.Units) if (u.Owner == me && u.Inside == 0) { if (u.D.IsWorker) workers.Add(u); else if (u.T == K.Scout) scout = u; else if ((u.D.Dmg > 0 || u.T == K.Medic) && u.D.Layer != Layer.Water) army.Add(u); }
            foreach (var u in workers) if (u.Order == Order.Move && u.Hp < u.D.Hp * 6 / 10) bad[u.Cy / 8 * 32 + u.Cx / 8] = w.Tick + 1500;
            foreach (var u in w.Units) if ((u.T == K.Wolf || w.Hostile(me, u.Owner) && u.D.Dmg > 0) && w.Sees(me, u)) bad[u.Cy / 8 * 32 + u.Cx / 8] = w.Tick + 600;
            if (scout != null && scout.Order == Order.Idle) Explore(scout); army0 = army.Count; Plan(workers, army); Cyber(); if (army0 < 5 + p.Era * 7) Array.Clear(saved, 0, 11); Military(); Work(workers); Fight(army); if (w.FilaEspera) o.RemoveAll(c => c.Type == Cmd.Train && c.A < 100 && p.Pop + Defs.Of((K)c.A).Pop > p.Cap); return o;
        }
        bool Afford(int[] c) { for (int i = 0; i < c.Length; i++) if (c[i] > 0 && p.Res[i] - saved[i] < c[i]) return false; return true; }
        void Reserve(int[] c) { for (int i = 0; i < c.Length; i++) saved[i] += c[i]; }

        void Plan(List<Entity> workers, List<Entity> army)
        {
            int want = (p.Era == 0 ? 14 : p.Era == 1 ? 22 : 30) - (level == 0 ? 6 + p.Era * 3 : 0) + (level == 2 ? 4 : 0); int inQ = 0; foreach (int q in hq.Queue) if (q == (int)K.Worker) inQ++;
            if (workers.Count + inQ < want && hq.Queue.Count < 2 && Afford(p.Cost(K.Worker))) { o.Add(new Command(me, Cmd.Train, hq.Id, (int)K.Worker)); Reserve(p.Cost(K.Worker)); }
            int pending = 0; bool housing = false; foreach (var b in w.Builds) if (b.Owner == me && !b.Done) { pending++; housing |= b.T == K.House; if (!workers.Exists(u => u.Order == Order.Build && u.Target == b.Id)) Send(workers, b, 2); }
            foreach (var b in w.Builds) if (b.Owner == me && b.Done && b.Hp < b.D.Hp * 7 / 10 && !workers.Exists(u => u.Order == Order.Build && u.Target == b.Id)) { Send(workers, b, 1); break; }
            if (workers.FindAll(u => u.Order == Order.Build && w.Get(u.Target) is { } m && m.D.IsUnit).Count < 2) foreach (var v in army) if (v.D.Class != Kls.Infantry && v.Hp < w.MaxHp(v) * 7 / 10 && v.Order == Order.Idle && World.Dist2(v, hq) < 18L * 18 * 1000000 && !workers.Exists(u => u.Order == Order.Build && u.Target == v.Id)) { Send(workers, v, 1); break; } // máquina ferida perto da base
            if (pending >= 3) return; var goals = new List<K>(); if (p.Cap < w.MaxPop && p.Pop + 5 + p.Era * 2 >= p.Cap && !housing) goals.Add(K.House);
            void G(K k, int n) { if (Have(k) < n) goals.Add(k); }
            if (workers.Count >= 5) G(K.Depot, 1); if (workers.Count >= 7) { G(K.Barracks, 1); G(K.Farm, 2); } if (workers.Count >= 10) { G(K.Farm, 3); G(K.Wind, 2); G(K.Turret, 1); }
            if (p.Era >= 1) { if (p.Used + 8 > p.Made) goals.Insert(0, p.Era >= 3 && p.Res[(int)Res.Uranium] > 20 && Have(K.Nuclear) == 0 ? K.Nuclear : p.Res[(int)Res.Oil] > 120 && Have(K.Thermal) < 2 ? K.Thermal : p.Res[(int)Res.Silicon] > 60 ? K.Solar : K.Wind); G(K.OilRig, 1); G(K.Depot, 2); G(K.Factory, 1); G(K.ChipFab, 1); G(K.Robotics, 1); G(K.Refinery, 1); G(K.Lab, 1); G(K.Farm, 5); G(K.OilRig, 2); G(K.Turret, 3); G(K.AntiAir, 1); G(K.Firewall, 1); }
            if (p.Era >= 2) { G(K.Farm, 7); G(K.Airfield, 1); G(K.Depot, 3); G(K.Barracks, 2); G(K.Laser, 2); G(K.Radar, 1); G(K.Cyber, 1); G(K.OilRig, 3); G(K.AntiAir, 3); } if (p.Era >= 3) { G(K.Nuclear, 1); G(K.Factory, 2); G(K.Robotics, 2); G(K.Laser, 4); }
            if (p.Era >= 2 && level > 0 && p.Res[(int)Res.Iron] > 700) { G(K.Barracks, 3); G(K.Factory, 3); G(K.Robotics, 3); } // ferro sobrando vira mais fábrica
            bool ready = p.Era == 0 ? Have(K.Barracks) > 0 && workers.Count >= (level == 0 ? 7 : 10) : p.Era == 1 ? Have(K.Factory) + Have(K.Robotics) > 0 && Have(K.Refinery) > 0 : p.Era == 2 && Have(K.Airfield) > 0; ready &= p.Era == 0 || army0 >= 2 + p.Era * 2; // juntar para a próxima era vem antes de novas obras
           
            if (level == 0 && w.Tick < 5000 + p.Era * 7000) ready = false; if (ready && !hq.Queue.Contains(Tech.Era)) { var c = Defs.EraCost[p.Era]; if (p.Can(c)) o.Add(new Command(me, Cmd.Train, hq.Id, Tech.Era)); else Reserve(c); }
            int[] food = new int[11]; if (p.Era > 0 && army0 < 6 + p.Era * 6) { food[0] = 60; food[3] = 60; Reserve(food); } // guarda o mínimo para tropa
            int tries = 0; foreach (var k in goals) { var c = p.Cost(k); if (tries++ < 2 && !Afford(c)) { Reserve(c); continue; } if (!Afford(c)) continue; if (Place(k, workers)) { Reserve(c); if (++pending >= 3) break; } }
            var lab = w.Builds.Find(b => b.Owner == me && b.T == K.Lab && b.Done && b.Queue.Count == 0); if (lab != null) { int t = Tech.Weapon + (w.Tick / 10 + me) % 3; if (w.Offers(lab, t) && Afford(p.ItemCost(t))) o.Add(new Command(me, Cmd.Train, lab.Id, t)); }
        }
        void Cyber()
        {
            var c = w.Builds.Find(b => b.Owner == me && b.T == K.Cyber && b.Done); if (c == null || level == 0) return; if (c.Queue.Count == 0 && w.Offers(c, Tech.Key) && p.Can(p.ItemCost(Tech.Key))) o.Add(new Command(me, Cmd.Train, c.Id, Tech.Key));
            if (p.Keys == 0) return; Entity? best = null; int bv = 0; foreach (var l in new[] { w.Units, w.Builds }) foreach (var e in l) if (e.D.Pop * 10 + e.D.Energy > 0 && w.Hackable(me, e)) { int v = (e.D.IsBuilding ? Math.Max(20, Math.Abs(e.D.Energy)) : e.D.Pop * 20) * w.HackChance(me, e); if (v > bv) { bv = v; best = e; } } if (best != null) o.Add(new Command(me, Cmd.Hack, 0, best.Id));
        }
        void Send(List<Entity> ws, Entity b, int n) { foreach (var u in ws.FindAll(u => u.Order != Order.Build).OrderBy(u => World.Dist2(u, b)).ThenBy(u => u.Id).Take(n)) o.Add(new Command(me, Cmd.Work, u.Id, b.Id)); }
        bool Place(K k, List<Entity> ws)
        {
            int sz = Defs.Of(k).Size, cx = hq.Cx, cy = hq.Cy; if (ws.Count == 0) return false;
            if (k == K.OilRig) { Entity? s = null; foreach (var n in w.Nodes) if (n.T == K.OilSpring && w.CanPlace(me, k, n.Ox, n.Oy) && World.Dist2(n, hq) < 40L * 40 * 1000000 && (s == null || World.Dist2(n, hq) < World.Dist2(s, hq))) s = n; if (s == null) return false; Site(k, s.Ox, s.Oy, ws); return true; }
            if (k == K.Depot) { Entity? s = null; long bd = long.MaxValue; foreach (var n in w.Nodes) { if (!n.D.IsNode || n.T == K.OilSpring || n.T == K.Carcass || w.See(me, n.Cx, n.Cy) == 0) continue; long d = World.Dist2(n, hq); if (d < 30000000 || d > 700000000) continue; bool near = false; foreach (var b in w.Builds) if (b.T == K.Depot && b.Owner == me && World.Dist2(b, n) < 36000000) near = true; if (near || n.T == K.Tree && Have(K.Depot) > 0) continue; if (d < bd) { bd = d; s = n; } } if (s != null) { cx = s.Cx; cy = s.Cy; } }
            bool def = k == K.Turret || k == K.Firewall || k == K.Laser || k == K.AntiAir; int mid = w.Map.W / 2; if (def) { cx += Math.Sign(mid - cx) * 7 + rng.Next(7) - 3; cy += Math.Sign(mid - cy) * 7 + rng.Next(7) - 3; }
            int r0 = k == K.Depot || def ? 1 : k == K.Farm || k == K.House ? 4 : 5; for (int r = r0; r < 20; r++) for (int t = 0; t < 14; t++)
            {
                int x = cx + rng.Next(2 * r + 1) - r - sz / 2, y = cy + rng.Next(2 * r + 1) - r - sz / 2; if (!w.CanPlace(me, k, x, y)) continue; bool room = true;
                for (int j = y - 1; j <= y + sz && room; j++) for (int i = x - 1; i <= x + sz; i++) if (!w.Map.Free(i, j) || w.Map.Water[j * w.Map.W + i]) { room = false; break; } if (!room && !(k == K.Depot && r < 5 && t > 8)) continue; Site(k, x, y, ws); return true;
            }
            return false;
        }
        void Site(K k, int x, int y, List<Entity> ws) { Entity? b = null; long bd = long.MaxValue; foreach (var u in ws) { if (u.Order == Order.Build) continue; long dx = u.Cx - x, dy = u.Cy - y, d = dx * dx + dy * dy; if (d < bd) { bd = d; b = u; } } b ??= ws[0]; o.Add(new Command(me, Cmd.Place, b.Id, x, y, (int)k)); }

        static readonly K[] mix = { K.Humanoid, K.Rifle, K.Tank, K.Spider, K.Rocket, K.Rifle, K.HeavyBot, K.Artillery, K.Gunship, K.Dog, K.Medic, K.Tank, K.Siege, K.Drone, K.Fighter, K.Rocket }; int next;
        void Military()
        {
            if (level == 0 && army0 >= 8 + p.Era * 3) return; // fácil: exército pequeno, para dar tempo de aprender
            // guarda o material raro para as armas que alcançam mais longe que as torres
            K far = level == 0 ? K.Rifle : p.Era >= 3 && w.Count(me, K.Siege) < 4 ? K.Siege : p.Era >= 2 && w.Count(me, K.Artillery) < 4 ? K.Artillery : K.Rifle;
            if (far != K.Rifle) { var c = p.Cost(far); var home = w.Builds.Find(b => b.Owner == me && b.Done && b.Queue.Count < 2 && w.Offers(b, (int)far)); if (home != null && Afford(c)) { o.Add(new Command(me, Cmd.Train, home.Id, (int)far)); Reserve(c); } else if (home != null) foreach (var x in new[] { Res.Gold, Res.Graphene, Res.Chips, Res.Uranium }) saved[(int)x] += c[(int)x]; }
            foreach (var b in w.Builds) { if (b.Owner != me || !b.Done || b.Queue.Count > (level == 2 || level == 1 && p.Res[(int)Res.Iron] > 700 ? 1 : 0) || b.T != K.Barracks && b.T != K.Factory && b.T != K.Robotics && b.T != K.Airfield) continue; for (int i = 0; i < mix.Length; i++) { var k = mix[(next + i) % mix.Length]; if (!w.Offers(b, (int)k) || !Afford(p.Cost(k)) || k == K.Medic && w.Count(me, k) >= 3) continue; o.Add(new Command(me, Cmd.Train, b.Id, (int)k)); Reserve(p.Cost(k)); next += i + 1; break; } }
        }
        static readonly int[][] share = { new[] { 40, 30, 12, 12, 6, 0, 0, 0, 0, 0, 0 }, new[] { 25, 13, 8, 27, 11, 10, 6, 0, 0, 0, 0 }, new[] { 27, 9, 6, 28, 12, 10, 8, 0, 0, 0, 0 }, new[] { 28, 6, 3, 28, 12, 10, 9, 0, 0, 4, 0 } };
        void Work(List<Entity> ws)
        {
            var n = new int[11]; int total = 0; foreach (var u in ws) if (u.Order == Order.Gather) { n[(int)u.CarryRes]++; total++; } int moved = 0;
            foreach (var u in ws)
            {
                bool idle = u.Order == Order.Idle, shift = !idle && u.Order == Order.Gather && moved == 0 && (w.Tick / 10 + u.Id) % 13 == 0; if (!idle && !shift) continue; var s = share[p.Era]; int best = -1, bv = int.MinValue;
                for (int r = 0; r < 11; r++) { if (s[r] == 0 || p.Res[r] >= p.Store) continue; int v = s[r] * (total + 1) - n[r] * 100 + (p.Res[r] < saved[r] ? 160 : 0) - p.Res[r] / 6; if (v > bv && (idle || r != (int)u.CarryRes)) { bv = v; best = r; } } if (best < 0) continue;
                if (shift) { int cur = (int)u.CarryRes; int cv = s[cur] * (total + 1) - n[cur] * 100 + (p.Res[cur] < saved[cur] ? 160 : 0) - p.Res[cur] / 6; if (bv - cv < 250 && p.Res[cur] < p.Store) continue; moved++; } if (Assign(u, (Res)best)) { n[best]++; total++; } else if (idle) for (int r = 0; r < 7; r++) if (r != best && Assign(u, (Res)r)) break;
            }
        }
        bool Assign(Entity u, Res r)
        {
            Entity? b = null; long bd = 45L * 45 * 1000000; foreach (var x in w.Nodes) if (x.D.IsNode && x.Amount > 0 && x.T != K.OilSpring && Defs.ResOf(x.T) == r && w.See(me, x.Cx, x.Cy) > 0 && !Danger(x)) { long d = World.Dist2(u, x) / 2 + World.Dist2(hq, x); if (d < bd) { bd = d; b = x; } }
            if (b == null && r == Res.Food) { if (u.D.Dmg > 0) foreach (var a in w.Units) if ((a.T == K.Deer || a.T == K.Boar) && w.See(me, a.Cx, a.Cy) > 0 && World.Dist2(hq, a) < 18L * 18 * 1000000) { long d = World.Dist2(u, a); if (d < bd) { bd = d; b = a; } } if (b == null) foreach (var f in w.Builds) if (f.T == K.Farm && f.Owner == me && f.Done) { int c = 0; foreach (var g in w.Units) if (g.Order == Order.Gather && g.Target == f.Id) c++; foreach (var g in o) if (g.Type == Cmd.Gather && g.A == f.Id) c++; if (c < 3) { b = f; break; } } }
            if (b == null) return false; o.Add(new Command(me, Cmd.Gather, u.Id, b.Id)); return true;
        }
        readonly Dictionary<int, int> bad = new Dictionary<int, int>(); // região -> tick até quando evitar
        bool Danger(Entity x) => bad.TryGetValue(x.Cy / 8 * 32 + x.Cx / 8, out int t) && t > w.Tick;
        void Explore(Entity s) { for (int i = 0; i < 12; i++) { int r = 14 + w.Tick / 60, x = hq.Cx + rng.Next(2 * r + 1) - r, y = hq.Cy + rng.Next(2 * r + 1) - r; if (w.Map.Free(x, y) && !w.Map.Water[y * w.Map.W + x] && w.See(me, x, y) == 0) { o.Add(new Command(me, Cmd.Move, s.Id, x, y)); return; } } }
        // Exército: junta perto da base, sai em bloco, espera os atrasados no caminho e recua quando a luta está perdida.
        readonly HashSet<int> strike = new HashSet<int>(); int strike0, stageX = -1, stageY;
        static long Cells(int n) => (long)n * n * World.Tile * World.Tile;
        long ToStage(Entity e) { long dx = e.X - stageX * (long)World.Tile, dy = e.Y - stageY * (long)World.Tile; return dx * dx + dy * dy; }
        void Go(Entity a, Cmd c, int x, int y) => o.Add(new Command(me, c, a.Id, x, y));
        /// Ponto de reunião: chão livre a uns 11 quadrados da base, na direção do meio do mapa.
        void Stage()
        {
            int mx = w.Map.W / 2, my = w.Map.H / 2, dx = mx - hq.Cx, dy = my - hq.Cy, m = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy))); int bx = hq.Cx + dx * 11 / m, by = hq.Cy + dy * 11 / m; stageX = hq.Cx; stageY = hq.Cy + 4 * Math.Sign(dy);
            for (int r = 0; r < 8; r++) for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { int x = bx + i, y = by + j; if (Math.Max(Math.Abs(i), Math.Abs(j)) != r || !w.Map.In(x, y) || !w.Map.Free(x, y) || w.Map.Water[y * w.Map.W + x]) continue; stageX = x; stageY = y; return; }
        }
        // Fora de Controle: junta um grupo, limpa a cidade mais urgente e volta a procurar. Os aliados dividem as cidades entre si.
        int alvoCidade = -1;
        void Limpar(List<Entity> army, bool ameaca)
        {
            for (int f = 0; f < World.Familias; f++) { int q = Tech.Cura + f; if (hq.Queue.Count < 3 && w.Offers(hq, q) && p.Can(p.ItemCost(q)) && !w.Builds.Exists(b => b.Queue.Contains(q))) { o.Add(new Command(me, Cmd.Train, hq.Id, q)); break; } }
            var chao = army.FindAll(a => a.D.Layer == Layer.Ground && a.D.Dmg > 0); int forca = 0; foreach (var a in chao) forca += a.D.Pop; bool emCampo = strike.Count > 0; if (emCampo && forca < 3) { foreach (var a in chao) if (strike.Contains(a.Id)) Go(a, Cmd.Move, stageX, stageY); strike.Clear(); alvoCidade = -1; return; }
            if (!emCampo && (ameaca || forca < 5 + 2 * w.Crises)) { foreach (var a in chao) if (a.Order == Order.Idle && ToStage(a) > Cells(7) && (w.Tick / 10 + a.Id) % 4 == 0) Go(a, Cmd.March, stageX, stageY); return; }
            if (alvoCidade < 0 || w.Cidades[alvoCidade].Amount == 0 || w.Tick % 300 < 10)
            {
                int nota = int.MinValue; alvoCidade = -1; for (int i = 0; i < w.Cidades.Count; i++) { var c = w.Cidades[i]; if (c.Amount == 0) continue; int d = (int)Math.Sqrt(World.Dist2(hq, c) / 1e6), v = c.Amount * 45 - d + (w.Cura[World.FamiliaDe(i)] ? -25 : Math.Min(20, w.Fragmentos[World.FamiliaDe(i)] * 5)) + (i * 7 + me * 5) % 12; if (v > nota) { nota = v; alvoCidade = i; } }
            }
            if (alvoCidade < 0) { strike.Clear(); return; } var alvo = w.Cidades[alvoCidade]; foreach (var a in army) if (a.D.Pop > 0) strike.Add(a.Id);
            foreach (var a in army) { if (a.D.Layer != Layer.Ground || a.D.Dmg == 0) { if (a.Order == Order.Idle && World.Dist2(a, alvo) > Cells(6)) Go(a, a.T == K.Medic ? Cmd.Move : Cmd.March, alvo.Cx, alvo.Cy + 4); } else if (a.Order != Order.Rescue || a.Target != alvo.Id) o.Add(new Command(me, Cmd.Rescue, a.Id, alvo.Id)); }
        }
        void Fight(List<Entity> army)
        {
            if (stageX < 0 || w.Tick % 600 < 10) Stage(); strike.RemoveWhere(id => w.Get(id) == null);
            if (target < 0 || !w.P[target].Alive) { target = -1; long bd = long.MaxValue; foreach (var b in w.Builds) if (b.T == K.Hq && b.Owner != me && b.Owner != w.Rebel) { long d = World.Dist2(hq, b) + rng.Next(2000) * 1000000L; if (d < bd) { bd = d; target = b.Owner; } } }
            var goal = target < 0 ? null : w.Builds.Find(b => b.Owner == target && b.T == K.Hq); int gy = goal == null ? 0 : goal.Cy + (goal.Cy < w.Map.H / 2 ? 3 : -4);
            Entity? threat = null; int danger = 0; foreach (var u in w.Units) if (u.Owner >= 0 && u.Owner != me && u.D.Dmg > 0 && !u.D.IsWorker && w.Hostile(me, u.Owner) && World.Dist2(hq, u) < Cells(20) && w.Sees(me, u)) { threat ??= u; danger += u.D.Pop; }
            var group = new List<Entity>(); var home = new List<Entity>(); int force = 0; foreach (var a in army) if (strike.Contains(a.Id)) { group.Add(a); force += a.D.Pop; } else home.Add(a);
            if (threat != null) foreach (var a in home) if (a.Order == Order.Idle || a.Order == Order.March && (w.Tick / 10 + a.Id) % 5 == 0) Go(a, Cmd.March, threat.Cx, threat.Cy);
            if (w.Modo == World.Controle) { Limpar(army, threat != null); return; }
            if (goal == null) return;
            if (group.Count > 0)
            {
                var ds = group.Select(a => World.Dist2(a, goal)).OrderBy(d => d).ToList(); long med = ds[ds.Count / 2]; int mid = (int)Math.Sqrt(med / 1e6), foes = 0; var core = group.OrderBy(a => Math.Abs(World.Dist2(a, goal) - med)).ThenBy(a => a.Id).First();
                foreach (var u in w.Units) if (u.Owner == target && u.D.Dmg > 0 && !u.D.IsWorker && World.Dist2(core, u) < Cells(15) && w.Sees(me, u)) foes += u.D.Pop;
                foreach (var b in w.Builds) if (b.Owner == target && b.Done && b.D.Dmg > 0 && b.T != K.AntiAir && World.Dist2(core, b) < Cells(13) && w.Sees(me, b)) foes += b.T == K.Laser ? 7 : 4;
                bool lost = force * 3 < strike0 && mid > 9 || foes > force * 8 / 5 && mid > 14;
                if (lost) { foreach (var a in group) Go(a, Cmd.Move, stageX, stageY); strike.Clear(); }
                else
                {
                    var guns = new List<Entity>(); foreach (var l in new[] { w.Units, w.Builds }) foreach (var e in l) if (e.Owner == target && e.D.Dmg > 0 && !e.D.IsWorker && e.Id != goal.Id && World.Dist2(e, goal) < Cells(26) && w.Sees(me, e)) guns.Add(e);
                    foreach (var a in group)
                    {
                        long d = World.Dist2(a, goal);
                        if (level > 0 && d < Cells(20) && a.D.Dmg > 0 && w.CanHit(a, goal)) // na porta: sem defesa por perto vai direto ao centro de comando, sem parar em casas e muros
                        {
                            bool armed = guns.Exists(g => World.Dist2(a, g) < Cells(Math.Max(8, a.D.Range + 1)) && w.CanHit(a, g));
                            if (!armed && a.Order != Order.Attack) o.Add(new Command(me, Cmd.Attack, a.Id, goal.Id)); else if (armed && a.Order != Order.March) Go(a, Cmd.March, goal.Cx + rng.Next(5) - 2, gy); continue;
                        }
                        bool ahead = level > 0 && mid > 22 && d < Cells(mid - 6);
                        if (ahead) { if (a.Order == Order.March && d < Cells(mid - 8)) o.Add(new Command(me, Cmd.Stop, a.Id)); }
                        else if (a.Order == Order.Idle) { if (d < Cells(16) && w.CanHit(a, goal)) o.Add(new Command(me, Cmd.Attack, a.Id, goal.Id)); else Go(a, Cmd.March, goal.Cx + rng.Next(5) - 2, gy); }
                    }
                }
            }
            if (threat != null && danger * 2 > force) return;
            int ready = 0; foreach (var a in home) { long d = ToStage(a); if (d < Cells(12)) ready += a.D.Pop; if (a.Order == Order.Idle && d > Cells(7) && (w.Tick / 10 + a.Id) % 4 == 0) Go(a, Cmd.March, stageX + rng.Next(5) - 2, stageY + rng.Next(5) - 2); }
            bool full = p.Pop >= w.MaxPop - 6; if (w.Tick < peace || ready == 0 || (group.Count == 0 ? ready < wave && !full : ready < Math.Max(8, force / 2))) return;
            if (group.Count == 0) { strike0 = 0; wave = Math.Min(level == 0 ? 12 : 24 + 12 * level, wave + 4 + 2 * level); }
            foreach (var a in home) if (ToStage(a) < Cells(12)) { strike.Add(a.Id); strike0 += a.D.Pop; Go(a, Cmd.March, goal.Cx + rng.Next(5) - 2, gy); }
        }
    }
}
