using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Desenho de uma entidade do núcleo. Só lê as regras; nunca as altera.
public partial class Visao : Node3D
{
    public const float M = Terreno.T / World.Tile;
    public Entity E = null!; public World W = null!; public Vector2 De, Para, Desvio, Pos; public float Raio, AlturaTotal, Giro, Voo; public bool Selecionada, Predio, JaVista, NaTela = true; public float Atraso; public string Modelo = "";
    float anda, recuo, tempo, passo, esc = 1, L1, L2, altura, porta, inclina; int dono = -9; Vector2 antes; float? miraYaw; Node3D? corpo, arma, gira, carga, miolo, andaime; readonly List<Node3D> rotores = new(), rodas = new(); readonly List<Perna> pernas = new(); MultiMeshInstance3D? refens; MeshInstance3D anel = null!; Node3D? fogo; char tipo; float comp;
    static readonly Dictionary<int, ShaderMaterial> aneis = new();
    sealed class Perna { public Vector3 Quadril, Casa, Pe, PeDe, PePara; public float T = 1; public int Grupo; public MeshInstance3D A = null!, B = null!; }

    public static readonly Dictionary<K, string> Modelos = new()
    {
        [K.Truck]="atlas8", [K.Ferry]="barco", [K.Airliner]="aviao", [K.Shuttle]="nave", [K.Interceptor]="interceptor",
        [K.HoverBus]="levitador", [K.HoverTank]="sentinela", [K.Aurora]="aurora", [K.VectorBot]="vetor", [K.Atlas]="atlas",
        [K.Worker] = "operario", [K.Scout] = "atlas8", [K.Rifle] = "soldado", [K.Rocket] = "foguete", [K.Sniper] = "atirador", [K.Medic] = "medico", [K.Commando] = "comando", [K.Tank] = "tanque_hd", [K.Artillery] = "caminhao", [K.Apc] = "transporte", [K.Collector] = "coletor", [K.Dog] = "cao", [K.Humanoid] = "humanoide", [K.HeavyBot] = "tita", [K.Spider] = "caminhante", [K.Siege] = "cerco", [K.Gunship] = "heli_hd", [K.Fighter] = "caca", [K.Drone] = "drone", [K.AirLift] = "cargueiro", [K.Patrol] = "lancha", [K.Destroyer] = "destroier", [K.SeaLift] = "balsa",
        [K.Hq] = "bastiao", [K.House] = "alojamento", [K.Depot] = "armazem", [K.Farm] = "plantacao", [K.Barracks] = "quartel", [K.Robotics] = "robotica", [K.Factory] = "forja", [K.Airfield] = "aeroporto", [K.Port] = "porto", [K.Lab] = "laboratorio", [K.Refinery] = "refinaria", [K.ChipFab] = "chips", [K.OilRig] = "petroleo", [K.Wind] = "eolica", [K.Solar] = "solar", [K.Thermal] = "termica", [K.Nuclear] = "nuclear", [K.Wall] = "muro", [K.Gate] = "portao", [K.Turret] = "torre", [K.AntiAir] = "antiaerea", [K.Laser] = "laser", [K.Radar] = "radar", [K.Firewall] = "firewall", [K.Cyber] = "cyber",
        [K.Tree] = "arvore2", [K.StoneMine] = "mina_pedra", [K.IronMine] = "mina_ferro", [K.GoldMine] = "mina_ouro", [K.SiliconMine] = "mina_silicio", [K.GraphiteMine] = "mina_grafite", [K.UraniumMine] = "mina_uranio", [K.OilSpring] = "nascente", [K.Carcass] = "carne", [K.Deer] = "cervo", [K.Boar] = "javali", [K.Wolf] = "lobo", [K.City] = "cidade",
        [K.Colony] = "alojamento", [K.Metropolis] = "bastiao_e1", [K.Road] = "estrada",
    };
    // ---------- cores e bandeiras ----------
    static Color H(int c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
    /// Cores de cada bandeira, da principal à reserva. Se duas nações da mesma partida têm a mesma principal, a segunda usa a próxima cor da própria bandeira.
    static readonly Color[][] paleta = { [H(0x00A048), H(0xFFD800), H(0x1450B4)], [H(0x2850C8), H(0xD02038), H(0xF2F2F2)], [H(0xDE2910), H(0xFFDE00), H(0xDE2910)], [H(0xF4F4F4), H(0xC8102E), H(0xF4F4F4)], [H(0x1E6EF0), H(0xF2F2F2), H(0xED2939)], [H(0xE01030), H(0xF6F6F6), H(0xE01030)], [H(0xF0F4FF), H(0x1454D2), H(0xE0301E)], [H(0x1C3CA0), H(0xD01838), H(0xF2F2F2)], [H(0xAA32FF), H(0x181020), H(0xFF2840)] };
    static readonly Color[] reserva = { H(0xF0B428), H(0x5AC8FA), H(0xFF8C28), H(0x20C8A0) }; static World? corDe; static (Color A, Color B)[] cores = [];
    static (Color A, Color B) Par(World w, int lado)
    {
        if (corDe != w)
        {
            corDe = w; cores = new (Color, Color)[w.P.Length]; var usadas = new List<Color>(); static float Dif(Color a, Color b) => Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B); float Perto(Color c) => usadas.Count == 0 ? 9 : usadas.Min(u => Dif(c, u));
            for (int i = 0; i < w.P.Length; i++) { var pl = paleta[w.P[i].Nation]; var op = i == w.Rebel ? pl.Take(1) : pl.Concat(reserva); var a = op.FirstOrDefault(c => Perto(c) > .68f, op.MaxBy(Perto)); var b = pl.FirstOrDefault(c => Dif(c, a) > .6f, pl[1]); usadas.Add(a); cores[i] = (a, b); }
        }
        return cores[lado];
    }
    public static Color Cor(World w, int lado) => lado < 0 ? new(1, .8f, .35f) : Par(w, lado).A;

    // ---------- eras: a construção muda de cara quando a nação avança ----------
    public static bool Evolui(K k) => k is K.Hq or K.House or K.Depot or K.Farm or K.Barracks or K.Turret or K.Wall or K.Gate || Tropa(k);
    static bool Tropa(K k) => k is K.Worker or K.Rifle or K.Rocket or K.Sniper or K.Medic or K.Commando;
    /// Era que esta construção deve mostrar; os rebeldes vivem de lona e chapa.
    public static int EraDe(World w, Entity e) => !Evolui(e.T) ? 2 : e.Owner < 0 || e.Owner == w.Rebel ? 0 : w.P[e.Owner].Era;
    // tropas: a roupa sem sufixo é a da Indústria; só operário e fuzileiro existem na Sobrevivência; o comando já nasce no Grafeno
    static string ModeloDe(K k, int era) => Tropa(k) ? era == 0 && k is (K.Worker or K.Rifle) || era == 2 && k != K.Commando || era == 3 ? $"{Modelos[k]}_e{era}" : Modelos[k] : !Evolui(k) || era == 2 || k == K.Hq && era == 3 ? Modelos[k] : $"{Modelos[k]}_e{era}";
    public static string Icone(World w, K k, int lado) => ModeloDe(k, lado < 0 || !Evolui(k) ? 2 : lado == w.Rebel ? 0 : w.P[lado].Era);
    /// Lê aos poucos os modelos de todas as eras, um por vez, para a virada não engasgar.
    static Queue<string>? frio; public static void Aquecer() { frio ??= new(Modelos.Keys.Where(Evolui).SelectMany(k => Enumerable.Range(0, 4).Select(e => ModeloDe(k, e))).Concat(["bastiao_e3", "pilar", "pilar_e0", "pilar_e1", "pilar_e3"]).Distinct()); if (frio.TryDequeue(out var m)) { Kit.Model(m); if (Modelos.Any(x => Tropa(x.Key) && m.StartsWith(x.Value))) Kit.Corpo(m); } }
    public int EraVista = 2; float brota = 1, espera = -1; Action? aoTrocar; MeshInstance3D? reator;
    public bool Trocando => espera >= 0;
    static float Alto(K k, int era) => (k, era) switch { (K.Hq, 0) => 5.8f, (K.Hq, 1) => 7.2f, (K.Hq, 3) => 8.5f, (K.House, 1) => 4, (K.House, 3) => 5.4f, (K.Depot, 0) => 2.6f, (K.Depot, 3) => 5, (K.Farm, 0) => 2.2f, (K.Farm, 1) => 3.4f, (K.Farm, 3) => 4.6f, (K.Barracks, 1) => 5.8f, (K.Barracks, 3) => 6.4f, (K.Gate, 3) => 4.9f, _ => 0 };
    /// Troca a aparência depois de uma espera; sem espera (partida carregada, casa revelada agora), na hora.
    public void Evoluir(int era, float demora = 0, Action? ao = null) { if (demora > 0) { espera = demora; aoTrocar = ao; return; } espera = -1; Trocar(era); }
    void Trocar(int era)
    {
        EraVista = era; Modelo = ModeloDe(E.T, era); if (Tropa(E.T)) { Vestir(); return; } if (corpo is MeshInstance3D c) c.Mesh = Kit.Part(Modelo, "base"); if (arma is MeshInstance3D a) a.Mesh = Kit.Part(Modelo, "arma"); if (E.T == K.Gate && gira is MeshInstance3D g) g.Mesh = Kit.Part(Modelo, "gira"); if (E.T == K.Wall) Lances(); Reator(); float h = Alto(E.T, era); AlturaTotal = h > 0 ? h : AlturaBase(); Pintar();
    }
    /// Roupa e arma novas no mesmo esqueleto: a pose e o passo continuam de onde estavam.
    void Vestir()
    {
        molde = Kit.Corpo(Modelo); pele!.Mesh = molde.Mesh; pele.Skin = molde.Skin; foreach (var (n, p) in new[] { (carga, "carga"), (picareta, "picareta"), (machado, "machado"), (malho, "martelo"), (mao, "arma") }) if (n is MeshInstance3D m) m.Mesh = Kit.Part(Modelo, p); Pintar();
    }
    void Reator() { bool q = E.T == K.Hq && EraVista == 3; if (q && reator == null) reator = Kit.Inst("bastiao_e3", "base", miolo!, new(0, .24f, 0)); else if (!q && reator != null) { reator.QueueFree(); miolo!.RemoveChild(reator); reator = null; } }

