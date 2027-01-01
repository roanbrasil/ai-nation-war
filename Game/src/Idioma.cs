using System.Text.RegularExpressions; using Godot;
namespace Cinzas;
/// Português é o texto do código; aqui fica o inglês. O Godot chama _GetMessage para cada rótulo, botão e dica, então trocar o idioma vale na hora.
public partial class Idioma : Translation
{
    public static bool En => TranslationServer.GetLocale().StartsWith("en"); static Idioma? ing; static readonly Dictionary<string, string> feito = new(); static readonly HashSet<string> faltou = new(); static readonly bool caça = OS.GetEnvironment("AINW_FALTA") != "";
    public static void Usar(string l) { if (ing == null) { ing = new Idioma { Locale = "en" }; TranslationServer.AddTranslation(ing); } TranslationServer.SetLocale(l == "en" ? "en" : "pt_BR"); }
    public override StringName _GetMessage(StringName s, StringName contexto) => En ? Trad(s.ToString()) : s; // o Godot cai no inglês quando o idioma atual não tem tradução
    /// Para texto desenhado direto na tela.
    public static string T(string s) => En ? Trad(s) : s;
    static string Trad(string s)
    {
        if (s.Length < 2 || !s.Any(char.IsLetter)) return s; if (feito.TryGetValue(s, out var r)) return r; if (feito.Count > 3000) feito.Clear(); return feito[s] = Faz(s);
    }
    static string Faz(string s)
    {
        if (Frases.TryGetValue(s, out var r)) return r; if (s.Contains('\n')) return string.Join("\n", s.Split('\n').Select(Trad));
        foreach (var (p, f) in Moldes) { var m = p.Match(s); if (m.Success) return f(m.Groups.Values.Skip(1).Select(g => g.Value).ToArray()); }
        int i = s.IndexOf(". "); if (i > 0 && i < s.Length - 2) return Trad(s[..(i + 1)]) + " " + Trad(s[(i + 2)..]); if (s.Contains(", ")) return string.Join(", ", s.Split(", ").Select(Trad)); if (s.EndsWith('.') && Frases.TryGetValue(s[..^1], out r)) return r + ".";
        if (Minusculas.TryGetValue(s, out r)) return r; if (caça && faltou.Add(s)) GD.Print("SEM INGLÊS: ", s); return s;
    }
    static (Regex, Func<string[], string>) M(string p, Func<string[], string> f) => (new Regex("^" + p + "$", RegexOptions.Compiled), f);
    static readonly (Regex, Func<string[], string>)[] Moldes =
    [
        M(@"Leva (\d+) segundos\.", g => $"Takes {g[0]} seconds."), M(@"(.+): pronto", g => $"{Trad(g[0])}: ready"),
        M(@"Faz: (.+)\.", g => $"Makes: {Trad(g[0])}."),
        // modos Fora de Controle e Colônias
        M(@"(Logística|Tática|Infiltração|Núcleo) (\d)", g => $"{Trad(g[0])} {g[1]}"), M(@"Infecção em (.+), nível (\d)", g => $"Infection in {Trad(g[0])}, level {g[1]}"), M(@"SURTO em (.+)! A IA se espalhou", g => $"OUTBREAK in {Trad(g[0])}! The AI has spread"), M(@"CRISE: a IA evoluiu e tomou (.+)", g => $"CRISIS: the AI evolved and took {Trad(g[0])}"), M(@"(.+) está limpa", g => $"{Trad(g[0])} is clean"), M(@"(.+) caiu para o nível (\d)", g => $"{Trad(g[0])} dropped to level {g[1]}"), M(@"IA de (.+) extinta", g => $"{Trad(g[0])} AI eradicated"),
        M(@"Antivírus de (.+) pronto", g => $"{Trad(g[0])} antivirus ready"), M(@"Antivírus de (.+) em produção\. Proteja o centro de comando\.", g => $"{Trad(g[0])} antivirus in production. Protect the command center."), M(@"Antivírus de (.+) liberado: pesquise no centro de comando\.", g => $"{Trad(g[0])} antivirus unlocked: research it at the command center."), M(@"Antivírus: (.+)", g => $"Antivirus: {Trad(g[0])}"), M(@"Precisa de (\d+) fragmentos desta família\. Depois, .+", g => $"Needs {g[0]} fragments of this family. After that, cleaning its cities takes half the time. All four antiviruses win the match."),
        M(@"Fragmentos: (\d+)/(\d+)\. Limpe cidades de (.+)", g => $"Fragments: {g[0]}/{g[1]}. Clean {Trad(g[2])} cities"), M(@"Limpe cidades de (.+): faltam (\d+) fragmentos\. .+", g => $"Clean {Trad(g[0])} cities: {g[1]} more fragments needed. A level 3 city that gets worse causes an outbreak."), M(@"Leve os soldados até uma cidade infectada e (.+) nela\. .+", g => $"Take your soldiers to an infected city and {Trad(g[0])} it. Each cleaned level gives 1 antivirus fragment."),
        M(@"Infecção nível (\d) de 3\. .+", g => $"Infection level {g[0]} of 3. Send soldiers with the right button to clean it."), M(@"Vizinhas: (.+)\.", g => $"Neighbors: {Trad(g[0])}."), M(@"Surtos (\d+)/(\d+)", g => $"Outbreaks {g[0]}/{g[1]}"), M(@"Modo: (.+)", g => $"Mode: {Trad(g[0])}"),
        M(@"Vence quem fizer (\d+) pontos", g => $"First to {g[0]} points wins"), M(@"rota (\d+)", g => $"route {g[0]}"), M(@"guarda (\d+)", g => $"guard {g[0]}"), M(@"invenções (\d+)", g => $"inventions {g[0]}"), M(@"Produção em (\S+), depois:", g => $"Production in {g[0]}, then:"), M(@"(\d+)/(\d+) pontos", g => $"{g[0]}/{g[1]} points"), M(@"Mercado \(M\): (\d+) na mesa", g => $"Market (M): {g[0]} on the table"), M(@"Seu porto troca por (\d) para 1\.", g => $"Your port trades {g[0]} for 1."), M(@"Banco: (\d+) por (\d+)", g => $"Bank: {g[0]} for {g[1]}"), M(@"(\d+) por (\d+)", g => $"{g[0]} for {g[1]}"),
        M(@"(.+) propôs uma troca", g => $"{Trad(g[0])} proposed a trade"), M(@"(.+) aceitou a sua troca", g => $"{Trad(g[0])} accepted your trade"), M(@"Setor libertado: \+(\d+) de (.+)", g => $"Sector freed: +{g[0]} {Trad(g[1])}"), M(@"IA rebelde tomou um setor de (.+)", g => $"The rebel AI took a {Trad(g[0])} sector"), M(@"Você tem (.+): 2 pontos", g => $"You hold {Trad(g[0])}: 2 points"), M(@"(.+) tem (a maior rota|a melhor guarda)", g => $"{Trad(g[0])} holds {Trad(g[1])}"), M(@"Vale 1 ponto\. Cada nação pode criar até (\d)\.", g => $"Worth 1 point. Each nation can create up to {g[0]}."), M(@"Recebe: (.+)\.", g => $"Receives: {Trad(g[0])}."), M(@"(comida|madeira|pedra|ferro|ouro) (\d)x", g => $"{Trad(g[0])} {g[1]}x"), M(@"(.+)\. Marca o recurso deste setor\.", g => $"{Trad(g[0])}. Marks this sector's resource."), M(@"(.+) chegou primeiro aos 10 pontos\.", g => $"{Trad(g[0])} reached 10 points first."),
        M(@"Vida (-?\d+)/(\d+)", g => $"Health {g[0]}/{g[1]}"), M(@"Vida (\d+)\.?", g => $"Health {g[0]}"), M(@"Vida (\d+), ataque (\d+), alcance (\d+)\.?", g => $"Health {g[0]}, attack {g[1]}, range {g[2]}"),
        M(@"(.+): tira (\d+) por (golpe|tiro), (\S+) por segundo, alcance (\d+)", g => $"{Trad(g[0])}: {g[1]} per {(g[2] == "tiro" ? "shot" : "hit")}, {g[3]} per second, range {g[4]}"), M(@"Contra (.+)", g => "Versus " + Trad(g[0])), M(@"(infantaria|veículos e robôs|aeronaves|prédios) −(\d+)", g => $"{Trad(g[0])} −{g[1]}"),
        M(@"Forte contra ([^.]+)", g => "Strong against " + Trad(g[0])), M(@"Ocupa (\d+) de população\.?", g => $"Uses {g[0]} population"), M(@"Gasta (\d+) de energia\.", g => $"Uses {g[0]} energy."),
        M(@"Patente: (.+), (\d+)/(\d+) abates para subir", g => $"Rank: {Trad(g[0])}, {g[1]}/{g[2]} kills to promote"), M(@"Patente: (.+), a mais alta", g => $"Rank: {Trad(g[0])}, the highest"), M(@"Nível (\d)/5 • \+(\d+)% vida( e dano)?(?: • (.+))?", g => $"Level {g[0]}/5 • +{g[1]}% health{(g[2] == "" ? "" : " and damage")}{(g[3] == "" ? "" : " • " + (g[3] == "máximo" ? "max" : g[3]))}"),
        M(@"Coletando (.+), leva (\d+)/(\d+)", g => $"Gathering {Trad(g[0])}, carrying {g[1]}/{g[2]}"), M(@"Carga (\d+)/(\d+)\. (.+)", g => $"Cargo {g[0]}/{g[1]}. {Trad(g[2])}"), M(@"(\d+)× ([^,]+)", g => $"{g[0]}× {Trad(g[1])}"), M(@"([^.]+)\. Invisível", g => Trad(g[0]) + ". Invisible"),
        M(@"Em construção: (\d+)%\. ?(.*)", g => $"Under construction: {g[0]}%. {Trad(g[1])}"), M(@"Construções resistem (\d+)% a mais\.", g => $"Buildings are {g[0]}% tougher."), M(@"Tropas batem (\d+)% mais forte em construções\.", g => $"Troops hit buildings {g[0]}% harder."), M(@"resistência \+(\d+)%", g => $"resistance +{g[0]}%"), M(@"Gerando (\d+) agora\.", g => $"Generating {g[0]} now."), M(@"Trabalhando: (\d)/3", g => $"Working: {g[0]}/3"), M(@"Invadida! Implode em (\d+) s", g => $"Hacked! Implodes in {g[0]} s"), M(@"IMPLOSÃO (\d+)", g => $"IMPLOSION {g[0]}"),
        M(@"(\d+) reféns presos\.", g => $"{g[0]} hostages held."), M(@"(\d+) reféns", g => $"{g[0]} hostages"), M(@"Restam (\d+)\.", g => $"{g[0]} left."), M(@"(\d+) escolhidos", g => $"{g[0]} selected"), M(@"(.+): (\d+)% de chance", g => $"{Trad(g[0])}: {g[1]}% chance"),
        M(@"Falta (\d+ de .+)", g => "Need " + string.Join(", ", g[0].Split(", ").Select(x => Trad(x)))), M(@"(\d+) de (.+)", g => $"{g[0]} {Trad(g[1])}"), M(@"Precisa da (.+)", g => $"Requires the {Trad(g[0])}"), M(@"Só (\d+|um) por nação", g => $"Only {(g[0] == "um" ? "one" : g[0])} per nation"), M(@"Máximo de (\d+)\.?", g => $"Maximum of {g[0]}"),
        M(@"Avançar: (.+)", g => "Advance: " + Trad(g[0])), M(@"(Armas|Blindagem|Coleta), nível (\d)", g => $"{Trad(g[0])}, level {g[1]}"), M(@"(\d+) (comida|madeira|pedra|ferro|ouro|silício|grafite|grafeno|petróleo|urânio|chips)", g => $"{g[0]} {Trad(g[1])}"),
        M(@"(.+): (\d+) de (\d+)(\. Armazém cheio: construa outro\.)?", g => $"{Trad(g[0])}: {g[1]} of {g[2]}{(g[3] == "" ? "" : ". Storage full: build another depot.")}"), M(@"Operários parados: (\d+) \(\.\)", g => $"Idle workers: {g[0]} (.)"), M(@"Parados: (\d+)", g => $"Idle: {g[0]}"),
        M(@"(\d+) partes de muro, (\d+) de pedra", g => $"{g[0]} wall pieces, {g[1]} stone"), M(@"Grupo (\d) salvo", g => $"Group {g[0]} saved"), M(@"Ataque: (.+)", g => "Under attack: " + Trad(g[0])), M(@"(.+): pesquisa concluída", g => Trad(g[0]) + ": research complete"), M(@"(.+) pronto", g => Trad(g[0]) + " ready"),
        M(@"(.+) foi invadida e vai implodir", g => Trad(g[0]) + " was hacked and will implode"), M(@"(.+) foi invadido pelo inimigo", g => Trad(g[0]) + " was hacked by the enemy"), M(@"(.+) agora é seu", g => Trad(g[0]) + " is now yours"), M(@"(.+) vai implodir", g => Trad(g[0]) + " will implode"), M(@"(.+): o jogador saiu, o computador assumiu", g => Trad(g[0]) + ": player left, the computer took over"), M(@"(.+): o jogador voltou", g => Trad(g[0]) + ": player is back"),
        M(@"(.+): (clique|toque) no lugar( e arraste para fazer a linha)?\. ?(.*)", g => $"{Trad(g[0])}: {(g[1] == "toque" ? "tap" : "click")} the spot{(g[2] == "" ? "" : " and drag to draw a line")}. {Trad(g[3])}"),
        M(@"Escolha um operário e (.+) numa árvore, mina ou cervo para coletar\. Mande o veículo explorador iluminar o mapa escuro\.", g => $"Select a worker and {Trad(g[0])} a tree, mine or deer to gather. Send the scout vehicle to light up the dark map."), M(@"Escolha o centro de comando e treine operários\. Cada um custa 50 de comida\. \((\d+)/5\)", g => $"Select the command center and train workers. Each one costs 50 food. ({g[0]}/5)"),
        M(@"Treine 4 soldados no quartel\. Eles também protegem dos lobos\. \((\d)/4\)", g => $"Train 4 soldiers at the barracks. They also keep the wolves away. ({g[0]}/4)"), M(@"Junte um exército e destrua o centro de comando inimigo\. \((\d+)/25\)", g => $"Raise an army and destroy the enemy command center. ({g[0]}/25)"),
        M(@"Endereço desta sala: (.*)\. Quem estiver na mesma rede entra com ele\.", g => $"Room address: {g[0].Replace(" ou ", " or ")}. Anyone on the same network can join with it."), M(@"(.+) \(você\)", g => g[0] + " (you)"), M(@"(.+), (\d+) min (\d+) s de guerra\.", g => $"{Trad(g[0])}, {g[1]} min {g[2]} s of war."), M(@"(\d) naç(?:ão|ões)", g => $"{g[0]} nation{(g[0] == "1" ? "" : "s")}"), M(@"(Salvo automático|Salvo rápido)(   .+)", g => (g[0] == "Salvo rápido" ? "Quick save" : "Autosave") + g[1]), M(@"([^()]+) \(([^()]+)\)", g => $"{Trad(g[0])} ({Trad(g[1])})"),
    ];
    static readonly Dictionary<string, string> Minusculas = new() { ["comida"] = "food", ["madeira"] = "wood", ["pedra"] = "stone", ["ferro"] = "iron", ["ouro"] = "gold", ["silício"] = "silicon", ["grafite"] = "graphite", ["grafeno"] = "graphene", ["petróleo"] = "oil", ["urânio"] = "uranium", ["chips"] = "chips", ["soldados"] = "soldiers", ["veículos e robôs"] = "vehicles and robots", ["aeronaves"] = "aircraft", ["prédios"] = "buildings", ["infantaria"] = "infantry", ["toque"] = "tap", ["clique com o botão direito"] = "right-click", ["para aprender"] = "for learning" };
    static readonly Dictionary<string, string> Frases = LerFrases("""
UNIDADES|UNITS
População máxima: fica na fila e nasce quando abrir vaga|Maximum population: it waits in the queue until there is room
Sem moradia: fica na fila até você construir um alojamento|No housing: it waits in the queue until you build more
Na fila, esperando vaga na população|In the queue, waiting for population room
Lote de chips|Chip batch
Chips de sucata|Scrap chips
Lote de grafeno|Graphene batch
Grafeno de carvão|Charcoal graphene
Perfuração funda|Deep drilling
Colheita com adubo|Fertilized harvest
Fundir ferro|Smelt iron
Vender madeira|Sell wood
Rende mais e sai mais rápido que a produção automática.|Yields more and finishes faster than automatic production.
Para quando falta silício.|For when silicon runs short.
Para quando falta grafite.|For when graphite runs short.
Um jato de petróleo de uma vez.|A burst of oil all at once.
Comida extra. Os operários continuam colhendo.|Extra food. Workers keep harvesting.
Troca madeira e pedra por ferro.|Turns wood and stone into iron.
Troca madeira por ouro.|Turns wood into gold.
Fila cheia|Queue is full
Armazém cheio: construa outro ou gaste|Storage is full: build another one or spend
Unidades|Units
Unidades (U)|Units (U)
Verde: pode treinar agora. Branco: falta o prédio. Apagado: falta avançar de era no centro de comando.|Green: you can train it now. White: the building is missing. Dimmed: advance the age at the command center first.
Avance de era no centro de comando para liberar as próximas.|Advance the age at the command center to unlock the next ones.
Construa a fábrica de veículos (menu Exército) e faça tanques.|Build the vehicle factory (Army menu) and make tanks.
Construa a refinaria: ela faz o grafeno dos helicópteros e dos robôs pesados.|Build the refinery: it makes the graphene for helicopters and heavy robots.
Construa a base aérea (menu Exército) e faça helicópteros, caças e drones.|Build the air base (Army menu) and make helicopters, fighters and drones.
Conquista|Conquest
Fora de Controle|Out of Control
Colônias|Colonies
CONQUISTA|CONQUEST
FORA DE CONTROLE|OUT OF CONTROL
COLÔNIAS|COLONIES
Logística|Logistics
Tática|Tactical
Infiltração|Infiltration
Núcleo|Core
Nova partida|New game
ESCOLHA O MODO DE JOGO|CHOOSE THE GAME MODE
MODO DE JOGO|GAME MODE
MODOS DE JOGO|GAME MODES
Modos de jogo|Game modes
ALIADOS DO COMPUTADOR|COMPUTER ALLIES
DIFICULDADE|DIFFICULTY
Você contra as outras nações. Construa a base, avance de era e destrua os centros de comando inimigos.|You against the other nations. Build your base, advance through the ages and destroy the enemy command centers.
Todos juntos contra a IA rebelde. Ela infecta cidades e se espalha pela rede. Criem os quatro antivírus antes do oitavo surto.|Everyone together against the rebel AI. It infects cities and spreads through the network. Create the four antiviruses before the eighth outbreak.
Corrida por 10 pontos num tabuleiro de setores. Funde colônias, abra estradas e negocie. A produção segue uma fila à vista de todos.|A race to 10 points on a board of sectors. Found colonies, open roads and trade. Production follows a queue everyone can see.
1 a 4 jogadores|1 to 4 players
1 a 4 jogadores no mesmo time, 15 a 30 min|1 to 4 players on the same team, 15 to 30 min
1 a 4 jogadores, 15 a 25 min|1 to 4 players, 15 to 25 min
Próxima infecção|Next infection
Próxima crise|Next crisis
Extinta|Eradicated
Antivírus pronto|Antivirus ready
Antivírus já criado|Antivirus already created
Limpando a infecção|Cleaning the infection
Cidade limpa.|Clean city.
Com o antivírus, a limpeza leva metade do tempo.|With the antivirus, cleaning takes half the time.
Cidades limpas|Levels cleaned
Os quatro antivírus funcionaram. A IA voltou ao controle.|The four antiviruses worked. The AI is back under control.
Foram surtos demais. A IA tomou a rede.|Too many outbreaks. The AI took over the network.
Todas as bases caíram. A IA tomou a rede.|Every base fell. The AI took over the network.
Seu centro de comando caiu, mas os aliados continuam lutando.|Your command center fell, but your allies are still fighting.
Sua rede de colônias chegou primeiro aos 10 pontos.|Your colony network reached 10 points first.
Colônia|Colony
Metrópole|Metropolis
Estrada|Road
Invenção|Invention
Pontos|Points
Rota|Route
Guarda|Guard
Invenções|Inventions
a maior rota|the longest route
a melhor guarda|the best guard
Metrópole pronta|Metropolis ready
Invenção pronta: 1 ponto|Invention ready: 1 point
Vale 1 ponto. Recebe dos três setores vizinhos.|Worth 1 point. Receives from the three neighboring sectors.
Vale 2 pontos e recebe em dobro dos setores vizinhos.|Worth 2 points and receives double from the neighboring sectors.
Leva a sua rede até o próximo canto do tabuleiro.|Takes your network to the next corner of the board.
Constrói colônias e estradas.|Builds colonies and roads.
Liberta setores tomados pela IA. Cada robô derrubado conta para a melhor guarda.|Frees sectors taken by the AI. Each robot destroyed counts toward the best guard.
Promover a metrópole|Upgrade to metropolis
Passa a valer 2 pontos e recebe em dobro dos setores vizinhos.|Becomes worth 2 points and receives double from the neighboring sectors.
Você já criou todas as invenções|You have already created every invention
Nenhum canto livre ao alcance: estenda a estrada|No free corner within reach: extend your road
Nenhum lugar livre para estrada|No free place for a road
A colônia precisa de um canto livre ligado à sua estrada|A colony needs a free corner connected to your road
A estrada precisa continuar a sua rede|The road must continue your network
Zona morta|Dead zone
TOMADO PELA IA|TAKEN BY THE AI
MERCADO|MARKET
Mercado (M)|Market (M)
Eu dou|I give
Eu recebo|I receive
dou|give
recebo|receive
por|for
O banco pede 4 por 1. Uma colônia num porto melhora a troca.|The bank asks 4 for 1. A colony at a port improves the rate.
Propor aos outros jogadores|Offer to the other players
Proposta aberta por 45 segundos|Offer open for 45 seconds
PROPOSTAS NA MESA|OFFERS ON THE TABLE
Retirar|Withdraw
Aceitar|Accept
Obra em andamento.|Construction in progress.
A IA tomou um setor seu e ele parou de produzir. Mande soldados para lá.|The AI took one of your sectors and it stopped producing. Send soldiers there.
Dá para fundar uma colônia: escolha um operário e Colônia. Os cantos livres piscam em verde.|You can found a colony: select a worker and Colony. Free corners pulse in green.
Escolha uma colônia e promova a metrópole: 2 pontos e produção em dobro.|Select a colony and upgrade it to a metropolis: 2 points and double production.
Construa uma estrada para alcançar um canto novo.|Build a road to reach a new corner.
Suas colônias recebem sozinhas quando um setor vizinho aparece na fila, à direita. Os pontos brancos mostram quantas vezes ele vem por volta.|Your colonies receive on their own when a neighboring sector comes up in the queue on the right. The white dots show how often it comes up per round.
Falta algum recurso? Troque no Mercado com o banco ou com os outros.|Short on a resource? Trade in the Market with the bank or the other players.
O modo clássico. Vence quem destruir o centro de comando dos outros.|The classic mode. Whoever destroys the other command centers wins.
Todas as nações são aliadas e enxergam juntas.|All nations are allies and share vision.
A IA tem quatro famílias, com três cidades cada.|The AI has four families with three cities each.
De tempos em tempos uma cidade piora, do nível 1 ao 3.|From time to time a city gets worse, from level 1 to 3.
Se já estava no 3, acontece um surto: as vizinhas pioram e uma tropa ataca a base mais próxima.|If it was already at 3, there is an outbreak: its neighbors get worse and a force attacks the nearest base.
Soldados na cerca limpam a cidade. Cada nível limpo dá 1 fragmento ao time.|Soldiers at the fence clean the city. Each cleaned level gives the team 1 fragment.
Com 5 fragmentos de uma família, o centro de comando pesquisa o antivírus dela.|With 5 fragments of a family, the command center researches its antivirus.
A família com antivírus e as três cidades limpas é extinta.|A family with an antivirus and its three cities clean is eradicated.
Vitória: quatro antivírus. Derrota: oito surtos ou todas as bases destruídas.|Victory: four antiviruses. Defeat: eight outbreaks or every base destroyed.
Ninguém ataca ninguém: vence quem fizer 10 pontos.|Nobody attacks anybody: the first to 10 points wins.
Colônia vale 1, metrópole vale 2, cada invenção vale 1.|A colony is worth 1, a metropolis 2, each invention 1.
Maior rota, a partir de 5 estradas: 2 pontos.|Longest route, from 5 roads up: 2 points.
Melhor guarda, a partir de 5 robôs derrubados: 2 pontos.|Best guard, from 5 robots destroyed up: 2 points.
Colônias ficam nos cantos dos setores, ligadas às suas estradas e nunca em cantos vizinhos.|Colonies stand on sector corners, connected to your roads and never on neighboring corners.
A fila à direita mostra quais setores produzem a seguir.|The queue on the right shows which sectors produce next.
Troque com o banco, com os portos ou com os outros jogadores.|Trade with the bank, the ports or the other players.
A IA rebelde toma setores: eles param até alguém derrotar os robôs.|The rebel AI takes sectors: they stop until someone defeats the robots.
Comida|Food
Madeira|Wood
Pedra|Stone
Ferro|Iron
Ouro|Gold
Silício|Silicon
Grafite|Graphite
Grafeno|Graphene
Petróleo|Oil
Urânio|Uranium
Chips|Chips
Era da Sobrevivência|Age of Survival
Era da Indústria|Age of Industry
Era do Grafeno|Age of Graphene
Era Nuclear|Nuclear Age
Robôs, tanques, navios, chips e grafeno liberados|Robots, tanks, ships, chips and graphene unlocked
Aviões, lasers, comandos e AI Security liberados|Aircraft, lasers, commandos and AI Security unlocked
Usina nuclear e canhão de trilho liberados|Nuclear plant and railgun unlocked
Avançar de era|Age advance
Armas melhores|Better weapons
Blindagem melhor|Better armor
Coleta mais rápida|Faster gathering
Chave de invasão|Hacking key
Brasil|Brazil
Estados Unidos|United States
China|China
Japão|Japan
França|France
Canadá|Canada
Rússia|Russia
Reino Unido|United Kingdom
IAs rebeldes|Rebel AIs
Comida e madeira 20% mais rápidas|Food and wood 20% faster
Aeronaves 20% mais baratas|Aircraft 20% cheaper
Constrói 25% mais rápido|Builds 25% faster
Robôs 20% mais baratos|Robots 20% cheaper
Usinas geram 25% mais energia|Power plants make 25% more energy
Minas e petróleo rendem 20% mais|Mines and oil yield 20% more
Tanques e artilharia 20% mais baratos|Tanks and artillery 20% cheaper
Navios 25% mais baratos|Ships 25% cheaper
Terra|Earth
Marte|Mars
Europa|Europa
Vulcânia|Vulcania
Equilibrada|Balanced
Vento forte, sol fraco, minas ricas|Strong wind, weak sun, rich mines
Lua gelada: muito petróleo, pouca comida|Frozen moon: plenty of oil, little food
Lagos de lava, sol forte, pouco vento|Lava lakes, strong sun, little wind
Recruta|Recruit
Cabo|Corporal
Sargento|Sergeant
Tenente|Lieutenant
Capitão|Captain
Série I|Series I
Série II|Series II
Série III|Series III
Série IV|Series IV
Série Ômega|Omega Series
Ferramentas|Tools
Canhão de trilho|Railgun
Canhão duplo|Twin cannon
Canhão duplo de 30 mm|Twin 30 mm cannon
Canhão naval duplo|Twin naval gun
Canhões de plasma|Plasma cannons
Canhões rotativos|Rotary cannons
Feixe de laser|Laser beam
Garra hidráulica|Hydraulic claw
Metralhadora 12,7 mm|12.7 mm machine gun
Mísseis antiaéreos|Anti-air missiles
Mísseis ar-ar|Air-to-air missiles
Mísseis e canhão|Missiles and cannon
Mordida|Bite
Presas|Tusks
Torre de guarda|Guard turret
Metralhadora leve|Light machine gun
Fuzil de assalto|Assault rifle
Lança-foguetes de ombro|Shoulder rocket launcher
Rifle de precisão|Precision rifle
Carabina silenciada|Silenced carbine
Canhão de 120 mm|120 mm cannon
Obuseiro de 155 mm|155 mm howitzer
Fuzil de plasma|Plasma rifle
Canhões duplos|Twin cannons
Operário|Worker
Coleta, caça, constrói e conserta prédios e máquinas.|Gathers, hunts, builds, and repairs buildings and machines.
Veículo explorador|Scout vehicle
Rápido e com visão longa. Ilumina o mapa escuro.|Fast, with long sight. Lights up the dark map.
Fuzileiro|Rifleman
Infantaria básica. Acerta aeronaves.|Basic infantry. Can hit aircraft.
Lança-foguetes|Rocket trooper
Forte contra veículos, robôs, aeronaves e prédios.|Strong against vehicles, robots, aircraft and buildings.
Franco-atirador|Sniper
Alcance longo contra infantaria.|Long range against infantry.
Comando|Commando
Elite. Invisível de longe, sabota prédios. Máximo de 3.|Elite. Invisible from afar, sabotages buildings. Maximum of 3.
Médico|Medic
Cura humanos próximos. Mande tratar um ferido e ele vai até lá.|Heals nearby humans. Send it to a wounded unit and it goes there.
Tanque|Tank
Blindado principal. Resistente e forte.|Main armor. Tough and strong.
Caminhão-canhão|Gun truck
Destrói prédios de longe. Fraco de perto.|Destroys buildings from afar. Weak up close.
Blindado de transporte|Armored carrier
Leva 8 soldados ou robôs leves.|Carries 8 soldiers or light robots.
Drone coletor|Gatherer drone
Coleta e constrói. Não come: gasta 1 de energia.|Gathers and builds. Does not eat: uses 1 energy.
Cão-robô|Robot dog
Rápido, morde de perto. Bom contra atiradores.|Fast, bites up close. Good against shooters.
Humanoide|Humanoid
Soldado de IA. Mais resistente que o fuzileiro.|AI soldier. Tougher than the rifleman.
Titã|Titan
Humanoide gigante com canhão rotativo.|Giant humanoid with a rotary cannon.
Aranha de combate|Combat spider
Quatro pernas e dois canhões de plasma.|Four legs and two plasma cannons.
Canhão de trilho|Railgun
Seis pernas. O tiro mais longo do jogo.|Six legs. The longest shot in the game.
Helicóptero de ataque|Attack helicopter
Voa sobre tudo. Bom contra veículos.|Flies over everything. Good against vehicles.
Caça|Fighter
O mais rápido. Domina o céu.|The fastest. Rules the sky.
Drone de ataque|Attack drone
Barato e ágil. Bom em enxame.|Cheap and agile. Good in swarms.
Helicóptero de carga|Cargo helicopter
Leva 8 soldados ou robôs leves pelo ar.|Airlifts 8 soldiers or light robots.
Lancha|Patrol boat
Barco rápido. Acerta aeronaves.|Fast boat. Can hit aircraft.
Destróier|Destroyer
Bombardeia a costa de longe.|Bombards the coast from afar.
Navio de transporte|Transport ship
Leva 12 unidades, até tanques.|Carries 12 units, even tanks.
Centro de comando|Command center
Treina operários, recebe recursos e avança de era.|Trains workers, receives resources and advances the age.
Alojamento|Housing
Moradia: abriga 8 pessoas, e 10, 12 e 16 nas eras seguintes. Limite de 250.|Housing: room for 8 people, then 10, 12 and 16 in later ages. The limit is 250.
Armazém|Depot
Guarda mais 400 de cada recurso. Ponto de entrega: faça perto das minas.|Stores 400 more of each resource. Drop-off point: build it near the mines.
Plantação|Farm
Comida sem fim. Até 3 operários trabalham nela.|Endless food. Up to 3 workers can work on it.
Quartel|Barracks
Treina soldados humanos.|Trains human soldiers.
Centro de robótica|Robotics center
Monta robôs com inteligência artificial.|Assembles robots with artificial intelligence.
Fábrica de veículos|Vehicle factory
Produz tanques, transporte e artilharia.|Produces tanks, transports and artillery.
Base aérea|Air base
Produz helicópteros, caças e drones.|Produces helicopters, fighters and drones.
Porto|Port
Produz navios. Precisa ficar na margem da água.|Produces ships. Must be built on the shore.
Laboratório|Laboratory
Pesquisa armas, blindagem e coleta melhores.|Researches better weapons, armor and gathering.
Refinaria de grafeno|Graphene refinery
Transforma 2 de grafite em 1 de grafeno.|Turns 2 graphite into 1 graphene.
Fábrica de chips|Chip factory
Só uma por nação. Transforma 2 de silício em 1 chip inteligente, o cérebro dos robôs.|Only one per nation. Turns 2 silicon into 1 smart chip, the brain of every robot.
Poço de petróleo|Oil well
Tira petróleo sem parar. Construa sobre uma nascente.|Pumps oil nonstop. Build it on an oil spring.
Turbina eólica|Wind turbine
Energia barata que varia com o vento: de 4 a 12.|Cheap energy that varies with the wind: from 4 to 12.
Painéis solares|Solar panels
Energia limpa e constante: 14.|Clean, steady energy: 14.
Termelétrica|Thermal plant
Energia: 45. Queima petróleo.|Energy: 45. Burns oil.
Usina nuclear|Nuclear plant
Energia: 160. Gasta urânio. Se for destruída, explode.|Energy: 160. Uses uranium. Explodes if destroyed.
Muro|Wall
Bloqueia o caminho. Arraste para fazer uma linha.|Blocks the way. Drag to draw a line.
Portão|Gate
Só as suas unidades passam.|Only your units can pass.
Torre de defesa|Defense turret
Atira em quem chega perto.|Shoots anyone who comes close.
Defesa antiaérea|Anti-air defense
Só acerta aeronaves. Precisa de energia.|Only hits aircraft. Needs energy.
Torre laser|Laser tower
Muito forte. Desliga se faltar energia.|Very strong. Shuts down without energy.
Radar|Radar
Enxerga muito longe.|Sees very far.
Firewall|Firewall
Protege contra invasão tudo a até 10 quadros. Só funciona com energia.|Protects everything within 10 tiles from hacking. Only works with energy.
Centro de AI Security|AI Security center
Dificulta invasões no exército inteiro e fabrica a rara chave de invasão, que toma máquinas inimigas.|Makes your whole army harder to hack and builds the rare hacking key, which takes over enemy machines.
Árvore|Tree
Dá madeira.|Gives wood.
Pedreira|Quarry
Dá pedra, para muros e torres.|Gives stone, for walls and turrets.
Mina de ferro|Iron mine
Dá ferro.|Gives iron.
Mina de ouro|Gold mine
Dá ouro.|Gives gold.
Jazida de silício|Silicon deposit
Dá silício, a matéria dos chips.|Gives silicon, the raw material for chips.
Mina de grafite|Graphite mine
Dá grafite, que a refinaria transforma em grafeno.|Gives graphite, which the refinery turns into graphene.
Mina de urânio|Uranium mine
Dá urânio, para a usina nuclear.|Gives uranium, for the nuclear plant.
Nascente de petróleo|Oil spring
Construa um poço de petróleo em cima.|Build an oil well on top of it.
Carne|Meat
Dá comida.|Gives food.
Cervo|Deer
Manso. Dá 120 de carne.|Harmless. Gives 120 meat.
Javali mutante|Mutant boar
Revida quando atacado. Dá 320 de carne.|Fights back when attacked. Gives 320 meat.
Lobo mutante|Mutant wolf
Ataca quem chega perto. Dá 60 de carne.|Attacks anyone who comes close. Gives 60 meat.
Cidade-prisão|Prison city
Reféns das IAs rebeldes. Leve soldados até a cerca para libertar.|Hostages of the rebel AIs. Bring soldiers to the fence to free them.
A cada 3 libertados, um vira fuzileiro.|For every 3 freed, one becomes a rifleman.
Caminhão de passageiros|Passenger truck
Leva até 10 passageiros por terra.|Carries up to 10 passengers by land.
Barco expresso|Express boat
Travessia rápida para 8 passageiros.|Fast crossing for 8 passengers.
Avião de transporte|Transport plane
Transporte aéreo para 16 passageiros.|Air transport for 16 passengers.
Nave de transporte|Dropship
Transporte aéreo de tropas e blindados. 12 vagas.|Air transport for troops and armor. 12 slots.
Nave interceptora|Interceptor ship
Intercepta aeronaves e protege os transportes.|Intercepts aircraft and protects transports.
Transporte magnético|Hover transport
Transporta 8 passageiros por terra.|Carries 8 passengers by land.
Tanque magnético|Hover tank
Blindado móvel de canhões duplos.|Mobile armor with twin cannons.
Ciborgue Aurora|Aurora cyborg
Infantaria cibernética de escolta.|Cybernetic escort infantry.
Ciborgue Vetor|Vector cyborg
Reconhecimento de longo alcance.|Long-range recon.
Bípede Atlas|Atlas walker
Bípede pesado para romper defesas.|Heavy walker for breaking defenses.
Parado|Idle
Andando|Moving
Avançando|Advancing
Atacando|Attacking
Construindo|Building
Libertando reféns|Freeing hostages
Embarcando|Boarding
Indo desembarcar|Going to unload
Clique com o botão direito para embarcar.|Right-click to board.
Ganhe XP ao desembarcar após 6 casas.|Earn XP by unloading after 6 tiles.
Botão direito com um operário para acelerar.|Right-click with a worker to speed it up.
Parada: falta petróleo.|Stopped: no oil.
Parada: falta urânio.|Stopped: no uranium.
Parada: falta silício.|Stopped: no silicon.
Parada: falta grafite.|Stopped: no graphite.
Operário e botão direito para coletar.|Select a worker and right-click to gather.
Clique para cancelar e receber de volta|Click to cancel and get a refund
Não acerta aeronaves|Cannot hit aircraft
Ainda em construção|Still under construction
População máxima|Maximum population
Limite de população: construa um alojamento|Population limit: build housing
Já está em andamento|Already in progress
Última era alcançada|Last age reached
Você já guarda 3 chaves|You already hold 3 keys
Nível máximo|Maximum level
Economia|Economy
Moradia, comida, armazém, petróleo, grafeno e chips.|Housing, food, storage, oil, graphene and chips.
Exército|Army
Onde se treinam soldados, robôs, veículos, aviões e navios.|Where soldiers, robots, vehicles, planes and ships are made.
Energia|Energy
Vento, sol, petróleo e urânio. Robôs e fábricas dependem dela.|Wind, sun, oil and uranium. Robots and factories depend on it.
Defesa|Defense
Muros, portões, torres, laser e firewall.|Walls, gates, turrets, laser and firewall.
Voltar|Back
Armas|Weapons
Blindagem|Armor
Coleta|Gathering
Libera robôs, tanques, navios, chips e grafeno.|Unlocks robots, tanks, ships, chips and graphene.
Libera aviões, lasers, comandos e AI Security.|Unlocks planes, lasers, commandos and AI Security.
Libera a usina nuclear e o canhão de trilho.|Unlocks the nuclear plant and the railgun.
Mais 12% de dano para todo o exército.|12% more damage for the whole army.
Mais 10% de vida para todas as unidades.|10% more health for all units.
Operários coletam 20% mais rápido.|Workers gather 20% faster.
Fabricar chave de invasão|Build hacking key
Item raro. Cada chave vale uma tentativa de invasão.|Rare item. Each key is good for one hacking attempt.
Invadir máquina inimiga|Hack enemy machine
Gasta 1 chave. Toma um robô, veículo, navio ou aeronave, ou faz uma base implodir em 5 segundos.|Uses 1 key. Takes over a robot, vehicle, ship or aircraft, or makes a base implode in 5 seconds.
Limite por inimigo: 10 máquinas ou 2 bases. Firewall do inimigo reduz muito a chance.|Limit per enemy: 10 machines or 2 bases. An enemy firewall greatly lowers the odds.
Fabrique uma chave de invasão primeiro|Build a hacking key first
Demolir|Demolish
Derruba a construção. Não devolve recursos.|Tears the building down. No refund.
Consertar|Repair
Recupera a vida de prédios, veículos, robôs, aeronaves e navios. Clique aqui e depois no alvo, ou use o botão direito no alvo.|Restores the health of buildings, vehicles, robots, aircraft and ships. Click here, then the target, or right-click the target.
Curar|Heal
Recupera a vida de soldados e operários. Clique aqui e depois no ferido, ou use o botão direito nele. Parado, o médico procura feridos por perto.|Restores the health of soldiers and workers. Click here, then the wounded unit, or right-click it. When idle, the medic looks for wounded nearby.
Escolha um prédio, veículo, robô, aeronave ou navio seu|Pick one of your buildings, vehicles, robots, aircraft or ships
Escolha um soldado ou operário seu|Pick one of your soldiers or workers
Este já está com a vida cheia|This one is already at full health
Escolha o prédio ou a máquina para consertar.|Pick the building or machine to repair.
Escolha quem o médico vai curar.|Pick who the medic will heal.
Consertando|Repairing
Curando|Healing
Parar|Stop
Avançar atacando|Attack-move
Vai até o ponto e enfrenta quem aparecer. O botão direito no chão faz o mesmo; clique duplo corre sem atirar.|Goes to the spot and fights anyone on the way. Right-clicking the ground does the same; double-click runs without shooting.
Fica onde está e atira em quem chegar perto.|Holds position and shoots anyone who comes close.
Desembarcar|Unload
Clique no lugar. O transporte vai até lá e solta a carga.|Click the spot. The transport goes there and drops its cargo.
Energia gerada / usada. Se faltar, robôs e fábricas ficam lentos e os lasers desligam.|Energy made / used. If short, robots and factories slow down and lasers shut off.
População / limite. Construa alojamentos para aumentar.|Population / limit. Build housing to raise it.
Chaves de invasão|Hacking keys
PAUSADO|PAUSED
PRÓXIMO PASSO|NEXT STEP
Tropa toda|Whole army
Tropa toda (P)|Whole army (P)
Laçar tropa|Lasso troops
Desmarcar|Deselect
Shift faz vários. Botão direito cancela.|Shift places several. Right-click cancels.
Escolha para onde avançar.|Choose where to advance.
Escolha a máquina ou base inimiga que quer invadir.|Choose the enemy machine or base to hack.
Escolha onde desembarcar.|Choose where to unload.
Com um operário escolhido, abra Economia e construa um alojamento para poder ter mais gente.|With a worker selected, open Economy and build housing so you can have more people.
Construa uma plantação para ter comida sem fim e um armazém perto das minas.|Build a farm for endless food and a depot near the mines.
Construa um quartel (menu Exército).|Build a barracks (Army menu).
Construa uma turbina eólica (menu Energia). Robôs e fábricas vão precisar.|Build a wind turbine (Energy menu). Robots and factories will need it.
No centro de comando, avance para a Era da Indústria.|At the command center, advance to the Age of Industry.
Construa um poço sobre uma nascente de petróleo, a poça escura cercada de pedras.|Build a well on an oil spring, the dark pool ringed by rocks.
Junte silício e construa a fábrica de chips: só uma por nação. Proteja bem!|Gather silicon and build the chip factory: only one per nation. Guard it well!
Construa o centro de robótica e monte robôs com IA.|Build the robotics center and assemble AI robots.
Explore o mapa com o batedor e avance para a Era do Grafeno.|Explore the map with the scout and advance to the Age of Graphene.
Partida carregada|Game loaded
Este arquivo não abre nesta versão|This file cannot be opened in this version
Sua nação caiu|Your nation has fallen
Seu centro de comando está sob ataque!|Your command center is under attack!
Seus operários estão sob ataque|Your workers are under attack
Suas tropas estão em combate|Your troops are in combat
Voltando para a partida…|Returning to the game…
As máquinas saíram de sincronia. Avise os outros jogadores.|The machines are out of sync. Tell the other players.
Partida salva|Game saved
Não consegui salvar|Could not save
Não dá para salvar partidas online|Online games cannot be saved
Construa um poço de petróleo aqui (menu Economia)|Build an oil well here (Economy menu)
Todos os operários estão ocupados|All workers are busy
Escolha uma máquina ou base inimiga|Choose an enemy machine or base
Humanos não podem ser invadidos|Humans cannot be hacked
O centro de comando não pode ser invadido|The command center cannot be hacked
Limite atingido: 10 máquinas ou 2 bases por inimigo|Limit reached: 10 machines or 2 bases per enemy
Este alvo não pode ser invadido|This target cannot be hacked
O poço precisa ficar sobre uma nascente de petróleo|The well must sit on an oil spring
O porto precisa ficar na margem, metade na água|The port must sit on the shore, half in the water
Não dá para construir aqui|Cannot build here
Invasão bloqueada|Hack blocked
AI Security bloqueou uma invasão|AI Security blocked a hack
Versões diferentes do jogo|Different game versions
A partida já começou|The game has already started
A sala está cheia|The room is full
Oito nações, máquinas que pensam e um mundo com pouca energia. Construa, invente e conquiste.|Eight nations, thinking machines and a world short on energy. Build, invent and conquer.
Continuar última partida|Continue last game
Jogar contra o computador|Play against the computer
Jogar online|Play online
Carregar partida|Load game
Como jogar|How to play
Opções|Options
Sair|Quit
Carregando…|Loading…
Preparando o mundo…|Preparing the world…
Conectando…|Connecting…
ESCOLHA SUA NAÇÃO|CHOOSE YOUR NATION
PLANETA|PLANET
ADVERSÁRIOS|OPPONENTS
DIFICULDADE|DIFFICULTY
Fácil|Easy
Normal|Normal
Difícil|Hard
COMEÇAR|START
JOGAR ONLINE|PLAY ONLINE
Até 4 pessoas. Uma cria a sala e passa o endereço; as outras entram. Vagas podem ser completadas pelo computador.|Up to 4 people. One creates the room and shares the address; the others join. The computer can fill empty slots.
Seu nome|Your name
Endereço|Address
exemplo: 192.168.0.10|example: 192.168.0.10
Criar sala neste aparelho|Create room on this device
Entrar no endereço|Join address
Não consegui abrir a sala. Já existe uma aberta neste aparelho?|Could not open the room. Is there already one open on this device?
Escreva o endereço de quem criou a sala|Type the address of whoever created the room
ATENÇÃO|ATTENTION
Não consegui conectar. Confira o endereço e se a sala está aberta.|Could not connect. Check the address and whether the room is open.
CONEXÃO PERDIDA|CONNECTION LOST
Seu lugar fica guardado. Enquanto isso, o computador joga por você.|Your seat is saved. Meanwhile, the computer plays for you.
Voltar para a partida|Return to the game
A conexão caiu|The connection dropped
Menu|Menu
SALA|ROOM
Pronto|Ready
Escolhendo…|Choosing…
Computador|Computer
Vaga livre|Open slot
COMPLETAR COM O COMPUTADOR|FILL WITH THE COMPUTER
Nenhum|None
DIFICULDADE DO COMPUTADOR|COMPUTER DIFFICULTY
Sair da sala|Leave room
Esperando os outros… (desfazer)|Waiting for the others… (undo)
ESTOU PRONTO|I'M READY
Falta alguém: espere outra pessoa entrar ou complete com o computador.|Someone is missing: wait for another person or fill with the computer.
CARREGAR PARTIDA|LOAD GAME
OPÇÕES|OPTIONS
Música|Music
Efeitos|Effects
QUALIDADE DOS GRÁFICOS (vale por inteiro na próxima partida)|GRAPHICS QUALITY (takes full effect in the next game)
Leve|Low
Média|Medium
Alta|High
BARRA DE VIDA EM TODOS|HEALTH BARS
Só feridos|Only wounded
Sempre|Always
NÚMEROS DE DANO|DAMAGE NUMBERS
DESFOQUE DE MOVIMENTO|MOTION BLUR
Não|No
Sim|Yes
MOVER O MAPA COM O MOUSE NA BORDA|SCROLL THE MAP AT THE SCREEN EDGE
Tela cheia (F11)|Full screen (F11)
IDIOMA|LANGUAGE
Português|Português
English|English
COMO JOGAR|HOW TO PLAY
CONTROLES|CONTROLS
ECONOMIA|ECONOMY
GUERRA|WAR
Toque curto: escolher ou dar a ordem|Short tap: select or give the order
Arrastar: mover o mapa|Drag: move the map
Dois dedos: zoom|Two fingers: zoom
Toque duplo na unidade: todas iguais|Double tap a unit: all of its kind
Laçar tropa: arraste para cercar|Lasso troops: drag around them
Toque duplo no chão: correr sem atirar|Double tap the ground: run without shooting
Segure um botão para ver o custo|Hold a button to see its cost
Botão esquerdo: escolher, arrastar para vários|Left button: select, drag for several
Botão direito: ordem (coletar, atacar, construir, embarcar)|Right button: order (gather, attack, build, board)
Direito duas vezes: correr sem atirar|Right button twice: run without shooting
Q W E R T, A S D F G, Z X C V B: botões do painel|Q W E R T, A S D F G, Z X C V B: panel buttons
Setas ou borda da tela: mover. Roda: zoom|Arrows or screen edge: move. Wheel: zoom
Ctrl + 1 a 9: salvar grupo. 1 a 9: chamar|Ctrl + 1 to 9: save group. 1 to 9: recall
Ponto: operário parado. P: tropa. H: base|Period: idle worker. P: army. H: base
Espaço: pausar. F5: salvar. Esc: menu|Space: pause. F5: save. Esc: menu
Comida: caça e plantação. Treina humanos.|Food: hunting and farms. Trains humans.
Madeira e pedra: casas, muros e torres.|Wood and stone: houses, walls and turrets.
Ferro: quase tudo de guerra.|Iron: almost everything for war.
Silício vira chips na fábrica de chips, uma só por nação. Chips fazem robôs.|Silicon becomes chips at the chip factory, one per nation. Chips make robots.
Grafite vira grafeno na refinaria. Grafeno faz aviões e lasers.|Graphite becomes graphene at the refinery. Graphene makes planes and lasers.
Petróleo move veículos e a termelétrica.|Oil powers vehicles and the thermal plant.
Urânio alimenta a usina nuclear.|Uranium feeds the nuclear plant.
Armazéns aumentam quanto você guarda.|Depots raise how much you can store.
Sem energia, robôs e lasers param.|Without energy, robots and lasers stop.
Vence quem destruir o centro de comando dos outros.|Destroy every other command center to win.
Lança-foguetes contra tanques, fuzileiros e cães contra soldados, artilharia contra prédios, antiaérea contra aviões.|Rockets against tanks, riflemen and dogs against soldiers, artillery against buildings, anti-air against planes.
Cada era deixa suas construções mais resistentes e suas tropas mais fortes contra construções.|Each age makes your buildings tougher and your troops stronger against buildings.
Quem abate sobe de patente e fica mais forte.|Units that score kills are promoted and get stronger.
Cidades-prisão: leve soldados à cerca e ganhe reforços.|Prison cities: bring soldiers to the fence and gain reinforcements.
AI Security: fabrique uma chave e invada até 10 máquinas ou 2 bases de cada inimigo. Firewall com energia protege as suas.|AI Security: build a key and hack up to 10 machines or 2 bases of each enemy. A powered firewall protects yours.
Usina nuclear destruída explode tudo em volta.|A destroyed nuclear plant blows up everything around it.
PAUSA|PAUSED
A partida online continua enquanto este menu está aberto.|The online game keeps running while this menu is open.
Continuar|Continue
Salvar partida|Save game
Sair para o menu|Quit to menu
VITÓRIA|VICTORY
DERROTA|DEFEAT
Nação|Nation
Era|Age
Abates|Kills
Perdas|Losses
Reféns livres|Hostages freed
Continuar assistindo|Keep watching
Jogar de novo|Play again
Menu principal|Main menu
""");
    static Dictionary<string, string> LerFrases(string t) { var d = new Dictionary<string, string>(); foreach (var l in t.Split('\n')) { int i = l.IndexOf('|'); if (i > 0) d[l[..i].Trim()] = l[(i + 1)..].Trim(); } return d; }
}
