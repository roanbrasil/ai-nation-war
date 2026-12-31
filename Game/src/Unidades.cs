using Godot; using Cinzas.Core;
namespace Cinzas;
using K = Cinzas.Core.K;
/// Tela com todas as unidades, separadas por era, dizendo onde cada uma é feita e o que falta.
public partial class Hud
{
    public void AbrirUnidades() { if (J.Vitrine || Colono) return; if (J.Rede == null) J.Pausado = true; Unidades(() => { J.Pausado = false; EmJogo(); }); }
    public void Unidades(Action volta)
    {
        bool jogando = !J.Vitrine; var p = J.Meu; var v = Tela("UNIDADES", jogando ? "Verde: pode treinar agora. Branco: falta o prédio. Apagado: falta avançar de era no centro de comando." : "Avance de era no centro de comando para liberar as próximas.", Ciano, true, 34); var h = Linha(v, 14); h.Alignment = BoxContainer.AlignmentMode.Center;
        for (int e = 0; e < 4; e++)
        {
            var c = Coluna(h, 4); c.CustomMinimumSize = new(292, 0); bool aberta = !jogando || p.Era >= e; Txt(c, Defs.EraNames[e], 17, aberta ? Ciano : Cinza);
            foreach (var g in Enum.GetValues<K>().Where(k => k < K.Colony && Defs.Of(k) is { IsUnit: true } d && d.Era == e).GroupBy(k => Defs.Of(k).At))
            {
                bool tem = jogando && J.W.Builds.Exists(b => b.Owner == J.Eu && b.T == g.Key && b.Done); var cor = !aberta ? new Color(.55f, .6f, .64f) : tem ? Verde : Colors.White; Txt(c, Defs.Of(g.Key).Name, 13, Ouro);
                var gr = new GridContainer { Columns = 2 }; gr.AddThemeConstantOverride("h_separation", 6); gr.AddThemeConstantOverride("v_separation", 2); c.AddChild(gr); foreach (var k in g) { var l = Linha(gr, 4); l.CustomMinimumSize = new(143, 32); l.MouseFilter = Control.MouseFilterEnum.Stop; l.TooltipText = $"{Defs.Of(k).Info}\n{Preco(Defs.Of(k).Cost)}"; var im = Img(l, Visao.Icone(J.W, k, -1), 30); im.Modulate = aberta ? Colors.White : new(1, 1, 1, .45f); var t = Txt(l, Defs.Of(k).Name, 12, cor); t.AutowrapMode = TextServer.AutowrapMode.WordSmart; t.CustomMinimumSize = new(105, 0); }
            }
        }
        Op(v, "Voltar", volta);
    }
    static string Preco(int[] c) => string.Join(", ", Enumerable.Range(0, 11).Where(i => c[i] > 0).Select(i => $"{c[i]} {Defs.ResNames[i].ToLower()}"));
    /// O que um prédio produz, para a pessoa saber antes de construir.
    static string Produz(K k) { var l = Defs.TrainedAt(k).Select(x => Defs.Of(x).Name).Concat(Receita.Todas.Where(r => r.Onde == k).Select(r => r.Nome)).ToList(); return l.Count == 0 ? "" : "\nFaz: " + string.Join(", ", l) + "."; }
}
