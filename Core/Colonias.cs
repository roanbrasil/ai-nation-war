using System;
using System.Collections.Generic;
using System.Linq;
namespace Cinzas.Core
{
    /// Um setor hexagonal do tabuleiro. Riqueza é quantas vezes ele aparece em cada volta da fila de produção.
    public sealed class Setor { public int X, Y, Riqueza; public bool Morto; public Res R; public int[] Cantos = new int[6]; }
    public sealed class Porto { public int A, B; public Res? R; }
    /// Troca aberta na mesa: dou Qd lotes de Da por Qp lotes de Pede.
    public struct Oferta { public bool Aberta; public Res Da, Pede; public int Qd, Qp, Ate; }

    /// Modo "Colônias": corrida pacífica por dez pontos num tabuleiro de hexágonos. A produção segue uma fila que todos enxergam, sem dados.
    public sealed partial class World
    {
        public const int PontosParaVencer = 10, Lote = 20, Ciclo = 200, RotaMinima = 5, GuardaMinima = 5, MaxInvencoes = 3;
        public static readonly Res[] Bens = { Res.Food, Res.Wood, Res.Stone, Res.Iron, Res.Gold };
        public readonly List<Setor> Setores = new List<Setor>(); public readonly List<(int X, int Y)> Cantos = new List<(int, int)>(); public readonly List<(int A, int B)> Lados = new List<(int, int)>(); public readonly List<Porto> Portos = new List<Porto>();
        public readonly List<int> FilaSetores = new List<int>(); public readonly int[] UltimaVez = new int[19]; public int ProxCiclo, ProxInvasao, DonoRota = -1, DonoGuarda = -1;
        public int[] Invencoes = new int[0], Defesas = new int[0], Rota = new int[0]; public Oferta[] Mesa = new Oferta[0]; int estradasVistas = -1;

        internal void ComecarColonias(uint seed)
        {
            caos = new Rng(seed ^ 0x2545f491u); int n = Rebel; Invencoes = new int[n + 1]; Defesas = new int[n + 1]; Rota = new int[n + 1]; Mesa = new Oferta[n + 1]; ProxCiclo = Ciclo; ProxInvasao = 2400; for (int i = 0; i < UltimaVez.Length; i++) UltimaVez[i] = -9999;
            foreach (var p in P) if (p.Index != Rebel) for (int i = 0; i < p.Vis.Length; i++) p.Vis[i] = 2;
            for (int i = 0; i < 8; i++) caos.Next(7); var vez = Enumerable.Range(0, n).ToList(); for (int i = n - 1; i > 0; i--) { int j = caos.Next(i + 1); (vez[i], vez[j]) = (vez[j], vez[i]); } var ordem = vez.Concat(Enumerable.Reverse(vez)).ToList(); // ordem sorteada na ida e invertida na volta; os primeiros números do gerador são parecidos entre sementes próximas
            for (int k = 0; k < ordem.Count; k++)
            {
                int lado = ordem[k], melhor = -1, nota = -1; var tem = new HashSet<Res>(); foreach (var b in Builds) if (b.Owner == lado && CantoDe(b) is var q && q >= 0) foreach (var s in Vizinhos(q)) tem.Add(Setores[s].R);
                for (int c = 0; c < Cantos.Count; c++) { if (!CantoLivre(c)) continue; int v = 0; var novo = new HashSet<Res>(tem); foreach (int s in Vizinhos(c)) if (!Setores[s].Morto) { v += Setores[s].Riqueza * 10; if (novo.Add(Setores[s].R)) v += 7; } v += caos.Next(4); if (v > nota) { nota = v; melhor = c; } }
                var (x, y) = Cantos[melhor]; Add(lado, K.Colony, x - 1, y - 1); int e = Lados.FindIndex(l => l.A == melhor || l.B == melhor); var (ex, ey) = MeioDe(e); Add(lado, K.Road, ex, ey);
                if (k < n) { Perto(lado, K.Worker, x, y); Perto(lado, K.Rifle, x, y); } else Perto(lado, K.Worker, x, y);
            }
            for (int i = 0; i < n; i++) foreach (var r in Bens) P[i].Res[(int)r] = 40; Encher(); Encher(); Pontuar();
        }
        void Perto(int lado, K k, int x, int y) { for (int r = 2; r < 8; r++) for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) if (Math.Max(Math.Abs(i), Math.Abs(j)) == r && Map.Pass(x + i, y + j, Layer.Ground, lado) && !Units.Exists(u => u.Cx == x + i && u.Cy == y + j)) { Add(lado, k, x + i, y + j); return; } }
        /// Põe uma volta inteira na fila: cada setor aparece tantas vezes quanto a sua riqueza, em ordem embaralhada.
        void Encher() { var l = new List<int>(); for (int i = 0; i < Setores.Count; i++) if (!Setores[i].Morto) for (int k = 0; k < Setores[i].Riqueza; k++) l.Add(i); for (int i = l.Count - 1; i > 0; i--) { int j = caos.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } FilaSetores.AddRange(l); }

