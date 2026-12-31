using System;
using System.Collections.Generic;
namespace Cinzas.Core
{
    public enum Order { Idle, Move, March, Gather, Attack, Build, Board, Unload, Rescue }
    public enum Cmd { Move, March, Gather, Attack, Work, Board, Unload, Rescue, Train, Cancel, Rally, Place, Stop, Demolish, Hack, Trade, Offer, Accept }

    public sealed class Entity
    {
        public int Id, Owner, X, Y, Hp, Cool, Target, TX, TY, Carry, Amount, Progress, Built = 1000, Kills, Rank, Inside, Load, HomeX, HomeY, RallyX = -1, RallyY, RallyTarget, LastFoe, Doom;
        public K T; public Order Order; public Res CarryRes; public Def D = null!; public readonly List<int> Queue = new List<int>();
        public bool Hidden; public int ShotAt; public bool Fired; // só a tela usa; fora do Hash
        public int Cx => X / World.Tile; public int Cy => Y / World.Tile;                                   // ladrilho em que está
        public int Ox => (X - D.Size * World.Tile / 2) / World.Tile; public int Oy => (Y - D.Size * World.Tile / 2) / World.Tile; // canto do prédio
        public bool Done => Built >= 1000;
    }
    public readonly struct Command
    {
        public readonly int Side, Unit, A, B, C; public readonly Cmd Type;
        public Command(int side, Cmd type, int unit, int a = 0, int b = 0, int c = 0) { Side = side; Type = type; Unit = unit; A = a; B = b; C = c; }
    }
    public sealed class Player
    {
        public int Index, Nation, Era, Cap, Pop, Made, Used, Eff = 100, Store, Rescued, Weapon, Armor, Gather, Lost, Killed, Keys; public bool Alive = true; public readonly int[] Res = new int[11];
        public int[] Hacked = null!; // pontos já tomados de cada inimigo
        public byte[] Vis = null!; // 0 nunca visto, 1 já explorado, 2 visível agora
        public Nation N => Defs.Nations[Nation];
        public int[] Cost(K k) { var d = Defs.Of(k); int p = d.Class == Kls.Air ? N.AirCost : d.Class == Kls.Robot || k == K.Drone && N.RobotCost < 100 ? N.RobotCost : d.Class == Kls.Vehicle ? N.TankCost : d.Class == Kls.Ship ? N.ShipCost : 100; if (p == 100) return d.Cost; var c = (int[])d.Cost.Clone(); for (int i = 0; i < c.Length; i++) c[i] = c[i] * p / 100; return c; }
        public int[] ItemCost(int q) => q < 100 ? Cost((K)q) : q == Tech.Era ? Defs.EraCost[Math.Min(Era, 2)] : q >= Tech.Cura ? Defs.ModoCost(q) : Defs.TechCost(q, q == Tech.Weapon ? Weapon : q == Tech.Armor ? Armor : Gather);
        public bool Can(int[] c) { for (int i = 0; i < c.Length; i++) if (Res[i] < c[i]) return false; return true; }
        public void Pay(int[] c, int sign = -1) { for (int i = 0; i < c.Length; i++) Res[i] += sign * c[i]; }
        public void Add(Res r, int n) { int i = (int)r; Res[i] = Math.Min(Math.Max(Store, Res[i]), Res[i] + n); }
    }

    /// Regras do jogo. Só inteiros: float pode divergir entre máquinas e impediria replay e multiplayer lockstep.
    public sealed partial class World
    {
        public const int PopAntiga = 120; public int MaxPop = 250; // partidas salvas até a 0.3.0 seguem com 120
        /// Com a população cheia, a encomenda fica paga na fila e começa quando abrir vaga (alguém morreu ou subiu um alojamento).
        public bool FilaEspera => MaxPop > PopAntiga; public bool EsperaVaga(Entity b) => FilaEspera && b.Queue.Count > 0 && b.Queue[0] < 100 && b.Progress == 0 && P[b.Owner].Pop + Defs.Of((K)b.Queue[0]).Pop > P[b.Owner].Cap;
        public static readonly int[] ExtraAlojamento = { 0, 2, 4, 8 }; // por era: cada alojamento abriga 8, 10, 12 e 16
        public const int Tile = 1000, TicksPerSecond = 10, CarryMax = 10, Hostages = 12, RescueWork = 50;
        public readonly Map Map; public readonly Player[] P; public readonly int Rebel; public readonly Planet Planet; public int Tick; public int Winner = -1; public bool Over;
        public readonly List<Entity> Units = new List<Entity>(), Builds = new List<Entity>(), Nodes = new List<Entity>(); // Units inclui animais
        public readonly List<string> Log = new List<string>(); public readonly List<(int X, int Y, int R)> Blasts = new List<(int, int, int)>(); // para a tela; limpos a cada tick
        readonly Dictionary<int, Entity> byId = new Dictionary<int, Entity>(); readonly Dictionary<int, int> damage = new Dictionary<int, int>(), killer = new Dictionary<int, int>(); readonly List<Entity>[] grid; readonly int gw, gh; const int G = 4; int next = 1; readonly List<int> hurt = new List<int>();
        public World(Map map, int[] nations, int planet = 0, int modo = Conquista, int nivel = 1)
        {
            Modo = modo; Nivel = nivel; Planet = Defs.Planets[planet];             Map = map; Rebel = nations.Length; P = new Player[nations.Length + 1]; for (int i = 0; i < P.Length; i++) P[i] = new Player { Index = i, Nation = i == Rebel ? Defs.Nations.Length - 1 : nations[i], Vis = new byte[map.W * map.H], Hacked = new int[nations.Length + 1], Era = i == Rebel ? 3 : 0 };
            gw = map.W / G + 1; gh = map.H / G + 1; grid = new List<Entity>[gw * gh]; for (int i = 0; i < grid.Length; i++) grid[i] = new List<Entity>();
        }
        public Entity? Get(int id) => byId.TryGetValue(id, out var e) ? e : null;
        public int MaxHp(Entity e) => e.D.Hp * (100 + 12 * e.Rank + (e.D.IsUnit && e.Owner >= 0 ? 10 * P[e.Owner].Armor : 0)) / 100;

        /// x, y: ladrilho (para prédios, o canto de cima à esquerda).
        public Entity Add(int owner, K k, int x, int y, bool ready = true)
        {
            var d = Defs.Of(k); var e = new Entity { Id = next++, Owner = owner, T = k, D = d, X = x * Tile + d.Size * Tile / 2, Y = y * Tile + d.Size * Tile / 2, HomeX = x, HomeY = y }; e.Hp = MaxHp(e); e.Hidden = k == K.Commando; byId[e.Id] = e;
            if (d.IsUnit || d.IsAnimal) Units.Add(e);
            else if (d.IsBuilding) { Builds.Add(e); if (!ready) { e.Built = 0; e.Hp = Math.Max(1, d.Hp / 10); } if (k != K.Road) Solid(e, k == K.Gate ? (byte)(owner + 2) : (byte)1); }
            else { Nodes.Add(e); e.Amount = k switch { K.Tree => 90, K.OilSpring => 1, K.City => Hostages, K.UraniumMine => 600, K.IronMine => 4000, K.Carcass => 0, _ => 1500 }; if (k != K.Carcass && k != K.OilSpring) Solid(e, 1); }
            return e;
        }
        void Solid(Entity e, byte v, bool keep = false) { for (int y = e.Oy; y < e.Oy + e.D.Size; y++) for (int x = e.Ox; x < e.Ox + e.D.Size; x++) Map.Set(x, y, v, keep); }

