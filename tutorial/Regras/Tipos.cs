namespace Mini;

public enum Tipo { Centro, Arvore, Pedra, Operario, Soldado }
public enum Ordem { Nada, Andar, Coletar, Atacar, Treinar }

/// Tudo que um jogador pode pedir cabe aqui. A e B mudam de sentido conforme a ordem.
public readonly record struct Comando(int Lado, Ordem Ordem, int Peca, int A, int B = 0);

public sealed record Ficha(int Vida, int Passo, int Visao, int Dano, int Alcance, int Custo, int Preparo);

public static class Fichas
{
    static readonly Dictionary<Tipo, Ficha> todas = new()
    {
        //                     vida passo visão dano alcance custo preparo
        [Tipo.Centro]   = new( 600,    0,    7,   0,      0,    0,      0),
        [Tipo.Arvore]   = new( 100,    0,    0,   0,      0,    0,      0),
        [Tipo.Pedra]    = new(   1,    0,    0,   0,      0,    0,      0),
        [Tipo.Operario] = new(  40,  150,    4,   0,      0,   50,     80),
        [Tipo.Soldado]  = new(  60,  180,    5,   6,      3,   60,    100),
    };
    public static Ficha De(Tipo t) => todas[t];
}

public sealed class Peca
{
    public int Id, Lado, X, Y, Vida, Carga, Alvo, DestX, DestY, Espera;
    public Tipo Tipo;
    public Ordem Ordem;
    public Ficha F => Fichas.De(Tipo);
    public int Cx => X / Mundo.Casa;
    public int Cy => Y / Mundo.Casa;
    public bool Anda => F.Passo > 0;
}
