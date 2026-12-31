// Adversário de antes de 2026-12-31, só para o simulador medir se o novo joga melhor.
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Cinzas.Core;
namespace Cinzas.Antigo
{
    /// Adversário: segue uma lista de metas, distribui operários pelo que falta e ataca em ondas. Usa as mesmas regras do jogador.
    public sealed class BotAntigo
    {
        readonly int me, peace, level; readonly Rng rng; int wave = 8, lastWave = 0; int target = -1; readonly List<Command> o = new List<Command>();
        /// level 0 fácil, 1 normal, 2 difícil
        public BotAntigo(int side, uint seed, int level = 1) { me = side; this.level = level; peace = level == 0 ? 9000 : level == 1 ? 6000 : 3600; rng = new Rng(seed + (uint)side * 977); wave = 6 + rng.Next(4); }
        World w = null!; Player p = null!; Entity hq = null!; readonly int[] saved = new int[11];
        int army0; int Have(K k) { int n = 0; foreach (var b in w.Builds) if (b.Owner == me && b.T == k) n++; return n; }

        public IReadOnlyList<Command> Think(World world)
        {
            w = world; p = w.P[me]; o.Clear(); if (!p.Alive || (w.Tick + me * 3) % (level == 0 ? 20 : 10) != 0) return o; hq = w.Builds.Find(b => b.Owner == me && b.T == K.Hq)!; if (hq == null) return o; Array.Clear(saved, 0, saved.Length);
            var workers = new List<Entity>(); var army = new List<Entity>(); Entity? scout = null; foreach (var u in w.Units) if (u.Owner == me && u.Inside == 0) { if (u.D.IsWorker) workers.Add(u); else if (u.T == K.Scout) scout = u; else if ((u.D.Dmg > 0 || u.T == K.Medic) && u.D.Layer != Layer.Water) army.Add(u); }
            foreach (var u in workers) if (u.Order == Order.Move && u.Hp < u.D.Hp * 6 / 10) bad[u.Cy / 8 * 32 + u.Cx / 8] = w.Tick + 1500;
            foreach (var u in w.Units) if ((u.T == K.Wolf || u.Owner >= 0 && u.Owner != me && u.D.Dmg > 0) && w.Sees(me, u)) bad[u.Cy / 8 * 32 + u.Cx / 8] = w.Tick + 600;
            if (scout != null && scout.Order == Order.Idle) Explore(scout); army0 = army.Count; Plan(workers, army); Cyber(); if (army0 < 5 + p.Era * 7) Array.Clear(saved, 0, 11); Military(); Work(workers); Fight(army); return o;
        }
        bool Afford(int[] c) { for (int i = 0; i < c.Length; i++) if (c[i] > 0 && p.Res[i] - saved[i] < c[i]) return false; return true; }
        void Reserve(int[] c) { for (int i = 0; i < c.Length; i++) saved[i] += c[i]; }