        /// Distância ao quadrado até a borda do alvo.
        public static long Dist2(Entity a, Entity b)
        {
            long dx = Math.Abs(a.X - b.X), dy = Math.Abs(a.Y - b.Y); if (b.D.Size > 1 || b.D.IsBuilding) { int h = b.D.Size * Tile / 2; dx = Math.Max(0, dx - h); dy = Math.Max(0, dy - h); }
            if (a.D.Size > 1) { int h = a.D.Size * Tile / 2; dx = Math.Max(0, dx - h); dy = Math.Max(0, dy - h); } return dx * dx + dy * dy;
        }
        static bool Within(Entity a, Entity b, int r) => Dist2(a, b) <= (long)r * r;
        public byte See(int side, int x, int y) => P[side].Vis[y * Map.W + x];
        public bool Sees(int side, Entity e)
        {
            if (e.Owner == side || side < 0 || Aliados(side, e.Owner)) return true; if (e.Hidden) return false; if (side == Rebel) return true; if (e.D.Size == 1) return See(side, e.Cx, e.Cy) == 2;
            for (int y = e.Oy; y < e.Oy + e.D.Size; y++) for (int x = e.Ox; x < e.Ox + e.D.Size; x++) if (See(side, x, y) == 2) return true; return false;
        }

        public void Step(IReadOnlyList<Command> cmds)
        {
            Log.Clear(); Blasts.Clear(); if (Over) return; Grid(); for (int i = 0; i < cmds.Count; i++) Apply(cmds[i]);
            if (Tick % 5 == 0) Vision(); if (Tick % 10 == 0) Economy();
            int n = Units.Count; for (int i = 0; i < n; i++) { var e = Units[i]; e.Fired = false; if (e.Inside == 0) { if (e.D.IsAnimal) Beast(e); else Act(e); } }
            Apart(); n = Builds.Count; for (int i = 0; i < n; i++) { Builds[i].Fired = false; Structure(Builds[i]); }
            Damage(); if (!Over && Modo == Controle) PassoControle(); else if (!Over && Modo == Colonias) PassoColonias(); Tick++;
        }
        void Grid() { foreach (var g in grid) g.Clear(); foreach (var e in Units) if (e.Inside == 0) grid[e.Cy / G * gw + e.Cx / G].Add(e); }

        // ---------- energia, população, estoque ----------
        public int Wind => 8 + (int)((Math.Abs(Tick % 1200 - 600) - 300) * 4 / 300); // de 4 a 12, em ciclos de 2 minutos
        void Economy()
        {
            foreach (var p in P) { p.Made = p.Used = p.Pop = 0; p.Cap = 0; p.Store = 0; }
            foreach (var u in Units) if (u.Owner >= 0) { P[u.Owner].Pop += u.D.Pop; P[u.Owner].Used -= u.D.Energy; }
            foreach (var b in Builds)
            {
                var p = P[b.Owner]; if (!FilaEspera) { foreach (int q in b.Queue) if (q < 100) p.Pop += Defs.Of((K)q).Pop; } else if (b.Queue.Count > 0 && b.Queue[0] < 100 && b.Progress > 0) p.Pop += Defs.Of((K)b.Queue[0]).Pop; if (!b.Done) continue; p.Cap += b.D.Pop + (b.T == K.House && MaxPop > PopAntiga ? ExtraAlojamento[p.Era] : 0); p.Store += b.D.Store; int e = b.D.Energy;
                if (b.T == K.Wind) e = Wind * Planet.Wind / 100; if (b.T == K.Solar) e = e * Planet.Solar / 100; if (b.T == K.Thermal) { if (Tick % 40 == 0) b.Amount = p.Res[(int)Res.Oil] > 0 ? 1 : 0; if (b.Amount == 0) e = 0; else if (Tick % 40 == 0) p.Res[(int)Res.Oil]--; } if (b.T == K.Nuclear) { if (Tick % 100 == 0) b.Amount = p.Res[(int)Res.Uranium] > 0 ? 1 : 0; if (b.Amount == 0) e = 0; else if (Tick % 100 == 0) p.Res[(int)Res.Uranium]--; }
                if (e > 0) p.Made += e * p.N.Energy / 100; else p.Used -= e;
                if (b.Queue.Count > 0) continue; if (b.T == K.OilRig && Tick % 20 == 0) p.Add(Res.Oil, Math.Max(1, (b.Progress += p.N.Oil * Planet.Oil / 100 * p.Eff / 100) / 100)); if (b.T == K.OilRig) b.Progress %= 100;
                if (b.T == K.ChipFab && p.Res[(int)Res.Silicon] >= 2 && p.Res[(int)Res.Chips] < p.Store && (b.Progress += p.Eff) >= 200) { b.Progress = 0; p.Res[(int)Res.Silicon] -= 2; p.Add(Res.Chips, 1); }
                if (b.T == K.Refinery && p.Res[(int)Res.Graphite] >= 2 && p.Res[(int)Res.Graphene] < p.Store && (b.Progress += p.Eff) >= 200) { b.Progress = 0; p.Res[(int)Res.Graphite] -= 2; p.Add(Res.Graphene, 1); }
            }
            foreach (var p in P) { p.Cap = Math.Min(MaxPop, p.Cap); p.Eff = p.Used <= p.Made || p.Used == 0 ? 100 : Math.Max(20, p.Made * 100 / p.Used); }
        }

        // ---------- visão ----------
        readonly Dictionary<int, (int, int)[]> disks = new Dictionary<int, (int, int)[]>();
        void Vision()
        {
            if (Modo == Colonias) return; // tabuleiro aberto: todos enxergam tudo
            foreach (var p in P) if (p.Index != Rebel) for (int i = 0; i < p.Vis.Length; i++) if (p.Vis[i] == 2) p.Vis[i] = 1;
            foreach (var e in Units) if (e.Owner >= 0 && e.Owner != Rebel && e.Inside == 0) Look(e); foreach (var e in Builds) if (e.Owner != Rebel) Look(e);
            if (Modo == Controle) for (int i = 0; i < Map.W * Map.H; i++) { byte v = 0; foreach (var p in P) if (p.Index != Rebel && p.Vis[i] > v) v = p.Vis[i]; if (v > 0) foreach (var p in P) if (p.Index != Rebel) p.Vis[i] = v; }
        }
        void Look(Entity e)
        {
            int r = e.Done ? e.D.Sight : 2; if (!disks.TryGetValue(r, out var d)) { var l = new List<(int, int)>(); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r + r) l.Add((x, y)); disks[r] = d = l.ToArray(); }
            var v = P[e.Owner].Vis; int cx = e.Cx, cy = e.Cy; foreach (var (x, y) in d) if (Map.In(cx + x, cy + y)) v[(cy + y) * Map.W + cx + x] = 2;
        }