        // ---------- tabuleiro ----------
        public (int X, int Y) MeioDe(int lado) => ((Cantos[Lados[lado].A].X + Cantos[Lados[lado].B].X) / 2, (Cantos[Lados[lado].A].Y + Cantos[Lados[lado].B].Y) / 2);
        /// Colônia e metrópole ficam centradas no canto do tabuleiro.
        public int CantoDe(Entity b) { if (b.T != K.Colony && b.T != K.Metropolis) return -1; int x = b.X / Tile, y = b.Y / Tile; return Cantos.IndexOf((x, y)); }
        public int LadoDe(Entity b) { if (b.T != K.Road) return -1; for (int i = 0; i < Lados.Count; i++) if (MeioDe(i) == (b.Cx, b.Cy)) return i; return -1; }
        public IEnumerable<int> Vizinhos(int canto) { for (int i = 0; i < Setores.Count; i++) if (Array.IndexOf(Setores[i].Cantos, canto) >= 0) yield return i; }
        public Entity? NoCanto(int c) { foreach (var b in Builds) if (CantoDe(b) == c) return b; return null; }
        public Entity? NoLado(int l) { var m = MeioDe(l); foreach (var b in Builds) if (b.T == K.Road && b.Cx == m.X && b.Cy == m.Y) return b; return null; }
        /// Regra da distância: nenhum canto vizinho pode estar ocupado.
        public bool CantoLivre(int c) { if (NoCanto(c) != null) return false; foreach (var (a, b) in Lados) if (a == c && NoCanto(b) != null || b == c && NoCanto(a) != null) return false; return true; }
        bool Chega(int side, int canto) { for (int i = 0; i < Lados.Count; i++) if ((Lados[i].A == canto || Lados[i].B == canto) && NoLado(i) is { } r && r.Owner == side && r.Done) return true; return false; }
        public bool PodeColonia(int side, int c) => CantoLivre(c) && Chega(side, c);
        public bool PodeEstrada(int side, int l)
        {
            if (NoLado(l) != null) return false; foreach (int c in new[] { Lados[l].A, Lados[l].B }) { var b = NoCanto(c); if (b != null) { if (b.Owner == side) return true; continue; } if (Chega(side, c)) return true; } return false; // não atravessa a colônia de outro
        }
        bool CabeColonias(int side, K k, int x, int y)
        {
            if (k == K.Colony) { int c = Cantos.IndexOf((x + 1, y + 1)); return c >= 0 && PodeColonia(side, c); }
            if (k == K.Road) for (int i = 0; i < Lados.Count; i++) if (MeioDe(i) == (x, y)) return PodeEstrada(side, i); return false;
        }

