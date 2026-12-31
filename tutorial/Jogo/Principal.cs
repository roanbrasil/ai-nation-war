using Godot;
using Mini;

/// Só desenha e traduz cliques em Comando. Nenhuma regra mora aqui.
public partial class Principal : Node3D
{
    static readonly Color[] cores = { new("2f7de1"), new("d8432f") };
    readonly Dictionary<int, Node3D> nos = new();
    readonly Dictionary<int, Vector3> antes = new();
    readonly List<Comando> ordens = new();
    Partida partida = null!; Camera3D camera = null!; Label texto = null!; Image luz = null!; ImageTexture nevoa = null!; MeshInstance3D anel = null!;
    double acumulado; int escolhida; string? foto; int fotoTick;

    public override void _Ready()
    {
        foto = System.Environment.GetEnvironmentVariable("MINI_FOTO");                       // modo foto: dois robôs jogam sozinhos
        int.TryParse(System.Environment.GetEnvironmentVariable("MINI_TICK") ?? "600", out fotoTick);
        partida = foto == null ? new Partida(7, new Robo(1)) : new Partida(7, new Robo(0), new Robo(1));

        camera = new Camera3D { Position = new(10, 17, 23), RotationDegrees = new(-55, 0, 0), Fov = 50 }; AddChild(camera);
        AddChild(new DirectionalLight3D { RotationDegrees = new(-50, -35, 0), ShadowEnabled = true, LightEnergy = 1.3f });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("0b0f14"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("9fb4cc"), AmbientLightEnergy = .6f } });

        luz = Image.CreateEmpty(Mundo.Lado, Mundo.Lado, false, Image.Format.Rgb8); nevoa = ImageTexture.CreateFromImage(luz);
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(Mundo.Lado, Mundo.Lado) }, Position = new(Mundo.Lado / 2f, 0, Mundo.Lado / 2f), MaterialOverride = new StandardMaterial3D { AlbedoTexture = nevoa, Roughness = 1 } });
        anel = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .45f, OuterRadius = .55f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.White, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }, Visible = false }; AddChild(anel);
        texto = new Label { Position = new(16, 12) }; texto.AddThemeFontSizeOverride("font_size", 22); var tela = new CanvasLayer(); tela.AddChild(texto); AddChild(tela);
        Desenhar(1);
    }

    public override void _Process(double delta)
    {
        if (foto != null)
        {
            while (partida.M.Tick < fotoTick && partida.M.Vencedor == Mundo.Neutro) partida.Passo();
            Desenhar(1); if (Engine.GetProcessFrames() < 30) return;                         // espera a primeira imagem ficar pronta
            GetViewport().GetTexture().GetImage().SavePng(foto); GD.Print($"FOTO {foto} tick {partida.M.Tick}"); foto = null; GetTree().Quit(); return;
        }
        acumulado += Math.Min(delta, .25); const double passo = 1.0 / Mundo.TicksPorSegundo;
        while (acumulado >= passo)
        {
            foreach (var p in partida.M.Pecas) antes[p.Id] = Lugar(p);
            partida.Passo(ordens.ToArray()); ordens.Clear(); acumulado -= passo;
        }
        Desenhar((float)(acumulado / passo));
        var v = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down"); camera.Position += new Vector3(v.X, 0, v.Y) * (float)delta * 14;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k && partida.M.Centro(0) is { } c)
        {
            if (k.Keycode == Key.O) ordens.Add(new(0, Ordem.Treinar, c.Id, (int)Tipo.Operario));
            if (k.Keycode == Key.S) ordens.Add(new(0, Ordem.Treinar, c.Id, (int)Tipo.Soldado));
        }
        if (e is not InputEventMouseButton { Pressed: true } b) return;
        var de = camera.ProjectRayOrigin(b.Position); var dir = camera.ProjectRayNormal(b.Position); var chao = de + dir * (-de.Y / dir.Y);
        int cx = Mathf.FloorToInt(chao.X), cy = Mathf.FloorToInt(chao.Z); if (cx < 0 || cy < 0 || cx >= Mundo.Lado || cy >= Mundo.Lado) return;
        var perto = partida.M.Pecas.Where(p => Visivel(p) && Lugar(p).DistanceTo(chao) < 1.1f).OrderBy(p => Lugar(p).DistanceTo(chao)).FirstOrDefault();
        if (b.ButtonIndex == MouseButton.Left) escolhida = perto is { Lado: 0, Anda: true } ? perto.Id : 0;
        if (b.ButtonIndex != MouseButton.Right || escolhida == 0) return;
        ordens.Add(perto switch
        {
            { Tipo: Tipo.Arvore } => new(0, Ordem.Coletar, escolhida, perto.Id),
            { Lado: 1 } => new(0, Ordem.Atacar, escolhida, perto.Id),
            _ => new(0, Ordem.Andar, escolhida, cx, cy),
        });
    }

    static Vector3 Lugar(Peca p) => new(p.X / (float)Mundo.Casa, 0, p.Y / (float)Mundo.Casa);
    bool Visivel(Peca p) => foto != null || partida.M.Visto[0][p.Cy * Mundo.Lado + p.Cx];

    void Desenhar(float parte)
    {
        var m = partida.M; var vivos = new HashSet<int>();
        foreach (var p in m.Pecas)
        {
            vivos.Add(p.Id); if (!nos.TryGetValue(p.Id, out var no)) { no = Criar(p); AddChild(no); nos[p.Id] = no; }
            var agora = Lugar(p); no.Visible = Visivel(p); no.Position = antes.TryGetValue(p.Id, out var a) ? a.Lerp(agora, parte) : agora;
        }
        foreach (int id in nos.Keys.Where(i => !vivos.Contains(i)).ToList()) { nos[id].QueueFree(); nos.Remove(id); antes.Remove(id); }
        for (int y = 0; y < Mundo.Lado; y++) for (int x = 0; x < Mundo.Lado; x++) luz.SetPixel(x, y, foto != null || m.Visto[0][y * Mundo.Lado + x] ? new Color("5d7a48") : new Color("0e1318"));
        nevoa.Update(luz); anel.Visible = nos.ContainsKey(escolhida); if (anel.Visible) anel.Position = nos[escolhida].Position + Vector3.Up * .05f;
        texto.Text = m.Vencedor == Mundo.Neutro ? $"Madeira {m.Madeira[0]}    O: operário (50)    S: soldado (60)" : m.Vencedor == 0 ? "Você venceu" : "Você perdeu";
    }

    static Node3D Criar(Peca p)
    {
        if (p.Tipo == Tipo.Centro && Godot.FileAccess.FileExists("res://casa.glb"))                 // arte entra sem mexer em regra nenhuma
        {
            var doc = new GltfDocument(); var est = new GltfState();
            if (doc.AppendFromFile("res://casa.glb", est) == Error.Ok && doc.GenerateScene(est) is Node3D casa)
            {
                foreach (var q in casa.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
                    for (int i = 0; i < q.Mesh.GetSurfaceCount(); i++)
                        if (q.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D { ResourceName: "time" } mt) { var c = (StandardMaterial3D)mt.Duplicate(); c.AlbedoColor = cores[p.Lado]; q.SetSurfaceOverrideMaterial(i, c); }
                return casa;
            }
        }
        var (tam, cor) = p.Tipo switch
        {
            Tipo.Centro => (new Vector3(1.8f, 1.6f, 1.8f), cores[Math.Max(0, p.Lado)]),
            Tipo.Arvore => (new Vector3(.5f, 1.5f, .5f), new Color("2f5d34")),
            Tipo.Pedra => (new Vector3(.9f, .6f, .9f), new Color("7b8088")),
            Tipo.Operario => (new Vector3(.4f, .7f, .4f), cores[p.Lado].Lightened(.35f)),
            _ => (new Vector3(.45f, 1f, .45f), cores[p.Lado]),
        };
        var n = new Node3D(); n.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = tam }, Position = new(0, tam.Y / 2, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = cor, Roughness = .8f } }); return n;
    }
}