        // ---------- ordens ----------
        public bool CanPlace(int side, K k, int x, int y)
        {
            var d = Defs.Of(k); if (!d.IsBuilding || d.Era > P[side].Era || d.Max > 0 && Count(side, k) >= d.Max) return false; if (Modo == Colonias ? !CabeColonias(side, k, x, y) : k >= K.Colony) return false; int water = 0, land = 0; bool spring = false;
            for (int j = y; j < y + d.Size; j++) for (int i = x; i < x + d.Size; i++) { if (!Map.In(i, j) || !Map.Free(i, j) || P[side].Vis[j * Map.W + i] == 0) return false; if (Map.Water[j * Map.W + i]) water++; else land++; }
            foreach (var n in Nodes) if (n.T == K.OilSpring || n.T == K.Carcass) { if (n.T == K.OilSpring && n.Ox == x && n.Oy == y) spring = true; else if (n.T == K.OilSpring && x < n.Ox + 2 && x + d.Size > n.Ox && y < n.Oy + 2 && y + d.Size > n.Oy) return false; }
            if (k == K.OilRig) return spring; if (spring) return false; if (k == K.Port) { if (water < 3 || land < 2) return false; } else if (water > 0) return false;
            if (d.Size > 1 || k != K.Gate) foreach (var u in Units) if (u.Inside == 0 && u.D.Layer != Layer.Air && u.Owner != side && u.Cx >= x && u.Cx < x + d.Size && u.Cy >= y && u.Cy < y + d.Size) return false; return true;
        }
        public int Count(int side, K k) { int n = 0; foreach (var b in Builds) if (b.Owner == side) { if (b.T == k) n++; foreach (int q in b.Queue) if (q == (int)k) n++; } if (Defs.Of(k).IsUnit) foreach (var u in Units) if (u.Owner == side && u.T == k) n++; return n; }
        // ---------- AI Security ----------
        public const int HackLimit = 10; // por inimigo: 1 ponto por unidade, 5 por base
        readonly Rng luck = new Rng(77);
        public static int HackPoints(Entity t) => t.D.IsBuilding ? 5 : 1;
        public bool Hackable(int side, Entity t) => Hostile(side, t.Owner) && t.Inside == 0 && t.Doom == 0 && Sees(side, t) && (t.D.IsBuilding ? t.Done && t.D.Energy != 0 && t.T != K.Hq : t.D.IsUnit && t.D.Class != Kls.Infantry) && P[side].Hacked[t.Owner] + HackPoints(t) <= HackLimit;
        /// Chance em % de a invasão dar certo. O centro do inimigo, com energia, protege tudo; perto dele, protege ainda mais.
        public int HackChance(int side, Entity t) { int c = 90; if (P[t.Owner].Eff >= 60) foreach (var b in Builds) if (b.Owner == t.Owner && b.Done) { if (b.T == K.Cyber) c = Math.Min(c, 45); else if (b.T == K.Firewall && Within(b, t, 10 * Tile)) c = Math.Min(c, 10); } return c; }
        void Hack(int side, Entity t)
        {
            var p = P[side]; if (p.Keys <= 0 || !Hackable(side, t) || !Builds.Exists(b => b.T == K.Cyber && b.Owner == side && b.Done)) return; p.Keys--; int old = t.Owner;
            if (luck.Next(100) >= HackChance(side, t)) { Log.Add($"{side}:Invasão bloqueada"); Log.Add($"{old}:AI Security bloqueou uma invasão"); return; }
            p.Hacked[old] += HackPoints(t); if (t.D.IsBuilding) { t.Doom = Tick + 50; Log.Add($"{side}:{t.D.Name} vai implodir"); Log.Add($"{old}:{t.D.Name} foi invadida e vai implodir"); return; }
            t.Owner = side; t.Order = Order.Idle; t.LastFoe = 0; t.Hidden = false; foreach (var u in Units) if (u.Inside == t.Id) Hit(u, 1 << 28, null); Log.Add($"{side}:{t.D.Name} agora é seu"); Log.Add($"{old}:{t.D.Name} foi invadido pelo inimigo");
        }
        void Apply(Command c)
        { if (c.Side < 0 || c.Side >= P.Length) return; // ordem de lado inexistente não derruba a partida
           
            var p = P[c.Side]; if (c.Type == Cmd.Place)
            {
                var k = (K)c.C; if (!CanPlace(c.Side, k, c.A, c.B) || !p.Can(p.Cost(k))) return; p.Pay(p.Cost(k)); var b = Add(c.Side, k, c.A, c.B, false); var w = Get(c.Unit); if (w != null && w.Owner == c.Side && w.D.IsWorker) { if (w.Order != Order.Build || Get(w.Target) == null) { w.Order = Order.Build; w.Target = b.Id; } } return;
            }
            if (c.Type >= Cmd.Trade) { if (Modo == Colonias && c.Side < Rebel) { if (c.Type == Cmd.Trade) Banco(c.Side, c.A, c.B); else if (c.Type == Cmd.Offer) Oferecer(c.Side, c.A, c.B, c.C); else Aceitar(c.Side, c.A); } return; }
            if (c.Type == Cmd.Hack) { var h = Get(c.A); if (h != null) Hack(c.Side, h); return; }
            var e = Get(c.Unit); if (e == null || e.Owner != c.Side) return;
            if (e.D.IsBuilding)
            {
                if (c.Type == Cmd.Rally) { e.RallyX = c.A; e.RallyY = c.B; e.RallyTarget = c.C; }
                else if (c.Type == Cmd.Demolish) { if (e.T != K.Hq && Modo != Colonias) Hit(e, 1 << 28, null); }
                else if (c.Type == Cmd.Cancel) { if (c.A < e.Queue.Count) { p.Pay(p.ItemCost(e.Queue[c.A]), 1); e.Queue.RemoveAt(c.A); if (c.A == 0) e.Progress = 0; } }
                else if (c.Type == Cmd.Train && Offers(e, c.A) && e.Queue.Count < 8)
                {
                    if (c.A < 100 && (!FilaEspera && p.Pop + Defs.Of((K)c.A).Pop > p.Cap || Defs.Of((K)c.A).Max is var mx && mx > 0 && Count(c.Side, (K)c.A) >= mx)) return; if (c.A >= 100 && c.A < Tech.Lote) foreach (var b in Builds) if (b.Owner == c.Side && b.Queue.Contains(c.A)) return;
                    var cost = p.ItemCost(c.A); if (!p.Can(cost)) return; p.Pay(cost); e.Queue.Add(c.A); if (c.A < 100 && !FilaEspera) p.Pop += Defs.Of((K)c.A).Pop;
                }
                return;
            }
            if (e.Inside != 0) return; if (c.Type == Cmd.Move || c.Type == Cmd.March || c.Type == Cmd.Unload) { if (!Map.In(c.A, c.B)) return; e.Order = c.Type == Cmd.Move ? Order.Move : c.Type == Cmd.March ? Order.March : Order.Unload; e.TX = c.A; e.TY = c.B; if (c.Type == Cmd.Unload && e.D.Capacity == 0) e.Order = Order.Move; return; }
            if (c.Type == Cmd.Stop) { e.Order = Order.Idle; return; } var t = Get(c.A); if (t == null) return; var o = c.Type switch { Cmd.Gather => Order.Gather, Cmd.Attack => Order.Attack, Cmd.Work => Order.Build, Cmd.Board => Order.Board, Cmd.Rescue => Order.Rescue, _ => Order.Idle };
            bool ok = o == Order.Gather ? Modo != Colonias && e.D.IsWorker && (t.D.IsNode && t.T != K.OilSpring || t.D.IsAnimal && e.D.Dmg > 0 || t.T == K.Farm && t.Owner == e.Owner && t.Done) : o == Order.Attack ? CanHit(e, t) && t.Owner != e.Owner && (t.Owner < 0 || Hostile(e.Owner, t.Owner)) : o == Order.Build ? Mends(e, t) && (t.D.IsBuilding || Hurt(t)) : o == Order.Board ? Fits(e, t) : o == Order.Rescue && t.T == K.City && e.D.Class != Kls.Ship && e.D.Class != Kls.Air;
            if (!ok) return; e.Order = o; e.Target = t.Id; if (o == Order.Gather) { e.TX = t.Cx; e.TY = t.Cy; if (!t.D.IsAnimal) { var r = Defs.ResOf(t.T); if (r != e.CarryRes) { e.Carry = 0; e.CarryRes = r; } } }
        }
        public bool Offers(Entity b, int q)
        {
            if (q >= Tech.Lote) return b.Done && Receita.De(q) is { } r && r.Onde == b.T && P[b.Owner].Era >= r.Era;
            if (!b.Done) return false; if (Modo == Colonias) return OfereceColonias(b, q); if (q >= Tech.Cura) return Modo == Controle && b.T == K.Hq && q < Tech.Cura + Familias && !Cura[q - Tech.Cura] && Fragmentos[q - Tech.Cura] >= FragmentosDaCura; var p = P[b.Owner]; if (q == Tech.Era) return b.T == K.Hq && p.Era < 3; if (q == Tech.Key) return b.T == K.Cyber && p.Keys < 3; if (q > Tech.Era) return b.T == K.Lab && (q == Tech.Weapon ? p.Weapon : q == Tech.Armor ? p.Armor : p.Gather) < 3; var d = Defs.Of((K)q); return d.IsUnit && d.At == b.T && d.Era <= p.Era;
        }
        public bool Fits(Entity e, Entity t) => e.D.IsUnit && e.Inside == 0 && t.Owner == e.Owner && t.D.Capacity > 0 && t.Id != e.Id && e.D.Capacity == 0 && e.D.Layer == Layer.Ground && Load(t) + Weight(e) <= t.D.Capacity && (t.T is K.SeaLift or K.Shuttle || e.D.Pop == 1 && e.T != K.Scout);
        static int Weight(Entity e) => e.D.Pop; static int Load(Entity t) => t.Load;
        public bool CanHit(Entity e, Entity t) => e.D.Dmg > 0 && !t.D.IsNode && t.T != K.City && e.D.Vs(t.D.Class) > 0 && t.Inside == 0;