        // ---------- pontos ----------
        public int Pontos(int side)
        {
            int n = Invencoes[side]; foreach (var b in Builds) if (b.Owner == side && b.Done) n += b.T == K.Colony ? 1 : b.T == K.Metropolis ? 2 : 0; if (DonoRota == side) n += 2; if (DonoGuarda == side) n += 2; return n;
        }
        /// Maior caminho sem repetir estrada. Colônia de outra nação corta o caminho.
        int MaiorRota(int side)
        {
            var meus = new List<int>(); for (int i = 0; i < Lados.Count; i++) if (NoLado(i) is { } r && r.Owner == side && r.Done) meus.Add(i); var corta = new HashSet<int>(); foreach (var b in Builds) if (b.Owner != side && CantoDe(b) is var q && q >= 0) corta.Add(q);
            int melhor = 0, passos = 0; var usado = new HashSet<int>();
            void Anda(int c, int n) { if (n > melhor) melhor = n; if (passos++ > 60000 || n > 0 && corta.Contains(c)) return; foreach (int l in meus) if (!usado.Contains(l) && (Lados[l].A == c || Lados[l].B == c)) { usado.Add(l); Anda(Lados[l].A == c ? Lados[l].B : Lados[l].A, n + 1); usado.Remove(l); } }
            foreach (int l in meus) { Anda(Lados[l].A, 0); Anda(Lados[l].B, 0); } return melhor;
        }
        void Pontuar()
        {
            int v = 0; foreach (var b in Builds) if (b.Done) v = v * 31 + b.Id; if (v != estradasVistas) { estradasVistas = v; for (int i = 0; i < Rebel; i++) Rota[i] = MaiorRota(i); }
            DonoRota = Dono(Rota, RotaMinima, DonoRota, "a maior rota"); DonoGuarda = Dono(Defesas, GuardaMinima, DonoGuarda, "a melhor guarda");
            for (int i = 0; i < Rebel; i++) if (Pontos(i) >= PontosParaVencer) { Acabar(i); return; }
        }
        /// O título só troca de mão quando alguém passa o dono; empate não tira.
        int Dono(int[] v, int minimo, int atual, string nome)
        {
            int m = atual >= 0 && v[atual] >= minimo ? atual : -1; for (int i = 0; i < Rebel; i++) if (v[i] >= minimo && (m < 0 || v[i] > v[m])) m = i;
            if (m != atual && m >= 0) for (int i = 0; i < Rebel; i++) Log.Add(i == m ? $"{i}:Você tem {nome}: 2 pontos" : $"{i}:{P[m].N.Name} tem {nome}"); return m;
        }

