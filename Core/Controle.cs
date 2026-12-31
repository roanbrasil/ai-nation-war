using System;
using System.Collections.Generic;
namespace Cinzas.Core
{
    /// Modo "Fora de Controle": todas as nações no mesmo time contra a IA rebelde, que infecta cidades e se espalha pela rede.
    /// Vence quem criar os quatro antivírus; perde quem deixar acontecer oito surtos ou perder todos os centros de comando.
    public sealed partial class World
    {
        public const int Conquista = 0, Controle = 1, Colonias = 2;
        public const int MaxSurtos = 8, NivelMax = 3, FragmentosDaCura = 5, Familias = 4, TrabalhoLimpeza = 300;
        public static readonly string[] NomesModo = { "Conquista", "Fora de Controle", "Colônias" };
        public static readonly string[] NomesFamilia = { "Logística", "Tática", "Infiltração", "Núcleo" };
        public readonly int Modo, Nivel; Rng caos = new Rng(1);
        /// Doze cidades: em cada família f, 3f é a de fora, 3f+1 a de dentro e 3f+2 a da diagonal. Amount guarda o nível da infecção.
        public readonly List<Entity> Cidades = new List<Entity>();
        public readonly int[] Fragmentos = new int[Familias]; public readonly bool[] Cura = new bool[Familias], Extinta = new bool[Familias];
        public int Surtos, Crises, ProxInfeccao, ProxCrise;

        public static int FamiliaDe(int cidade) => cidade / 3;
        public static readonly (int A, int B)[] Rede = CriarRede();
        static (int, int)[] CriarRede()
        {
            var r = new List<(int, int)>();
            for (int f = 0; f < Familias; f++) { r.Add((3 * f, 3 * f + 1)); r.Add((3 * f + 1, 3 * f + 2)); r.Add((3 * f + 1, (3 * f + 5) % 12)); }
            return r.ToArray();
        }
        /// No modo cooperativo todas as nações são aliadas; nas Colônias ninguém ataca ninguém. A IA rebelde é inimiga de todos.
        public bool Hostile(int a, int b) => a != b && b >= 0 && a >= 0 && (Modo == Conquista || a == Rebel || b == Rebel);
        public bool Aliados(int a, int b) => Modo == Controle && a >= 0 && b >= 0 && a != Rebel && b != Rebel;
        public bool Venceu(int lado) => Over && (Modo == Controle ? (Winner == Rebel) == (lado == Rebel) : Winner == lado);
        /// Quanto trabalho falta por nível nesta cidade. Com o antivírus pronto, a limpeza leva metade do tempo.
        public int Esforco(Entity cidade) { int i = Cidades.IndexOf(cidade); return Modo != Controle || i < 0 ? RescueWork : Cura[FamiliaDe(i)] ? TrabalhoLimpeza / 2 : TrabalhoLimpeza; }

        int Intervalo => Math.Max(300, (Nivel == 0 ? 1000 : Nivel == 1 ? 800 : 650) - Crises * (Nivel == 0 ? 35 : 50));
        int EntreCrises => Nivel == 0 ? 3300 : Nivel == 1 ? 2600 : 2100;

        internal void ComecarControle(uint seed)
        {
            caos = new Rng(seed ^ 0x5bd1e995u); ProxInfeccao = 1200; ProxCrise = EntreCrises + 900;
            foreach (var c in Cidades) { c.Amount = 0; foreach (var p in P) if (p.Index != Rebel) for (int y = c.Oy - 1; y <= c.Oy + 4; y++) for (int x = c.Ox - 1; x <= c.Ox + 4; x++) if (Map.In(x, y)) p.Vis[y * Map.W + x] = 1; }
            for (int i = 0; i < 4; i++) { int c = 3 * i + caos.Next(3); Cidades[c].Amount = i < 2 ? 2 : 1; Guardas(c, 1); }
        }
        void PassoControle()
        {
            if (Tick >= ProxInfeccao) { ProxInfeccao = Tick + Intervalo; Infectar(Sorteio(false), new HashSet<int>()); if (caos.Next(4) < Rebel - 1) Infectar(Sorteio(false), new HashSet<int>()); }
            if (!Over && Tick >= ProxCrise) { ProxCrise = Tick + EntreCrises; Crise(); }
        }
        int Sorteio(bool calma)
        {
            var l = new List<int>(); for (int i = 0; i < Cidades.Count; i++) if (!Extinta[FamiliaDe(i)] && (!calma || Cidades[i].Amount < 2)) l.Add(i);
            return l.Count == 0 ? -1 : l[caos.Next(l.Count)];
        }
        void Infectar(int c, HashSet<int> passou)
        {
            if (c < 0 || Over || Extinta[FamiliaDe(c)] || !passou.Add(c)) return; var e = Cidades[c];
            if (e.Amount < NivelMax) { e.Amount++; e.Progress = 0; Guardas(c, 1); Avisar($"Infecção em {NomeCidade(c)}, nível {e.Amount}"); return; }
            Surtos++; Avisar($"SURTO em {NomeCidade(c)}! A IA se espalhou"); if (Surtos >= MaxSurtos) { Acabar(Rebel); return; }
            Onda(c); foreach (var (a, b) in Rede) if (a == c) Infectar(b, passou); else if (b == c) Infectar(a, passou);
        }
        void Crise()
        {
            Crises++; int c = Sorteio(true); if (c < 0) c = Sorteio(false); if (c < 0) return;
            Cidades[c].Amount = NivelMax; Guardas(c, 2); Avisar($"CRISE: a IA evoluiu e tomou {NomeCidade(c)}");
        }
        public static string NomeCidade(int c) => $"{NomesFamilia[FamiliaDe(c)]} {c % 3 + 1}";
        void Avisar(string s) { foreach (var p in P) if (p.Index != Rebel) Log.Add($"{p.Index}:{s}"); }