        // ---------- unidades ----------
        void Act(Entity e)
        {
            if (e.Cool > 0) e.Cool--; var d = e.D;
            switch (e.Order)
            {
                case Order.Move: if (Go(e, e.TX, e.TY, 1) || Crowd(e)) e.Order = Order.Idle; break;
                case Order.March: { var f = Foe(e, d.Range, true); if (f != null) Fire(e, f); else if (Go(e, e.TX, e.TY, 1) || Crowd(e)) e.Order = Order.Idle; break; }
                case Order.Idle: Idle(e); break;
                case Order.Attack:
                {
                    var t = Get(e.Target); if (t == null || t.Inside != 0 || !Sees(e.Owner, t) && !t.D.IsBuilding) { e.Order = Order.Idle; break; }
                    var near = t.D.IsBuilding && t.D.Dmg == 0 ? Foe(e, d.Range, false) : null; Fire(e, near ?? t); break; // no caminho para um prédio, responde a quem chega perto
                }
                case Order.Gather: Gather(e); break; case Order.Build: Construct(e); break;
                case Order.Board: { var t = Get(e.Target); if (t == null || !Fits(e, t)) { e.Order = Order.Idle; break; } if (Within(e, t, Tile * 5 / 2)) { e.Inside = t.Id; e.X = t.X; e.Y = t.Y; t.Load += Weight(e); e.Order = Order.Idle; } else GoTo(e, t); break; }
                case Order.Unload: if (Go(e, e.TX, e.TY, 1)) { Drop(e); e.Order = Order.Idle; } break;
                case Order.Rescue:
                {
                    var t = Get(e.Target); if (t == null || t.Amount == 0) { e.Order = Order.Idle; break; } var g = Foe(e, d.Range + 1, false); if (g != null) { Fire(e, g); break; } if (!Within(e, t, Tile * 3 / 2)) { GoTo(e, t); break; } if (Modo == Controle) { Limpar(e, t); break; }
                    if (++t.Progress >= RescueWork) { t.Progress = 0; t.Amount--; var p = P[e.Owner]; p.Rescued++; if (p.Rescued % 3 == 0) foreach (var b in Builds) if (b.T == K.Hq && b.Owner == e.Owner && b.Done) { Spawn(b, K.Rifle); break; } p.Add(Res.Food, 25); }
                    break;
                }
            }
            if (e.T == K.Commando && Tick % 5 == 0) { bool seen = e.Cool > 0; if (!seen) Near(e, 3, o => { if (Hostile(o.Owner, e.Owner)) seen = true; }); if (!seen) foreach (var b in Builds) if (b.D.Dmg > 0 && Hostile(b.Owner, e.Owner) && Within(e, b, 3 * Tile)) { seen = true; break; } e.Hidden = !seen; }
            if (e.D.IsWorker && e.LastFoe != 0 && e.Order != Order.Attack) { var f = Get(e.LastFoe); e.LastFoe = 0; if (f != null && e.Hp < MaxHp(e) * 6 / 10 && !(e.Order == Order.Gather && e.Target == f.Id && f.T != K.Boar)) foreach (var b in Builds) if (b.T == K.Hq && b.Owner == e.Owner) { e.Order = Order.Move; e.TX = b.Cx; e.TY = b.Cy < Map.H / 2 ? b.Oy - 1 : b.Oy + b.D.Size; break; } }
            if (e.T == K.Medic && Tick % 10 == 0) { Entity? w = null; Near(e, 4, o => { if (o.Owner == e.Owner && o.D.Class == Kls.Infantry && o.Hp < MaxHp(o) && (w == null || o.Hp < w.Hp)) w = o; }); if (w != null) { w.Hp = Math.Min(MaxHp(w), w.Hp + 8); e.ShotAt = w.Id; } }
            if (e.Rank >= 3 && Tick % 20 == 0 && e.Hp < MaxHp(e)) e.Hp++;
        }
        void Idle(Entity e)
        {
            if (e.D.IsWorker) { if (e.LastFoe != 0 && e.D.Dmg > 0) { var b = Get(e.LastFoe); e.LastFoe = 0; if (b != null && b.D.IsAnimal) Set(e, Order.Attack, b); } return; }
            if (e.T == K.Medic && (Tick + e.Id) % 10 == 0) { var q = Patient(e, MendReach); if (q != null && !Within(e, q, 4 * Tile)) { Set(e, Order.Build, q); return; } }
            if (e.Hidden) return; // comando escondido não se entrega
            var f = Foe(e, e.D.Range + 2, true); if (f != null) { Fire(e, f); return; } if (e.Owner == Rebel) { if (e.LastFoe != 0) { var a = Get(e.LastFoe); e.LastFoe = 0; if (a != null && CanHit(e, a)) Set(e, Order.Attack, a); } else if (Math.Abs(e.Cx - e.HomeX) + Math.Abs(e.Cy - e.HomeY) > 3) { e.Order = Order.March; e.TX = e.HomeX; e.TY = e.HomeY; } }
        }
        static void Set(Entity e, Order o, Entity t) { e.Order = o; e.Target = t.Id; }
        void Near(Entity e, int cells, Action<Entity> f) { int r = cells / G + 1, gx = e.Cx / G, gy = e.Cy / G; long m = (long)cells * Tile * cells * Tile; for (int y = Math.Max(0, gy - r); y <= Math.Min(gh - 1, gy + r); y++) for (int x = Math.Max(0, gx - r); x <= Math.Min(gw - 1, gx + r); x++) foreach (var o in grid[y * gw + x]) if (o != e && o.Inside == 0 && Dist2(e, o) <= m) f(o); }
        /// Inimigo mais perto que esta entidade enxerga e consegue acertar. Unidades têm prioridade sobre prédios.
        Entity? Foe(Entity e, int cells, bool buildings)
        {
            if (e.D.Dmg == 0) return null; Entity? best = null; long bd = long.MaxValue; int r = cells / G + 1, gx = e.Cx / G, gy = e.Cy / G; long m = (long)cells * Tile * cells * Tile; long min = (long)e.D.MinRange * Tile * e.D.MinRange * Tile;
            for (int y = Math.Max(0, gy - r); y <= Math.Min(gh - 1, gy + r); y++) for (int x = Math.Max(0, gx - r); x <= Math.Min(gw - 1, gx + r); x++) foreach (var o in grid[y * gw + x])
            {
                if (!Hostile(e.Owner, o.Owner) && !(o.T == K.Wolf && e.Owner >= 0)) continue; long d = Dist2(e, o); if (d > m || d < min || d >= bd || !CanHit(e, o) || !Sees(e.Owner, o)) continue; bd = d; best = o;
            }
            if (best != null || !buildings) return best; bool armed = false;
            foreach (var o in Builds) { if (!Hostile(e.Owner, o.Owner)) continue; long d = Dist2(e, o); bool a = o.D.Dmg > 0; if (d > m || d < min || !CanHit(e, o) || armed && !a || armed == a && d >= bd || !Sees(e.Owner, o)) continue; if (o.T == K.Wall && best != null) continue; armed = a; bd = d; best = o; } return best;
        }
        void Fire(Entity e, Entity t)
        {
            long d = Dist2(e, t); int r = e.D.Range * Tile; if (e.D.Range <= 2) r = Math.Max(r, Tile * 3 / 2); if (d > (long)r * r) { GoTo(e, t); return; } if (d < (long)e.D.MinRange * Tile * e.D.MinRange * Tile) { if (e.Order == Order.Attack) e.Order = Order.Idle; return; }
            if (e.Cool > 0) return; e.Cool = e.D.Cool; e.ShotAt = t.Id; e.Fired = true; int w = e.D.Dmg * (100 + 12 * e.Rank + (e.Owner >= 0 && e.Owner != Rebel ? 12 * P[e.Owner].Weapon : 0)) / 100; Hit(t, Math.Max(1, Siege(e, t, w * e.D.Vs(t.D.Class) / 100)), e);
            if (e.D.Splash > 0 && t.D.Layer != Layer.Air) { Grid1(t, e, w); }
        }
        void Grid1(Entity t, Entity e, int w) => Near(t, e.D.Splash, o => { if (Hostile(e.Owner, o.Owner) && o.D.Layer != Layer.Air && CanHit(e, o)) Hit(o, Siege(e, o, w * e.D.Vs(o.D.Class) / 250), e); });
        /// Dano em construção: a era de quem ataca aumenta, a era de quem defende diminui. Bichos e rebeldes não têm era.
        public int Siege(Entity e, Entity t, int n) => t.D.IsBuilding ? n * (100 + EraOf(e, Defs.EraSiege)) / (100 + EraOf(t, Defs.EraWall)) : n;
        int EraOf(Entity e, int[] v) => e.Owner >= 0 && e.Owner != Rebel ? v[P[e.Owner].Era] : 0;
        public void Abater(Entity e) => Hit(e, 1 << 28, null); // só para testes
        void Hit(Entity t, int n, Entity? by) { if (damage.TryGetValue(t.Id, out int d)) damage[t.Id] = Math.Min(1 << 28, d + n); else { damage[t.Id] = n; hurt.Add(t.Id); } if (by != null) { killer[t.Id] = by.Id; t.LastFoe = by.Id; } }

