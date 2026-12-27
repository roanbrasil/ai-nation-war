using System;
using System.Collections.Generic;
namespace Cinzas.Core
{
    /// Gerador próprio: System.Random pode mudar entre versões do .NET e quebraria o determinismo.
    public sealed class Rng
    {
        uint s;
        public Rng(uint seed) { s = seed * 2654435761u + 1u; if (s == 0) s = 1; }
        public int Next(int max) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (int)(s % (uint)max); }
        public uint State => s;
    }

    public sealed class Map
    {
        public readonly int W, H; public readonly bool[] Water; readonly byte[] solid; // 0 livre, 1 bloqueado, 2/3 portão do jogador 0/1
        readonly Dictionary<long, int[]> fields = new Dictionary<long, int[]>(); readonly Queue<int> q = new Queue<int>();
        public Map(int w, int h) { W = w; H = h; Water = new bool[w * h]; solid = new byte[w * h]; }
        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public void Set(int x, int y, byte v, bool keep = false) { solid[y * W + x] = v; if (!keep) fields.Clear(); }
        public bool Free(int x, int y) => In(x, y) && solid[y * W + x] == 0;
        public bool Pass(int x, int y, Layer l, int side)
        {
            if (!In(x, y)) return false; if (l == Layer.Air) return true; int i = y * W + x, s = solid[i];
            return Water[i] == (l == Layer.Water) && (s == 0 || s == side + 2);
        }
        /// Passos até o alvo (ladrilho ou área de um prédio). Uma busca serve a todas as unidades com o mesmo destino.
        public int[] Field(int tx, int ty, int size, Layer l, int side)
        {
            long key = ((((long)ty * W + tx) * 8 + size) * 2 + (int)l) * 4 + side + 1; if (fields.TryGetValue(key, out var f)) return f;
            if (fields.Count > 500) fields.Clear(); f = new int[W * H]; for (int i = 0; i < f.Length; i++) f[i] = int.MaxValue; q.Clear();
            for (int y = ty; y < ty + size; y++) for (int x = tx; x < tx + size; x++) if (In(x, y)) { f[y * W + x] = 0; q.Enqueue(y * W + x); }
            while (q.Count > 0)
            {
                int c = q.Dequeue(), x = c % W, y = c / W, d = f[c] + 1;
                if (Pass(x + 1, y, l, side) && f[c + 1] == int.MaxValue) { f[c + 1] = d; q.Enqueue(c + 1); }
                if (Pass(x - 1, y, l, side) && f[c - 1] == int.MaxValue) { f[c - 1] = d; q.Enqueue(c - 1); }
                if (Pass(x, y + 1, l, side) && f[c + W] == int.MaxValue) { f[c + W] = d; q.Enqueue(c + W); }
                if (Pass(x, y - 1, l, side) && f[c - W] == int.MaxValue) { f[c - W] = d; q.Enqueue(c - W); }
            }
            return fields[key] = f;
        }
        /// Próximo ladrilho rumo ao alvo, sem cortar quina. Sem caminho, chega o mais perto que der. Falso = parar aqui.
        public bool Next(int x, int y, int tx, int ty, int size, Layer l, int side, out int nx, out int ny)
        {
            var f = Field(tx, ty, size, l, side); nx = x; ny = y; int best = f[y * W + x];
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int ax = x + dx, ay = y + dy; if ((dx == 0 && dy == 0) || !Pass(ax, ay, l, side) || (dx != 0 && dy != 0 && (!Pass(ax, y, l, side) || !Pass(x, ay, l, side)))) continue;
                if (f[ay * W + ax] < best) { best = f[ay * W + ax]; nx = ax; ny = ay; }
            }
            if (best != int.MaxValue) return nx != x || ny != y;
            long D(int a, int b) { long p = a - tx, r = b - ty; return p * p + r * r; } long bd = D(x, y);
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Pass(x + dx, y + dy, l, side) && (dx == 0 || dy == 0 || (Pass(x + dx, y, l, side) && Pass(x, y + dy, l, side))) && D(x + dx, y + dy) < bd) { bd = D(x + dx, y + dy); nx = x + dx; ny = y + dy; }
            return nx != x || ny != y;
        }
    }
}
