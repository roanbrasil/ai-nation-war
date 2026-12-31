using Godot;
namespace Cinzas;
/// Tiros, explosões, fumaça, destroços e som. Tudo some sozinho.
public partial class Efeitos : Node3D
{
    sealed class Vida { public Node3D N = null!; public float T, Max; public Action<float>? Passo; }
    readonly List<Vida> vivos = new(); readonly Dictionary<string, double> ultimo = new(); readonly List<AudioStreamPlayer3D> vozes = new(); int voz; double agora;
    static readonly BoxMesh traco = new() { Size = new(1, 1, 1) }; static StandardMaterial3D? tr, ts, fogoM, fumoM, brilhoM;

    public override void _Ready() { for (int i = 0; i < 20; i++) { var a = new AudioStreamPlayer3D { UnitSize = 32, MaxDistance = 220, AttenuationFilterCutoffHz = 20500, Bus = "Efeitos" }; AddChild(a); vozes.Add(a); } }
    static StandardMaterial3D Brilho(Color c, float e) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(c.R * e, c.G * e, c.B * e), BlendMode = BaseMaterial3D.BlendModeEnum.Add };
    static StandardMaterial3D Quad(string t, bool add) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, AlbedoTexture = Kit.Tex(t), VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, ParticlesAnimHFrames = 1, ParticlesAnimVFrames = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableReceiveShadows = true, ProximityFadeEnabled = !add, ProximityFadeDistance = 1 };
    static void Mats() { tr ??= Brilho(new(1, .62f, .25f), 5); ts ??= Brilho(new(1, .12f, .06f), 7); fogoM ??= Quad("fumaca", true); fumoM ??= Quad("fumaca", false); brilhoM ??= Quad("brilho", true); }

    public void Som(string s, Vector3 p, float db = 0)
    {
        if (ultimo.TryGetValue(s, out var u) && agora - u < .07) return; ultimo[s] = agora;
        var a = vozes[voz++ % vozes.Count]; a.Stream = Kit.Snd(s); a.Position = p; a.VolumeDb = db; a.PitchScale = .92f + GD.Randf() * .16f; a.Play();
    }
    void Viver(Node3D n, float t, Action<float>? passo = null) { AddChild(n); vivos.Add(new() { N = n, Max = t, Passo = passo }); }
    void Clarao(Vector3 p, Color c, float e, float r, float t) { var l = new OmniLight3D { LightColor = c, LightEnergy = e, OmniRange = r, Position = p, LightVolumetricFogEnergy = 2 }; Viver(l, t, k => l.LightEnergy = e * (1 - k)); }

    static CpuParticles3D Nuvem(Material m, int n, float vida, float vel, float tam, Color a, Color b, float sobe, float crescer = 2.2f, float raio = .4f)
    {
        var g = new Gradient(); g.SetColor(0, a); g.SetColor(1, new Color(b, 0)); g.AddPoint(.35f, a.Lerp(b, .5f)); var c = new Curve { MaxValue = 4 }; c.AddPoint(new(0, .5f)); c.AddPoint(new(1, crescer));
        return new() { Mesh = new QuadMesh { Material = m }, Amount = n, Lifetime = vida, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = raio, Direction = Vector3.Up, Spread = 70, InitialVelocityMin = vel * .3f, InitialVelocityMax = vel, Gravity = new(sobe * .35f, sobe, 0), DampingMin = vel * .5f, DampingMax = vel, ScaleAmountMin = tam * .6f, ScaleAmountMax = tam, ScaleAmountCurve = c, AngleMin = 0, AngleMax = 360, AngularVelocityMin = -25, AngularVelocityMax = 25, ColorRamp = g, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
    void Jato(CpuParticles3D p, Vector3 pos) { p.OneShot = true; p.Explosiveness = .92f; p.Position = pos; Viver(p, (float)p.Lifetime + .3f); p.Emitting = true; }

    static readonly Dictionary<uint, StandardMaterial3D> cores = new(); static StandardMaterial3D CorTiro(Color c, float e) { uint k = c.ToRgba32(); return cores.TryGetValue(k, out var m) ? m : cores[k] = Brilho(c, e); }
    /// tipo: 0 bala, 1 laser, 2 canhão, 3 míssil, 4 trilho
    public void Tiro(Vector3 a, Vector3 b, Color time, int tipo)
    {
        Mats(); float d = a.DistanceTo(b); if (d < .3f) return; var dir = (b - a) / d; bool pesado = tipo is 2 or 4; var cor = tipo is 1 or 4 ? time.Lerp(Colors.White, .15f) : new Color(1, .65f, .3f); Clarao(a + dir * .3f, cor, pesado ? 9 : 3, pesado ? 11 : 5, .09f); float dur;
        if (tipo is 1 or 4) // feixe contínuo
        {
            float g = tipo == 4 ? .16f : .06f; dur = .02f; var n = new MeshInstance3D { Mesh = traco, MaterialOverride = CorTiro(cor, 6), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.Basis = Olha(dir) * Basis.FromScale(new(g, g, d)); n.Position = (a + b) / 2; Viver(n, tipo == 4 ? .3f : .11f, k => n.Basis = Olha(dir) * Basis.FromScale(new(g * (1 - k), g * (1 - k), d)));
        }
        else
        {
            float comp = tipo == 2 ? 2.4f : tipo == 3 ? .8f : 1.7f, esp = tipo == 2 ? .13f : tipo == 3 ? .12f : .05f; dur = d / (tipo == 3 ? 34f : tipo == 2 ? 75f : 95f); var n = new MeshInstance3D { Mesh = traco, MaterialOverride = tr, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.Basis = Olha(dir) * Basis.FromScale(new(esp, esp, comp)); n.Position = a; float arco = tipo == 2 && d > 24 ? d * .10f : tipo == 3 ? 1.2f : 0; Viver(n, dur, k => n.Position = a.Lerp(b, k) + Vector3.Up * (arco * 4 * k * (1 - k)));
            if (tipo == 3) { var f = Nuvem(fumoM!, 22, .9f, .3f, .55f, new(.75f, .74f, .72f, .55f), new(.5f, .5f, .5f), .2f, 2, .05f); f.LocalCoords = false; Viver(f, dur + .9f, k => { float q = Mathf.Min(1, k * (dur + .9f) / dur); f.Position = a.Lerp(b, q) + Vector3.Up * (arco * 4 * q * (1 - q)); if (q >= 1) f.Emitting = false; }); }
        }
        Jato(Nuvem(brilhoM!, pesado ? 5 : 2, .09f, 1, pesado ? 2.2f : .8f, cor * 3, cor, 0, 1, .05f), a + dir * .25f); if (tipo == 2) Jato(Nuvem(fumoM!, 10, 1.3f, 3, 1.1f, new(.30f, .27f, .25f, .5f), new(.2f, .185f, .175f), .8f), a);
        Som(pesado ? "canhao" : tipo == 1 ? "laser" : tipo == 3 ? "missil" : "tiro", a, pesado ? 2 : -7);
        GetTree().CreateTimer(dur).Timeout += () => { if (!IsInstanceValid(this)) return; if (tipo >= 2) Explosao(b, tipo == 3 ? .5f : .75f); else { Jato(Nuvem(brilhoM!, 6, .28f, 6, .22f, cor * 4, cor, -9, .3f, .1f), b); Jato(Nuvem(fumoM!, 3, .6f, 1.2f, .5f, new(.26f, .22f, .185f, .4f), new(.2f, .175f, .155f), .5f), b); } };
    }
    static Basis Olha(Vector3 d) => Basis.LookingAt(d, Mathf.Abs(d.Y) > .95f ? Vector3.Right : Vector3.Up);
    public void Poeira(Vector3 p, float s) { Mats(); Jato(Nuvem(fumoM!, 7, 1.1f, 1.6f * s, .7f * s, new(.42f, .36f, .29f, .4f), new(.4f, .36f, .3f), .5f, 2, .4f * s), p); }
    public void Lascas(Vector3 p, Color c) { Mats(); Jato(Nuvem(fumoM!, 4, .5f, 2.5f, .22f, new(c, .9f), c, -6, .8f, .15f), p); }
    /// Soldado que troca de equipamento: faíscas subindo pelo corpo.
    public void Vestir(Vector3 p, Color c) { Mats(); var luz = c.Lerp(new(1, .85f, .55f), .5f); Jato(Nuvem(brilhoM!, 12, .7f, 2.2f, .13f, luz * 4, luz, 2.5f, .3f, .5f), p + Vector3.Up * 1.2f); }
    /// Mudança de era: clarão, anel de luz que corre pelo chão e poeira da obra.
    public void Evoluir(Vector3 p, Color c, float r, bool grande)
    {
        Mats(); var luz = c.Lerp(new(1, .85f, .55f), .5f); Clarao(p + Vector3.Up * (r + 1), luz, grande ? 16 : 7, r * (grande ? 5 : 3), grande ? 1.4f : .8f); Poeira(p, r * .8f); Jato(Nuvem(brilhoM!, grande ? 60 : 22, 1.2f, r * 2, .24f, luz * 5, luz, 3, .3f, r * .7f), p + Vector3.Up);
        for (int i = 0; i < (grande ? 3 : 1); i++) { int q = i; float fim = r * (grande ? 3.2f + q * 1.6f : 1.7f); var n = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .975f, OuterRadius = 1 }, MaterialOverride = CorTiro(luz, 1.1f), Position = p + Vector3.Up * .5f, Scale = Vector3.One * .1f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Viver(n, .9f + q * .35f, k => { float e = Mathf.Max(.1f, fim * (1 - (1 - k) * (1 - k))); n.Scale = new(e, Mathf.Max(.02f, (1 - k) * 1.5f), e); n.Transparency = k; }); }
        if (grande) Som("pronto", p, -4);
    }
    /// Onda digital da invasão.
    public void Invasao(Vector3 p, Color c) { Mats(); Clarao(p + Vector3.Up * 2, c, 10, 12, .8f); Jato(Nuvem(brilhoM!, 40, 1.1f, 7, .3f, c * 5, c, 3, .4f, 1.2f), p + Vector3.Up); for (int i = 0; i < 3; i++) { var n = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .92f, OuterRadius = 1 }, MaterialOverride = CorTiro(c, 5), Position = p, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; float h = i * .8f; Viver(n, .9f, k => { n.Position = p + Vector3.Up * (h + k * 2); n.Scale = new Vector3(1, 1, 1) * (.5f + k * 4) ; }); } Som("invasao", p, 4); }
    /// Explosão atômica: clarão, cogumelo e onda de choque.
    public void Atomica(Vector3 p) { Mats(); Clarao(p + Vector3.Up * 8, new(1, .85f, .6f), 60, 90, 2.2f); Explosao(p, 4.5f); for (int i = 0; i < 6; i++) { int q = i; GetTree().CreateTimer(.12 * i).Timeout += () => { if (IsInstanceValid(this)) Jato(Nuvem(q % 2 == 0 ? fogoM! : fumoM!, 18, 3.5f, 5, 6.5f, q % 2 == 0 ? new(2.6f, 1.1f, .3f) : new(.16f, .13f, .12f, .8f), new(.2f, .16f, .15f), 1.6f, 2.4f, 2.6f), p + Vector3.Up * (2 + q * 3.2f)); }; } GetTree().CreateTimer(.75).Timeout += () => { if (IsInstanceValid(this)) Jato(Nuvem(fumoM!, 44, 6, 11, 8, new(.55f, .25f, .10f, .9f), new(.17f, .14f, .13f), .9f, 2.6f, 5), p + Vector3.Up * 21); }; }
    public void Explosao(Vector3 p, float s, bool som = true)
    {
        Mats(); Clarao(p + Vector3.Up * s, new(1, .55f, .2f), 14 * s, 16 * s, .45f);
        Jato(Nuvem(brilhoM!, 3, .16f, 1, 5 * s, new(4, 2.6f, 1.2f), new(2, .8f, .2f), 0, 1.2f, .2f), p); Jato(Nuvem(fogoM!, 16, .65f, 6 * s, 2.0f * s, new(3.2f, 1.35f, .35f), new(.9f, .16f, .03f), 2, 2, .5f * s), p);
        Jato(Nuvem(fumoM!, 16, 2.6f, 5 * s, 2.3f * s, new(.10f, .09f, .085f, .85f), new(.2f, .18f, .16f), 1.6f, 2.8f, .6f * s), p + Vector3.Up * .4f); Jato(Nuvem(brilhoM!, 26, .9f, 15 * s, .2f, new(5, 2.6f, .8f), new(2, .4f, .1f), -14, .2f, .2f), p);
        if (som) Som(s > 1.4f ? "explosao" : "canhao", p, s > 1.4f ? 6 : -4);
    }
    public static Node3D Incendio(Node pai, Vector3 p, float s, bool luz)
    {
        Mats(); var r = new Node3D { Position = p }; pai.AddChild(r);
        var f = Nuvem(fogoM!, 14, .9f, 1.3f * s, 1.1f * s, new(2.6f, 1.0f, .25f), new(.8f, .12f, .02f), 2.4f, .5f, .45f * s); f.Spread = 25; f.Preprocess = 2; r.AddChild(f);
        var g = Nuvem(fumoM!, 26, 7, 2.6f * s, 2.2f * s, new(.075f, .07f, .068f, .62f), new(.2f, .18f, .165f), .55f, 3.6f, .4f * s); g.Spread = 12; g.Position = new(0, 1.1f * s, 0); g.Preprocess = 7; r.AddChild(g);
        if (luz) r.AddChild(new OmniLight3D { LightColor = new(1, .48f, .16f), LightEnergy = 3.2f * s, OmniRange = 9 * s, Position = new(0, 1.2f, 0) }); return r;
    }
    /// Sopro contínuo de um prédio. tipo: 0 fumaça escura, 1 vapor, 2 fogueira, 3 chama de alívio, 4 faíscas de solda.
    public static CpuParticles3D Sopro(Node pai, Vector3 p, int tipo, float s)
    {
        Mats(); var c = tipo switch
        {
            0 => Nuvem(fumoM!, 14, 5.5f, 1.5f * s, 1.5f * s, new(.16f, .15f, .15f, .5f), new(.34f, .33f, .32f), .5f, 3.2f, .15f * s),
            1 => Nuvem(fumoM!, 16, 5, 1.6f * s, 2.0f * s, new(.86f, .9f, .94f, .34f), new(.9f, .93f, .96f), .55f, 3f, .55f * s),
            2 => Nuvem(fumoM!, 9, 4, .8f * s, .7f * s, new(.42f, .4f, .38f, .34f), new(.5f, .48f, .46f), .4f, 3, .1f),
            3 => Nuvem(fogoM!, 10, .7f, 1.3f * s, .75f * s, new(2.6f, 1.05f, .28f), new(.8f, .14f, .02f), 2.6f, .4f, .1f),
            _ => Nuvem(brilhoM!, 18, .55f, 4.5f * s, .42f * s, new(9, 6.5f, 3.2f), new(5, 1.6f, .3f), -8, .25f, .05f)
        };
        c.Spread = tipo == 4 ? 65 : 14; if (tipo == 4) c.Explosiveness = .75f; c.Position = p; c.Emitting = false; pai.AddChild(c); return c;
    }
    /// Lança as peças da unidade destruída; caem, ficam queimadas no chão e afundam.
    public void Destrocos(IEnumerable<MeshInstance3D> pecas, Vector3 centro, float forca, bool queimar)
    {
        foreach (var m in pecas)
        {
            var g = m.GlobalTransform; var n = new MeshInstance3D { Mesh = m.Mesh }; AddChild(n); n.GlobalTransform = g; if (queimar) n.SetInstanceShaderParameter("burn", .8f);
            var v = ((g.Origin - centro) * new Vector3(1, .3f, 1)).Normalized() * forca * (.4f + GD.Randf()) + Vector3.Up * forca * (.5f + GD.Randf() * .7f); var eixo = new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f).Normalized(); float gira = forca * (.6f + GD.Randf()), ult = 0; bool chao = false;
            RemoveChild(n); Viver(n, 16, k =>
            {
                float t = k * 16, dt = t - ult; ult = t; if (!chao) { v.Y -= 14 * dt; n.Position += v * dt; n.Basis = new Basis(eixo, gira * dt) * n.Basis; float y = Terreno.Altura(n.Position.X, n.Position.Z) + .12f; if (n.Position.Y <= y) { n.Position = n.Position with { Y = y }; if (v.Y < -3) { v = v * new Vector3(.45f, -.25f, .45f); gira *= .4f; } else chao = true; } }
                else if (t > 12) n.Position += Vector3.Down * dt * .35f;
            }); n.Transform = g;
        }
    }
    /// Prédio destruído: treme, afunda queimando e deixa entulho por um tempo.
    public void Desabar(IEnumerable<MeshInstance3D> pecas, Vector3 centro, float lado, float alto)
    {
        float tomba = (GD.Randf() - .5f) * .22f, tomba2 = (GD.Randf() - .5f) * .22f; foreach (var m in pecas) { var g = m.GlobalTransform; var n = new MeshInstance3D { Mesh = m.Mesh }; AddChild(n); n.SetInstanceShaderParameter("burn", .75f); RemoveChild(n); var rel = g.Origin - centro; Viver(n, 3f, k => { float q = Mathf.Min(1, k * 1.5f), a = q * q; var r = Basis.FromEuler(new(tomba * a, 0, tomba2 * a)); n.Transform = new(r * g.Basis, centro + r * rel + Vector3.Down * a * (alto + .6f) + new Vector3(GD.Randf() - .5f, 0, GD.Randf() - .5f) * .12f * (1 - q)); }); n.Transform = g; }
        var part = Kit.Model("sucata"); int qt = lado < 5 ? 1 : lado < 8 ? 3 : 5; for (int i = 0; i < qt; i++) { float ang = i * 2.4f + GD.Randf(), r = i == 0 ? 0 : lado * .3f; var p = centro + new Vector3(Mathf.Cos(ang) * r, -.1f, Mathf.Sin(ang) * r); p.Y = Terreno.Altura(p.X, p.Z) - .1f; float esc = lado * (qt == 1 ? .3f : .22f) * (.8f + GD.Randf() * .4f); foreach (var (_, mesh) in part) { var n = new MeshInstance3D { Mesh = mesh, Position = p, Basis = Basis.FromEuler(new(0, ang, 0)).Scaled(Vector3.One * esc) }; n.SetInstanceShaderParameter("burn", .55f); var b = p; Viver(n, 45, k => n.Position = b + Vector3.Down * (Mathf.Max(0, .03f - k) * 60 + Mathf.Max(0, k - .9f) * 25)); } }
        Poeira(centro, lado * .6f); Poeira(centro + Vector3.Up * 2, lado * .8f);
    }
    public void Cair(Node3D corpo) { var b = corpo.Basis; corpo.GetParent()?.RemoveChild(corpo); float lado = GD.Randf() < .5f ? 1 : -1; Viver(corpo, 14, k => { float t = k * 14; if (t < 1.4f && corpo is Visao vi) vi.Caido(Mathf.Min(1, t / .75f)); corpo.Basis = b * Basis.FromEuler(new(-Mathf.Pi / 2 * Mathf.Min(1, t * t * 5), 0, lado * .3f * Mathf.Min(1, t * 2))); if (t > 11) corpo.Position += Vector3.Down * .004f; }); }

    public override void _Process(double dt)
    {
        agora += dt; for (int i = vivos.Count - 1; i >= 0; i--) { var v = vivos[i]; v.T += (float)dt; if (v.T >= v.Max) { v.N.QueueFree(); vivos.RemoveAt(i); } else v.Passo?.Invoke(v.T / v.Max); }
    }
}
