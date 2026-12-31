using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
namespace Cinzas.Core
{
    /// Uma partida é a linha COMECA mais as ordens de cada tick. O mesmo texto serve para a rede, para salvar e para rever.
    public sealed class Partida
    {
        public readonly World W; public readonly int Me; public readonly int[] Nations; public readonly string Inicio; public readonly List<string> Historia = new List<string>(); readonly IBot?[] bots; readonly uint seed; readonly int level;
        /// COMECA9|semente|planeta|nível|nações|humanos|modo|eu. O COMECA8 tinha população máxima de 120. O COMECA7 também, e não tem o modo: vale como Conquista.
        public Partida(string linha)
        {
            var a = linha.Split('|'); Inicio = linha; seed = uint.Parse(a[1]); level = int.Parse(a[3]); Nations = a[4].Split(',').Select(int.Parse).ToArray(); int humans = int.Parse(a[5]), modo = a.Length > 7 ? int.Parse(a[6]) : 0; Me = int.Parse(a[^1]);
            W = MapGen.Create(seed, Nations, int.Parse(a[2]), modo, level); if (a[0] != Marca) W.MaxPop = World.PopAntiga; bots = new IBot?[Nations.Length]; for (int i = humans; i < bots.Length; i++) bots[i] = Robo(i);
        }
        IBot Robo(int lado) => W.Modo == World.Colonias ? new BotColono(lado, seed, level) : new Bot(lado, seed, level);
        /// Muda junto com o mapa ou as regras: partidas salvas antes disso não abrem, em vez de abrir erradas.
        public const string Marca = "COMECA9"; static readonly string[] Antigas = { "COMECA7", "COMECA8" };
        public static string Comeco(uint seed, int planet, int level, int[] nations, int humans, int me, int modo = 0) => $"{Marca}|{seed}|{planet}|{level}|{string.Join(",", nations)}|{humans}|{modo}|{me}";
        public static string Texto(IEnumerable<Command> c) => string.Join(";", c.Select(x => $"{x.Side},{(int)x.Type},{x.Unit},{x.A},{x.B},{x.C}"));
        public static List<Command> Ler(string s)
        {
            var r = new List<Command>(); if (s.Length == 0) return r; foreach (var q in s.Split(';')) { var v = q.Split(','); if (v.Length == 6) r.Add(new Command(int.Parse(v[0]), (Cmd)int.Parse(v[1]), int.Parse(v[2]), int.Parse(v[3]), int.Parse(v[4]), int.Parse(v[5]))); } return r;
        }
        public void Tick(List<Command> cmds) { if (cmds.Count > 0) Historia.Add($"T|{W.Tick}|{Texto(cmds)}"); foreach (var b in bots) if (b != null) cmds.AddRange(b.Think(W)); W.Step(cmds); }
        /// Aplica uma linha do servidor: T (ordens do tick), F (jogador saiu, o computador assume), V (voltou). Verdadeiro se o tempo andou.
        public bool Linha(string l)
        {
            var a = l.Split('|'); if (a[0] == "T") { Tick(Ler(a[2])); return true; }
            if (a[0] == "F" || a[0] == "V") { int s = int.Parse(a[1]); bots[s] = a[0] == "F" ? Robo(s) : null; Historia.Add($"{a[0]}|{s}|{W.Tick}"); } return false;
        }
        public string Salvar() => Inicio + "\n" + string.Join("\n", Historia) + $"\nFIM|{W.Tick}\n";
        public static Partida Carregar(string texto)
        {
            var l = texto.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries); if (!l[0].StartsWith(Marca + "|") && !Antigas.Contains(l[0].Split('|')[0])) throw new InvalidDataException("partida salva em outra versão do mapa"); var p = new Partida(l[0]); int i = 1; int end = int.Parse(l[^1].Split('|')[1]); var none = new List<Command>();
            while (p.W.Tick < end) { while (i < l.Length - 1 && l[i][0] != 'T' && int.Parse(l[i].Split('|')[2]) == p.W.Tick) p.Linha(l[i++]); if (i < l.Length - 1 && l[i][0] == 'T' && int.Parse(l[i].Split('|')[1]) == p.W.Tick) p.Linha(l[i++]); else { none.Clear(); p.Tick(none); } } return p;
        }
    }

    /// Servidor de uma sala para até 4 pessoas. Só repassa ordens em ordem; as regras rodam igual em cada máquina.
    public sealed class Servidor : IDisposable
    {
        public const int Porta = 7777, Max = 4; public const string Versao = "9";
        sealed class C { public TcpClient T = null!; public NetworkStream S = null!; public string Nome = "", Chave = ""; public int Nacao, Lado = -1; public bool Pronto, Vivo = true; public readonly ConcurrentQueue<string> Entra = new ConcurrentQueue<string>(); public readonly BlockingCollection<byte[]> Sai = new BlockingCollection<byte[]>(20000); }
        readonly TcpListener l; readonly List<C> cs = new List<C>(); readonly object trava = new object(); volatile bool fim; readonly Action<string> log; int planeta, bots, nivel = 1, modo; bool jogando; int tick; readonly List<string> hist = new List<string>(); readonly string?[] donos = new string?[Max]; string comeco = ""; readonly Dictionary<int, string> hashes = new Dictionary<int, string>(); int vazio;
        public int PortaReal => ((IPEndPoint)l.LocalEndpoint).Port;
        public int IntervaloMs = 100;
        public Servidor(int porta = Porta, Action<string>? log = null) { this.log = log ?? (_ => { }); l = new TcpListener(IPAddress.Any, porta); l.Start(); new Thread(Aceitar) { IsBackground = true }.Start(); new Thread(Relogio) { IsBackground = true }.Start(); }
        void Aceitar()
        {
            while (!fim) try
            {
                var t = l.AcceptTcpClient(); lock (trava) if (cs.Count >= 12) { t.Close(); continue; } t.NoDelay = true; var c = new C { T = t, S = t.GetStream() }; new Thread(() => Ler(c)) { IsBackground = true }.Start(); new Thread(() => Escrever(c)) { IsBackground = true }.Start(); lock (trava) cs.Add(c);
            }
            catch (Exception) when (fim) { return; } catch (SocketException) { }
        }
        static void Ler(C c) { try { Linhas(c.S, s => { if (c.Entra.Count > 5000) throw new IOException("excesso de mensagens"); c.Entra.Enqueue(s); }); } catch (Exception) { } c.Vivo = false; }
        /// Lê linhas de até 256 KB; mais que isso derruba a conexão.
        internal static void Linhas(Stream s, Action<string> f)
        {
            var b = new byte[8192]; var m = new MemoryStream(); int n; while ((n = s.Read(b, 0, b.Length)) > 0) { int i0 = 0; for (int i = 0; i < n; i++) if (b[i] == 10) { m.Write(b, i0, i - i0); i0 = i + 1; f(Encoding.UTF8.GetString(m.ToArray())); m.SetLength(0); } m.Write(b, i0, n - i0); if (m.Length > 262144) throw new IOException("linha longa demais"); }
        }
        static void Escrever(C c) { try { foreach (var b in c.Sai.GetConsumingEnumerable()) c.S.Write(b, 0, b.Length); } catch (Exception) { c.Vivo = false; } }
        static void Mandar(C c, string s) { if (c.Vivo && !c.Sai.TryAdd(Encoding.UTF8.GetBytes(s + "\n"))) c.Vivo = false; }
        void Todos(string s) { foreach (var c in cs) if (c.Chave != "") Mandar(c, s); }
        static string Limpo(string s) { var r = new string(s.Where(x => char.IsLetterOrDigit(x) || x == ' ' || x == '-' || x == '_').Take(16).ToArray()).Trim(); return r == "" ? "Jogador" : r; }
        void Sala() { var g = cs.Where(c => c.Chave != "" && c.Vivo).ToList(); for (int i = 0; i < g.Count; i++) Mandar(g[i], $"SALA|{i}|{planeta}|{Math.Min(bots, Max - g.Count)}|{nivel}|{string.Join(";", g.Select(c => $"{c.Nome}:{c.Nacao}:{(c.Pronto ? 1 : 0)}"))}|{modo}"); }
        static int Num(string s, int max) => int.TryParse(s, out int v) && v >= 0 && v < max ? v : 0;

        void Relogio()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); long prox = 0; while (!fim)
            {
                long falta = prox - sw.ElapsedMilliseconds; if (falta > 0) Thread.Sleep((int)falta); prox = Math.Max(prox + IntervaloMs, sw.ElapsedMilliseconds - 1000); lock (trava) try { Passo(); } catch (Exception e) { log("erro: " + e.Message); }
            }
        }
        void Passo()
        {
            var ordens = new List<Command>(); bool mudou = false;
            foreach (var c in cs.ToList())
            {
                while (c.Entra.TryDequeue(out var s)) { var a = s.Split('|'); mudou |= Tratar(c, a, ordens); }
                if (c.Vivo) continue; cs.Remove(c); c.Sai.CompleteAdding(); c.T.Close(); mudou = true; if (c.Nome != "") log($"{c.Nome} saiu"); if (jogando && c.Lado >= 0) Anotar($"F|{c.Lado}");
            }
            if (!jogando) { if (mudou) Sala(); var g = cs.Where(c => c.Chave != "").ToList(); if (g.Count > 0 && g.All(c => c.Pronto) && g.Count + bots >= (modo == World.Controle ? 1 : 2)) Comecar(g); return; }
            if (!cs.Exists(c => c.Lado >= 0)) { if (++vazio > 600) { jogando = false; hist.Clear(); hashes.Clear(); tick = 0; bots = 0; log("sala vazia, aberta de novo"); } return; } vazio = 0; // espera um minuto alguém voltar
            Anotar($"T|{tick++}|{Partida.Texto(ordens)}");
        }
        void Anotar(string s) { hist.Add(s); foreach (var c in cs) if (c.Lado >= 0) Mandar(c, s); }
        bool Tratar(C c, string[] a, List<Command> ordens)
        {
            if (a[0] == "OLA" && a.Length >= 4 && c.Chave == "")
            {
                if (a[1] != Versao) { Mandar(c, "NAO|Versões diferentes do jogo"); return false; } string chave = Limpo(a[3]); int lado = jogando ? Array.IndexOf(donos, chave) : -1; if (jogando && (lado < 0 || cs.Exists(x => x.Lado == lado))) { Mandar(c, "NAO|A partida já começou"); return false; }
                if (!jogando && cs.Count(x => x.Chave != "") >= Max) { Mandar(c, "NAO|A sala está cheia"); return false; } c.Nome = Limpo(a[2]); c.Chave = chave; log($"{c.Nome} entrou");
                if (jogando) { Mandar(c, comeco + lado); Mandar(c, $"ATRASO|{tick}"); var b = new StringBuilder(); foreach (var h in hist) { b.Append(h).Append('\n'); if (b.Length > 60000) { c.Sai.TryAdd(Encoding.UTF8.GetBytes(b.ToString())); b.Clear(); } } if (b.Length > 0) c.Sai.TryAdd(Encoding.UTF8.GetBytes(b.ToString())); c.Lado = lado; Anotar($"V|{lado}"); return false; }
                c.Nacao = Enumerable.Range(0, Defs.Nations.Length - 1).First(n => !cs.Exists(x => x != c && x.Chave != "" && x.Nacao == n)); return true;
            }
            if (c.Chave == "") return false;
            if (jogando)
            {
                if (a[0] == "O" && a.Length == 2 && c.Lado >= 0) { foreach (var x in Partida.Ler(a[1]).Take(600)) if (Enum.IsDefined(typeof(Cmd), x.Type)) ordens.Add(new Command(c.Lado, x.Type, x.Unit, x.A, x.B, x.C)); }
                else if (a[0] == "H" && a.Length == 3) { int t = Num(a[1], int.MaxValue); if (!hashes.TryGetValue(t, out var h)) hashes[t] = a[2]; else if (h != a[2]) { log($"dessincronia no tick {t}"); Todos($"DESSINC|{t}"); } }
                else if (a[0] == "FALA" && a.Length >= 2) Todos($"FALA|{c.Nome}|{Frase(a[1])}"); return false;
            }
            bool dono = cs.First(x => x.Chave != "") == c; switch (a[0])
            {
                case "NACAO": { int n = Num(a[1], Defs.Nations.Length - 1); if (!cs.Exists(x => x != c && x.Chave != "" && x.Nacao == n)) c.Nacao = n; return true; }
                case "PRONTO": c.Pronto = a[1] == "1"; return true; case "PLANETA" when dono: planeta = Num(a[1], Defs.Planets.Length); return true; case "BOTS" when dono: bots = Num(a[1], Max); return true; case "NIVEL" when dono: nivel = Num(a[1], 3); return true; case "MODO" when dono: modo = Num(a[1], World.NomesModo.Length); return true;
                case "FALA": Todos($"FALA|{c.Nome}|{Frase(a[1])}"); return false;
            }
            return false;
        }
        static string Frase(string s) => new string(s.Where(x => !char.IsControl(x)).Take(120).ToArray());
        void Comecar(List<C> g)
        {
            var na = g.Select(c => c.Nacao).ToList(); int hum = na.Count; var r = new Random(); while (na.Count < Math.Min(Max, hum + bots)) { var livres = Enumerable.Range(0, Defs.Nations.Length - 1).Where(n => !na.Contains(n)).ToList(); na.Add(livres[r.Next(livres.Count)]); }
            string s = Partida.Comeco((uint)r.Next(1, 100000), planeta, nivel, na.ToArray(), hum, 0, modo); comeco = s.Substring(0, s.LastIndexOf('|') + 1); jogando = true; tick = 0; hist.Clear(); hashes.Clear(); Array.Clear(donos, 0, Max); for (int i = 0; i < g.Count; i++) { g[i].Lado = i; g[i].Pronto = false; donos[i] = g[i].Chave; Mandar(g[i], comeco + i); } log($"partida com {hum} pessoa(s) e {na.Count - hum} do computador");
        }
        public void Dispose() { fim = true; l.Stop(); lock (trava) foreach (var c in cs) c.T.Close(); }
    }

    public sealed class Cliente : IDisposable
    {
        readonly TcpClient t; readonly NetworkStream s; public readonly ConcurrentQueue<string> Chegou = new ConcurrentQueue<string>(); public volatile bool Vivo = true;
        public Cliente(string host, int porta, string nome, string chave, int esperaMs = 4000)
        {
            t = new TcpClient(); if (!t.ConnectAsync(host, porta).Wait(esperaMs)) { t.Close(); throw new IOException("o servidor não respondeu"); } t.NoDelay = true; s = t.GetStream(); new Thread(() => { try { Servidor.Linhas(s, Chegou.Enqueue); } catch (Exception) { } Vivo = false; }) { IsBackground = true }.Start(); Mandar($"OLA|{Servidor.Versao}|{nome}|{chave}");
        }
        public void Mandar(string x) { try { var b = Encoding.UTF8.GetBytes(x + "\n"); s.Write(b, 0, b.Length); } catch (Exception) { Vivo = false; } }
        public void Ordens(List<Command> c) { if (c.Count > 0) Mandar("O|" + Partida.Texto(c)); }
        public void Dispose() { Vivo = false; t.Close(); }
    }
}
