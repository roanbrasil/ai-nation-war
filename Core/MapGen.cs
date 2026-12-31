using System;
using System.Collections.Generic;
namespace Cinzas.Core
{
    /// Mapa sorteado e exatamente justo: sorteia um quarto e espelha nos outros três. Lago no centro com uma ilha rica.
    public static class MapGen
    {
        public const int Size = 176; // era 112: agora há muito mais mapa escuro para explorar
        public static World Create(uint seed, int[] nations, int planet = 0, int modo = 0, int nivel = 1) { if (modo == World.Colonias) return Tabuleiro.Criar(seed, nations, planet, nivel); for (uint k = 0; ; k++) { var w = Try(seed + k * 1000, nations, planet, modo, nivel); if (w == null) continue; if (modo == World.Controle) w.ComecarControle(seed); return w; } }
        static World? Try(uint seed, int[] nations, int planet, int modo, int nivel)
        {
            var r = new Rng(seed); const int S = Size, C = S / 2; var m = new Map(S, S); int n = nations.Length;
            // água: contorno irregular suavizado, calculado num quarto
            var rad = new int[91]; int a0 = 15 + r.Next(5); for (int i = 0; i <= 90; i++) { if (i % 15 == 0) a0 = Math.Max(14, Math.Min(21, a0 + r.Next(7) - 3)); rad[i] = a0 * 10; } for (int k = 0; k < 30; k++) for (int i = 1; i < 90; i++) rad[i] = (rad[i - 1] + rad[i] * 2 + rad[i + 1]) / 4;
            for (int y = 0; y < C; y++) for (int x = 0; x < C; x++)
            {
                int dx = C - x, dy = C - y, ang = dx + dy == 0 ? 0 : 90 * dx / (dx + dy), d = (dx * dx + dy * dy) * 100; bool wet = d < rad[ang] * rad[ang] && dx * dx + dy * dy > 38;
                m.Water[y * S + x] = m.Water[y * S + S - 1 - x] = m.Water[(S - 1 - y) * S + x] = m.Water[(S - 1 - y) * S + S - 1 - x] = wet;
            }
            var w = new World(m, nations, planet, modo, nivel); var taken = new bool[S * S];
            bool Put(K k, int x, int y, int amount = 0, bool wet = false) // x, y no quarto de cima à esquerda
            {
                int s = Defs.Of(k).Size; if (x < 1 || y < 1 || x + s > C || y + s > C) return false; for (int j = y; j < y + s; j++) for (int i = x; i < x + s; i++) if (taken[j * S + i] || m.Water[j * S + i] != wet) return false;
                for (int j = y; j < y + s; j++) for (int i = x; i < x + s; i++) taken[j * S + i] = true; foreach (var (px, py) in Four(x, y, s)) { var e = w.Add(-1, k, px, py); if (amount > 0) e.Amount = amount; } return true;
            }
            void Live(K k, int x, int y, int owner = -1) { if (x > 0 && y > 0 && x < C && y < C && !taken[y * S + x] && !m.Water[y * S + x]) foreach (var (px, py) in Four(x, y, 1)) w.Add(owner, k, px, py); }
            const int B = 17; for (int j = B - 2; j < B + 6; j++) for (int i = B - 2; i < B + 6; i++) taken[j * S + i] = true; // área da base
            void Mine(K k, int x, int y, int cnt, int amount = 0) { for (int q = 0; q < cnt; q++) Put(k, x + q % 2, y + q / 2, amount); }
            Mine(K.StoneMine, B - 9, B + 4, 3); Mine(K.IronMine, B + 10, B - 3, 4); Mine(K.GoldMine, B - 2, B + 11, 3); Mine(K.SiliconMine, B + 14, B + 4, 3); Mine(K.GraphiteMine, B + 5, B + 15, 3); Mine(K.UraniumMine, B + 26, B - 8, 2); Mine(K.IronMine, B + 3, B + 27, 4); Mine(K.GoldMine, B + 27, B + 5, 3);
            Put(K.OilSpring, B - 8, B - 8); Put(K.OilSpring, B + 18, B - 9); Put(K.OilSpring, B - 10, B + 20);
            Live(K.Deer, B + 6, B - 6); Live(K.Deer, B + 7, B - 6); Live(K.Deer, B + 7, B - 7); Live(K.Deer, B + 6, B - 7); Live(K.Boar, B - 7, B + 9); Live(K.Boar, B + 11, B + 11); Live(K.Deer, B + 23, B); Live(K.Deer, B + 24, B); Live(K.Deer, B + 23, B + 1); Live(K.Wolf, B + 20, B + 14); Live(K.Wolf, B + 19, B + 14);
            void Grove(int x, int y, int rd, int dens) { for (int j = -rd; j <= rd; j++) for (int q = -rd; q <= rd; q++) if (q * q + j * j <= rd * rd && r.Next(100) < dens) Put(K.Tree, x + q, y + j); }
            Grove(B + 1, B - 8, 2, 80); Grove(B + 11, B + 6, 2, 80); Grove(B - 8, B + 14, 3, 72); Grove(B + 15, B - 12, 3, 72);
            // cidades-prisão guardadas pelas IAs rebeldes, a meio caminho entre dois cantos (ficam em cima do eixo de simetria)
            if (modo == World.Controle) foreach (var (cx, cy) in new[] { (C - 2, 14), (C - 2, 48), (46, 46), (158, C - 2), (124, C - 2), (126, 46), (C - 2, 158), (C - 2, 124), (126, 126), (14, C - 2), (48, C - 2), (46, 126) }) // três por família: norte, leste, sul, oeste
            {
                w.Cidades.Add(w.Add(-1, K.City, cx, cy)); for (int j = -1; j < 5; j++) for (int i = -1; i < 5; i++) taken[(cy + j) * S + cx + i] = true;
            }
            else foreach (var (x, y) in new[] { (C - 2, 14), (14, C - 2) }) for (int q = 0; q < 2; q++)
            {
                int cx = q == 0 ? x : S - 4 - x, cy = q == 0 ? y : S - 4 - y; w.Add(-1, K.City, cx, cy); for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) if (m.In(cx + i, cy + j)) taken[(cy + j) * S + cx + i] = true;
                foreach (var (gx, gy, k) in new[] { (-2, 1, K.Humanoid), (5, 2, K.Humanoid), (2, 5, K.Dog), (1, -2, K.Dog) }) if (n > 0) w.Add(w.Rebel, k, cx + gx, cy + gy);
            }
            // ilha: só de barco ou pelo ar
            Put(K.UraniumMine, C - 1, C - 1, 1500); Put(K.GoldMine, C - 3, C - 1, 1500); Put(K.OilSpring, C - 4, C - 4); Put(K.OilSpring, C - 9, C - 9, 0, true); w.Add(w.Rebel, K.Spider, C - 1, C - 3); w.Add(w.Rebel, K.HeavyBot, C, C + 2);
            for (int q = 0; q < 9; q++) // florestas fechadas, com clareiras entre elas
            {
                int x = 5 + r.Next(C - 10), y = 5 + r.Next(C - 10), rd = 3 + r.Next(3); if (Math.Abs(x - B - 2) + Math.Abs(y - B - 2) < 22 + rd || x > C - 12 && y < 26 || y > C - 12 && x < 26) continue;
                Grove(x, y, rd, 90); Grove(x + r.Next(2 * rd + 1) - rd, y + r.Next(2 * rd + 1) - rd, rd - 1, 88); Grove(x + r.Next(2 * rd + 1) - rd, y + r.Next(2 * rd + 1) - rd, rd - 1, 80);
            }
            for (int q = 0; q < 72; q++) // matas, pedras e bichos soltos
            {
                int x = 2 + r.Next(C - 3), y = 2 + r.Next(C - 3), rd = 1 + r.Next(3); if (Math.Abs(x - B - 2) + Math.Abs(y - B - 2) < 18 + rd || x > C - 7 && y < 21 || y > C - 7 && x < 21) continue; int z = r.Next(10);
                if (z == 0) { K k = new[] { K.StoneMine, K.IronMine, K.SiliconMine, K.GraphiteMine }[r.Next(4)]; Mine(k, x, y, 3); } else if (z == 1) { Live(K.Wolf, x, y); Live(K.Wolf, x + 1, y); } else if (z == 2) { Live(K.Deer, x, y); Live(K.Deer, x + 1, y); Live(K.Deer, x, y + 1); } else Grove(x, y, rd, 65);
            }
            var corner = new (int X, int Y)[] { (B, S - 4 - B), (S - 4 - B, B), (B, B), (S - 4 - B, S - 4 - B) }; if ((seed & 1) == 0) { (corner[0], corner[1]) = (corner[1], corner[0]); (corner[2], corner[3]) = (corner[3], corner[2]); } // o canto de cada um varia de partida para partida
            for (int i = 0; i < n; i++)
            {
                var (bx, by) = corner[i]; w.Add(i, K.Hq, bx, by); var p = w.P[i]; p.Res[0] = 200; p.Res[1] = 200; p.Res[2] = 100; p.Res[3] = 60; int sx = bx < C ? 1 : -1, sy = by < C ? 1 : -1;
                foreach (var (k, fx, fy) in new[] { (K.Worker, 4, 1), (K.Rifle, 1, 4), (K.Scout, 4, 4) }) w.Add(i, k, sx > 0 ? bx + fx : bx + 3 - fx, sy > 0 ? by + fy : by + 3 - fy); // um construtor, um soldado e um veículo
            }
            var f = m.Field(corner[0].X, corner[0].Y, 4, Layer.Ground, 0); foreach (var (bx, by) in corner) if (f[(by + 5) * S + bx] == int.MaxValue) return null;
            foreach (var t in w.Nodes) if (t.D.IsNode && t.T != K.Tree && Math.Abs(t.Cx - C) + Math.Abs(t.Cy - C) > 28) { bool ok = false; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) if (m.In(t.Cx + i, t.Cy + j) && f[(t.Cy + j) * S + t.Cx + i] < int.MaxValue) ok = true; if (!ok) return null; }
            return w;
        }
        static (int, int)[] Four(int x, int y, int s) => new[] { (x, Size - s - y), (Size - s - x, y), (x, y), (Size - s - x, Size - s - y) };
    }
}