        // ---------- produção, invasões e trocas ----------
        public bool Tomado(int setor) { var s = Setores[setor]; foreach (var u in Units) if (u.Owner == Rebel && u.HomeX == s.X && u.HomeY == s.Y) return true; return false; }
        void PassoColonias()
        {
            if (Tick >= ProxCiclo) { ProxCiclo = Tick + CicloAgora; for (int k = 0; k < 2; k++) { int s = FilaSetores[0]; FilaSetores.RemoveAt(0); Produzir(s); } if (FilaSetores.Count < 12) Encher(); }
            if (Tick >= ProxInvasao) { ProxInvasao = Tick + (Nivel == 0 ? 1900 : Nivel == 1 ? 1500 : 1200); Invadir(); } if (Tick % 10 == 0) foreach (var u in Units.FindAll(u => u.Owner == Rebel && Tick - u.Amount > Permanencia)) Remove(u); for (int i = 0; i < Rebel; i++) if (Mesa[i].Aberta && Tick >= Mesa[i].Ate) Mesa[i].Aberta = false; if (Tick % 5 == 0) Pontuar();
        }
        /// A produção acelera a cada cinco minutos, para a partida caminhar para um fim.
        public int CicloAgora => Math.Max(100, Ciclo - Tick / 3000 * 20);
        public const int Permanencia = 1200;
        public int MaxTomados => 1 + Nivel;
        void Produzir(int s)
        {
            UltimaVez[s] = Tick; if (Tomado(s)) return; foreach (int c in Setores[s].Cantos) if (NoCanto(c) is { } b && b.Done) P[b.Owner].Add(Setores[s].R, b.T == K.Metropolis ? 2 * Lote : Lote);
        }
        /// A IA rebelde ocupa um setor produtivo, de preferência de quem está na frente. Ele para até ser libertado.
        void Invadir()
        {
            int lider = 0; for (int i = 1; i < Rebel; i++) if (Pontos(i) > Pontos(lider)) lider = i; int alvo = -1, nota = -1;
            for (int s = 0; s < Setores.Count; s++) { if (Setores[s].Morto || Tomado(s)) continue; int v = caos.Next(12); foreach (int c in Setores[s].Cantos) if (NoCanto(c) is { } b) v += (b.T == K.Metropolis ? 2 : 1) * Setores[s].Riqueza * (b.Owner == lider ? 3 : 2); if (v > nota) { nota = v; alvo = s; } }
            if (alvo < 0) return; var tomados = Enumerable.Range(0, Setores.Count).Where(Tomado).OrderBy(s => Units.Where(u => u.Owner == Rebel && u.HomeX == Setores[s].X && u.HomeY == Setores[s].Y).Min(u => u.Id)).ToList();
            for (int k = 0; k <= tomados.Count - MaxTomados; k++) { var v = Setores[tomados[k]]; foreach (var u in Units.FindAll(u => u.Owner == Rebel && u.HomeX == v.X && u.HomeY == v.Y)) Remove(u); } // ela não segura tudo: larga o mais antigo
            int onda = Tick / 3000, n = Math.Min(4, 1 + (Nivel + 1) / 2 + onda / 3); var q = Setores[alvo];
            for (int i = 0; i < n; i++) for (int t = 0; t < 40; t++) { int x = q.X + caos.Next(9) - 4, y = q.Y + caos.Next(9) - 4; if (!Map.Pass(x, y, Layer.Ground, Rebel)) continue; var u = Add(Rebel, onda >= 4 && i == 0 ? K.Humanoid : K.Dog, x, y); u.HomeX = q.X; u.HomeY = q.Y; u.Amount = Tick; break; }
            for (int i = 0; i < Rebel; i++) Log.Add($"{i}:IA rebelde tomou um setor de {Defs.ResNames[(int)q.R].ToLowerInvariant()}");
        }
        void Abatido(Entity e, Entity by)
        {
            if (Modo != Colonias || e.Owner != Rebel || by.Owner < 0 || by.Owner == Rebel) return; Defesas[by.Owner]++; foreach (var u in Units) if (u != e && u.Hp > 0 && u.Owner == Rebel && u.HomeX == e.HomeX && u.HomeY == e.HomeY) return;
            var s = Setores.Find(q => q.X == e.HomeX && q.Y == e.HomeY); if (s == null) return; P[by.Owner].Add(s.R, 2 * Lote); Log.Add($"{by.Owner}:Setor libertado: +{2 * Lote} de {Defs.ResNames[(int)s.R].ToLowerInvariant()}");
        }
        /// Quantos lotes o banco pede por um: 4, ou 3 com um porto comum, ou 2 com o porto daquele recurso.
        public int Taxa(int side, Res r) { int t = 4; foreach (var p in Portos) if (NoCanto(p.A) is { } a && a.Owner == side && a.Done || NoCanto(p.B) is { } b && b.Owner == side && b.Done) t = Math.Min(t, p.R == null ? 3 : p.R == r ? 2 : 4); return t; }
        static bool Bem(int r) => Array.IndexOf(Bens, (Res)r) >= 0;
        void Banco(int side, int da, int pede) { if (!Bem(da) || !Bem(pede) || da == pede) return; var p = P[side]; int c = Taxa(side, (Res)da) * Lote; if (p.Res[da] < c || p.Res[pede] >= p.Store) return; p.Res[da] -= c; p.Add((Res)pede, Lote); }
        void Oferecer(int side, int da, int pede, int q)
        {
            int qd = q / 10, qp = q % 10; if (da == pede) { Mesa[side].Aberta = false; return; } if (!Bem(da) || !Bem(pede) || qd < 1 || qp < 1 || qd > 9 || P[side].Res[da] < qd * Lote) return;
            Mesa[side] = new Oferta { Aberta = true, Da = (Res)da, Pede = (Res)pede, Qd = qd, Qp = qp, Ate = Tick + 450 }; for (int i = 0; i < Rebel; i++) if (i != side) Log.Add($"{i}:{P[side].N.Name} propôs uma troca");
        }
        public bool PodeAceitar(int side, int de) => de >= 0 && de < Rebel && de != side && Mesa[de].Aberta && P[de].Res[(int)Mesa[de].Da] >= Mesa[de].Qd * Lote && P[side].Res[(int)Mesa[de].Pede] >= Mesa[de].Qp * Lote;
        void Aceitar(int side, int de)
        {
            if (!PodeAceitar(side, de)) return; var o = Mesa[de]; Mesa[de].Aberta = false; P[de].Res[(int)o.Da] -= o.Qd * Lote; P[side].Res[(int)o.Pede] -= o.Qp * Lote; P[side].Add(o.Da, o.Qd * Lote); P[de].Add(o.Pede, o.Qp * Lote); Log.Add($"{de}:{P[side].N.Name} aceitou a sua troca");
        }
        bool OfereceColonias(Entity b, int q) => (b.T == K.Colony || b.T == K.Metropolis) && (q == (int)K.Worker || q == (int)K.Rifle || q == Tech.Metropole && b.T == K.Colony && !b.Queue.Contains(q) || q == Tech.Invencao && Invencoes[b.Owner] < MaxInvencoes);
        void Promover(Entity b) { int x = b.Ox - 1, y = b.Oy - 1, dono = b.Owner; var fila = b.Queue.ToList(); Solid(b, 0); Remove(b); var m = Add(dono, K.Metropolis, x, y); m.Queue.AddRange(fila); Log.Add($"{dono}:Metrópole pronta"); }