        // ---------- trabalho ----------
        void Gather(Entity e)
        {
            var p = P[e.Owner]; if (e.Carry >= CarryMax)
            {
                Entity? b = null; long bd = long.MaxValue; foreach (var o in Builds) if (o.Owner == e.Owner && o.Done && (o.T == K.Hq || o.T == K.Depot)) { long d = Dist2(e, o); if (d < bd) { bd = d; b = o; } }
                if (b == null) return; if (!Within(e, b, Tile * 3 / 2)) { GoTo(e, b); return; } p.Add(e.CarryRes, e.Carry); e.Carry = 0; return;
            }
            var t = Get(e.Target); if (t == null || t.D.IsNode && t.Amount <= 0) { t = Another(e); if (t == null) { e.Order = Order.Idle; return; } e.Target = t.Id; }
            if (t.D.IsAnimal) { e.TX = t.Cx; e.TY = t.Cy; Fire(e, t); return; } if (t.D.IsNode) { e.TX = t.Cx; e.TY = t.Cy; } var res = Defs.ResOf(t.T); if (res != e.CarryRes) { e.Carry = 0; e.CarryRes = res; }
            if (!Within(e, t, Tile * 3 / 2)) { if (!GoTo(e, t)) { if (++e.Progress > 25) { e.Progress = 0; e.Target = 0; } } else e.Progress = 0; return; } if (e.Cool > 0) return;
            if (t.T == K.Farm) { int n = 0; foreach (var o in Units) if (o.Order == Order.Gather && o.Target == t.Id) { n++; if (o == e) break; } if (n > 3) { e.Order = Order.Idle; return; } }
            int rate = 100 + 20 * p.Gather; rate = rate * (res == Res.Food ? p.N.Food : res == Res.Wood ? p.N.Wood : p.N.Mine) / 100; rate = rate * (t.T == K.Farm ? Planet.Farm : res == Res.Food || res == Res.Wood ? 100 : Planet.Mine) / 100; e.Cool = (t.T == K.Farm ? 1200 : t.T == K.Carcass ? 500 : 800) / rate; e.Carry++; if (t.D.IsNode && --t.Amount <= 0) { if (t.T != K.Carcass) Solid(t, 0, true); Remove(t); }
        }
        Entity? Another(Entity e)
        {
            Entity? b = null; long bd = 15L * Tile * 15 * Tile; foreach (var n in Nodes) { if (!n.D.IsNode || n.Amount <= 0 || n.T == K.OilSpring || Defs.ResOf(n.T) != e.CarryRes || See(e.Owner, n.Cx, n.Cy) == 0) continue; long dx = n.X - (e.TX * Tile + 500), dy = n.Y - (e.TY * Tile + 500), d = dx * dx + dy * dy; if (d < bd) { bd = d; b = n; } }
            if (b != null || e.CarryRes != Res.Food) return b;
            if (e.D.Dmg > 0) foreach (var a in Units) if (a.T == K.Deer && See(e.Owner, a.Cx, a.Cy) == 2) { long d = Dist2(e, a); if (d < bd) { bd = d; b = a; } } if (b != null) return b;
            foreach (var f in Builds) if (f.T == K.Farm && f.Owner == e.Owner && f.Done) { int n = 0; foreach (var o in Units) if (o != e && o.Order == Order.Gather && o.Target == f.Id) n++; if (n < 3) return f; } return null;
        }
        /// Quem recupera quem: operário conserta prédios e máquinas; médico cura humanos.
        public static bool Mends(Entity e, Entity t) => t != e && t.Owner == e.Owner && e.Inside == 0 && t.Inside == 0 && (e.D.IsWorker ? t.D.IsBuilding || t.D.IsUnit && t.D.Class != Kls.Infantry : e.T == K.Medic && t.D.IsUnit && t.D.Class == Kls.Infantry);
        public bool Hurt(Entity t) => !t.Done || t.Hp < MaxHp(t);
        public const int MendReach = 8;
        /// O mais ferido que esta unidade sabe recuperar, a poucas casas dela.
        Entity? Patient(Entity e, int cells) { Entity? w = null; Near(e, cells, o => { if (Mends(e, o) && Hurt(o) && (w == null || (long)o.Hp * MaxHp(w) < (long)w.Hp * MaxHp(o))) w = o; }); return w; }
        void Mend(Entity e, Entity? t)
        {
            if (t == null || !Mends(e, t) || !Hurt(t)) { var q = Patient(e, MendReach); if (q != null) Set(e, Order.Build, q); else e.Order = Order.Idle; return; }
            if (!Within(e, t, t.D.Layer == Layer.Water ? Tile * 5 / 2 : Tile * 3 / 2)) { if (!GoTo(e, t)) e.Order = Order.Idle; return; } if (e.Cool > 0) return; e.ShotAt = t.Id; e.Cool = 5; t.Hp = Math.Min(MaxHp(t), t.Hp + (e.T == K.Medic ? 5 : 4));
        }
        void Construct(Entity e)
        {
            if (e.T == K.Medic || Get(e.Target) is { } m && m.D.IsUnit) { Mend(e, Get(e.Target)); return; }
            var t = Get(e.Target); if (t == null || t.Done && t.Hp >= t.D.Hp) { After(e, t); return; } if (!Within(e, t, Tile * 3 / 2)) { GoTo(e, t); return; } if (e.Cool > 0) return; var p = P[e.Owner]; e.ShotAt = t.Id;
            if (!t.Done) { int add = 1000 * p.N.Build / 100 / Math.Max(1, t.D.Time / 2); int before = t.Built; t.Built = Math.Min(1000, t.Built + Math.Max(1, add)); t.Hp = Math.Min(t.D.Hp, t.Hp + t.D.Hp * 9 / 10 * (t.Built - before) / 1000 + 1); e.Cool = 2; if (t.Done) { t.Hp = Math.Max(t.Hp, t.D.Hp * 95 / 100); Log.Add($"{t.Owner}:{t.D.Name} pronto"); if (t.Hp >= t.D.Hp - t.D.Hp / 20) t.Hp = t.D.Hp; if (t.T == K.Nuclear || t.T == K.Thermal) t.Amount = 1; } }
            else { t.Hp = Math.Min(t.D.Hp, t.Hp + 6); e.Cool = 4; }
        }
        void After(Entity e, Entity? t)
        {
            e.Order = Order.Idle; foreach (var b in Builds) if (b.Owner == e.Owner && !b.Done && Within(e, b, Tile * 12)) { Set(e, Order.Build, b); return; } if (t == null) return;
            if (t.T == K.Farm && e.D.IsWorker) { Set(e, Order.Gather, t); e.TX = t.Cx; e.TY = t.Cy; return; }
            if (t.T == K.Depot) { Entity? b = null; long bd = 9L * Tile * 9 * Tile; foreach (var n in Nodes) if (n.D.IsNode && n.T != K.OilSpring && Dist2(t, n) is var d && d < bd) { bd = d; b = n; } if (b != null) { Set(e, Order.Gather, b); e.TX = b.Cx; e.TY = b.Cy; } }
        }
        void Experience(Entity e, int points)
        {
            e.Kills += points;
            while (e.Rank < 4 && e.Kills >= Defs.RankKills[e.Rank+1])
            {
                int hp = MaxHp(e);
                e.Rank++;
                e.Hp += MaxHp(e)-hp;
            }
        }
        void Drop(Entity t)
        {
            foreach (var u in Units) if (u.Inside == t.Id) for (int r = 0; r < 5 && u.Inside != 0; r++) for (int y = t.Cy - r; y <= t.Cy + r && u.Inside != 0; y++) for (int x = t.Cx - r; x <= t.Cx + r; x++)
                if (Math.Max(Math.Abs(x - t.Cx), Math.Abs(y - t.Cy)) == r && Map.Pass(x, y, Layer.Ground, u.Owner)) {
                    // Só pontua após desembarque e deslocamento real desde o embarque.
                    if (Dist2(u,t) >= 36L * Tile * Tile) Experience(t, Weight(u));
                    u.X = x * Tile + 500; u.Y = y * Tile + 500; u.Inside = 0; u.Order = Order.Idle; t.Load -= Weight(u); break; }
        }