        K Robo(int familia)
        {
            int t = Crises + caos.Next(2); if (t <= 1) return familia == 1 ? K.Humanoid : K.Dog; if (t <= 3) return familia == 3 ? K.HeavyBot : caos.Next(3) == 0 ? K.Dog : K.Humanoid;
            if (t <= 5) return familia switch { 0 => K.Humanoid, 1 => K.Spider, 2 => K.VectorBot, _ => K.HeavyBot }; return caos.Next(4) == 0 ? K.Atlas : caos.Next(2) == 0 ? K.Spider : K.HeavyBot;
        }
        int Rebeldes() { int n = 0; foreach (var u in Units) if (u.Owner == Rebel) n++; return n; }
        /// Robôs que protegem a cidade. O limite por cidade impede que uma esquecida vire uma fortaleza impossível.
        void Guardas(int c, int extra)
        {
            var e = Cidades[c]; int perto = 0; foreach (var u in Units) if (u.Owner == Rebel && Dist2(u, e) < 64L * Tile * Tile) perto++;
            int n = Math.Min(extra + Crises / 3, 2 + e.Amount + Crises / 2 - perto); for (int i = 0; i < n && Rebeldes() < 140; i++) Nascer(e, Robo(FamiliaDe(c)), e.Cx, e.Cy);
        }
        Entity? Nascer(Entity e, K k, int hx, int hy)
        {
            for (int r = 3; r < 9; r++) for (int t = 0; t < 12; t++) { int x = e.Cx + caos.Next(2 * r + 1) - r, y = e.Cy + caos.Next(2 * r + 1) - r; if (!Map.Pass(x, y, Defs.Of(k).Layer, Rebel)) continue; var u = Add(Rebel, k, x, y); u.HomeX = Defs.Of(k).Layer == Layer.Air || hx != e.Cx || hy != e.Cy ? hx : x; u.HomeY = hx != e.Cx || hy != e.Cy ? hy : y; return u; }
            return null;
        }
        /// Todo surto manda uma tropa contra o centro de comando mais perto.
        void Onda(int c)
        {
            var e = Cidades[c]; Entity? h = null; foreach (var b in Builds) if (b.T == K.Hq && b.Owner != Rebel && (h == null || Dist2(e, b) < Dist2(e, h))) h = b; if (h == null) return;
            int n = 1 + Nivel + Crises + Rebel; int gx = h.Cx, gy = h.Cy + (h.Cy < Map.H / 2 ? 3 : -4);
            for (int i = 0; i < n && Rebeldes() < 140; i++) { var u = Nascer(e, Robo(FamiliaDe(c)), gx, gy); if (u != null) { u.Order = Order.March; u.TX = gx; u.TY = gy; } }
        }
        /// Um tick de limpeza por unidade encostada na cidade.
        void Limpar(Entity e, Entity t)
        {
            int c = Cidades.IndexOf(t); if (c < 0) return; int f = FamiliaDe(c); if (++t.Progress < Esforco(t)) return; t.Progress = 0; t.Amount--; var p = P[e.Owner]; p.Rescued++;
            if (!Cura[f]) Fragmentos[f]++; foreach (var r in new[] { Res.Food, Res.Iron, Res.Gold }) p.Add(r, 40);
            Avisar(t.Amount == 0 ? $"{NomeCidade(c)} está limpa" : $"{NomeCidade(c)} caiu para o nível {t.Amount}"); Extinguir(f);
        }
        /// Com o antivírus pronto e as três cidades limpas, a família não volta mais.
        void Extinguir(int f) { if (!Cura[f] || Extinta[f]) return; for (int j = 0; j < 3; j++) if (Cidades[3 * f + j].Amount > 0) return; Extinta[f] = true; Avisar($"IA de {NomesFamilia[f]} extinta"); }
        void Curar(int f)
        {
            if (Cura[f]) return; Cura[f] = true; Avisar($"Antivírus de {NomesFamilia[f]} pronto"); Extinguir(f); foreach (bool b in Cura) if (!b) return;
            foreach (var p in P) if (p.Index != Rebel && p.Alive) { Acabar(p.Index); return; }
        }
        void Acabar(int quem) { Over = true; Winner = quem; }

        void HashModo(Action<int> m)
        {
            m(Modo); if (Modo == Controle) { m(Surtos); m(Crises); m(ProxInfeccao); m(ProxCrise); m((int)caos.State); for (int f = 0; f < Familias; f++) { m(Fragmentos[f]); m(Cura[f] ? 1 : 0); m(Extinta[f] ? 1 : 0); } }
            if (Modo == Colonias) HashColonias(m);
        }
    }
}
