using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Desenho de uma entidade do núcleo. Só lê as regras; nunca as altera.
public partial class Visao : Node3D
{
    public const float M = Terreno.T / World.Tile;
    public Entity E = null!; public World W = null!; public Vector2 De, Para, Desvio, Pos; public float Raio, AlturaTotal, Giro, Voo; public bool Selecionada, Predio, JaVista; public string Modelo = "";
    float anda, recuo, tempo, passo, esc = 1, L1, L2, altura, porta, inclina; int dono = -9; Vector2 antes; float? miraYaw; Node3D? corpo, arma, gira, carga, miolo, andaime; readonly List<Node3D> rotores = new(), rodas = new(); readonly List<Perna> pernas = new(); MultiMeshInstance3D? refens; MeshInstance3D anel = null!; Node3D? fogo; char tipo; float comp;
    static readonly Dictionary<int, ShaderMaterial> aneis = new();
    sealed class Perna { public Vector3 Quadril, Casa, Pe, PeDe, PePara; public float T = 1; public int Grupo; public MeshInstance3D A = null!, B = null!; }

    public static readonly Dictionary<K, string> Modelos = new()
    {
        [K.Worker] = "operario", [K.Scout] = "moto", [K.Rifle] = "soldado", [K.Rocket] = "foguete", [K.Sniper] = "atirador", [K.Medic] = "medico", [K.Commando] = "comando", [K.Tank] = "tanque", [K.Artillery] = "caminhao", [K.Apc] = "transporte", [K.Collector] = "coletor", [K.Dog] = "cao", [K.Humanoid] = "humanoide", [K.HeavyBot] = "tita", [K.Spider] = "caminhante", [K.Siege] = "cerco", [K.Gunship] = "helicoptero", [K.Fighter] = "caca", [K.Drone] = "drone", [K.AirLift] = "cargueiro", [K.Patrol] = "lancha", [K.Destroyer] = "destroier", [K.SeaLift] = "balsa",
        [K.Hq] = "base_resistencia", [K.House] = "alojamento", [K.Depot] = "armazem", [K.Farm] = "plantacao", [K.Barracks] = "quartel", [K.Robotics] = "robotica", [K.Factory] = "fabrica", [K.Airfield] = "aeroporto", [K.Port] = "porto", [K.Lab] = "laboratorio", [K.Refinery] = "refinaria", [K.ChipFab] = "chips", [K.OilRig] = "petroleo", [K.Wind] = "eolica", [K.Solar] = "solar", [K.Thermal] = "termica", [K.Nuclear] = "nuclear", [K.Wall] = "muro", [K.Gate] = "portao", [K.Turret] = "torre", [K.AntiAir] = "antiaerea", [K.Laser] = "laser", [K.Radar] = "radar", [K.Firewall] = "firewall", [K.Cyber] = "cyber",
        [K.Tree] = "arvore2", [K.StoneMine] = "mina_pedra", [K.IronMine] = "mina_ferro", [K.GoldMine] = "mina_ouro", [K.SiliconMine] = "mina_silicio", [K.GraphiteMine] = "mina_grafite", [K.UraniumMine] = "mina_uranio", [K.OilSpring] = "nascente", [K.Carcass] = "carne", [K.Deer] = "cervo", [K.Boar] = "javali", [K.Wolf] = "lobo", [K.City] = "cidade",
    };
    public static Color Cor(World w, int lado) { if (lado < 0) return new(1, .8f, .35f); var n = w.P[lado].N; return new(n.R / 255f, n.G / 255f, n.B / 255f); }