        // ---------- prédios ----------
        void Structure(Entity b)
        {
            if (b.Doom != 0 && Tick >= b.Doom) { Hit(b, 1 << 28, null); return; } if (!b.Done) return; if (b.Cool > 0) b.Cool--; var p = P[b.Owner];
            if (b.D.Dmg > 0 && (b.D.Energy >= 0 || p.Eff >= 60 || b.Owner == Rebel)) { var f = Foe(b, b.D.Range, false); if (f != null) Fire(b, f); } if (b.Queue.Count == 0) return;
            if (EsperaVaga(b)) return; if (FilaEspera && b.Queue[0] < 100 && b.Progress == 0) p.Pop += Defs.Of((K)b.Queue[0]).Pop; // começou: a vaga fica guardada
            int q = b.Queue[0], need = q < 100 ? Defs.Of((K)q).Time : q == Tech.Era ? Defs.EraTime[Math.Min(2, p.Era)] : Defs.TechTime(q); b.Progress += b.D.Energy < 0 ? p.Eff : 100; if (b.Progress < need * 100) return; b.Progress = 0; b.Queue.RemoveAt(0);
            if (Receita.De(q) is { } lote) { p.Add(lote.Sai, lote.Qtd); Log.Add($"{b.Owner}:{lote.Nome}: pronto"); return; }
            if (q >= Tech.Cura) { if (q == Tech.Metropole) Promover(b); else if (q == Tech.Invencao) { Invencoes[b.Owner]++; Log.Add($"{b.Owner}:Invenção pronta: 1 ponto"); } else Curar(q - Tech.Cura); return; }
            if (q == Tech.Era) { p.Era++; Log.Add($"{b.Owner}:{Defs.EraNames[p.Era]}"); } else if (q == Tech.Weapon) p.Weapon++; else if (q == Tech.Armor) { p.Armor++; } else if (q == Tech.Gather) p.Gather++; else if (q == Tech.Key) p.Keys++; else Spawn(b, (K)q); if (q > Tech.Era) Log.Add($"{b.Owner}:{Tech.Names[q - 100]}: pesquisa concluída");
        }
        public Entity? Spawn(Entity b, K k)
        {
            var d = Defs.Of(k); int cx = b.Cx, cy = b.Cy; int gx = b.RallyX >= 0 ? b.RallyX : cx + Math.Sign(Map.W / 2 - cx) * b.D.Size, gy = b.RallyX >= 0 ? b.RallyY : cy + Math.Sign(Map.H / 2 - cy) * b.D.Size; (int, int) at = (-1, -1); long bd = long.MaxValue;
            for (int r = b.D.Size / 2; r < 9 && at.Item1 < 0; r++) for (int y = cy - r - 1; y <= cy + r + 1; y++) for (int x = cx - r - 1; x <= cx + r + 1; x++) { if (d.Layer == Layer.Air ? !Map.In(x, y) : !Map.Pass(x, y, d.Layer, b.Owner)) continue; long q = (long)(x - gx) * (x - gx) + (long)(y - gy) * (y - gy) + 4L * ((x - cx) * (x - cx) + (y - cy) * (y - cy)); if (q < bd) { bd = q; at = (x, y); } }
            if (at.Item1 < 0) return null; var e = Add(b.Owner, k, at.Item1, at.Item2); if (b.RallyX < 0) return e; var t = Get(b.RallyTarget);
            if (t != null && d.IsWorker && (t.D.IsNode || t.T == K.Farm)) { Set(e, Order.Gather, t); e.TX = t.Cx; e.TY = t.Cy; if (!t.D.IsAnimal) e.CarryRes = Defs.ResOf(t.T); } else { e.Order = d.IsWorker ? Order.Move : Order.March; e.TX = b.RallyX; e.TY = b.RallyY; } return e;
        }

