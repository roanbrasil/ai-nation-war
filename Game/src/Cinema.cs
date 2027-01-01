using Godot;
namespace Cinzas;
/// Espelho d'água: uma câmera refletida no nível da água desenha o mundo em meia resolução, só quando há água na tela.
public partial class Reflexo : Node3D
{
    public const uint SemReflexo = 2; public ShaderMaterial Agua = null!; public Func<Vector2, bool> TemAgua = null!; public Godot.Environment Ceu = null!; SubViewport sv = null!; Camera3D cam = null!; int q; public bool Ativo;
    public override void _Ready() { ProcessPriority = 100; sv = new SubViewport { UseHdr2D = true, Msaa3D = Viewport.Msaa.Disabled, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, PositionalShadowAtlasSize = 0, MeshLodThreshold = 4 }; AddChild(sv); cam = new Camera3D { CullMask = ~SemReflexo, Environment = Ceu }; sv.AddChild(cam); cam.Current = true; Agua.SetShaderParameter("reflexo", sv.GetTexture()); }
    public override void _Process(double dt)
    {
        var c = GetViewport().GetCamera3D(); if (c == null) return; if (q++ % 6 == 0) Ativo = Visivel(c); if (!Ativo) { Agua.SetShaderParameter("reflexo_on", 0f); return; }
        var t = (Vector2I)(GetViewport().GetVisibleRect().Size * GetViewport().GetScreenTransform().Scale / 2); t = new(Mathf.Clamp(t.X, 64, 1280), Mathf.Clamp(t.Y, 64, 720)); if (sv.Size != t) sv.Size = t;
        Vector3 p = c.GlobalPosition, f = -c.GlobalBasis.Z; p.Y = 2 * Terreno.Nivel - p.Y; f.Y = -f.Y; cam.Fov = c.Fov; cam.Near = c.Near; cam.Far = Mathf.Min(c.Far, 400); cam.LookAtFromPosition(p, p + f, Vector3.Up);
        Agua.SetShaderParameter("reflexo_vp", cam.GetCameraProjection() * new Projection(cam.GlobalTransform.AffineInverse())); Agua.SetShaderParameter("reflexo_on", 1f); sv.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
    bool Visivel(Camera3D c)
    {
        var s = GetViewport().GetVisibleRect().Size; for (int j = 0; j <= 8; j++) for (int i = 0; i <= 12; i++) { var p = new Vector2(s.X * i / 12, s.Y * j / 8); Vector3 o = c.ProjectRayOrigin(p), d = c.ProjectRayNormal(p); if (d.Y > -.01f) continue; var h = o + d * ((Terreno.Nivel - o.Y) / d.Y); if (TemAgua(new(h.X, h.Z))) return true; } return false;
    }
}
/// Desfoque de movimento: borra cada ponto na direção em que ele andou desde o quadro anterior. Curto de propósito, para a batalha continuar legível.
public partial class Desfoque : CompositorEffect
{
    const string Codigo = """
        #version 450
        layout(local_size_x=8,local_size_y=8) in;
        layout(set=0,binding=0) uniform sampler2D cor; layout(set=0,binding=1) uniform sampler2D vel; layout(rgba16f,set=0,binding=2) uniform restrict writeonly image2D saida;
        layout(push_constant) uniform P { vec2 tam; float forca; float maximo; } p;
        void main(){ ivec2 i=ivec2(gl_GlobalInvocationID.xy); if(any(greaterThanEqual(i,ivec2(p.tam)))) return; vec2 u=(vec2(i)+0.5)/p.tam; vec4 c=textureLod(cor,u,0.0);
            if(p.maximo>0.0){ vec2 v=textureLod(vel,u,0.0).xy*p.forca*p.tam; float l=length(v); if(l>1.0){ v*=min(1.0,p.maximo/l)/p.tam; float r=fract(52.9829189*fract(dot(vec2(i),vec2(0.06711056,0.00583715)))); vec3 s=vec3(0.0); for(int k=0;k<9;k++) s+=min(textureLod(cor,u+v*((float(k)+r)/9.0-0.5),0.0).rgb,vec3(12.0)); c.rgb=s/9.0; } }
            imageStore(saida,i,c); }
        """;
    RenderingDevice? rd; Rid sombra, linha, amostra; bool falhou; public static float Forca = .6f, Maximo = 26; ulong antes;
    public Desfoque() { EffectCallbackType = EffectCallbackTypeEnum.PostTransparent; NeedsMotionVectors = true; AccessResolvedColor = true; AccessResolvedDepth = true; }
    bool Preparar()
    {
        if (linha.IsValid) return true; if (falhou) return false; rd = RenderingServer.GetRenderingDevice(); if (rd == null) { falhou = true; return false; }
        var spv = rd.ShaderCompileSpirVFromSource(new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = Codigo }); if (spv.CompileErrorCompute != "") { GD.PushError("desfoque: " + spv.CompileErrorCompute); falhou = true; return false; }
        sombra = rd.ShaderCreateFromSpirV(spv); linha = rd.ComputePipelineCreate(sombra); amostra = rd.SamplerCreate(new RDSamplerState { MinFilter = RenderingDevice.SamplerFilter.Linear, MagFilter = RenderingDevice.SamplerFilter.Linear }); return linha.IsValid;
    }
    RDUniform Tex(int b, Rid t) { var u = new RDUniform { UniformType = RenderingDevice.UniformType.SamplerWithTexture, Binding = b }; u.AddId(amostra); u.AddId(t); return u; }
    static RDUniform Img(int b, Rid t) { var u = new RDUniform { UniformType = RenderingDevice.UniformType.Image, Binding = b }; u.AddId(t); return u; }
    public override void _RenderCallback(int tipo, RenderData dados)
    {
        if (!Preparar() || dados.GetRenderSceneBuffers() is not RenderSceneBuffersRD b) return; var t = b.GetInternalSize(); if (t.X == 0 || t.Y == 0) return; ulong ja = Time.GetTicksUsec(); float dt = antes == 0 ? .016f : Mathf.Clamp((ja - antes) / 1e6f, .002f, .1f); antes = ja;
        const uint uso = (uint)(RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.StorageBit); if (!b.HasTexture("ainw", "desfoque")) b.CreateTexture("ainw", "desfoque", RenderingDevice.DataFormat.R16G16B16A16Sfloat, uso, RenderingDevice.TextureSamples.Samples1, t, 1, 1, true, false);
        Rid cor = b.GetColorLayer(0, false), vel = b.GetVelocityLayer(0, false), /* o 'false' é obrigatório: sem ele o 4.8 devolve a imagem com amostras */ tmp = b.GetTextureSlice("ainw", "desfoque", 0, 0, 1, 1); if (!vel.IsValid) return;
        Passar(cor, vel, tmp, t, Forca * Mathf.Min(1, .0167f / dt), Maximo * t.Y / 1080f); Passar(tmp, vel, cor, t, 0, 0);
    }
    void Passar(Rid de, Rid vel, Rid para, Vector2I t, float forca, float max)
    {
        var set = UniformSetCacheRD.GetCache(sombra, 0, [Tex(0, de), Tex(1, vel), Img(2, para)]); var k = new byte[16]; Buffer.BlockCopy(new[] { t.X, t.Y, forca, max }, 0, k, 0, 16); long l = rd!.ComputeListBegin(); rd.ComputeListBindComputePipeline(l, linha); rd.ComputeListBindUniformSet(l, set, 0); rd.ComputeListSetPushConstant(l, k, 16); rd.ComputeListDispatch(l, (uint)(t.X + 7) / 8, (uint)(t.Y + 7) / 8, 1); rd.ComputeListEnd();
    }
    /// Devolve a memória da placa. Precisa rodar antes de o motor desligar a placa de vídeo (ver Opcoes.SoltarLente).
    public void Soltar() { falhou = true; if (rd == null) return; if (sombra.IsValid) rd.FreeRid(sombra); if (amostra.IsValid) rd.FreeRid(amostra); sombra = linha = amostra = default; rd = null; }
}
/// Partículas no ar conforme o planeta: pólen, poeira, neve ou brasa. Acompanham a câmera.
public partial class Ar : GpuParticles3D
{
    public static Ar Novo(int planeta)
    {
        var (n, tam, cor, brilho, grav, vento) = planeta switch { 1 => (420, .055f, new Color(1, .78f, .55f, .34f), 0f, -.05f, 2.2f), 2 => (900, .06f, new Color(.95f, .98f, 1, .75f), 0f, -1.1f, .7f), 3 => (380, .05f, new Color(1, .42f, .10f, .95f), 3.2f, .35f, .6f), _ => (300, .045f, new Color(1, .95f, .72f, .50f), 0f, -.03f, .5f) };
        var g = new Gradient(); g.Offsets = [0, .2f, .8f, 1]; g.Colors = [new(cor, 0), cor, cor, new(cor, 0)]; var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true, AlbedoTexture = Kit.Tex("brilho"), EmissionEnabled = brilho > 0, Emission = cor, EmissionEnergyMultiplier = brilho, BlendMode = brilho > 0 ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix };
        var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new(42, 7, 34), Gravity = new(0, grav * .25f, 0), Direction = new(.86f, 0, .5f), Spread = 35, InitialVelocityMin = vento * .5f, InitialVelocityMax = vento, ScaleMin = .6f, ScaleMax = 1.7f, TurbulenceEnabled = true, TurbulenceNoiseStrength = .35f, TurbulenceNoiseScale = 3, ColorRamp = new GradientTexture1D { Gradient = g } };
        return new Ar { Amount = n, Lifetime = 10, Preprocess = 10, ProcessMaterial = p, DrawPass1 = new QuadMesh { Size = Vector2.One * tam * 2, Material = m }, VisibilityAabb = new(new(-70, -20, -60), new(140, 50, 120)), CastShadow = ShadowCastingSetting.Off, Layers = Reflexo.SemReflexo };
    }
    public override void _Process(double dt) { if (GetViewport().GetCamera3D() is not CameraRts c) return; Visible = c.Zoom < 110; Position = new(c.Alvo.X, 6.5f, c.Alvo.Y); }
}