    public static Visao Criar(World w, Entity e, Node pai)
    {
        var v = new Visao { E = e, W = w, Modelo = Modelos[e.T] }; v.De = v.Para = v.Pos = v.antes = new(e.X * M, e.Y * M); v.Giro = e.D.IsUnit || e.D.IsAnimal ? e.Id * 1.3f % Mathf.Tau : 0; pai.AddChild(v); v.Montar(); v.Pintar(); return v;
    }
    ShaderMaterial Anel() { if (!aneis.TryGetValue(E.Owner, out var m)) { aneis[E.Owner] = m = Kit.Shader("anel"); } m.SetShaderParameter("cor", E.Owner < 0 ? new Color(1, .8f, .35f) : Cor(W, E.Owner).Lerp(Colors.White, .25f)); return m; }
    static IEnumerable<MeshInstance3D> Pecas(Node n) => n.GetChildren().SelectMany(Pecas).Concat(n is MeshInstance3D m ? new[] { m } : []);
    /// Cor da nação em todas as peças; refeito quando a unidade é tomada por invasão.
    void Pintar() { dono = E.Owner; var c = Cor(W, E.Owner); var l = c.SrgbToLinear(); var q = new Color(l.R, l.G, l.B); foreach (var m in Pecas(this)) if (m != anel && m != rastro) m.SetInstanceShaderParameter(Kit.Time, q); anel.MaterialOverride = Anel(); }