        // ---------- animais ----------
        void Beast(Entity a)
        {
            if (a.Cool > 0) a.Cool--; if (a.T == K.Deer && a.LastFoe != 0) { var h = Get(a.LastFoe); a.LastFoe = 0; if (h != null) { int dx = Math.Sign(a.X - h.X), dy = Math.Sign(a.Y - h.Y); a.TX = Clamp(a.Cx + dx * 4, Map.W); a.TY = Clamp(a.Cy + dy * 4, Map.H); a.Order = Order.Move; } }
            if (a.T == K.Boar && a.LastFoe != 0) { a.Target = a.LastFoe; a.LastFoe = 0; a.Order = Order.Attack; }
            if (a.T == K.Wolf && a.Order != Order.Attack && (Tick + a.Id) % 5 == 0) { Entity? v = null; long bd = long.MaxValue; Near(a, 4, o => { if (o.Owner >= 0 && o.D.Layer == Layer.Ground && Dist2(a, o) < bd) { bd = Dist2(a, o); v = o; } }); if (v == null && a.LastFoe != 0) v = Get(a.LastFoe); if (v != null) Set(a, Order.Attack, v); }
            if (a.Order == Order.Attack) { var t = Get(a.Target); if (t == null || t.Inside != 0 || t.D.IsBuilding || t.D.Layer != Layer.Ground || Math.Abs(a.Cx - a.HomeX) + Math.Abs(a.Cy - a.HomeY) > 14) { a.Order = Order.Move; a.TX = a.HomeX; a.TY = a.HomeY; a.LastFoe = 0; } else Fire(a, t); return; }
            if (a.Order == Order.Move) { if (Go(a, a.TX, a.TY, 1, a.T == K.Deer ? (a.LastFoe != 0 ? 110 : 42) : a.LastFoe != 0 ? 80 : 45)) a.Order = Order.Idle; return; }
            if ((Tick * 7 + a.Id * 131) % 150 == 0) { int h = Tick * 31 + a.Id * 17; a.TX = Clamp(a.HomeX + h % 5 - 2, Map.W); a.TY = Clamp(a.HomeY + h / 5 % 5 - 2, Map.H); a.Order = Order.Move; }
        }
        static int Clamp(int v, int m) => v < 1 ? 1 : v > m - 2 ? m - 2 : v;

        // ---------- espaço entre as unidades ----------
        /// Metade do espaço que a unidade ocupa, em milésimos de ladrilho.
        public static int Body(Def d) => d.Class == Kls.Infantry ? 260 : d.Pop >= 2 || d.Layer != Layer.Ground ? 850 : d.Class == Kls.Robot ? 330 : 600;
        static bool Busy(Entity e) => e.D.IsWorker && (e.Order == Order.Gather || e.Order == Order.Build);
        int[] pushX = new int[64], pushY = new int[64];
        /// Afasta quem ficou por cima de outro. O empurrão é menor que o passo, então ninguém trava em passagem estreita.
        void Apart()
        {
            int n = Units.Count; if (pushX.Length < n) { pushX = new int[n * 2]; pushY = new int[n * 2]; }
            for (int i = 0; i < n; i++)
            {
                pushX[i] = pushY[i] = 0; var e = Units[i]; if (e.Inside != 0 || e.D.IsAnimal || e.Hidden || Busy(e)) continue; int px = 0, py = 0, gx = e.Cx / G, gy = e.Cy / G;
                for (int y = Math.Max(0, gy - 1); y <= Math.Min(gh - 1, gy + 1); y++) for (int x = Math.Max(0, gx - 1); x <= Math.Min(gw - 1, gx + 1); x++) foreach (var o in grid[y * gw + x])
                {
                    if (o == e || o.Inside != 0 || o.D.IsAnimal || o.Hidden || o.D.Layer != e.D.Layer || Busy(o)) continue; long min = Body(e.D) + Body(o.D), dx = e.X - o.X, dy = e.Y - o.Y, q = dx * dx + dy * dy; if (q >= min * min) continue;
                    long len = Sqrt(q); if (len < 20) { int a = Math.Min(e.Id, o.Id) % 4, s = e.Id < o.Id ? 1 : -1; dx = (a == 1 ? 0 : a == 3 ? -7 : 10) * s; dy = (a == 0 ? 3 : a == 1 ? 10 : 7) * s; len = 10; q = 0; }
                    long over = min - Sqrt(q); if (over < 40) continue; long k = over * Math.Max(1, o.D.Pop) / (Math.Max(1, e.D.Pop) + Math.Max(1, o.D.Pop)); px += (int)(dx * k / len); py += (int)(dy * k / len);
                }
                if (px == 0 && py == 0) continue; int cap = e.Order == Order.Idle || e.Fired || e.Cool > 0 ? 90 : Math.Max(20, e.D.Speed * 45 / 100); long l = Sqrt((long)px * px + (long)py * py); if (l > cap) { px = (int)(px * cap / l); py = (int)(py * cap / l); } pushX[i] = px; pushY[i] = py;
            }
            for (int i = 0; i < n; i++)
            {
                if (pushX[i] == 0 && pushY[i] == 0) continue; var e = Units[i]; int x = e.X + pushX[i], y = e.Y + pushY[i]; bool Ok(int a, int b) => a >= 0 && b >= 0 && (a / Tile == e.Cx && b / Tile == e.Cy || Map.Pass(a / Tile, b / Tile, e.D.Layer, e.Owner) && Map.Pass(a / Tile, e.Cy, e.D.Layer, e.Owner) && Map.Pass(e.Cx, b / Tile, e.D.Layer, e.Owner));
                if (Ok(x, y)) { e.X = x; e.Y = y; } else if (Ok(x, e.Y)) e.X = x; else if (Ok(e.X, y)) e.Y = y;
            }
        }
        /// Verdadeiro quando um companheiro com o mesmo destino já parou ali e a unidade encostou nele.
        bool Crowd(Entity e)
        {
            long hx = e.TX * Tile + 500 - e.X, hy = e.TY * Tile + 500 - e.Y; if (hx * hx + hy * hy > 64L * Tile * Tile) return false; int gx = e.Cx / G, gy = e.Cy / G;
            for (int y = Math.Max(0, gy - 1); y <= Math.Min(gh - 1, gy + 1); y++) for (int x = Math.Max(0, gx - 1); x <= Math.Min(gw - 1, gx + 1); x++) foreach (var o in grid[y * gw + x])
            {
                if (o == e || o.Owner != e.Owner || o.Order != Order.Idle || o.Inside != 0 || o.D.IsWorker || o.D.Layer != e.D.Layer || o.TX != e.TX || o.TY != e.TY) continue;
                long m = Body(e.D) + Body(o.D) + 120, dx = e.X - o.X, dy = e.Y - o.Y; if (dx * dx + dy * dy <= m * m) return true;
            }
            return false;
        }