        void Plan(List<Entity> workers, List<Entity> army)
        {
            int want = (p.Era == 0 ? 14 : p.Era == 1 ? 22 : 30) - (level == 0 ? 6 : 0) + (level == 2 ? 4 : 0); int inQ = 0; foreach (int q in hq.Queue) if (q == (int)K.Worker) inQ++;
            if (workers.Count + inQ < want && hq.Queue.Count < 2 && Afford(p.Cost(K.Worker))) { o.Add(new Command(me, Cmd.Train, hq.Id, (int)K.Worker)); Reserve(p.Cost(K.Worker)); }
            int pending = 0; bool housing = false; foreach (var b in w.Builds) if (b.Owner == me && !b.Done) { pending++; housing |= b.T == K.House; if (!workers.Exists(u => u.Order == Order.Build && u.Target == b.Id)) Send(workers, b, 2); }
            foreach (var b in w.Builds) if (b.Owner == me && b.Done && b.Hp < b.D.Hp * 7 / 10 && !workers.Exists(u => u.Order == Order.Build && u.Target == b.Id)) { Send(workers, b, 1); break; }
            if (workers.FindAll(u => u.Order == Order.Build && w.Get(u.Target) is { } m && m.D.IsUnit).Count < 2) foreach (var v in army) if (v.D.Class != Kls.Infantry && v.Hp < w.MaxHp(v) * 7 / 10 && v.Order == Order.Idle && World.Dist2(v, hq) < 18L * 18 * 1000000 && !workers.Exists(u => u.Order == Order.Build && u.Target == v.Id)) { Send(workers, v, 1); break; } // máquina ferida perto da base
            if (pending >= 3) return; var goals = new List<K>(); if (p.Cap < World.MaxPop && p.Pop + 5 + p.Era * 2 >= p.Cap && !housing) goals.Add(K.House);
            void G(K k, int n) { if (Have(k) < n) goals.Add(k); }
            if (workers.Count >= 5) G(K.Depot, 1); if (workers.Count >= 7) { G(K.Barracks, 1); G(K.Farm, 2); } if (workers.Count >= 10) { G(K.Farm, 3); G(K.Wind, 2); G(K.Turret, 1); }
            if (p.Era >= 1) { if (p.Used + 8 > p.Made) goals.Insert(0, p.Era >= 3 && p.Res[(int)Res.Uranium] > 20 && Have(K.Nuclear) == 0 ? K.Nuclear : p.Res[(int)Res.Oil] > 120 && Have(K.Thermal) < 2 ? K.Thermal : p.Res[(int)Res.Silicon] > 60 ? K.Solar : K.Wind); G(K.OilRig, 1); G(K.Depot, 2); G(K.Factory, 1); G(K.ChipFab, 1); G(K.Robotics, 1); G(K.Refinery, 1); G(K.Lab, 1); G(K.Farm, 5); G(K.OilRig, 2); G(K.Turret, 3); G(K.AntiAir, 1); G(K.Firewall, 1); }
            if (p.Era >= 2) { G(K.Airfield, 1); G(K.Depot, 3); G(K.Barracks, 2); G(K.Laser, 2); G(K.Radar, 1); G(K.Cyber, 1); G(K.OilRig, 3); G(K.AntiAir, 3); } if (p.Era >= 3) { G(K.Nuclear, 1); G(K.Factory, 2); G(K.Robotics, 2); G(K.Laser, 4); }
            bool ready = p.Era == 0 ? Have(K.Barracks) > 0 && workers.Count >= 10 : p.Era == 1 ? Have(K.Factory) + Have(K.Robotics) > 0 && Have(K.Refinery) > 0 : p.Era == 2 && Have(K.Airfield) > 0; ready &= p.Era == 0 || army0 >= 2 + p.Era * 2; // juntar para a próxima era vem antes de novas obras
           
            if (ready && !hq.Queue.Contains(Tech.Era)) { var c = Defs.EraCost[p.Era]; if (p.Can(c)) o.Add(new Command(me, Cmd.Train, hq.Id, Tech.Era)); else Reserve(c); }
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
            foreach (var b in w.Builds) { if (b.Owner != me || !b.Done || b.Queue.Count > (level == 2 ? 1 : 0) || b.T != K.Barracks && b.T != K.Factory && b.T != K.Robotics && b.T != K.Airfield) continue; for (int i = 0; i < mix.Length; i++) { var k = mix[(next + i) % mix.Length]; if (!w.Offers(b, (int)k) || !Afford(p.Cost(k)) || k == K.Medic && w.Count(me, k) >= 3) continue; o.Add(new Command(me, Cmd.Train, b.Id, (int)k)); Reserve(p.Cost(k)); next += i + 1; break; } }
        }
        static readonly int[][] share = { new[] { 40, 30, 12, 12, 6, 0, 0, 0, 0, 0, 0 }, new[] { 25, 13, 8, 27, 11, 10, 6, 0, 0, 0, 0 }, new[] { 22, 9, 6, 33, 12, 12, 7, 0, 0, 0, 0 }, new[] { 19, 6, 4, 39, 13, 11, 6, 0, 0, 5, 0 } };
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
        void Fight(List<Entity> army)
        {
            // quem já está na porta do inimigo não espera reforço
            if (target >= 0 && w.P[target].Alive) { var h = w.Builds.Find(b => b.Owner == target && b.T == K.Hq); if (h != null) foreach (var a in army) if (a.Order == Order.Idle && a.D.Dmg > 0 && World.Dist2(a, h) < 24L * 24 * 1000000) o.Add(new Command(me, w.CanHit(a, h) ? Cmd.Attack : Cmd.March, a.Id, w.CanHit(a, h) ? h.Id : h.Cx, h.Cy + (h.Cy < w.Map.H / 2 ? 3 : -4))); }
            Entity? threat = null; foreach (var u in w.Units) if (u.Owner >= 0 && u.Owner != me && u.D.Dmg > 0 && w.Sees(me, u) && World.Dist2(hq, u) < 20L * 20 * 1000000) { threat = u; break; }
            if (threat != null) { { foreach (var a in army) if (a.Order == Order.Idle && World.Dist2(a, threat) < 900000000) o.Add(new Command(me, Cmd.March, a.Id, threat.Cx, threat.Cy)); if (army.Count < 30) return; } }
            int idle = 0, val = 0; foreach (var a in army) if (a.Order == Order.Idle && World.Dist2(a, hq) < 40L * 40 * 1000000) { idle++; val += a.D.Pop; } if (w.Tick < peace || val < wave && p.Pop < World.MaxPop - 6 || idle == 0) return;
            if (target < 0 || !w.P[target].Alive) { target = -1; long bd = long.MaxValue; foreach (var b in w.Builds) if (b.T == K.Hq && b.Owner != me && World.Dist2(hq, b) + rng.Next(2000) * 1000000L is var d && d < bd) { bd = d; target = b.Owner; } } if (target < 0) return;
            var goal = w.Builds.Find(b => b.Owner == target && b.T == K.Hq); if (goal == null) { target = -1; return; } bool near = false; foreach (var a in army) near |= World.Dist2(a, goal) < 14L * 14 * 1000000;
            foreach (var a in army) if (a.Order == Order.Idle) o.Add(World.Dist2(a, goal) < 16L * 16 * 1000000 && w.CanHit(a, goal) ? new Command(me, Cmd.Attack, a.Id, goal.Id) : new Command(me, Cmd.March, a.Id, goal.Cx + rng.Next(5) - 2, goal.Cy + rng.Next(2) * 6 - 3));
            if (w.Tick - lastWave > 300) { wave = Math.Min(30, wave + 3 + level); lastWave = w.Tick; if (rng.Next(3) == 0) target = -1; }
        }
    }
}