    MeshInstance3D No(string p, Vector3 q, Node3D? pai = null) => Kit.Inst(Modelo, p, pai ?? this, q);
    void Montar()
    {
        Predio = !E.D.IsUnit && !E.D.IsAnimal; switch (E.T)
        {
            case K.Worker or K.Rifle or K.Rocket or K.Sniper or K.Medic or K.Commando or K.Humanoid: Gente(E.T == K.Humanoid ? 1.48f : 1.36f); break; case K.HeavyBot: Gente(2.2f); break;
            case K.Dog: Bicho(1.3f, .72f, .30f, .402f, .20f, .40f, .40f); break; case K.Deer: Bicho(1.35f, .95f, .45f, .50f, .11f, .34f, .42f); break; case K.Boar: Bicho(1.55f, .72f, .34f, .36f, .13f, .34f, .38f); break; case K.Wolf: Bicho(1.5f, .78f, .37f, .41f, .09f, .32f, .38f); break;
            case K.Spider: Aranha(2.25f, 1.15f, 2.25f, [-.52f, .52f], .62f, -.22f, 1.85f, 1.65f, .85f, 1.7f); break; case K.Siege: Aranha(2.75f, 1.3f, 2.7f, [-1.04f, 0, 1.04f], 1.07f, -.26f, 2.75f, 2.2f, .95f, 2.5f); break;
            case K.Tank: Carro(1.27f, -.1f, [], 0, 0, 2.2f, 3.0f); break; case K.Artillery: Carro(1.3f, -.8f, [1.9f, -.55f, -1.75f], .86f, .55f, 2.3f, 3.4f); break; case K.Apc: Carro(1.72f, .6f, [1.8f, .6f, -.6f, -1.8f], .98f, .52f, 2.2f, 2.8f); break; case K.Scout: Carro(-1, 0, [.92f, -.85f], 0, .42f, 1.1f, 2.3f); esc = 1.3f; break;
            case K.Collector: Voa(2.6f, 1, 1.1f, 3.4f, [(.95f, .24f, .85f), (-.95f, .24f, .85f), (.95f, .24f, -.85f), (-.95f, .24f, -.85f)]); break; case K.Drone: Voa(6.5f, 1.35f, 1.2f, 1.6f, [(.8f, .17f, .72f), (-.8f, .17f, .72f), (.8f, .17f, -.72f), (-.8f, .17f, -.72f)]); break;
            case K.Gunship: Voa(9, 1.05f, 2.4f, 3, [(0, 1.15f, .1f)]); { var c = No("cauda", new(.12f, .9f, -4.25f), miolo); rodas.Add(c); } break; case K.AirLift: Voa(9.5f, 1.05f, 3, 3, [(2.9f, .75f, .6f), (-2.9f, .75f, .6f), (2.9f, .75f, -1.9f), (-2.9f, .75f, -1.9f)]); break; case K.Fighter: Voa(13, 1.15f, 2.4f, 2, []); break;
            case K.Patrol: Navio(.85f, 1.9f, 1.15f, 2.6f, 3.6f); break; case K.Destroyer: Navio(1.42f, 4.2f, 1.1f, 5.5f, 8); break; case K.SeaLift: Navio(-1, 0, 1.1f, 4.2f, 5); break;
            default: Construcao(); break;
        }
        Scale = Vector3.One * esc; anel = new MeshInstance3D { Mesh = Predio ? new PlaneMesh { Size = Vector2.One * 2 * (Raio + .5f) } : new PlaneMesh { Size = Vector2.One * 2 * (Raio + .35f) }, Visible = false, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(anel); Atualizar(0, 1, null);
    }
    // ---------- corpos com esqueleto ----------
    sealed class Membro { public Node3D A = null!, B = null!; public Node3D? C; public float L1, L2, X, Z, Fase; public int S; } readonly List<Membro> bracos = new(), membros = new(); Node3D? cabeca, mao, malho, picareta, machado; float fase, mirada, ombro, trabalho, quadrilY, poFase; MeshInstance3D? rastro; public static Efeitos? Fx;
    void Gente(float s)
    {
        tipo = 'g'; esc = s; altura = .88f; ombro = E.T == K.HeavyBot ? .345f : .205f; corpo = new Node3D { Position = new(0, .88f, 0) }; AddChild(corpo); No("tronco", default, corpo); cabeca = No("cabeca", new(0, .60f, 0), corpo);
        foreach (int l in new[] { -1, 1 }) { bracos.Add(new() { A = No("braco", default, corpo), B = No("ante", default, corpo), S = l, L1 = .28f, L2 = .30f }); membros.Add(new() { A = No("coxa", default), B = No("canela", default), C = No("pe", default), S = l, X = .095f * l, L1 = .42f, L2 = .42f, Fase = l < 0 ? 0 : .5f }); }
        if (E.T == K.Worker) { carga = No("carga", default, corpo); picareta = No("picareta", default, corpo); machado = No("machado", default, corpo); malho = No("martelo", default, corpo); } else if (E.T != K.HeavyBot) mao = No("arma", default, corpo); Raio = .57f * s; AlturaTotal = 1.95f * s;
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
    void Andar(float dist, float vel, bool alvo, float dt)
    {
        float k = passo, comp = Mathf.Clamp(.85f + vel / esc * .40f, 1f, 2.15f), t = tempo, id = E.Id * 1.7f; fase = Frac(fase + dist / (esc * comp)); mirada = Mathf.MoveToward(mirada, alvo || recuo > 0 ? 1 : 0, dt * 5); bool op = E.D.IsWorker, tita = E.T == K.HeavyBot; float w = Mathf.Tau * fase, corre = Mathf.Clamp((vel / esc - 1.4f) / 1.6f, 0, 1), ap = Mathf.Lerp(.60f, .42f, corre);
        bool lida = op && k < .25f && (E.Order == Order.Gather && E.Carry < World.CarryMax && E.Cool > 0 || E.Order == Order.Build && E.Cool > 0 || recuo > 0); trabalho = Mathf.MoveToward(trabalho, lida ? 1 : 0, dt * 4); float ciclo = Frac(t * 1.05f + id), golpe = ciclo < .55f ? Mathf.SmoothStep(0f, 1f, ciclo / .55f) : ciclo < .72f ? 1 - Mathf.Pow((ciclo - .55f) / .17f, 2) : 0; // sobe devagar, desce de uma vez
        float resp = Mathf.Sin(t * 1.5f + id) * (1 - k), peso = Mathf.Sin(t * .33f + id) * (1 - k) * (1 - mirada); var quad = new Vector3(peso * .022f, .88f - .035f * k - .045f * mirada * (1 - k) - .05f * trabalho * (1 - golpe) + Mathf.Cos(2 * w) * .026f * k + resp * .004f, 0);
        float curva = .05f * k + .13f * k * corre + (1 - k) * mirada * .10f + trabalho * Mathf.Lerp(.55f, -.05f, golpe) - recuo * recuo * (tita ? .10f : .05f); corpo!.Position = quad; corpo.Rotation = new(curva, Mathf.Sin(w) * .10f * k * (1 - .7f * mirada), Mathf.Sin(w) * .03f * k + peso * .02f); var bc = corpo.Transform;
        foreach (var m in membros)
        {
            var (z, y, g) = Passada(Frac(fase + m.Fase), ap, comp, Mathf.Lerp(.13f, .27f, corre)); float zp = (mirada + trabalho) * (m.S > 0 ? .17f : -.15f) + (m.S > 0 ? .035f : -.035f); var pe = new Vector3(m.S * Mathf.Lerp(tita ? .17f : .115f, .075f, k), .06f + y * k, Mathf.Lerp(zp, z + .04f, k)); Dobrar(m, bc * new Vector3(m.X * (tita ? 1.5f : 1), -.02f, 0), pe, new(m.S * .12f, 0, 1), 1); m.C!.Rotation = new(g * k, m.S * .16f * (1 - k), 0);
        }
        Transform3D arma3 = Transform3D.Identity; float vai = Mathf.Sin(w), bal = Mathf.Sin(2 * w) * .012f * k;
        if (mao != null)
        {
            var (p0, r0, p1, r1) = E.T switch { K.Rocket => (new Vector3(-.17f, .47f, .10f), new Vector3(-.42f, .04f, 0), new Vector3(-.17f, .49f, .12f), new Vector3(-curva, 0, 0)), K.Medic => (new Vector3(-.29f, -.07f + Mathf.Abs(vai) * .03f * k, .04f + vai * .10f * k), new Vector3(-curva, 0, 0), new Vector3(-.29f, -.07f, .06f), default), _ => (new Vector3(-.12f, .22f, .22f), new Vector3(.34f, .62f, .10f), new Vector3(-.085f, .485f, .27f), new Vector3(-curva, 0, 0)) }; float q = Mathf.SmoothStep(0f, 1f, mirada);
            arma3 = new(Basis.FromEuler(r0.Lerp(r1, q)), p0.Lerp(p1, q) + new Vector3(vai * .018f * k, bal + resp * .004f, -recuo * recuo * .07f)); mao.Transform = arma3;
        }
        foreach (var m in bracos)
        {
            var om = new Vector3(ombro * m.S, .50f, 0); Vector3 h; float s = m.S < 0 ? -vai : vai; // braço contrário à perna
            if (mao != null && E.T != K.Medic) h = arma3 * (m.S < 0 ? new Vector3(0, -.035f, 0) : E.T == K.Rocket ? new Vector3(0, -.03f, .26f) : new Vector3(.01f, .0f, .33f));
            else if (mao != null && m.S < 0) h = arma3.Origin;
            else if (tita) h = new Vector3(m.S * .43f, -.02f, .14f + s * .16f * k).Lerp(new(m.S * .36f, .22f, .42f - recuo * recuo * .10f), mirada);
            else { h = new Vector3(m.S * (.27f + .02f * resp), -.055f + Mathf.Abs(s) * .10f * k * (.5f + corre), .05f + s * .27f * k + .06f * corre); if (trabalho > 0) { float an = Mathf.Lerp(1.75f, -.55f, golpe); var tt = new Transform3D(Basis.FromEuler(new(an - curva * .3f, 0, 0)), new(-.02f, Mathf.Lerp(.16f, .42f, golpe), Mathf.Lerp(.40f, .24f, golpe))); h = h.Lerp(tt * new Vector3(0, m.S < 0 ? .10f : -.14f, 0), trabalho); if (m.S < 0) foreach (var f in new[] { picareta, machado, malho }) if (f != null) f.Transform = tt; } }
            Dobrar(m, om, h, new(m.S * .55f, -.6f, -.55f), -1);
        }
        if (picareta != null) { var alvoT = trabalho > .15f ? W.Get(E.Target)?.T : null; malho!.Visible = trabalho > .15f && E.Order == Order.Build; machado!.Visible = trabalho > .15f && !malho.Visible && alvoT == K.Tree; picareta.Visible = trabalho > .15f && !malho.Visible && !machado.Visible; }
        float olha = Mathf.Sin(t * .41f + id) * Mathf.Sin(t * .19f + id * 2.3f) * 1.25f * (1 - k) * (1 - mirada) * (1 - trabalho); cabeca!.Rotation = new(-curva * .75f + Mathf.Sin(t * .27f + id) * .06f * (1 - k) + mirada * .05f, olha - corpo.Rotation.Y * .8f, mao != null && E.T != K.Medic ? mirada * .13f : 0);
    }
    void Trotar(float dist, float vel, float dt)
    {
        float k = passo, comp = Mathf.Clamp(.55f + vel / esc * .30f, .7f, 2.1f) * altura / .8f, id = E.Id; fase = Frac(fase + dist / (esc * comp)); float w = Mathf.Tau * fase, corre = Mathf.Clamp(vel / esc / 5, 0, 1), pasta = E.D.IsAnimal && k < .1f && E.Order == Order.Idle ? Mathf.SmoothStep(.1f, .6f, Mathf.Sin(tempo * .35f + id)) : 0; trabalho = Mathf.Lerp(trabalho, pasta, Mathf.Min(1, dt * 1.5f));
        corpo!.Position = new(Mathf.Sin(tempo * .4f + id) * .012f * (1 - k), altura + Mathf.Abs(Mathf.Sin(w)) * .045f * k - .03f * k + Mathf.Sin(tempo * 1.7f + id) * .005f - trabalho * .06f, recuo * .28f); corpo.Rotation = new(Mathf.Sin(2 * w) * .05f * k * corre + trabalho * (E.T == K.Deer ? .30f : .16f) - recuo * .15f, 0, Mathf.Sin(w) * .02f * k); var bc = corpo.Transform;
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
    void Construcao()
    {
        tipo = 'p'; Raio = E.D.Size * 1.45f; miolo = new Node3D(); AddChild(miolo); string b = E.T switch { K.OilSpring or K.Carcass => "mina", K.Wall => "", _ => "base" }; if (b != "") corpo = No(b, default, miolo);
        AlturaTotal = E.T switch { K.Hq => 9, K.House => 3, K.Depot => 4, K.Farm => 2.6f, K.Barracks => 5, K.Robotics => 5.5f, K.Factory => 7.5f, K.Airfield => 7, K.Port => 7, K.Lab => 5.5f, K.Refinery => 7, K.ChipFab => 5.5f, K.OilRig => 6.2f, K.Wind => 12, K.Solar => 2, K.Thermal => 9.5f, K.Nuclear => 9, K.Wall => 3, K.Gate => 4, K.Turret => 3.4f, K.AntiAir => 3, K.Laser => 4.6f, K.Radar => 7, K.Firewall => 5.6f, K.Cyber => 9, K.City => 6.5f, K.Carcass => 1, _ => 1.2f };
        (string P, Vector3 Q)? g = E.T switch { K.Hq => ("radar", new(-2.3f, 3.7f, .6f)), K.OilRig => ("gira", new(0, 4.6f, 0)), K.Wind => ("gira", new(0, 9.1f, .55f)), K.Radar => ("gira", new(0, 3.9f, 0)), K.Firewall => ("gira", new(0, 4.8f, -.7f)), K.Gate => ("gira", default), _ => null }; if (g is { } q) gira = No(q.P, q.Q, miolo);
        float ya = E.T switch { K.Turret => 1.95f, K.AntiAir => 1.3f, K.Laser => 3.1f, _ => 0 }; if (ya > 0) { arma = No("arma", new(0, ya, 0), miolo); arma.RotationOrder = EulerOrder.Yxz; }
        if (E.T is K.Hq) Lampada(new(0, 3, 5), new(1, .75f, .45f), 4, 13); if (E.T == K.City) { Lampada(new(0, 3.5f, 2), new(1, .35f, .2f), 5, 13); Refens(); } if (E.T == K.Carcass) Giro = E.Id * 1.7f; if (!E.Done) Obra();
    }
    void Obra()
    {
        andaime = new Node3D(); AddChild(andaime); float h = E.D.Size * Terreno.T / 2 - .5f; int n = Math.Max(1, (int)(AlturaTotal / 1.9f)); for (int i = 0; i < Math.Min(3, n); i++) foreach (var (x, z) in E.D.Size == 1 ? new[] { (0f, 0f) } : new[] { (-h, -h), (h, -h), (-h, h), (h, h) }) { var a = Kit.Inst("andaime", "base", andaime, new(x, i * 1.8f, z)); if (E.D.Size == 1) a.Scale = new(1.9f, 1, 1.9f); }
    }
    /// O muro se molda aos vizinhos: pilar nas pontas e quinas, lances inteiros nas retas.
    public void Vizinhos(Func<int, int, bool> muro)
    {
        if (E.T is not (K.Wall or K.Gate)) return; bool n = muro(E.Cx, E.Cy - 1), s = muro(E.Cx, E.Cy + 1), l = muro(E.Cx + 1, E.Cy), o = muro(E.Cx - 1, E.Cy); if (E.T == K.Gate) { Giro = n || s ? Mathf.Pi / 2 : 0; return; }
        foreach (var c in miolo!.GetChildren()) { miolo.RemoveChild(c); c.QueueFree(); } void Lance(float x, float z, float yaw) { var m = Kit.Inst("muro", "base", miolo, new(x, 0, z)); m.Rotation = new(0, yaw, 0); m.Scale = new(.5f, 1, 1); }
        if (l) Lance(.75f, 0, 0); if (o) Lance(-.75f, 0, 0); if (s) Lance(0, .75f, Mathf.Pi / 2); if (n) Lance(0, -.75f, Mathf.Pi / 2); if (!(l && o && !n && !s) && !(n && s && !l && !o)) Kit.Inst("pilar", "base", miolo); Pintar();
    }
    void Lampada(Vector3 p, Color c, float e, float r) => AddChild(new OmniLight3D { Position = p, LightColor = c, LightEnergy = e, OmniRange = r });
    void Refens()
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Kit.Part("refem", "refem"), InstanceCount = World.Hostages }; var g = new RandomNumberGenerator { Seed = (ulong)E.Id };
        for (int i = 0; i < World.Hostages; i++) mm.SetInstanceTransform(i, new(Basis.FromEuler(new(0, g.Randf() * 6.3f, 0)).Scaled(Vector3.One * 1.2f), new(-3.4f + i % 5 * 1.25f + g.RandfRange(-.3f, .3f), .18f, .6f + i / 5 * 1.0f + g.RandfRange(-.25f, .25f)))); AddChild(refens = new() { Multimesh = mm });
    }

    public Vector3 Centro => GlobalPosition + Vector3.Up * (Voo > 0 ? Voo + .4f : Predio ? Mathf.Min(AlturaTotal * .35f, 3) : AlturaTotal * .55f);
    public Vector3 Topo => Position + Vector3.Up * ((Voo > 0 ? Voo + 1 : 0) + AlturaTotal);
    public Vector3 Boca()
    {
        int l = (int)(tempo * 7) % 2 == 0 ? 1 : -1; if (tipo == 'v') return miolo!.ToGlobal(new(E.T == K.Drone ? 0 : 1.2f * l, -.25f, .9f)); if (mao != null) return mao.ToGlobal(E.T switch { K.Rocket => new(0, .1f, .72f), K.Sniper => new(0, .045f, 1.14f), _ => new(0, .045f, .73f) }); if (E.T == K.HeavyBot) return bracos[l > 0 ? 1 : 0].B.ToGlobal(new(0, .74f, 0)); if (arma == null) return tipo is 'g' or 'b' ? corpo!.ToGlobal(new(0, .2f, .6f)) : Centro;
        return arma.ToGlobal(E.T switch { K.Tank => new(0, .48f, 4), K.Artillery => new(0, 1.05f, 3.45f), K.Apc => new(0, .38f, 1.5f), K.Spider => new(.86f * l, .2f, 1.35f), K.Siege => new(0, .94f, 4), K.Patrol => new(.14f * l, .45f, 1.3f), K.Destroyer => new(.25f * l, .85f, 2.9f), K.Turret => new(.22f * l, .66f, 1.9f), K.AntiAir => new(.95f * l, 1.4f, 1.1f), K.Laser => new(0, .8f, 2.4f), _ => new(0, .5f, 1) });
    }
    int hpAntes = -1; /// Quanto de vida mudou desde o último tick (negativo = dano).
    public int Mudou() { int h = Math.Max(0, E.Hp), q = hpAntes < 0 || !E.Done ? 0 : h - hpAntes; hpAntes = h; return q; } public int Restava => Math.Max(0, hpAntes);
    public void Tick() { De = Para; Para = new(E.X * M, E.Y * M); if (De.DistanceTo(Para) > 8) De = Pos = antes = Para; }
    public void Recuar() => recuo = 1;
    static float Vira(float a, float b, float t) => a + Mathf.Wrap(b - a, -Mathf.Pi, Mathf.Pi) * Mathf.Clamp(t, 0, 1);

    public void Atualizar(float dt, float a, Vector2? alvo)
    {
        tempo += dt; if (dono != E.Owner && dono != -9) Pintar(); recuo = Mathf.Max(0, recuo - dt * 6); if (!Predio) Pos = De.Lerp(Para, a) + Desvio;
        var d = Pos - antes; antes = Pos; float vel = dt > 0 ? d.Length() / dt : 0; passo = Mathf.Lerp(passo, Mathf.Clamp(vel / 3.2f, 0, 1), Mathf.Min(1, dt * 10)); anda += d.Length(); Position = tipo == 'v' ? new(Pos.X, Mathf.Max(0, Terreno.Altura(Pos.X, Pos.Y)), Pos.Y) : tipo == 'n' ? new(Pos.X, Terreno.Nivel + .05f + Mathf.Sin(tempo * 1.1f + E.Id) * .07f, Pos.Y) : Terreno.Chao(Pos.X, Pos.Y);
        if (E.T == K.Port) Position = Position with { Y = .05f };
        if (!Predio)
        {
            float? mira = alvo is { } q ? Mathf.Atan2(q.X - Pos.X, q.Y - Pos.Y) : null, rumo = vel > .5f ? Mathf.Atan2(d.X, d.Y) : null; bool torre = arma != null; float rapido = tipo switch { 'c' => 5f, 'n' => 1.8f, 'v' => 4, _ => 9 }, g0 = Giro;
            var quer = torre ? rumo : mira ?? rumo; if (quer is { } w) Giro = Vira(Giro, w, dt * rapido); if (dt > 0) inclina = Mathf.Lerp(inclina, Mathf.Clamp(Mathf.Wrap(Giro - g0, -Mathf.Pi, Mathf.Pi) / dt, -2, 2), Mathf.Min(1, dt * 4));
            if (torre) { miraYaw = Vira(miraYaw ?? Giro, mira ?? Giro, dt * 6); arma!.Rotation = new(E.T == K.Artillery ? -.05f - (mira != null ? .1f : 0) : 0, miraYaw.Value - Giro, 0); if (tipo != 'a') arma.Position = arma.Position with { Z = altura - recuo * recuo * (E.T is K.Artillery or K.Tank or K.Destroyer ? .4f : .1f) }; else arma.Position = new(0, 0, -recuo * recuo * .25f); }
        }
        else if (arma != null) { if (alvo is { } q) miraYaw = Mathf.Atan2(q.X - Pos.X, q.Y - Pos.Y); arma.Rotation = new(E.T == K.AntiAir && alvo != null ? -.35f : 0, Vira(arma.Rotation.Y, miraYaw ?? Mathf.Sin(tempo * .3f + E.Id) * 1.5f, dt * (miraYaw != null ? 7 : 1)), 0); if (alvo == null && dt > 0) miraYaw = null; }
        Rotation = new(0, Giro, 0); switch (tipo)
        {
            case 'g': Andar(d.Length(), vel, alvo != null, dt); break;
            case 'b': Trotar(d.Length(), vel, dt); break;
            case 'c': if (passo > .5f && Visible && Fx != null && (poFase += dt) > .22f) { poFase = 0; Fx.Poeira(GlobalPosition - GlobalBasis.Z * Raio * .8f, E.T == K.Scout ? .35f : .6f); } foreach (var r in rodas) r.Rotation = new(anda / comp / esc, 0, 0); corpo!.Position = new(0, Mathf.Sin(tempo * 31 + E.Id) * (passo < .1f ? .0025f : .006f) + Mathf.Sin(anda * 1.1f) * .02f * passo, 0); corpo.Rotation = new(-recuo * recuo * (E.T is K.Tank or K.Artillery ? .06f : .02f) + Mathf.Sin(anda * 1.3f) * .014f * passo, 0, E.T == K.Scout ? -inclina * .20f : Mathf.Sin(anda * .9f + 1) * .016f * passo + inclina * .02f); break; // motor vibra, suspensão balança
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
    void PredioVivo(float dt)
    {
        if (andaime != null) { float k = E.Built / 1000f; miolo!.Position = new(0, -(1 - k) * AlturaTotal * .92f, 0); if (E.Done) { andaime.QueueFree(); andaime = null; miolo.Position = default; } }
        bool on = E.Done && (E.Owner < 0 || E.D.Energy >= 0 || W.P[E.Owner].Eff >= 60); if (gira != null && E.Done) switch (E.T) { case K.Hq: case K.Radar: if (on) gira.RotateY(dt * .8f); break; case K.Firewall: if (on) gira.RotateY(dt * 1.6f); break; case K.Wind: gira.RotateZ(-dt * (.6f + W.Wind * .16f)); break; case K.OilRig: gira.Rotation = new(Mathf.Sin(tempo * 1.8f) * .22f * (on ? 1 : 0), 0, 0); break; case K.Gate: { bool perto = W.Units.Exists(u => u.Owner == E.Owner && u.Inside == 0 && Math.Abs(u.X - E.X) + Math.Abs(u.Y - E.Y) < 3500); porta = Mathf.Lerp(porta, perto ? 1 : 0, Mathf.Min(1, dt * 5)); gira.Position = new(0, -porta * 2.8f, 0); break; } }
        if (E.Doom != 0) { float s = 1 - .05f * Mathf.Abs(Mathf.Sin(tempo * 14)); Scale = new(s, s, s); } if (refens != null) refens.Multimesh.VisibleInstanceCount = E.Amount;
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
        if (E.T is K.Carcass or K.OilSpring) { QueueFree(); return; } if (E.D.IsAnimal || E.D.Class == Kls.Infantry) { anel.Visible = false; fx.Cair(this); return; }
        float g = E.D.IsBuilding ? .5f + E.D.Size * .6f : E.D.Pop > 1 ? 1.5f : .9f; fx.Explosao(Centro, g); if (E.D.Size > 2) for (int i = 0; i < E.D.Size * 2; i++) { float s = E.D.Size; var p = GlobalPosition + new Vector3((GD.Randf() - .5f) * 2.4f * s, 1 + GD.Randf() * AlturaTotal * .5f, (GD.Randf() - .5f) * 2.4f * s); fx.GetTree().CreateTimer(.15 + i * .18).Timeout += () => { if (IsInstanceValid(fx)) fx.Explosao(p, 1.3f); }; }
        var ps = Pecas(this).Where(m => m != anel && m != rastro && m.Visible && m.GetParent() != andaime).ToList(); if (E.D.IsBuilding && E.D.Size > 1) fx.Desabar(ps, GlobalPosition, E.D.Size * Terreno.T, AlturaTotal); else fx.Destrocos(ps, GlobalPosition, E.D.IsBuilding ? 3 : 6, true); QueueFree();
    }
}