        // ---------- movimento ----------
        bool GoTo(Entity e, Entity t) => !Go(e, t.D.Size > 1 ? t.Ox : t.Cx, t.D.Size > 1 ? t.Oy : t.Cy, t.D.Size);
        /// Anda um tick; verdadeiro quando chegou ou não consegue chegar mais perto.
        bool Go(Entity e, int tx, int ty, int size, int pct = 100)
        {
            int nx, ny, speed = e.D.Speed * pct / 100; bool last;
            if (e.D.Layer == Layer.Air) { nx = tx + size / 2; ny = ty + size / 2; last = true; }
            else if (e.Cx == tx && e.Cy == ty && size == 1) { nx = tx; ny = ty; last = true; }
            else if (!Map.Next(e.Cx, e.Cy, tx, ty, size, e.D.Layer, e.Owner, out nx, out ny)) { nx = e.Cx; ny = e.Cy; last = true; } else last = nx == tx && ny == ty && size == 1;
            long dx = nx * Tile + 500 - e.X, dy = ny * Tile + 500 - e.Y, len = Sqrt(dx * dx + dy * dy); if (len <= speed) { e.X += (int)dx; e.Y += (int)dy; return last; } e.X += (int)(dx * speed / len); e.Y += (int)(dy * speed / len); return false;
        }
        static long Sqrt(long v) { if (v < 2) return v; long r = v, q = (v + 1) / 2; while (q < r) { r = q; q = (r + v / r) / 2; } return r; }

        // ---------- dano e fim ----------
        void Damage()
        {
            if (hurt.Count == 0) return; var dead = new List<Entity>();
            for (int i = 0; i < hurt.Count; i++)
            {
                var e = Get(hurt[i]); if (e == null) continue; e.Hp -= damage[e.Id]; if (e.Hp > 0) continue; dead.Add(e);
                if (killer.TryGetValue(e.Id, out int k) && Get(k) is { } by && by.Owner >= 0) { P[by.Owner].Killed++; Abatido(e, by); if (e.Owner >= 0 && by.D.IsUnit) { Experience(by, Math.Max(1, e.D.Pop)); } }
            }
            hurt.Clear(); damage.Clear(); killer.Clear();
            foreach (var e in dead)
            {
                if (Get(e.Id) == null) continue; Remove(e); if (e.Owner >= 0) P[e.Owner].Lost++; if (e.D.IsBuilding && e.T != K.Road) Solid(e, 0);
                if (e.D.IsAnimal) { var c = Add(-1, K.Carcass, e.Cx, e.Cy); c.Amount = e.T == K.Boar ? 320 : e.T == K.Deer ? 120 : 60; foreach (var u in Units) if (u.Order == Order.Gather && u.Target == e.Id) { u.Target = c.Id; if (u.CarryRes != Res.Food) { u.Carry = 0; u.CarryRes = Res.Food; } } }
                if (e.D.Capacity > 0) for (int i = Units.Count - 1; i >= 0; i--) if (Units[i].Inside == e.Id) { P[e.Owner].Lost++; Remove(Units[i]); }
                if (e.T == K.Nuclear && e.Done && e.Amount > 0) { Blasts.Add((e.X, e.Y, 7)); foreach (var u in Units) if (u.Inside == 0 && Within(e, u, 7 * Tile)) Hit(u, 700, null); foreach (var b in Builds) if (Within(e, b, 5 * Tile)) Hit(b, 700, null); }
            }
            if (dead.Exists(e => e.T == K.Hq))
            {
                int alive = 0, w = -1; foreach (var p in P) { if (p.Index == Rebel || !p.Alive) continue; if (!Builds.Exists(b => b.T == K.Hq && b.Owner == p.Index)) { p.Alive = false; Log.Add($"{p.Index}:caiu"); foreach (var u in Units) if (u.Owner == p.Index) Hit(u, 1 << 28, null); foreach (var b in Builds) if (b.Owner == p.Index) Hit(b, 1 << 28, null); } else { alive++; w = p.Index; } }
                if (Modo == Controle) { if (alive == 0) Acabar(Rebel); } else if (alive <= 1) { Over = true; Winner = w; }
            }
        }
        void Remove(Entity e) { byId.Remove(e.Id); if (e.D.IsUnit || e.D.IsAnimal) { Units.Remove(e); if (e.Inside != 0 && Get(e.Inside) is { } t) t.Load -= Weight(e); } else if (e.D.IsBuilding) Builds.Remove(e); else Nodes.Remove(e); }

        /// Impressão digital do estado: duas máquinas em sincronia têm o mesmo valor em todo tick.
        public ulong Hash()
        {
            ulong h = 14695981039346656037UL; void M(int v) { h = (h ^ (uint)v) * 1099511628211UL; } M(Tick); M(Winner);
            foreach (var p in P) { foreach (int r in p.Res) M(r); M(p.Era); M(p.Cap); M(p.Pop); M(p.Eff); M(p.Rescued); M(p.Weapon); M(p.Armor); M(p.Gather); M(p.Keys); foreach (int q in p.Hacked) M(q); int v = 0; foreach (byte b in p.Vis) v = v * 31 + b; M(v); }
            foreach (var l in new[] { Units, Builds, Nodes }) foreach (var e in l) { M(e.Id); M(e.Owner); M((int)e.T); M(e.X); M(e.Y); M(e.Hp); M(e.Cool); M((int)e.Order); M(e.Target); M(e.TX); M(e.TY); M(e.Carry); M((int)e.CarryRes); M(e.Amount); M(e.Progress); M(e.Built); M(e.Kills); M(e.Doom); M(e.Inside); M(e.Hidden ? 1 : 0); foreach (int q in e.Queue) M(q); } if (Modo != Conquista) HashModo(M); return h;
        }
    }
}