    public static Visao Criar(World w, Entity e, Node pai)
    {
        var v = new Visao { E = e, W = w, EraVista = EraDe(w, e), Modelo = ModeloDe(e.T, EraDe(w, e)) }; v.De = v.Para = v.Pos = v.antes = new(e.X * M, e.Y * M); v.Giro = e.D.IsUnit || e.D.IsAnimal ? e.Id * 1.3f % Mathf.Tau : 0; pai.AddChild(v); v.Montar(); v.Pintar(); return v;
    }
    ShaderMaterial Anel() { if (!aneis.TryGetValue(E.Owner, out var m)) { aneis[E.Owner] = m = Kit.Shader("anel"); } m.SetShaderParameter("cor", E.Owner < 0 ? new Color(1, .8f, .35f) : Cor(W, E.Owner).Lerp(Colors.White, .25f)); return m; }
    static IEnumerable<MeshInstance3D> Pecas(Node n) => n.GetChildren().SelectMany(Pecas).Concat(n is MeshInstance3D m ? new[] { m } : []);
    /// Cor da nação em todas as peças; refeito quando a unidade é tomada por invasão.
    void Pintar()
    {
        dono = E.Owner; var c = Cor(W, E.Owner).SrgbToLinear(); var d = E.Owner < 0 ? c : Par(W, E.Owner).B.SrgbToLinear(); int nat = E.Owner < 0 ? 0 : W.P[E.Owner].Nation; float pele = Sorte(3); pele *= pele; var q = new Color(c.R, c.G, c.B, nat); var q2 = new Color(d.R, d.G, d.B, pele); if (E.Owner >= 0 && bandeira == null) Hastear();
        foreach (var m in Pecas(this)) if (m != anel && m != rastro) { m.SetInstanceShaderParameter(Kit.Time, q); if (m != bandeira) m.SetInstanceShaderParameter("team2", q2); } if (bandeira != null) bandeira.Visible = E.Owner >= 0; anel.MaterialOverride = Anel();
    }
    MeshInstance3D? bandeira; OmniLight3D? luzCidade;
    /// Número fixo de 0 a 1 para esta unidade: altura, tom de pele, ritmo do passo.
    float Sorte(int k) { uint h = (uint)(E.Id * 2654435761u + k * 40503u); h ^= h >> 13; h *= 1274126177; h ^= h >> 16; return (h & 0xFFFF) / 65535f; }
    void Hastear()
    {
        (Node3D? Pai, Vector3 P, float L, float M)? b = E.T switch
        {
            K.Tank => (corpo, new(-1.15f, 1.35f, -2.35f), .95f, 1.7f), K.Artillery => (corpo, new(-1.0f, 1.5f, 1.0f), .85f, 1.9f), K.Apc => (corpo, new(-1.0f, 1.6f, -2.5f), .9f, 1.5f), K.Siege => (corpo, new(0, .9f, -1.4f), .95f, 1.5f), K.HeavyBot => (corpo, new(-.26f, .55f, -.26f), .42f, .95f), K.Commando => (corpo, new(-.07f, .42f, -.22f), .26f, .62f),
            K.Patrol => (corpo, new(0, 1.0f, -3.4f), .9f, 1.7f), K.Destroyer => (corpo, new(0, 1.3f, -7.1f), 1.7f, 2.9f), K.SeaLift => (corpo, new(1.7f, 3.0f, -4.3f), 1.4f, 2.2f),
            K.Hq => (miolo, new(3.6f, 0, 3.6f), 3.0f, 8.5f), K.Metropolis => (miolo, new(0, 0, 0), 2.4f, 8.5f), K.Barracks or K.Factory or K.Lab or K.Robotics or K.Airfield or K.ChipFab or K.Cyber => (miolo, new(E.D.Size * 1.32f, 0, E.D.Size * 1.32f), 1.9f, 5.6f), K.Depot or K.Port or K.Refinery or K.Nuclear or K.Thermal => (miolo, new(E.D.Size * 1.32f, 0, E.D.Size * 1.32f), 1.6f, 4.6f), K.House or K.Colony => (miolo, new(E.D.Size * 1.28f, 0, E.D.Size * 1.28f), 1.2f, 3.6f), K.Turret => (miolo, new(-1.1f, 0, -1.1f), .9f, 3.6f), _ => null
        };
        if (b is { Pai: not null } q) bandeira = Kit.Bandeira(q.Pai, q.P, q.L, q.M);
    }

