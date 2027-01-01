using Godot; using Cinzas.Core;
namespace Cinzas;
/// Trilha: uma música por situação (menu, calmaria, batalha, modos, fim), com passagem suave entre elas. Composta em Art/musica.py.
public partial class Musica : Node
{
    public Jogo J = null!; public string Atual = ""; readonly AudioStreamPlayer[] som = new AudioStreamPlayer[2]; int qual; double calmaDesde, fimDesde = -99; string fim = ""; static readonly Dictionary<string, AudioStreamOggVorbis> faixas = new();
    public const double Folego = 18, Passagem = 2.5; static double Agora => Time.GetTicksMsec() / 1000.0;
    static AudioStreamOggVorbis Faixa(string n) { if (faixas.TryGetValue(n, out var f)) return f; f = AudioStreamOggVorbis.LoadFromBuffer(Kit.Bytes($"snd/m_{n}.ogg")); f.Loop = n is not ("vitoria" or "derrota"); return faixas[n] = f; }
    public override void _Ready() { for (int i = 0; i < 2; i++) AddChild(som[i] = new AudioStreamPlayer { Bus = "Musica", VolumeDb = -60 }); }
    public void Fim(bool ganhou) { fim = ganhou ? "vitoria" : "derrota"; fimDesde = Agora; }
    public void Comecou() { fim = ""; fimDesde = -99; calmaDesde = Agora; }
    /// Qual música combina com o momento.
    public string Escolher()
    {
        if (fim != "") return Agora - fimDesde < 13 ? fim : "tema"; if (J.Vitrine || J.P == null) return "tema"; if (Agora - J.UltCombate < Folego) return "batalha";
        if (J.W.Modo == World.Colonias) return "colonias"; if (J.W.Modo == World.Controle) return "rebelde"; return (int)((Agora - calmaDesde) / 240) % 2 == 0 ? "planicie" : "oficina";
    }
    public override void _Process(double dt)
    {
        string q = Escolher(); if (q != Atual) { Atual = q; qual ^= 1; som[qual].Stream = Faixa(q); som[qual].VolumeDb = q is "batalha" or "vitoria" or "derrota" ? -12 : -40; som[qual].Play(); }
        for (int i = 0; i < 2; i++) { float v = Mathf.DbToLinear(som[i].VolumeDb), alvo = i == qual ? 1 : 0; v = Mathf.MoveToward(v, alvo, (float)(dt / Passagem)); som[i].VolumeDb = Mathf.LinearToDb(Mathf.Max(v, .001f)); if (i != qual && v <= .001f && som[i].Playing) som[i].Stop(); }
    }
}
