using System;
using System.Collections.Generic;
using System.Linq;
namespace Cinzas.Core
{
    /// Adversário do modo Colônias: escolhe a próxima obra, troca o que sobra pelo que falta e liberta setores tomados.
    public sealed class BotColono : IBot
    {
        readonly int me, level; readonly Rng rng; readonly List<Command> o = new List<Command>(); World w = null!; Player p = null!; int proxOferta;
        public BotColono(int side, uint seed, int level = 1) { me = side; this.level = level; rng = new Rng(seed + (uint)side * 7919); }
        static readonly int[] espera = { 60, 25, 10 }; // décimos de segundo entre uma decisão e outra

        public IReadOnlyList<Command> Think(World world)
        {
            w = world; p = w.P[me]; o.Clear(); if ((w.Tick + me * 3) % espera[level] != 0) return o;
            var meus = w.Builds.FindAll(b => b.Owner == me); var ops = w.Units.FindAll(u => u.Owner == me && u.D.IsWorker); var tropa = w.Units.FindAll(u => u.Owner == me && !u.D.IsWorker && u.D.Dmg > 0);
            Guardar(tropa); foreach (var b in meus) if (!b.Done && !ops.Exists(u => u.Order == Order.Build && u.Target == b.Id)) Mandar(ops, b);
            var casas = meus.FindAll(b => b.Done && b.T != K.Road); if (casas.Count == 0) return o; var livre = casas.Find(b => b.Queue.Count == 0);
            bool obra = meus.Exists(b => !b.Done); Aceita(null); int[]? quer = null;
            bool cerco = tropa.Count < 2 + w.Tick / 6000 && livre != null && Preso(); if (cerco) quer = p.Cost(K.Rifle); if (ops.Count < 2 && livre != null) { quer = p.Cost(K.Worker); if (p.Can(quer)) { Treina(livre, (int)K.Worker); return o; } }
            else if (cerco && p.Can(quer!)) { Treina(livre!, (int)K.Rifle); return o; }
            if (quer == null)
            {
                int canto = MelhorCanto(true); var colonia = casas.Where(b => b.T == K.Colony && b.Queue.Count == 0).OrderByDescending(b => Valor(w.CantoDe(b))).FirstOrDefault(); bool metro = colonia != null && Peso(Defs.ModoCost(Tech.Metropole)) <= (canto >= 0 ? Peso(p.Cost(K.Colony)) : 999);
                if (canto >= 0 && !metro) { quer = p.Cost(K.Colony); if (!obra && p.Can(quer)) { var (x, y) = w.Cantos[canto]; Constroi(K.Colony, x - 1, y - 1, ops); return o; } }
                else if (metro) { quer = Defs.ModoCost(Tech.Metropole); if (p.Can(quer)) { Treina(colonia!, Tech.Metropole); return o; } }
                bool precisaRota = canto < 0 || w.DonoRota != me && w.Rota[me] >= 4; if (precisaRota && !obra && p.Can(p.Cost(K.Road)) && (canto < 0 || !metro)) { int l = MelhorLado(); if (l >= 0) { var (x, y) = w.MeioDe(l); Constroi(K.Road, x, y, ops); return o; } }
                if (canto < 0 && !metro && MelhorLado() >= 0) quer = p.Cost(K.Road); quer ??= p.ItemCost(Tech.Invencao);
                if (w.Invencoes[me] < World.MaxInvencoes && livre != null && !meus.Exists(b => b.Queue.Contains(Tech.Invencao)) && p.Can(p.ItemCost(Tech.Invencao)) && (w.Pontos(me) >= 5 || colonia == null)) { Treina(livre, Tech.Invencao); return o; }
            }
            Trocar(quer); return o;
        }
        int Peso(int[] c) { int n = 0; for (int i = 0; i < c.Length; i++) n += Math.Max(0, c[i] - p.Res[i]); return n; }
        void Treina(Entity b, int q) => o.Add(new Command(me, Cmd.Train, b.Id, q));
        void Constroi(K k, int x, int y, List<Entity> ops) { var u = ops.OrderBy(a => Math.Abs(a.Cx - x) + Math.Abs(a.Cy - y)).ThenBy(a => a.Id).FirstOrDefault(); if (u != null) o.Add(new Command(me, Cmd.Place, u.Id, x, y, (int)k)); }
        void Mandar(List<Entity> ops, Entity b) { var u = ops.OrderBy(a => World.Dist2(a, b)).ThenBy(a => a.Id).FirstOrDefault(); if (u != null) o.Add(new Command(me, Cmd.Work, u.Id, b.Id)); }
        int Valor(int canto) { int v = 0; foreach (int s in w.Vizinhos(canto)) if (!w.Setores[s].Morto) v += 10 * w.Setores[s].Riqueza + 3; foreach (var q in w.Portos) if (q.A == canto || q.B == canto) v += 6; return v; }
        int MelhorCanto(bool ligado) { int m = -1, n = -1; for (int c = 0; c < w.Cantos.Count; c++) if ((ligado ? w.PodeColonia(me, c) : w.CantoLivre(c)) && Valor(c) is var v && v > n) { n = v; m = c; } return m; }
        /// Estrada que mais aproxima de um canto livre bom; sem canto livre, a que alonga a rota.
        int MelhorLado()
        {
            int m = -1, n = int.MinValue; for (int l = 0; l < w.Lados.Count; l++)
            {
                if (!w.PodeEstrada(me, l)) continue; int v = rng.Next(3); foreach (int c in new[] { w.Lados[l].A, w.Lados[l].B }) { if (w.CantoLivre(c)) v += Valor(c); if (w.NoCanto(c) is { } b && b.Owner != me) v -= 30; for (int k = 0; k < w.Lados.Count; k++) if (k != l && (w.Lados[k].A == c || w.Lados[k].B == c)) { int d = w.Lados[k].A == c ? w.Lados[k].B : w.Lados[k].A; if (w.CantoLivre(d) && w.NoLado(k) == null) v = Math.Max(v, Valor(d) / 2); } }
                if (v > n) { n = v; m = l; }
            }
            return m;
        }
        bool Preso() { for (int s = 0; s < w.Setores.Count; s++) if (w.Tomado(s)) foreach (int c in w.Setores[s].Cantos) if (w.NoCanto(c) is { } b && b.Owner == me) return true; return w.Defesas[me] >= 3 && w.DonoGuarda != me; }
        void Guardar(List<Entity> tropa)
        {
            int alvo = -1, nota = 0; for (int s = 0; s < w.Setores.Count; s++) { if (!w.Tomado(s)) continue; int v = 1; foreach (int c in w.Setores[s].Cantos) if (w.NoCanto(c) is { } b && b.Owner == me) v += b.T == K.Metropolis ? 20 : 10; if (v > nota) { nota = v; alvo = s; } }
            if (alvo < 0) return; int inimigos = 0; foreach (var u in w.Units) if (u.Owner == w.Rebel && u.HomeX == w.Setores[alvo].X && u.HomeY == w.Setores[alvo].Y) inimigos++; if (tropa.Count < inimigos) return;
            foreach (var a in tropa) if (a.Order == Order.Idle && !a.Fired) o.Add(new Command(me, Cmd.March, a.Id, w.Setores[alvo].X, w.Setores[alvo].Y));
        }
        /// Vale aceitar o que falta em troca do que sobra, sem entregar a vitória a quem está quase lá.
        void Aceita(int[]? quer) { for (int i = 0; i < w.Rebel; i++) if (w.PodeAceitar(me, i) && w.Pontos(i) < World.PontosParaVencer - 2) { var f = w.Mesa[i]; if (p.Res[(int)f.Da] < 40 && p.Res[(int)f.Pede] - f.Qp * World.Lote >= 40 && f.Qp <= f.Qd + 1) { o.Add(new Command(me, Cmd.Accept, 0, i)); return; } } }
        void Trocar(int[]? quer)
        {
            if (quer == null) return; foreach (var falta in World.Bens.Where(r => p.Res[(int)r] < quer[(int)r]).OrderBy(r => p.Res[(int)r] - quer[(int)r]))
            {
                foreach (var sobra in World.Bens.OrderByDescending(r => p.Res[(int)r] - quer[(int)r])) { if (sobra == falta) continue; int t = w.Taxa(me, sobra) * World.Lote; if (p.Res[(int)sobra] - t >= quer[(int)sobra]) { o.Add(new Command(me, Cmd.Trade, 0, (int)sobra, (int)falta)); return; } }
                if (w.Tick >= proxOferta && !w.Mesa[me].Aberta) { var s = World.Bens.Where(r => r != falta && p.Res[(int)r] - World.Lote >= quer[(int)r]).OrderByDescending(r => p.Res[(int)r]).ToList(); if (s.Count > 0) { proxOferta = w.Tick + 600; o.Add(new Command(me, Cmd.Offer, 0, (int)s[0], (int)falta, 11)); return; } }
            }
        }
    }
}