        void HashColonias(Action<int> m)
        {
            m(ProxCiclo); m(ProxInvasao); m(DonoRota); m(DonoGuarda); m((int)caos.State); foreach (int s in FilaSetores) m(s); for (int i = 0; i < Rebel; i++) { m(Invencoes[i]); m(Defesas[i]); m(Rota[i]); var o = Mesa[i]; m(o.Aberta ? 1 : 0); m((int)o.Da); m((int)o.Pede); m(o.Qd); m(o.Qp); m(o.Ate); }
        }
    }

    public static class Tabuleiro
    {
        /// Medidas inteiras de um hexágono de pé: vizinhos dividem exatamente os mesmos cantos.
        static readonly (int X, int Y)[] canto = { (0, -14), (12, -7), (12, 7), (0, 14), (-12, 7), (-12, -7) };
        public static World Criar(uint seed, int[] nations, int planet, int nivel)
        {
            var r = new Rng(seed); const int S = MapGen.Size, C = S / 2; var m = new Map(S, S); var borda = new int[72]; int a0 = 70; for (int i = 0; i < 72; i++) { a0 = Math.Max(68, Math.Min(75, a0 + r.Next(5) - 2)); borda[i] = a0; } for (int k = 0; k < 6; k++) for (int i = 0; i < 72; i++) borda[i] = (borda[(i + 71) % 72] + 2 * borda[i] + borda[(i + 1) % 72]) / 4;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { int dx = x - C, dy = y - C, s = Math.Abs(dx) + Math.Abs(dy), q = s == 0 ? 0 : 18 * Math.Abs(dy) / s; int ang = dx >= 0 ? dy >= 0 ? q : 71 - q : dy >= 0 ? 35 - q : 36 + q; m.Water[y * S + x] = dx * dx + dy * dy > borda[ang] * borda[ang]; }
            var w = new World(m, nations, planet, World.Colonias, nivel); var bens = new List<Res>(); foreach (var (b, n) in new[] { (Res.Food, 4), (Res.Wood, 4), (Res.Gold, 4), (Res.Stone, 3), (Res.Iron, 3) }) for (int i = 0; i < n; i++) bens.Add(b); var ric = new List<int>(); for (int i = 0; i < 18; i++) ric.Add(1 + i % 3);
            void Mexe<T>(List<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } } Mexe(bens); Mexe(ric); int prox = 0;
            for (int linha = -2; linha <= 2; linha++) for (int k = 0; k < 5 - Math.Abs(linha); k++)
            {
                var s = new Setor { X = C + (2 * k - 4 + Math.Abs(linha)) * 12, Y = C + linha * 21 }; if (linha == 0 && k == 2) { s.Morto = true; s.R = Res.Silicon; } else { s.R = bens[prox]; s.Riqueza = ric[prox++]; }
                for (int i = 0; i < 6; i++) { var p = (s.X + canto[i].X, s.Y + canto[i].Y); int c = w.Cantos.IndexOf(p); if (c < 0) { c = w.Cantos.Count; w.Cantos.Add(p); } s.Cantos[i] = c; }
                for (int i = 0; i < 6; i++) { int a = s.Cantos[i], b = s.Cantos[(i + 1) % 6]; if (!w.Lados.Contains((a, b)) && !w.Lados.Contains((b, a))) w.Lados.Add((a, b)); } w.Setores.Add(s);
            }
            // portos: nove lados da costa, espalhados por igual
            var costa = w.Lados.Where(l => w.Setores.Count(s => s.Cantos.Contains(l.A) && s.Cantos.Contains(l.B)) == 1).ToList(); var volta = new List<(int A, int B)> { costa[0] }; costa.RemoveAt(0); while (costa.Count > 0) { int fim = volta[^1].B, i = costa.FindIndex(l => l.A == fim || l.B == fim); if (i < 0) break; var l = costa[i]; costa.RemoveAt(i); volta.Add(l.A == fim ? l : (l.B, l.A)); }
            var tipos = new List<Res?> { null, null, null, null }; foreach (var b in World.Bens) tipos.Add(b); Mexe(tipos); int ini = r.Next(3); for (int i = 0; i < 9; i++) { var l = volta[(ini + i * volta.Count / 9) % volta.Count]; w.Portos.Add(new Porto { A = l.A, B = l.B, R = tipos[i] }); }
            foreach (var s in w.Setores) Enfeitar(w, s, r); w.ComecarColonias(seed); return w;
        }
        /// Cada setor mostra no chão o que produz. Só enfeite: aqui ninguém coleta à mão.
        static void Enfeitar(World w, Setor s, Rng r)
        {
            if (s.Morto) { foreach (var (x, y) in new[] { (-3, -2), (2, -3), (3, 2), (-2, 3) }) w.Add(-1, K.GraphiteMine, s.X + x, s.Y + y); return; }
            int n = s.R == Res.Wood ? 14 + 8 * s.Riqueza : s.R == Res.Food ? 2 + 2 * s.Riqueza : 1 + 2 * s.Riqueza; var usado = new HashSet<(int, int)>();
            for (int i = 0, t = 0; i < n && t < 300; t++)
            {
                int x = r.Next(17) - 8, y = r.Next(17) - 8; if (x * x + y * y > 70 || x * x + y * y < (s.R == Res.Wood ? 10 : 6) || !usado.Add((x, y)) || !w.Map.Free(s.X + x, s.Y + y) || w.Map.Water[(s.Y + y) * w.Map.W + s.X + x]) continue; i++;
                w.Add(-1, s.R switch { Res.Wood => K.Tree, Res.Stone => K.StoneMine, Res.Iron => K.IronMine, Res.Gold => K.GoldMine, _ => K.Deer }, s.X + x, s.Y + y);
            }
        }
    }
}