    MeshInstance3D No(string p, Vector3 q, Node3D? pai = null) => Kit.Inst(Modelo, p, pai ?? this, q);
    void Montar()
    {
        Predio = !E.D.IsUnit && !E.D.IsAnimal; switch (E.T)
        {
            case K.Worker or K.Rifle or K.Rocket or K.Sniper or K.Medic or K.Commando or K.Humanoid: Gente(E.T == K.Humanoid ? 1.48f : 1.36f); break; case K.HeavyBot: Gente(2.2f); break;
            case K.Dog: Bicho(1.3f, .72f, .30f, .402f, .20f, .40f, .40f); break; case K.Deer: Fera(1.30f, .92f, 1.75f); break; case K.Boar: Fera(1.45f, .66f, 1.15f); break; case K.Wolf: Fera(1.40f, .74f, 1.25f); break;
            case K.Spider: Aranha(2.25f, 1.15f, 2.25f, [-.52f, .52f], .62f, -.22f, 1.85f, 1.65f, .85f, 1.7f); break; case K.Siege: Aranha(2.75f, 1.3f, 2.7f, [-1.04f, 0, 1.04f], 1.07f, -.26f, 2.75f, 2.2f, .95f, 2.5f); break;
            case K.Tank: Carro(1.24f, .06f, [], 0, 0, 2.2f, 3.0f); break; case K.Artillery: Carro(1.3f, -.8f, [1.9f, -.55f, -1.75f], .86f, .55f, 2.3f, 3.4f); break; case K.Apc: Carro(1.72f, .6f, [1.8f, .6f, -.6f, -1.8f], .98f, .52f, 2.2f, 2.8f); break; case K.Scout: Carro(-1, 0, [2.88f, 1.26f, -1.07f, -2.74f], 1.31f, .68f, 1.9f, 2.3f); esc = .62f; break;
            case K.Collector: Voa(2.6f, 1, 1.1f, 3.4f, [(.95f, .24f, .85f), (-.95f, .24f, .85f), (.95f, .24f, -.85f), (-.95f, .24f, -.85f)]); break; case K.Drone: Voa(6.5f, 1.35f, 1.2f, 1.6f, [(.8f, .17f, .72f), (-.8f, .17f, .72f), (.8f, .17f, -.72f), (-.8f, .17f, -.72f)]); break;
            case K.Gunship: Voa(9, 1.05f, 2.4f, 3, [(0, .986f, 0)]); { var c = No("cauda", new(-.174f, .67f, -4.43f), miolo); rodas.Add(c); } break; case K.AirLift: Voa(9.5f, 1.05f, 3, 3, [(2.9f, .75f, .6f), (-2.9f, .75f, .6f), (2.9f, .75f, -1.9f), (-2.9f, .75f, -1.9f)]); break; case K.Fighter: Voa(13, 1.15f, 2.4f, 2, []); break;
            case K.Patrol: Navio(.85f, 1.9f, 1.15f, 2.6f, 3.6f); break; case K.Destroyer: Navio(1.42f, 4.2f, 1.1f, 5.5f, 8); break; case K.SeaLift: Navio(-1, 0, 1.1f, 4.2f, 5); break;
            case K.Truck: Carro(-1, 0, [2.88f, 1.26f, -1.07f, -2.74f], 1.31f, .68f, 2.8f, 3.4f); break;
            case K.Ferry: Navio(-1,0,1,3.3f,2.7f); break;
            case K.Airliner: Voa(12,1,4.5f,3.1f,[]); break;
            case K.Shuttle: Voa(10, 1, 3.7f, 3.1f, [(2.62f, .1f, 1.95f), (-2.62f, .1f, 1.95f), (2.62f, .1f, -1.95f), (-2.62f, .1f, -1.95f)]); break; case K.Interceptor: Voa(10, 1, 3.7f, 3.1f, []); break;
            case K.HoverBus: Carro(-1, 0, [], 0, 1, 2.5f, 2.9f); break; case K.HoverTank: Carro(1.32f, -.25f, [], 0, 1, 2.5f, 2.5f); break;
            case K.Aurora or K.VectorBot: Gente(1.45f); break;
            case K.Atlas: Gente(2.65f); break;
            default: Construcao(); break;
        }
        Scale = Vector3.One * esc; anel = new MeshInstance3D { Mesh = Predio ? new PlaneMesh { Size = Vector2.One * 2 * (Raio + .5f) } : new PlaneMesh { Size = Vector2.One * 2 * (Raio + .35f) }, Visible = false, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(anel); Atualizar(0, 1, null);
    }
    // ---------- corpos com esqueleto ----------
    sealed class Membro { public Node3D A = null!, B = null!; public Node3D? C; public float L1, L2, X, Z, Fase; public int S; } readonly List<Membro> bracos = new(), membros = new(); Node3D? cabeca, mao, malho, picareta, machado; float fase, mirada, ombro, trabalho, quadrilY, poFase; MeshInstance3D? rastro; public static Efeitos? Fx;
    Skeleton3D? esq; Kit.Molde molde = null!; readonly Dictionary<string, int> oi = new(); readonly Transform3D[] ante = new Transform3D[2]; float ritmo = 1, velAnt, arranque, comp2; bool tita;
    void Osso(string n, Transform3D t) => esq!.SetBonePose(oi[n], t);
    Vector3 Junta(string n) => molde.Rest[oi[n]].Origin;
    MeshInstance3D? pele;
    void Encarnar(string f) { molde = Kit.Corpo(f); esq = new Skeleton3D(); for (int i = 0; i < molde.Nomes.Count; i++) { esq.AddBone(molde.Nomes[i]); oi[molde.Nomes[i]] = i; esq.SetBonePose(i, molde.Rest[i]); } AddChild(esq); esq.AddChild(pele = new MeshInstance3D { Mesh = molde.Mesh, Skin = molde.Skin, Skeleton = new NodePath("..") }); fase = Sorte(1); ritmo = .94f + .12f * Sorte(2); }
    void Gente(float s)
    {
        tipo = 'g'; tita = E.T is K.HeavyBot or K.Atlas; bool robo = tita || E.T == K.Humanoid; esc = robo ? s : s * (.955f + .09f * Sorte(4)); altura = .88f; ombro = tita ? .345f : .205f; string f = E.T != K.Humanoid ? Modelo : E.Owner == W.Rebel ? "endo" : new[] { "humanoide", "atleta", "endo" }[E.Id % 3]; Encarnar(f); corpo = new Node3D { Position = new(0, .88f, 0) }; AddChild(corpo);
        if (E.T == K.Worker) { carga = No("carga", default, corpo); picareta = No("picareta", default, corpo); machado = No("machado", default, corpo); malho = No("martelo", default, corpo); } else if (!tita) mao = No("arma", default, corpo); Raio = .57f * s; AlturaTotal = 1.95f * s;
    }
    void Bicho(float s, float alt, float l1, float l2, float x, float zf, float zt)
    {
        tipo = 'b'; esc = s; altura = alt; quadrilY = E.T == K.Dog ? alt : alt - .02f; corpo = new Node3D { Position = new(0, alt, 0) }; AddChild(corpo); No("corpo", default, corpo); foreach (int l in new[] { -1, 1 }) foreach (int f in new[] { 1, -1 }) membros.Add(new() { A = No("coxa", default), B = No("canela", default), S = l, X = x * l, Z = f > 0 ? zf : -zt, L1 = l1, L2 = l2, Fase = l * f > 0 ? 0 : .5f }); Raio = .75f * s; AlturaTotal = (alt + .45f) * s;
    }
    /// Dois ossos de 'de' até 'ate', dobrando para o lado 'dobra'. sinal diz se a frente da peça olha para a dobra.
    static void Dobrar(Membro m, Vector3 de, Vector3 ate, Vector3 dobra, float sinal)
    {
        var v = ate - de; float l = Mathf.Clamp(v.Length(), .05f, m.L1 + m.L2 - .004f); var y = v.Normalized(); var f = (dobra - y * dobra.Dot(y)).Normalized(); float a = (m.L1 * m.L1 - m.L2 * m.L2 + l * l) / (2 * l), h = Mathf.Sqrt(Mathf.Max(0, m.L1 * m.L1 - a * a)); var j = de + y * a + f * h; var fim = de + y * l; m.A.Transform = Peca(de, j, f * sinal); m.B.Transform = Peca(j, fim, f * sinal); if (m.C != null) m.C.Position = fim;
    }
    static Transform3D Peca(Vector3 a, Vector3 b, Vector3 frente) { var y = (b - a).Normalized(); var z = (frente - y * frente.Dot(y)).Normalized(); return new(new Basis(y.Cross(z), y, z), a); }
    /// Passada: o pé fica parado no chão enquanto apoia e só depois balança para a frente.
    static (float Z, float Y, float Giro) Passada(float p, float apoio, float comp, float sobe) { if (p < apoio) { float u = p / apoio; return (Mathf.Lerp(.5f, -.5f, u) * apoio * comp, 0, u < .15f ? -.3f * (1 - u / .15f) : u > .65f ? .75f * (u - .65f) / .35f : 0); } float q = (p - apoio) / (1 - apoio), s = Mathf.SmoothStep(0f, 1f, q); return (Mathf.Lerp(-.5f, .5f, s) * apoio * comp, Mathf.Sin(q * Mathf.Pi) * sobe, Mathf.Lerp(.75f, -.3f, s)); }
    static float Frac(float x) => x - Mathf.Floor(x);
    /// Interpola uma curva dada em pontos iguais entre 0 e 1.
    static float Curva(float q, float[] c) { float x = Mathf.Clamp(q, 0, 1) * (c.Length - 1); int i = Math.Min((int)x, c.Length - 2); float t = x - i, a = c[Math.Max(0, i - 1)], b = c[i], d = c[i + 1], e = c[Math.Min(c.Length - 1, i + 2)]; return .5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t); }
    // o pé no ar, da ponta do pé saindo do chão ao calcanhar tocando: avanço, altura e inclinação, andando e correndo
    static readonly float[] andZ = { -1, -.93f, -.38f, .42f, 1.05f, 1 }, andY = { .0f, .075f, .085f, .035f, .055f, 0 }, andG = { .95f, .85f, .40f, 0, -.28f, -.32f }, corZ = { -1, -1.10f, -.60f, .28f, 1.06f, 1 }, corY = { .02f, .23f, .33f, .22f, .085f, 0 }, corG = { 1.0f, 1.30f, 1.0f, .30f, -.12f, -.16f };
    /// Pé pela fase do passo: no apoio ele não escorrega; toca de calcanhar, assenta e sai pela ponta.
    static (float Z, float Y, float G) Pe(float p, float apoio, float comp, float corre)
    {
        float m = apoio * comp, frente = .53f * m, tras = -.47f * m, z, y, g; if (p < apoio) { float u = p / apoio, ini = Mathf.Lerp(.62f, .50f, corre); z = frente - comp * p; y = 0; g = u < .16f ? Mathf.Lerp(-.32f, -.16f, corre) * (1 - u / .16f) : u > ini ? Mathf.Lerp(.95f, 1.0f, corre) * Mathf.Pow((u - ini) / (1 - ini), 1.5f) : 0; }
        else { float q = (p - apoio) / (1 - apoio), n = Mathf.Lerp(Curva(q, andZ), Curva(q, corZ), corre); z = (frente + tras) / 2 + n * m / 2; y = Mathf.Lerp(Curva(q, andY), Curva(q, corY), corre); g = Mathf.Lerp(Curva(q, andG), Curva(q, corG), corre); }
        if (g > 0) { y += .125f * Mathf.Sin(Mathf.Min(g, 1.2f)) * (p < apoio ? 1 : Mathf.Max(0, 1 - (p - apoio) / (1 - apoio) * 1.6f)); z += .125f * (1 - Mathf.Cos(g)); } else y += .05f * Mathf.Sin(-g); return (z, y, g);
    }
    static (Transform3D A, Transform3D B, Vector3 Fim) Dois(Vector3 de, Vector3 ate, Vector3 dobra, float l1, float l2, float sinal) { var v = ate - de; float l = Mathf.Clamp(v.Length(), .05f, l1 + l2 - .003f); var y = v.Normalized(); var f = (dobra - y * dobra.Dot(y)).Normalized(); float a = (l1 * l1 - l2 * l2 + l * l) / (2 * l), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - a * a)); var j = de + y * a + f * h; var fim = de + y * l; return (Peca(de, j, f * sinal), Peca(j, fim, f * sinal), fim); }
    static Basis Rot(float x, float y, float z) => Basis.FromEuler(new(x, y, z));
    void Andar(float dist, float vel, bool alvo, float dt)
    {
        float v = vel / esc, k = passo, t = tempo, id = E.Id * 1.7f, corre = Mathf.SmoothStep(1.7f, 2.7f, v); comp2 = Mathf.Lerp(comp2, Mathf.Clamp(.72f + v * .46f, .9f, tita ? 1.9f : 2.25f) * ritmo, dt > 0 ? Mathf.Min(1, dt * 6) : 1); float comp = comp2; fase = Frac(fase + dist / (esc * comp)); mirada = Mathf.MoveToward(mirada, alvo || recuo > 0 ? 1 : 0, dt * 5); bool op = E.D.IsWorker; if (tita) corre *= .35f;
        if (dt > 0) { arranque = Mathf.Lerp(arranque, Mathf.Clamp((vel - velAnt) / dt / esc, -5, 5), Mathf.Min(1, dt * 7)); velAnt = vel; } float ap = Mathf.Lerp(.61f, .355f, corre), w = Mathf.Tau * (fase - ap * .5f); // w = 0 no meio do apoio do pé direito
        bool lida = op && k < .25f && (E.Order == Order.Gather && E.Carry < World.CarryMax && E.Cool > 0 || E.Order == Order.Build && E.Cool > 0 || recuo > 0); trabalho = Mathf.MoveToward(trabalho, lida ? 1 : 0, dt * 4); float ciclo = Frac(t * (.95f + .15f * Sorte(5)) + id), golpe = ciclo < .55f ? Mathf.SmoothStep(0f, 1f, ciclo / .55f) : ciclo < .70f ? 1 - Mathf.Pow((ciclo - .55f) / .15f, 2) : 0;
        float par = 1 - k, resp = Mathf.Sin(t * 1.6f + id), peso = Mathf.Clamp(Mathf.Sin(t * (.21f + .1f * Sorte(6)) + id) * 2.2f, -1, 1) * par * (1 - mirada) * (1 - trabalho), lado = Mathf.Cos(w), sobe = Mathf.Cos(2 * w), carregado = op && E.Carry >= 4 ? 1 : 0;
        // quadril: oscila para a perna de apoio, cai do lado do pé no ar, gira com o passo
        float qy = .88f - k * Mathf.Lerp(.020f, .034f, corre) + k * sobe * Mathf.Lerp(.020f, -.026f, corre) - .055f * mirada * par - .06f * trabalho * (1 - golpe) - .010f * Mathf.Abs(peso) - .02f * carregado * k; if (tita) qy -= .015f * par;
        float qx = -lado * k * Mathf.Lerp(.024f, .012f, corre) + peso * .034f, giroQ = Mathf.Sin(w) * k * Mathf.Lerp(.11f, .17f, corre) * (1 - .4f * mirada), cai = -lado * k * Mathf.Lerp(.065f, .05f, corre) - peso * .075f; float tronc = Mathf.Lerp(.035f, .135f, corre) * k + Mathf.Clamp(arranque * .028f, -.13f, .16f) + carregado * .16f; float vira = Mathf.Clamp(-inclina * .07f, -.16f, .16f) * k;
        var quad = new Transform3D(Rot(.35f * tronc + .03f * k, giroQ, cai + vira * .5f), new(qx, qy + .003f * resp * par, 0));
        // tronco: gira ao contrário do quadril e compensa a queda
        float curva = tronc + mirada * par * .09f + trabalho * Mathf.Lerp(.60f, -.10f, golpe) - recuo * recuo * (tita ? .10f : .06f) + resp * .010f * par, giroT = -Mathf.Sin(w) * k * Mathf.Lerp(.10f, .22f, corre) * (mao != null && E.T != K.Medic ? .55f : 1) * (1 - .7f * mirada) - trabalho * Mathf.Lerp(.05f, .38f, golpe); var lomb = new Vector3(0, .11f, 0);
        var tron = new Transform3D(Rot(curva, giroT, lado * k * .030f + peso * .045f + vira), quad * lomb); tron = tron * new Transform3D(Basis.Identity, -lomb); corpo!.Transform = tron; Osso("quadril", quad); Osso("tronco", tron);
        float olha = Mathf.Clamp(Mathf.Sin(t * .37f + id) * 1.6f, -1, 1) * Mathf.Sin(t * .17f + id * 2.3f) * 1.0f * par * (1 - mirada) * (1 - trabalho) + Mathf.Clamp(inclina * .18f, -.35f, .35f) * k; var cb = tron * new Vector3(0, .60f, 0); var bt = tron.Basis.GetRotationQuaternion(); var alvoC = Basis.FromEuler(new(curva * .25f + Mathf.Sin(t * .27f + id) * .06f * par + mirada * .04f, olha, mao != null && E.T != K.Medic ? mirada * .13f : 0)).GetRotationQuaternion(); Osso("cabeca", new(new Basis(bt.Slerp(alvoC, .82f)), cb));
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1; string l = i == 0 ? "E" : "D"; var (z, y, g) = Pe(Frac(fase + (i == 0 ? 0 : .5f)), ap, comp, corre); float zp = (mirada + trabalho) * (s > 0 ? .19f : -.17f) + (s > 0 ? .03f : -.04f) + (peso * s < 0 ? .06f * Mathf.Abs(peso) : 0), larg = tita ? .19f : .118f; float quadX = tita ? .1425f : .095f;
            var pe = new Vector3(s * Mathf.Lerp(larg + .012f * Sorte(7), tita ? .13f : Mathf.Lerp(.070f, .052f, corre), k) + (tita ? 0 : 0), .06f + y * k, Mathf.Lerp(zp, z + tronc * .15f, k)); var (a, b, fim) = Dois(quad * new Vector3(s * quadX, 0, 0), pe, new(s * Mathf.Lerp(.22f, .06f, k), 0, 1), .42f, .42f, 1); Osso("coxa" + l, a); Osso("canela" + l, b); Osso("pe" + l, new(Rot(0, s * Mathf.Lerp(.20f, .07f, k), 0) * Rot(g * k, 0, 0), fim));
        }
        Transform3D arma3 = Transform3D.Identity; float bal = -Mathf.Sin(w), atraso = Mathf.Cos(2 * w + .7f);
        if (mao != null)
        {
            var (p0, r0, p1, r1) = E.T switch { K.Rocket => (new Vector3(-.17f, .47f, .10f), new Vector3(-.42f, .04f, 0), new Vector3(-.17f, .49f, .12f), new Vector3(-curva, 0, 0)), K.Medic => (new Vector3(-.29f, -.07f + Mathf.Abs(bal) * .03f * k, .04f + bal * .11f * k), new Vector3(-curva, 0, 0), new Vector3(-.29f, -.07f, .06f), default), _ => (new Vector3(-.12f, Mathf.Lerp(.20f, .27f, corre * k), .235f), new Vector3(Mathf.Lerp(.34f, -.10f, corre * k), .66f, .10f), new Vector3(-.085f, .485f, .27f), new Vector3(-curva, -giroT, 0)) }; float q = Mathf.SmoothStep(0f, 1f, mirada), solto = k * (1 - .8f * q);
            arma3 = new(Basis.FromEuler(r0.Lerp(r1, q) + new Vector3(atraso * .035f * solto, bal * .07f * solto, bal * .05f * solto)), p0.Lerp(p1, q) + new Vector3(bal * .016f * solto, atraso * .014f * solto + resp * .004f * par, -recuo * recuo * .07f)); mao.Transform = arma3;
        }
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1; string l = i == 0 ? "E" : "D"; var om = new Vector3(ombro * s, .50f + .006f * resp * par, 0); Vector3 h; float o = s < 0 ? bal : -bal; var cot = new Vector3(s * .55f, -.6f, -.55f); // braço contrário à perna
            if (mao != null && E.T != K.Medic) h = arma3 * (s < 0 ? new Vector3(0, -.035f, 0) : E.T == K.Rocket ? new Vector3(0, -.03f, .26f) : new Vector3(.01f, .0f, .33f));
            else if (mao != null && s < 0) h = arma3.Origin;
            else if (tita) h = new Vector3(s * .45f, -.02f + Mathf.Max(0, o) * .05f * k, .13f + o * .20f * k).Lerp(new(s * .37f, .22f, .42f - recuo * recuo * .10f), mirada);
            else
            {
                // andando o braço pende como pêndulo; correndo o cotovelo fecha e a mão vai do quadril ao peito
                var pend = new Vector3(s * (.262f + .01f * resp), -.060f + o * o * .035f + Mathf.Max(0, o) * .05f, .045f + o * .23f); var fech = new Vector3(s * (.215f - .055f * Mathf.Max(0, o)), .135f + o * .125f, .165f + o * .20f); h = new Vector3(s * .262f, -.066f + .004f * resp, .035f + .02f * Sorte(8)).Lerp(pend.Lerp(fech, corre), k); cot = cot.Lerp(new(s * .30f, -.45f, -.85f), corre * k);
                if (trabalho > 0) { float an = Mathf.Lerp(1.80f, -.75f, golpe); var tt = new Transform3D(Basis.FromEuler(new(an - curva * .3f, 0, 0)), new(-.02f, Mathf.Lerp(.14f, .50f, golpe), Mathf.Lerp(.42f, .20f, golpe))); h = h.Lerp(tt * new Vector3(0, s < 0 ? .10f : -.14f, 0), trabalho); if (s < 0) foreach (var f in new[] { picareta, machado, malho }) if (f != null) f.Transform = tt; }
                if (carregado > 0) h = h.Lerp(new(s * .13f, .36f, .17f), .9f); // segura as alças do saco
            }
            var (a, b, _) = Dois(om, h, cot, .28f, .30f, -1); Osso("braco" + l, tron * a); Osso("ante" + l, ante[i] = tron * b);
        }
        if (picareta != null) { var alvoT = trabalho > .15f ? W.Get(E.Target)?.T : null; malho!.Visible = trabalho > .15f && E.Order == Order.Build; machado!.Visible = trabalho > .15f && !malho.Visible && alvoT == K.Tree; picareta.Visible = trabalho > .15f && !malho.Visible && !machado.Visible; }
    }
    /// Queda: os joelhos cedem, os braços abrem e a cabeça tomba. k de 0 a 1.
    public void Caido(float k)
    {
        if (esq == null || tipo != 'g') return; float q = Mathf.SmoothStep(0f, 1f, k), a = Sorte(9), b = Sorte(10); var tron = new Transform3D(Rot(-.12f * q, (a - .5f) * .7f * q, (b - .5f) * .35f * q), new(0, .88f - .03f * q, 0)); corpo!.Transform = tron; Osso("quadril", new(Rot(0, 0, (a - .5f) * .3f * q), tron.Origin)); Osso("tronco", tron); Osso("cabeca", new(tron.Basis * Rot(-.25f * q, (b - .5f) * 1.5f * q, .2f * q), tron * new Vector3(0, .60f, 0)));
        for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; string l = i == 0 ? "E" : "D"; float d = i == 0 ? a : b; float jo = Mathf.Sin(Mathf.Min(1, k * 1.6f) * Mathf.Pi) * .22f + q * d * .24f; var (c, e, f) = Dois(new(s * (tita ? .1425f : .095f), tron.Origin.Y, 0), new(s * (.12f + .14f * d * q), .06f + jo, -.02f + jo * .25f), new(s * .5f * d, 0, 1), .42f, .42f, 1); Osso("coxa" + l, c); Osso("canela" + l, e); Osso("pe" + l, new(Rot(.55f * q, s * .5f * q, 0), f)); var h = new Vector3(s * .27f, .0f, .1f).Lerp(new(s * (.42f + .16f * d), .12f + .50f * d, -.10f), q); var (g, j, _) = Dois(new(ombro * s, .50f, 0), h, new(s * .5f, -.6f, -.4f), .28f, .30f, -1); Osso("braco" + l, tron * g); Osso("ante" + l, tron * j); }
        if (mao != null) { mao.Position = mao.Position.Lerp(new(-.45f, .1f, .12f), Mathf.Min(1, k * .2f)); }
    }
    // ---------- quatro patas ----------
    static readonly string[] pernas4 = { "TE", "FE", "TD", "FD" }; float pastar;
    void Fera(float s, float alt, float topo) { tipo = 'b'; esc = s * (.92f + .16f * Sorte(4)); altura = alt; Encarnar(Modelo); corpo = new Node3D { Position = new(0, alt, 0) }; AddChild(corpo); Raio = .75f * s; AlturaTotal = topo * s; }
    void Correr(float dist, float vel, float dt)
    {
        float v = vel / esc / altura, k = passo, t = tempo, id = E.Id, trote = Mathf.SmoothStep(1.2f, 2.0f, v), galope = Mathf.SmoothStep(4.6f, 6f, v), comp = Mathf.Clamp(.80f + v * .42f, .9f, 3.4f) * altura * ritmo; comp2 = Mathf.Lerp(comp2, comp, dt > 0 ? Mathf.Min(1, dt * 5) : 1); comp = comp2; fase = Frac(fase + dist / (esc * comp)); float w = Mathf.Tau * fase, ap = Mathf.Lerp(Mathf.Lerp(.64f, .46f, trote), .30f, galope);
        bool calmo = E.D.IsAnimal && k < .15f && E.Order == Order.Idle; pastar = Mathf.Lerp(pastar, calmo ? Mathf.SmoothStep(-.1f, .35f, Mathf.Sin(t * .23f + id * 2.1f)) : 0, Mathf.Min(1, dt * 1.6f)); float par = 1 - k, resp = Mathf.Sin(t * 1.9f + id), ataque = Mathf.Sin(Mathf.Min(1, recuo) * Mathf.Pi), abaixa = E.T switch { K.Deer => .10f, _ => .04f };
        var bc = new Transform3D(Rot(pastar * abaixa * 1.6f + Mathf.Sin(w * 2 + .6f) * .022f * k * trote + Mathf.Sin(w) * .13f * galope - ataque * .10f, Mathf.Sin(w) * .035f * k * (1 - trote), Mathf.Sin(w) * .030f * k * (1 - galope) + Mathf.Clamp(-inclina * .06f, -.12f, .12f) * k), new(Mathf.Sin(w) * .014f * k * (1 - trote), altura - .018f * k - pastar * .045f + Mathf.Cos(2 * w + 1f) * .022f * k * Mathf.Lerp(.5f, 1, trote) + Mathf.Sin(w) * .05f * galope + resp * .003f, ataque * .22f)); corpo!.Transform = bc; var o = new Vector3(0, altura, 0); Osso("corpo", bc);
        // pescoço baixa para pastar ou farejar, acompanha o passo; a cabeça fica nivelada
        float pPasto = E.T switch { K.Deer => 1.95f, K.Boar => .42f, _ => .80f }, cPasto = E.T switch { K.Deer => -.55f, K.Boar => .15f, _ => .10f }, olha = Mathf.Clamp(Mathf.Sin(t * .33f + id) * 2, -1, 1) * .55f * par * (1 - pastar), mast = Mathf.Sin(t * 7 + id) * .035f * pastar; float pp = pastar * pPasto + Mathf.Sin(2 * w + .4f) * .045f * k + k * trote * (E.T == K.Deer ? .16f : .22f) + ataque * .35f + resp * .012f;
        var np = new Transform3D(bc.Basis * Rot(pp, olha * .45f, 0), bc * (Junta("pescoco") - o)); Osso("pescoco", np); Osso("cabeca", new(np.Basis * Rot(pastar * cPasto - k * trote * .16f - Mathf.Sin(2 * w + .4f) * .04f * k + mast, olha * .75f, Mathf.Sin(t * .5f + id) * .05f * par), np * (Junta("cabeca") - Junta("pescoco"))));
        var r1 = molde.Rest[oi["rabo"]]; var r2 = molde.Rest[oi["rabo2"]]; float ab = Mathf.Sin(t * (E.T == K.Wolf ? 1.6f : 2.6f) + id) * (E.T == K.Wolf ? .16f : .30f * Mathf.Max(0, Mathf.Sin(t * .7f + id))) + Mathf.Sin(w) * .12f * k; var b1 = bc.Basis * Rot(-k * trote * .35f, ab, 0); var o1 = bc * (r1.Origin - o); Osso("rabo", new(b1 * r1.Basis, o1)); var o2 = o1 + b1 * (r2.Origin - r1.Origin); Osso("rabo2", new(b1 * Rot(-k * trote * .25f, ab * 1.3f, 0) * r2.Basis, o2));
        for (int i = 0; i < 4; i++)
        {
            string l = pernas4[i]; bool fr = l[0] == 'F'; float def = Mathf.Lerp(i switch { 0 => 0, 1 => Mathf.Lerp(.25f, .5f, trote), 2 => .5f, _ => Mathf.Lerp(.75f, 1f, trote) }, i switch { 0 => 0, 1 => .5f, 2 => .1f, _ => .6f }, galope), p = Frac(fase + def), m = ap * comp, z, y, dob; Vector3 q0 = Junta("a" + l), q1 = Junta("b" + l), q2 = Junta("c" + l); var chao = new Vector3(q2.X, 0, 0); chao.Z = Pe0(l);
            if (p < ap) { z = m * .5f - comp * p; y = 0; dob = Mathf.Max(0, p / ap - .72f) / .28f * .35f; } else { float u = (p - ap) / (1 - ap), e = Mathf.SmoothStep(0f, 1f, u); z = Mathf.Lerp(-.5f, .5f, e) * m + Mathf.Sin(u * Mathf.Pi) * -.04f; y = Mathf.Sin(Mathf.Pow(u, .8f) * Mathf.Pi) * altura * Mathf.Lerp(.11f, .20f, Mathf.Max(trote, galope)); dob = Mathf.Sin(Mathf.Pow(u, .7f) * Mathf.Pi) * (fr ? 1.25f : .75f) + .35f * (1 - e) * (1 - u); }
            float troca = Mathf.Max(0, Mathf.Sin(t * .4f + id + i * 1.7f) - .93f) * 5 * par; var pe = chao + new Vector3(0, y * k + troca * .05f, z * k + (fr ? pastar * .10f * (l[1] == 'E' ? 1 : -1) : 0)); var c0 = chao - q2; float phi = dob * k + troca * .5f + z * k * (fr ? .55f : .35f) / altura; var jc = pe - Rot(phi, 0, 0) * c0; // canela tomba para trás quando o casco sai do chão
            var de = bc * (q0 - o); var (a, b, fim) = Dois(de, jc, new(0, 0, fr ? -1 : 1), (q1 - q0).Length(), (q2 - q1).Length(), fr ? -1 : 1); Osso("a" + l, a); Osso("b" + l, b); Osso("c" + l, Peca(fim, fim + (pe - jc), new(0, 0, 1)));
        }
    }
    float Pe0(string l) { var c = molde.Rest[oi["c" + l]]; return c.Origin.Z + c.Basis.Y.Z * (c.Origin.Y / Mathf.Max(.2f, -c.Basis.Y.Y)); }
    void Trotar(float dist, float vel, float dt)
    {
        if (esq != null) { Correr(dist, vel, dt); return; }
        float k = passo, comp = Mathf.Clamp(.55f + vel / esc * .30f, .7f, 2.1f) * altura / .8f, id = E.Id; fase = Frac(fase + dist / (esc * comp)); float w = Mathf.Tau * fase, corre = Mathf.Clamp(vel / esc / 5, 0, 1);
        corpo!.Position = new(Mathf.Sin(tempo * .4f + id) * .012f * (1 - k), altura - .03f * k + Mathf.Cos(2 * w + 1) * .022f * k + Mathf.Sin(tempo * 1.7f + id) * .005f, recuo * .28f); corpo.Rotation = new(Mathf.Sin(2 * w) * .05f * k * corre - recuo * .15f, 0, Mathf.Sin(w) * .02f * k - Mathf.Clamp(inclina * .06f, -.12f, .12f) * k); var bc = corpo.Transform;
        foreach (var m in membros) { var (z, y, _) = Passada(Frac(fase + m.Fase), .5f, comp, .20f * altura); Dobrar(m, bc * new Vector3(m.X, quadrilY - altura, m.Z), new(m.X * 1.05f, .03f + y * k, m.Z - .02f + z * k), new(0, 0, -1), -1); }
    }
    void Carro(float yArma, float zArma, float[] zs, float x, float raioRoda, float raio, float alt) { tipo = 'c'; comp = raioRoda; corpo = No("corpo", default); if (yArma > 0) { arma = No("arma", new(0, yArma, zArma), corpo); arma.RotationOrder = EulerOrder.Yxz; altura = zArma; } foreach (float z in zs) if (x == 0) rodas.Add(No("roda", new(0, raioRoda, z))); else foreach (int i in new[] { -1, 1 }) rodas.Add(No("roda", new(x * i, raioRoda, z))); Raio = raio; AlturaTotal = alt; }
    void Voa(float voo, float s, float raio, float alt, (float X, float Y, float Z)[] rs) { tipo = 'v'; Voo = voo; Raio = raio; AlturaTotal = alt; miolo = new Node3D { Scale = Vector3.One * s, Position = new(0, voo, 0) }; AddChild(miolo); corpo = No("corpo", default, miolo); if (E.T == K.Collector) carga = No("carga", default, miolo); foreach (var (x, y, z) in rs) rotores.Add(No("rotor", new(x, y, z), miolo)); }
    void Navio(float y, float z, float s, float raio, float alt) { tipo = 'n'; esc = s; corpo = new Node3D(); AddChild(corpo); No("corpo", default, corpo); if (y > 0) { arma = No("arma", new(0, y, z), corpo); altura = z; } Raio = raio; AlturaTotal = alt; float c = E.T switch { K.Patrol => 3.4f, K.Destroyer => 7, _ => 5.4f }, l = E.T == K.Patrol ? 2.2f : E.T == K.Destroyer ? 3.4f : 4; rastro = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(l * 2.6f, c * 4.2f) }, Position = new(0, .06f, -c * 1.05f), Rotation = new(0, Mathf.Pi, 0), MaterialOverride = Espuma(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(rastro); }
    static ShaderMaterial? espuma; static ShaderMaterial Espuma() { if (espuma == null) { espuma = Kit.Shader("rastro"); espuma.SetShaderParameter("noise_t", Kit.Tex("ruido")); espuma.RenderPriority = 2; } return espuma; }
    void Aranha(float alt, float l1, float l2, float[] zs, float qx, float qy, float px, float pz, float s, float raio)
    {
        tipo = 'a'; L1 = l1 * s; L2 = l2 * s; comp = s; altura = alt * s; Raio = raio; AlturaTotal = alt + 1.2f; corpo = new Node3D { Position = new(0, altura, 0), Scale = Vector3.One * s }; AddChild(corpo); No("corpo", default, corpo); arma = No("arma", default, corpo); int k = 0;
        foreach (float z in zs) foreach (int x in new[] { -1, 1 }) { var p = new Perna { Quadril = new(qx * x * s, altura + qy * s, z * s), Casa = new(px * x * s, 0, (zs.Length == 3 ? z / 1.04f * pz : Mathf.Sign(z) * pz) * s), Grupo = zs.Length == 3 ? (k % 2 ^ (k / 2 % 2)) : (x * z > 0 ? 0 : 1) }; k++; p.A = No("coxa", default); p.B = No("canela", default); p.A.TopLevel = p.B.TopLevel = true; pernas.Add(p); }
    }
    float AlturaBase() => E.T switch { K.Hq => 5.2f, K.House or K.Colony => 3, K.Metropolis => 5.5f, K.Depot => 4, K.Farm => 2.6f, K.Barracks => 5, K.Robotics => 5.5f, K.Factory => 4.6f, K.Airfield => 7, K.Port => 7, K.Lab => 5.5f, K.Refinery => 7, K.ChipFab => 5.5f, K.OilRig => 5, K.Wind => 12, K.Solar => 2, K.Thermal => 9.5f, K.Nuclear => 9, K.Wall => 3, K.Gate => 4, K.Turret => 3.4f, K.AntiAir => 3, K.Laser => 4.6f, K.Radar => 7, K.Firewall => 5.6f, K.Cyber => 8, K.City => 6.5f, K.Carcass => 1, _ => 1.2f };
    void Construcao()
    {
        if (E.T == K.Road) { Estrada(); return; } tipo = 'p'; Raio = E.D.Size * 1.45f; miolo = new Node3D(); AddChild(miolo); string b = E.T switch { K.OilSpring or K.Carcass => "mina", K.Wall or K.Metropolis => "", _ => "base" }; if (E.T == K.Metropolis) Metropole(); if (b != "") corpo = No(b, E.T is K.Hq or K.Factory ? new(0, .24f, 0) : default, miolo); // o pátio fica acima das ondas do chão
        Reator(); AlturaTotal = Alto(E.T, EraVista) is > 0 and var alt ? alt : AlturaBase();
        (string P, Vector3 Q)? g = E.T switch { K.OilRig => ("gira", new(0, 3.4f, 0)), K.Cyber => ("gira", new(0, 6.4f, -.8f)), K.Port => ("gira", new(2.45f, 4.35f, 2.8f)), K.Wind => ("gira", new(0, 9.1f, .55f)), K.Radar => ("gira", new(0, 3.9f, 0)), K.Firewall => ("gira", new(0, 4.8f, -.7f)), K.Gate => ("gira", default), _ => null }; if (g is { } q) gira = No(q.P, q.Q, miolo); if (E.T == K.Robotics) foreach (var r in Bracos) { var n = No("gira", new(r.X, 0, -r.Y), miolo); n.Rotation = new(0, r.A, 0); n.Scale = Vector3.One * r.S; guindaste.Add(n); }
        float ya = E.T switch { K.Turret => 1.95f, K.AntiAir => 1.3f, K.Laser => 3.1f, _ => 0 }; if (ya > 0) { arma = No("arma", new(0, ya, 0), miolo); arma.RotationOrder = EulerOrder.Yxz; }
        if (E.T is K.Hq) Lampada(new(0, 3, 5), new(1, .75f, .45f), 4, 13); if (E.T == K.City) { Lampada(new(0, 3.5f, 2), new(1, .35f, .2f), 5, 13); if (W.Modo != World.Controle) Refens(); } if (E.T == K.Carcass) Giro = E.Id * 1.7f; if (!E.Done) Obra();
    }
    void Obra()
    {
        andaime = new Node3D(); AddChild(andaime); float h = E.D.Size * Terreno.T / 2 - .5f; int n = Math.Max(1, (int)(AlturaTotal / 1.9f)); for (int i = 0; i < Math.Min(3, n); i++) foreach (var (x, z) in E.D.Size == 1 ? new[] { (0f, 0f) } : new[] { (-h, -h), (h, -h), (-h, h), (h, h) }) { var a = Kit.Inst("andaime", "base", andaime, new(x, i * 1.8f, z)); if (E.D.Size == 1) a.Scale = new(1.9f, 1, 1.9f); }
    }
    /// O muro se molda aos vizinhos: pilar nas pontas e quinas, lances inteiros nas retas.
    public void Vizinhos(Func<int, int, bool> muro)
    {
        if (E.T is not (K.Wall or K.Gate)) return; bool n = muro(E.Cx, E.Cy - 1), s = muro(E.Cx, E.Cy + 1), l = muro(E.Cx + 1, E.Cy), o = muro(E.Cx - 1, E.Cy); if (E.T == K.Gate) { Giro = n || s ? Mathf.Pi / 2 : 0; return; }
        viz = (n, s, l, o); Lances();
    }
    (bool N, bool S, bool L, bool O) viz;
    void Lances()
    {
        var (n, s, l, o) = viz;
        foreach (var c in miolo!.GetChildren()) { miolo.RemoveChild(c); c.QueueFree(); } void Lance(float x, float z, float yaw, float k = .5f) { var m = Kit.Inst(Modelo, "base", miolo, new(x, 0, z)); m.Rotation = new(0, yaw, 0); m.Scale = new(k, 1, 1); }
        if (l && o) Lance(0, 0, 0, 1); else { if (l) Lance(.75f, 0, 0); if (o) Lance(-.75f, 0, 0); } if (n && s) Lance(0, 0, Mathf.Pi / 2, 1); else { if (s) Lance(0, .75f, Mathf.Pi / 2); if (n) Lance(0, -.75f, Mathf.Pi / 2); } if (!(l && o && !n && !s) && !(n && s && !l && !o)) Kit.Inst(Modelo.Replace("muro", "pilar"), "base", miolo); Pintar();
    }
    void Lampada(Vector3 p, Color c, float e, float r) => AddChild(new OmniLight3D { Position = p, LightColor = c, LightEnergy = e, OmniRange = r });
    void Refens()
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Kit.Corpo("refem").Mesh, InstanceCount = World.Hostages }; var g = new RandomNumberGenerator { Seed = (ulong)E.Id };
        for (int i = 0; i < World.Hostages; i++) mm.SetInstanceTransform(i, new(Basis.FromEuler(new(0, g.Randf() * 6.3f, 0)).Scaled(Vector3.One * 1.2f), new(-3.4f + i % 5 * 1.25f + g.RandfRange(-.3f, .3f), .18f, .6f + i / 5 * 1.0f + g.RandfRange(-.25f, .25f)))); AddChild(refens = new() { Multimesh = mm });
    }

    public Vector3 Centro => GlobalPosition + Vector3.Up * (Voo > 0 ? Voo + .4f : Predio ? Mathf.Min(AlturaTotal * .35f, 3) : AlturaTotal * .55f);
    public Vector3 Topo => Position + Vector3.Up * ((Voo > 0 ? Voo + 1 : 0) + AlturaTotal);
    public Vector3 Boca()
    {
        int l = (int)(tempo * 7) % 2 == 0 ? 1 : -1; if (tipo == 'v') return miolo!.ToGlobal(E.T == K.Interceptor ? new(1.45f * l, -.1f, 2.5f) : new(E.T == K.Drone ? 0 : 1.2f * l, -.25f, .9f)); if (mao != null) return mao.ToGlobal(E.T switch { K.Rocket => new(0, .1f, .72f), K.Sniper => new(0, .045f, 1.14f), _ => new(0, .045f, .73f) }); if (tita) return ToGlobal(ante[l > 0 ? 1 : 0] * new Vector3(0, .74f, 0)); if (arma == null) return tipo is 'g' or 'b' ? corpo!.ToGlobal(new(0, .2f, .6f)) : Centro;
        return arma.ToGlobal(E.T switch { K.Tank => new(0, .48f, 4), K.HoverTank => new(.42f * l, .36f, 3.2f), K.Artillery => new(0, 1.05f, 3.45f), K.Apc => new(0, .38f, 1.5f), K.Spider => new(.86f * l, .2f, 1.35f), K.Siege => new(0, .94f, 4), K.Patrol => new(.14f * l, .45f, 1.3f), K.Destroyer => new(.25f * l, .85f, 2.9f), K.Turret => new(.22f * l, .66f, 1.9f), K.AntiAir => new(.95f * l, 1.4f, 1.1f), K.Laser => new(0, .8f, 2.4f), _ => new(0, .5f, 1) });
    }
    int hpAntes = -1; /// Quanto de vida mudou desde o último tick (negativo = dano).
    public int Mudou() { int h = Math.Max(0, E.Hp), q = hpAntes < 0 || !E.Done ? 0 : h - hpAntes; hpAntes = h; return q; } public int Restava => Math.Max(0, hpAntes);
    public void Tick() { De = Para; Para = new(E.X * M, E.Y * M); if (De.DistanceTo(Para) > 8) De = Pos = antes = Para; }
    public void Recuar() => recuo = 1;
    static float Vira(float a, float b, float t) => a + Mathf.Wrap(b - a, -Mathf.Pi, Mathf.Pi) * Mathf.Clamp(t, 0, 1);

    /// Dentro do que a câmera mostra, com folga para a sombra e a barra de vida.
    public bool Aparece(Plane[] pl) { float r = Raio + AlturaTotal + 6; var c = new Vector3(Pos.X, Voo + AlturaTotal * .5f, Pos.Y); foreach (var q in pl) if (q.DistanceTo(c) > r) return false; return true; }
    public void Atualizar(float dt, float a, Vector2? alvo)
    {
        tempo += dt; if (espera >= 0 && (espera -= dt) < 0) { Trocar(EraDe(W, E)); brota = 0; aoTrocar?.Invoke(); aoTrocar = null; } if (dono != E.Owner && dono != -9) Pintar(); recuo = Mathf.Max(0, recuo - dt * 6); if (!Predio) { var bruto = De.Lerp(Para, a) + Desvio; if (tipo is 'g' or 'b' && dt > 0 && bruto.DistanceTo(Pos) < 6) Pos = Pos.Lerp(bruto, 1 - Mathf.Exp(-dt * 8)); else Pos = bruto; } // curva suave em vez de quinas no caminho
        var d = Pos - antes; antes = Pos; float vel = dt > 0 ? d.Length() / dt : 0; passo = Mathf.Lerp(passo, Mathf.Clamp(vel / 3.2f, 0, 1), Mathf.Min(1, dt * 10)); anda += d.Length(); Position = tipo == 'v' ? new(Pos.X, Mathf.Max(0, Terreno.Altura(Pos.X, Pos.Y)), Pos.Y) : tipo == 'n' ? new(Pos.X, Terreno.Nivel + .05f + Mathf.Sin(tempo * 1.1f + E.Id) * .07f, Pos.Y) : Terreno.Chao(Pos.X, Pos.Y);
        if (E.T == K.Port) Position = Position with { Y = .05f };
        if (!Predio)
        {
            float? mira = alvo is { } q ? Mathf.Atan2(q.X - Pos.X, q.Y - Pos.Y) : null, rumo = vel > .5f ? Mathf.Atan2(d.X, d.Y) : null; bool torre = arma != null; float rapido = tipo switch { 'c' => 5f, 'n' => 1.8f, 'v' => 4, _ => 6.5f }, g0 = Giro;
            var quer = torre ? rumo : mira ?? rumo; if (quer is { } w) Giro = Vira(Giro, w, dt * rapido); if (dt > 0) inclina = Mathf.Lerp(inclina, Mathf.Clamp(Mathf.Wrap(Giro - g0, -Mathf.Pi, Mathf.Pi) / dt, -2, 2), Mathf.Min(1, dt * 4));
            if (torre) { miraYaw = Vira(miraYaw ?? Giro, mira ?? Giro, dt * 6); arma!.Rotation = new(E.T == K.Artillery ? -.05f - (mira != null ? .1f : 0) : 0, miraYaw.Value - Giro, 0); if (tipo != 'a') arma.Position = arma.Position with { Z = altura - recuo * recuo * (E.T is K.Artillery or K.Tank or K.Destroyer ? .4f : .1f) }; else arma.Position = new(0, 0, -recuo * recuo * .25f); }
        }
        else if (arma != null) { if (alvo is { } q) miraYaw = Mathf.Atan2(q.X - Pos.X, q.Y - Pos.Y); arma.Rotation = new(E.T == K.AntiAir && alvo != null ? -.35f : 0, Vira(arma.Rotation.Y, miraYaw ?? Mathf.Sin(tempo * .3f + E.Id) * 1.5f, dt * (miraYaw != null ? 7 : 1)), 0); if (alvo == null && dt > 0) miraYaw = null; }
        Rotation = new(0, Giro, 0); switch (tipo)
        {
            case 'g': Andar(d.Length(), vel, alvo != null, dt); break;
            case 'b': Trotar(d.Length(), vel, dt); break;
            case 'c': if (passo > .5f && Visible && Fx != null && (poFase += dt) > .22f) { poFase = 0; Fx.Poeira(GlobalPosition - GlobalBasis.Z * Raio * .8f, E.T == K.Scout ? .35f : .6f); } foreach (var r in rodas) r.Rotation = new(anda / comp / esc, 0, 0); corpo!.Position = new(0, Mathf.Sin(tempo * 31 + E.Id) * (passo < .1f ? .0025f : .006f) + Mathf.Sin(anda * 1.1f) * .02f * passo, 0); corpo.Rotation = new(-recuo * recuo * (E.T is K.Tank or K.Artillery ? .06f : .02f) + Mathf.Sin(anda * 1.3f) * .014f * passo, 0, E.T == K.Scout ? inclina * .05f : Mathf.Sin(anda * .9f + 1) * .016f * passo + inclina * .02f); if (E.T is K.HoverBus or K.HoverTank) corpo.Position = new(0, .1f + Mathf.Sin(tempo * 1.7f + E.Id) * .06f, 0); break; // motor vibra, suspensão balança
            case 'n': corpo!.Rotation = new(-passo * .035f + Mathf.Sin(tempo * .9f + E.Id) * (.014f + .012f * passo), 0, Mathf.Sin(tempo * .6f + E.Id * 2) * .028f + inclina * .06f); rastro?.SetInstanceShaderParameter("forca", passo); break;
            case 'v':
            {
                bool baixo = E.T == K.Collector && passo < .2f && E.Order is Order.Gather or Order.Build; float y = Voo - (baixo ? .7f : 0) + Mathf.Sin(tempo * 1.7f + E.Id) * .14f; if (E.T == K.Fighter && passo < .4f) { miolo!.Position = miolo.Position.Lerp(new Vector3(Mathf.Sin(tempo * 1.1f + E.Id) * 7, Voo, Mathf.Cos(tempo * 1.1f + E.Id) * 7), Mathf.Min(1, dt * 1.5f)); miolo.Rotation = new(0, Vira(miolo.Rotation.Y, tempo * 1.1f + E.Id + Mathf.Pi / 2 - Giro, dt * 2), .5f); break; } // caça circula em vez de parar no ar
                var alvoP = new Vector3(0, y, 0); miolo!.Position = dt == 0 ? alvoP : miolo.Position.Lerp(alvoP, Mathf.Min(1, dt * 3)); float inc = E.T switch { K.Fighter => .04f, K.AirLift => .07f, _ => .2f }; miolo.Rotation = new(Mathf.LerpAngle(miolo.Rotation.X, passo * inc, Mathf.Min(1, dt * 4)), Mathf.LerpAngle(miolo.Rotation.Y, 0, Mathf.Min(1, dt * 4)), Mathf.LerpAngle(miolo.Rotation.Z, -inclina * (E.T == K.Fighter ? .5f : .14f), Mathf.Min(1, dt * 4))); foreach (var r in rotores) r.RotateY(dt * (E.T == K.Gunship ? 26 : 38)); foreach (var r in rodas) r.RotateX(dt * 40); break;
            }
            case 'a': Pernas(dt, vel, d); break;
            case 'p': PredioVivo(dt); break;
        }
        if (carga != null) carga.Visible = E.Carry >= 4; anel.Visible = Selecionada; if (Selecionada) anel.GlobalPosition = (Voo > 0 ? new(Position.X, Terreno.Altura(Position.X, Position.Z), Position.Z) : Position) + Vector3.Up * .16f;
    }
    /// De onde sai fumaça, na medida dos modelos do Blender (x, y, z), o tipo de sopro e o tamanho. As chaminés vêm da saída CHAMINES de Art/predios_hd.py.
    static (float X, float Y, float Z, int Tipo, float S)[] Fumo(K k, int era) => (k, era) switch
    {
        (K.Hq, 0) => [(-1.2f, -2.6f, 1.1f, 2, 1.2f)], (K.Hq, 1) => [(4.6f, 4.2f, 6.9f, 0, 1), (6, 4.2f, 5.9f, 0, .85f)], (K.House, 0) => [(-.55f, -1.35f, .6f, 2, .8f)], (K.House, 1) => [(.5f, 2, 5.1f, 2, 1)], (K.Depot, 1) => [(1.95f, 2.1f, 4.3f, 2, 1)], (K.Farm, 1) => [(4.1f, 3.9f, 3.8f, 2, .9f)],
        (K.Barracks, 1) => [(-3.6f, 3.4f, 5.7f, 0, .6f)], (K.Thermal, _) => [(3.1f, 2.8f, 6.8f, 0, .9f), (3.1f, .5f, 6.8f, 0, .9f)], (K.Nuclear, _) => [(-3.4f, 3.2f, 6.7f, 1, 1.5f), (1.2f, 3.6f, 6.7f, 1, 1.5f)], (K.Refinery, _) => [(2.3f, 1.1f, 6.7f, 1, .6f)], (K.OilRig, _) => [(2.3f, 2.3f, 4.6f, 3, 1)],
        (K.Robotics, _) => [(-1.8f, -2.9f, 1.3f, 4, 1), (.2f, -2.9f, 1.3f, 4, 1)], (K.Factory, _) => [(-1.2f, -1.6f, 1.6f, 4, 1.2f), (1.4f, -1.2f, 1.2f, 4, 1.2f)], _ => []
    };
    List<CpuParticles3D>? sopros; int soproEra = -1; float labuta; readonly List<Node3D> guindaste = new();
    /// Braços da robótica: x, y, ângulo e tamanho, como em Art/predios_hd.py.
    static readonly (float X, float Y, float A, float S)[] Bracos = [(-1.8f, -2, 0, 1), (.3f, -2, -.3f, 1), (3.3f, -3, Mathf.Pi * 1.5f, 1.25f)];
    public static bool SemSopro; public bool Soprando => sopros != null && sopros.Exists(s => s.Emitting); public float Gesto => guindaste.Count > 0 ? guindaste[0].Rotation.Y : gira?.Position.Z ?? 0;
    /// Fumaça só onde há trabalho: a termelétrica precisa de óleo; quartel e fábricas, de alguém em produção.
    void Soprar(bool on)
    {
        bool trabalha = on && E.T switch { K.Barracks or K.Factory or K.Robotics => E.Queue.Count > 0, K.Thermal => E.Amount > 0, _ => true } && !Jogo.Leve && !SemSopro;
        if (soproEra != EraVista) { soproEra = EraVista; sopros?.ForEach(s => s.QueueFree()); sopros = null; }
        if (sopros == null && trabalha && Fumo(E.T, EraVista) is { Length: > 0 } f) sopros = f.Select(q => Efeitos.Sopro(miolo!, new(q.X, q.Z, -q.Y), q.Tipo, q.S)).ToList();
        if (sopros != null) foreach (var s in sopros) { if (s.Emitting != trabalha) s.Emitting = trabalha; if (s.Visible != NaTela) s.Visible = NaTela; }
    }
    void PredioVivo(float dt)
    {
        if (brota < 1) { brota = Mathf.Min(1, brota + dt / .7f); float k = 1 - Mathf.Pow(1 - brota, 3) * Mathf.Cos(brota * 9); miolo!.Scale = new(1, Mathf.Max(.05f, k), 1); }
        if (andaime != null) { float k = E.Built / 1000f; miolo!.Position = new(0, -(1 - k) * AlturaTotal * .92f, 0); if (E.Done) { andaime.QueueFree(); andaime = null; miolo.Position = default; } }
        bool on = E.Done && (E.Owner < 0 || E.D.Energy >= 0 || W.P[E.Owner].Eff >= 60); if (gira != null && E.Done) switch (E.T) { case K.Radar: if (on) gira.RotateY(dt * .8f); break; case K.Cyber: if (on) gira.RotateY(dt * .9f); break; case K.Firewall: if (on) gira.RotateY(dt * 1.6f); break; case K.Wind: gira.RotateZ(-dt * (.6f + W.Wind * .16f)); break; case K.OilRig: gira.Rotation = new(Mathf.Sin(tempo * 1.8f) * .2f * (on ? 1 : 0), 0, 0); break; case K.Gate: { bool perto = W.Units.Exists(u => u.Owner == E.Owner && u.Inside == 0 && Math.Abs(u.X - E.X) + Math.Abs(u.Y - E.Y) < 3500); porta = Mathf.Lerp(porta, perto ? 1 : 0, Mathf.Min(1, dt * 5)); gira.Position = new(0, -porta * 2.8f, 0); break; } }
        if (E.D.IsBuilding) Soprar(on); if (E.Done && on) labuta += dt * (E.Queue.Count > 0 ? 1 : E.T == K.Port ? .3f : 0);
        for (int i = 0; i < guindaste.Count; i++) guindaste[i].Rotation = new(0, Bracos[i].A + Mathf.Sin(labuta * 1.5f + i * 2.1f) * .6f, 0); if (E.T == K.Port && gira != null) gira.Position = new(2.45f, 4.35f, 2.5f + 1.4f * Mathf.Sin(labuta * .7f));
        if (E.Doom != 0) { float s = 1 - .05f * Mathf.Abs(Mathf.Sin(tempo * 14)); Scale = new(s, s, s); } if (refens != null) refens.Multimesh.VisibleInstanceCount = E.Amount; if (E.T == K.City && W.Modo == World.Controle) { luzCidade ??= GetChildren().OfType<OmniLight3D>().First(); int nv = Math.Clamp(E.Amount, 0, 3); luzCidade.LightColor = nv == 0 ? new(.35f, 1, .6f) : new(1, .5f - .14f * nv, .12f); luzCidade.LightEnergy = nv == 0 ? 4 : 5 + 3 * nv + Mathf.Sin(tempo * (2 + 2 * nv)) * nv; luzCidade.OmniRange = 16; }
        if (E.D.IsBuilding && E.Done && E.D.Size > 1) { bool arde = E.Hp < E.D.Hp * .55f; if (arde && fogo == null) fogo = Efeitos.Incendio(this, new(E.D.Size * .4f, AlturaTotal * .4f, -.6f), .6f + E.D.Size * .15f, true); else if (!arde && fogo != null) { fogo.QueueFree(); fogo = null; } }
    }
    void Pernas(float dt, float vel, Vector2 d)
    {
        var mundo = new Transform3D(new Basis(Vector3.Up, Giro), Position); bool g0 = pernas.Exists(p => p.Grupo == 0 && p.T < 1), g1 = pernas.Exists(p => p.Grupo == 1 && p.T < 1); var frente = dt > 0 ? new Vector3(d.X, 0, d.Y) / dt : default;
        foreach (var p in pernas)
        {
            var casa = mundo * p.Casa; casa.Y = Terreno.Altura(casa.X, casa.Z); if (dt == 0 || p.Pe.DistanceTo(casa) > 6) { p.Pe = casa; p.T = 1; }
            if (p.T >= 1 && !(p.Grupo == 0 ? g1 : g0) && p.Pe.DistanceTo(casa) > (vel > .5f ? .55f : .3f) * comp) { p.T = 0; p.PeDe = p.Pe; if (p.Grupo == 0) g0 = true; else g1 = true; }
            if (p.T < 1) { p.T = Mathf.Min(1, p.T + dt / .22f); p.PePara = casa + frente * .20f; p.PePara.Y = Terreno.Altura(p.PePara.X, p.PePara.Z); p.Pe = p.PeDe.Lerp(p.PePara, Mathf.SmoothStep(0f, 1f, p.T)) + Vector3.Up * Mathf.Sin(p.T * Mathf.Pi) * .55f * comp; }
            var h = mundo * p.Quadril; h.Y += Mathf.Sin(tempo * 1.6f + E.Id) * .03f; var v = p.Pe - h; float l = Mathf.Min(v.Length(), L1 + L2 - .02f); var y = v.Normalized(); var fora = (mundo.Basis * new Vector3(p.Casa.X, 0, p.Casa.Z * .6f)).Normalized() * .55f + Vector3.Up; var perp = (fora - y * fora.Dot(y)).Normalized();
            float a = (L1 * L1 - L2 * L2 + l * l) / (2 * l), q = Mathf.Sqrt(Mathf.Max(0, L1 * L1 - a * a)); var j = h + y * a + perp * q; p.A.Transform = Osso(h, j, perp); p.B.Transform = Osso(j, p.Pe, perp);
        }
        corpo!.Position = new(0, altura + Mathf.Sin(tempo * 1.6f + E.Id) * .03f, 0); corpo.Rotation = new(-recuo * .035f + passo * .03f, 0, Mathf.Sin(anda * 1.6f) * .018f * passo);
    }
    static Transform3D Osso(Vector3 a, Vector3 b, Vector3 perp) { var y = (b - a).Normalized(); var z = -(perp - y * perp.Dot(y)).Normalized(); return new(new Basis(y.Cross(z), y, z), a); }
    /// Esconde também as peças que não seguem o corpo (pernas de aranha, anel).
    public void Mostrar(bool v) { if (Visible == v) return; Visible = v; foreach (var p in pernas) p.A.Visible = p.B.Visible = v; if (!v) anel.Visible = false; else { De = Para; Pos = antes = Para; foreach (var p in pernas) p.Pe = new(9999, 0, 0); } }

    public void Morrer(Efeitos fx)
    {
        if (E.T is K.Carcass or K.OilSpring) { QueueFree(); return; } if (esq != null) { if (E.D.Class == Kls.Robot) fx.Explosao(Centro, tita ? 1.2f : .6f); anel.Visible = false; fx.Cair(this); return; }
        float g = E.D.IsBuilding ? .5f + E.D.Size * .6f : E.D.Pop > 1 ? 1.5f : .9f; fx.Explosao(Centro, g); if (E.D.Size > 2) for (int i = 0; i < E.D.Size * 2; i++) { float s = E.D.Size; var p = GlobalPosition + new Vector3((GD.Randf() - .5f) * 2.4f * s, 1 + GD.Randf() * AlturaTotal * .5f, (GD.Randf() - .5f) * 2.4f * s); fx.GetTree().CreateTimer(.15 + i * .18).Timeout += () => { if (IsInstanceValid(fx)) fx.Explosao(p, 1.3f); }; }
        var ps = Pecas(this).Where(m => m != anel && m != rastro && m.Visible && m.GetParent() != andaime).ToList(); if (E.D.IsBuilding && E.D.Size > 1) fx.Desabar(ps, GlobalPosition, E.D.Size * Terreno.T, AlturaTotal); else fx.Destrocos(ps, GlobalPosition, E.D.IsBuilding ? 3 : 6, true); QueueFree();
    }
}
