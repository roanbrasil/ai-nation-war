using System.Collections.Generic;
namespace Cinzas.Core
{
    /// Encomenda: a pessoa paga na hora e o prédio entrega um lote. Enquanto fabrica, a produção automática dele espera.
    public sealed class Receita
    {
        public readonly K Onde; public readonly int Era, Qtd, Tempo; public readonly string Nome, Info; public readonly int[] Custo; public readonly Res Sai; public string Ico => Nome == "Chips de sucata" ? "sucata" : Nome == "Grafeno de carvão" ? "arvore0" : "rec" + (int)Sai;
        Receita(K onde, int era, string nome, Res sai, int qtd, int tempo, int[] custo, string info) { Onde = onde; Era = era; Nome = nome; Sai = sai; Qtd = qtd; Tempo = tempo; Custo = custo; Info = info; }
        // a posição na lista é o número da ordem na rede: acrescentar só no fim
        public static readonly Receita[] Todas =
        {
            new Receita(K.ChipFab, 1, "Lote de chips", Res.Chips, 20, 200, Defs.C(silicon: 30, gold: 15), "Rende mais e sai mais rápido que a produção automática."),
            new Receita(K.ChipFab, 1, "Chips de sucata", Res.Chips, 10, 200, Defs.C(iron: 80, gold: 40), "Para quando falta silício."),
            new Receita(K.Refinery, 1, "Lote de grafeno", Res.Graphene, 20, 200, Defs.C(graphite: 30, gold: 15), "Rende mais e sai mais rápido que a produção automática."),
            new Receita(K.Refinery, 1, "Grafeno de carvão", Res.Graphene, 10, 200, Defs.C(wood: 120), "Para quando falta grafite."),
            new Receita(K.OilRig, 1, "Perfuração funda", Res.Oil, 40, 200, Defs.C(iron: 40), "Um jato de petróleo de uma vez."),
            new Receita(K.Farm, 0, "Colheita com adubo", Res.Food, 80, 250, Defs.C(wood: 50), "Comida extra. Os operários continuam colhendo."),
            new Receita(K.Depot, 1, "Fundir ferro", Res.Iron, 60, 200, Defs.C(wood: 60, stone: 60), "Troca madeira e pedra por ferro."),
            new Receita(K.Depot, 1, "Vender madeira", Res.Gold, 40, 200, Defs.C(wood: 100), "Troca madeira por ouro."),
        };
        public static Receita? De(int q) => q >= Tech.Lote && q - Tech.Lote < Todas.Length ? Todas[q - Tech.Lote] : null;
    }
}
