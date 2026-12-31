namespace Mini;

public static class Caminho
{
    static readonly (int X, int Y)[] vizinhos = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    /// Dá um passo em direção à casa (dx, dy). Verdadeiro quando já está a `perto` casas ou menos.
    public static bool Andar(Mundo m, Peca p, int dx, int dy, int perto)
    {
        if (Math.Max(Math.Abs(p.Cx - dx), Math.Abs(p.Cy - dy)) <= perto && (perto > 0 || Centrado(p, dx, dy))) return true;
        var (nx, ny) = Proxima(m, p.Cx, p.Cy, dx, dy);
        int ax = nx * Mundo.Casa + Mundo.Casa / 2 - p.X, ay = ny * Mundo.Casa + Mundo.Casa / 2 - p.Y;
        int d = Raiz(ax * ax + ay * ay), v = p.F.Passo; if (d == 0) return nx == p.Cx && ny == p.Cy;
        if (d <= v) { p.X += ax; p.Y += ay; } else { p.X += ax * v / d; p.Y += ay * v / d; }
        return false;
    }
    static bool Centrado(Peca p, int cx, int cy) => p.X == cx * Mundo.Casa + Mundo.Casa / 2 && p.Y == cy * Mundo.Casa + Mundo.Casa / 2;

    /// Busca em largura a partir do destino; devolve a casa vizinha mais próxima dele.
    static (int, int) Proxima(Mundo m, int x, int y, int dx, int dy)
    {
        const int L = Mundo.Lado; var dist = new int[L * L]; Array.Fill(dist, int.MaxValue);
        var livre = new bool[L * L]; Array.Fill(livre, true); foreach (var q in m.Pecas) if (!q.Anda) livre[q.Cy * L + q.Cx] = false;
        var fila = new Queue<int>(); dist[dy * L + dx] = 0; fila.Enqueue(dy * L + dx);
        while (fila.Count > 0)
        {
            int c = fila.Dequeue(), cx = c % L, cy = c / L; if (cx == x && cy == y) break;
            foreach (var (vx, vy) in vizinhos)
            {
                int nx = cx + vx, ny = cy + vy; if (nx < 0 || ny < 0 || nx >= L || ny >= L) continue;
                int n = ny * L + nx; if (!livre[n] || dist[n] != int.MaxValue) continue;
                if (vx != 0 && vy != 0 && (!livre[cy * L + nx] || !livre[ny * L + cx])) continue;   // não corta quina
                dist[n] = dist[c] + 1; fila.Enqueue(n);
            }
        }
        (int, int) melhor = (x, y); int menor = dist[y * L + x];
        foreach (var (vx, vy) in vizinhos)
        {
            int nx = x + vx, ny = y + vy; if (nx < 0 || ny < 0 || nx >= L || ny >= L || !livre[ny * L + nx]) continue;
            if (vx != 0 && vy != 0 && (!livre[y * L + nx] || !livre[ny * L + x])) continue;
            if (dist[ny * L + nx] < menor) { menor = dist[ny * L + nx]; melhor = (nx, ny); }
        }
        return melhor;
    }

    static int Raiz(int n) { if (n < 2) return n; int r = n, q = (r + 1) / 2; while (q < r) { r = q; q = (r + n / r) / 2; } return r; }
}
