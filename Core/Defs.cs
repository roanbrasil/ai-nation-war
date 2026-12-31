using System.Collections.Generic;
namespace Cinzas.Core
{
    public enum Res { Food, Wood, Stone, Iron, Gold, Silicon, Graphite, Graphene, Oil, Uranium, Chips }
    public enum Kls { Infantry, Vehicle, Robot, Air, Ship, Building, Animal, Node }
    public enum Layer { Ground, Water, Air }
    public enum K
    {
        Worker, Scout, Rifle, Rocket, Sniper, Medic, Commando, Tank, Artillery, Apc, Collector, Dog, Humanoid, HeavyBot, Spider, Siege, Gunship, Fighter, Drone, AirLift, Patrol, Destroyer, SeaLift,
        Hq, House, Depot, Farm, Barracks, Robotics, Factory, Airfield, Port, Lab, Refinery, ChipFab, OilRig, Wind, Solar, Thermal, Nuclear, Wall, Gate, Turret, AntiAir, Laser, Radar, Firewall, Cyber,
        Tree, StoneMine, IronMine, GoldMine, SiliconMine, GraphiteMine, UraniumMine, OilSpring, Carcass, Deer, Boar, Wolf, City,
        Truck, Ferry, Airliner, Shuttle, Interceptor, HoverBus, HoverTank, Aurora, VectorBot, Atlas,
        Colony, Metropolis, Road
    }
    /// Pesquisas entram na mesma fila das unidades, com código a partir de 100.
    public static class Tech { public const int Era = 100, Weapon = 101, Armor = 102, Gather = 103, Key = 104, Cura = 110, Metropole = 120, Invencao = 121, Lote = 130; public static readonly string[] Names = { "Avançar de era", "Armas melhores", "Blindagem melhor", "Coleta mais rápida", "Chave de invasão" }; }

    public sealed class Def
    {
        public K Id; public Kls Class; public Layer Layer; public string Name = "", Info = "", Weapon = "";
        public int Hp, Speed, Dmg, Range, Cool = 10, Sight = 7, Size = 1, Time, Era, Pop, Energy, Capacity, Splash, MinRange, Store, Max; public K At; public int[] Cost = new int[11];
        public int VsInf = 100, VsVeh = 100, VsAir, VsBld = 60; // porcentagem do dano por tipo de alvo; VsAir 0 = não alcança aeronaves
        public bool IsUnit => Id <= K.SeaLift || Id >= K.Truck && Id <= K.Atlas; public bool IsBuilding => Id >= K.Hq && Id <= K.Cyber || Id >= K.Colony; public bool IsNode => Id >= K.Tree && Id <= K.Carcass; public bool IsAnimal => Id >= K.Deer && Id <= K.Wolf; public bool IsWorker => Id == K.Worker || Id == K.Collector;
        public int Vs(Kls k) => k == Kls.Air ? VsAir : k == Kls.Building ? VsBld : k == Kls.Infantry || k == Kls.Animal ? VsInf : VsVeh;
    }

    public sealed class Nation { public string Name = "", Bonus = ""; public int R, G, B, Food = 100, Wood = 100, Oil = 100, Mine = 100, AirCost = 100, RobotCost = 100, TankCost = 100, ShipCost = 100, Build = 100, Energy = 100; }

    /// Outros planetas: mesma regra, outra economia de energia e outro visual. Porcentagens.
    public sealed class Planet { public string Name = "", Info = ""; public int Solar = 100, Wind = 100, Farm = 100, Mine = 100, Oil = 100; }

    /// Tabela única de unidades e construções. Mudar o equilíbrio do jogo é mudar números aqui.
    public static class Defs
    {
        static readonly Def[] t = new Def[(int)K.Road + 1];
        public static Def Of(K k) => t[(int)k];
        public static readonly string[] ResNames = { "Comida", "Madeira", "Pedra", "Ferro", "Ouro", "Silício", "Grafite", "Grafeno", "Petróleo", "Urânio", "Chips" };
        public static readonly string[] EraNames = { "Era da Sobrevivência", "Era da Indústria", "Era do Grafeno", "Era Nuclear" };
        public static readonly Nation[] Nations =
        {
            new Nation { Name = "Brasil", Bonus = "Comida e madeira 20% mais rápidas", R = 30, G = 190, B = 80, Food = 120, Wood = 120 },
            new Nation { Name = "Estados Unidos", Bonus = "Aeronaves 20% mais baratas", R = 50, G = 110, B = 240, AirCost = 80 },
            new Nation { Name = "China", Bonus = "Constrói 25% mais rápido", R = 225, G = 40, B = 40, Build = 125 },
            new Nation { Name = "Japão", Bonus = "Robôs 20% mais baratos", R = 240, G = 110, B = 180, RobotCost = 80 },
            new Nation { Name = "França", Bonus = "Usinas geram 25% mais energia", R = 150, G = 80, B = 230, Energy = 125 },
            new Nation { Name = "Canadá", Bonus = "Minas e petróleo rendem 20% mais", R = 245, G = 140, B = 30, Mine = 120, Oil = 120 },
            new Nation { Name = "Rússia", Bonus = "Tanques e artilharia 20% mais baratos", R = 40, G = 200, B = 210, TankCost = 80 },
            new Nation { Name = "Reino Unido", Bonus = "Navios 25% mais baratos", R = 240, G = 205, B = 60, ShipCost = 75 },
            new Nation { Name = "IAs rebeldes", R = 255, G = 25, B = 90 },
        };
        public static readonly Planet[] Planets =
        {
            new Planet { Name = "Terra", Info = "Equilibrada" },
            new Planet { Name = "Marte", Info = "Vento forte, sol fraco, minas ricas", Solar = 70, Wind = 150, Mine = 120, Farm = 85 },
            new Planet { Name = "Europa", Info = "Lua gelada: muito petróleo, pouca comida", Solar = 60, Oil = 150, Farm = 80 },
            new Planet { Name = "Vulcânia", Info = "Lagos de lava, sol forte, pouco vento", Solar = 140, Wind = 60, Mine = 115 },
        };
        static readonly string[] human = { "Recruta", "Cabo", "Sargento", "Tenente", "Capitão" }, robot = { "Série I", "Série II", "Série III", "Série IV", "Série Ômega" };
        public static readonly int[] RankKills = { 0, 2, 5, 9, 15 };
        public static bool HasLevel(Def d) => d.IsUnit && d.Class is Kls.Vehicle or Kls.Ship or Kls.Air;
        public static string Rank(K k, int r) => HasLevel(Of(k)) ? $"Nível {r+1}/5" : (Of(k).Class == Kls.Robot || k == K.Drone ? robot : human)[r];
        public static readonly int[][] EraCost = { C(food: 250, wood: 200, stone: 80), C(food: 300, iron: 260, gold: 180), C(food: 350, iron: 320, gold: 280, graphene: 70) };
        public static readonly int[] EraTime = { 350, 500, 650 };
        /// Por era do dono: quanto a construção resiste a mais e quanto a tropa bate mais forte em construções, em %.
        public static readonly int[] EraWall = { 0, 15, 30, 45 }, EraSiege = { 0, 15, 30, 45 };
        /// Antivírus, metrópole e invenção: pesquisas que só existem nos outros modos de jogo.
        public static int[] ModoCost(int q) => Receita.De(q) is { } r ? r.Custo : q == Tech.Metropole ? C(food: 40, iron: 60) : q == Tech.Invencao ? C(food: 40, iron: 40, gold: 40) : C(food: 200, iron: 120, gold: 100);
        public static int TechTime(int q) => Receita.De(q) is { } r ? r.Tempo : q == Tech.Metropole ? 200 : q == Tech.Invencao ? 250 : q >= Tech.Cura ? 600 : 400;
        public static int[] TechCost(int tech, int level) => tech == Tech.Key ? C(gold: 150, graphene: 40, uranium: 15, chips: 40) : tech == Tech.Gather ? C(wood: 120 * (level + 1), gold: 90 * (level + 1)) : C(iron: 150 * (level + 1), gold: 110 * (level + 1), silicon: 70 * (level + 1));
        public static int[] C(int food = 0, int wood = 0, int stone = 0, int iron = 0, int gold = 0, int silicon = 0, int graphite = 0, int graphene = 0, int oil = 0, int uranium = 0, int chips = 0) => new[] { food, wood, stone, iron, gold, silicon, graphite, graphene, oil, uranium, chips };

        static void Unit(K k, string n, Kls c, Layer l, K at, int era, int hp, int speed, int dmg, int range, int cool, int time, int[] cost, string info, int vi = 100, int vv = 100, int va = 0, int vb = 60, int sight = 8, int cap = 0, int splash = 0, int min = 0, int pop = 1, int energy = 0) =>
            t[(int)k] = new Def { Id = k, Class = c, Layer = l, Name = n, Info = info, At = at, Era = era, Hp = hp, Speed = speed, Dmg = dmg, Range = range, Cool = cool, Time = time, Cost = cost, VsInf = vi, VsVeh = vv, VsAir = va, VsBld = vb, Sight = sight, Capacity = cap, Splash = splash, MinRange = min, Pop = pop, Energy = energy };
        static void Build(K k, string n, int era, int size, int hp, int time, int[] cost, int energy, string info, int pop = 0, int dmg = 0, int range = 0, int cool = 10, int sight = 6, int va = 0, int vi = 100, int vv = 100, int store = 0) =>
            t[(int)k] = new Def { Id = k, Class = Kls.Building, Name = n, Info = info, Era = era, Size = size, Hp = hp, Time = time, Cost = cost, Energy = energy, Pop = pop, Dmg = dmg, Range = range, Cool = cool, Sight = sight, VsAir = va, VsInf = vi, VsVeh = vv, Store = store };
        static void Nature(K k, string n, Kls c, int hp, string info, int size = 1, int speed = 0, int dmg = 0, int cool = 12) => t[(int)k] = new Def { Id = k, Class = c, Name = n, Info = info, Hp = hp, Size = size, Speed = speed, Dmg = dmg, Range = 1, Cool = cool, Sight = 0, VsBld = 0 };

        /// Nome da arma de cada um. O dano por tiro é Dmg; a pausa entre tiros é Cool, em décimos de segundo.
        static void Arm() { foreach (var (k, n) in new[] { (K.Worker, "Ferramentas"), (K.Scout, "Metralhadora leve"), (K.Rifle, "Fuzil de assalto"), (K.Rocket, "Lança-foguetes de ombro"), (K.Sniper, "Rifle de precisão"), (K.Commando, "Carabina silenciada"), (K.Tank, "Canhão de 120 mm"), (K.Artillery, "Obuseiro de 155 mm"), (K.Apc, "Metralhadora 12,7 mm"), (K.Dog, "Garra hidráulica"), (K.Humanoid, "Fuzil de plasma"), (K.HeavyBot, "Canhões rotativos"), (K.Spider, "Canhões de plasma"), (K.Siege, "Canhão de trilho"), (K.Gunship, "Mísseis e canhão"), (K.Fighter, "Mísseis ar-ar"), (K.Drone, "Metralhadora leve"), (K.Patrol, "Canhão duplo de 30 mm"), (K.Destroyer, "Canhão naval duplo"), (K.Hq, "Torre de guarda"), (K.Turret, "Canhão duplo"), (K.AntiAir, "Mísseis antiaéreos"), (K.Laser, "Feixe de laser"), (K.Boar, "Presas"), (K.Wolf, "Mordida") }) t[(int)k].Weapon = n; }
        static Defs()
        {
            const Kls I = Kls.Infantry, V = Kls.Vehicle, B = Kls.Robot, A = Kls.Air, S = Kls.Ship; const Layer G = Layer.Ground, W = Layer.Water, Y = Layer.Air;
            // humanos: comida
            Unit(K.Worker, "Operário", I, G, K.Hq, 0, 50, 135, 4, 2, 10, 90, C(food: 50), "Coleta, caça, constrói e conserta prédios e máquinas.", vb: 10, sight: 6);
            Unit(K.Scout, "Veículo explorador", V, G, K.Hq, 0, 70, 260, 5, 3, 10, 130, C(food: 50, iron: 20), "Rápido e com visão longa. Ilumina o mapa escuro.", vb: 10, sight: 11);
            Unit(K.Rifle, "Fuzileiro", I, G, K.Barracks, 0, 80, 140, 9, 5, 10, 130, C(food: 55, iron: 15), "Infantaria básica. Acerta aeronaves.", vi: 110, vv: 50, va: 80, vb: 55);
            Unit(K.Rocket, "Lança-foguetes", I, G, K.Barracks, 1, 85, 115, 30, 6, 26, 170, C(food: 60, iron: 30, oil: 10), "Forte contra veículos, robôs, aeronaves e prédios.", vi: 35, vv: 150, va: 130, vb: 140);
            Unit(K.Sniper, "Franco-atirador", I, G, K.Barracks, 2, 55, 130, 55, 9, 32, 200, C(food: 60, gold: 60, graphene: 10), "Alcance longo contra infantaria.", vi: 130, vv: 15, vb: 5, sight: 11);
            Unit(K.Commando, "Comando", I, G, K.Barracks, 2, 110, 165, 45, 6, 22, 320, C(food: 80, gold: 120, graphene: 20, chips: 10), "Elite. Invisível de longe, sabota prédios. Máximo de 3.", vi: 150, vv: 40, vb: 260, sight: 12);
            Unit(K.Medic, "Médico", I, G, K.Barracks, 1, 60, 150, 0, 4, 10, 150, C(food: 60, gold: 40), "Cura humanos próximos. Mande tratar um ferido e ele vai até lá.");
            // veículos: ferro e petróleo
            Unit(K.Tank, "Tanque", V, G, K.Factory, 1, 360, 110, 38, 6, 20, 230, C(food: 20, iron: 130, oil: 45), "Blindado principal. Resistente e forte.", vi: 75, vb: 130, splash: 1, pop: 2);
            Unit(K.Artillery, "Caminhão-canhão", V, G, K.Factory, 2, 140, 95, 80, 12, 45, 280, C(food: 20, iron: 120, gold: 50, graphene: 25, oil: 40), "Destrói prédios de longe. Fraco de perto.", vi: 80, vv: 60, vb: 170, splash: 2, min: 4, pop: 2);
            Unit(K.Apc, "Blindado de transporte", V, G, K.Factory, 1, 260, 175, 9, 5, 9, 180, C(iron: 90, oil: 25), "Leva 8 soldados ou robôs leves.", vv: 40, va: 60, vb: 25, cap: 8, pop: 2);
            // robôs com IA: ferro, silício e energia
            Unit(K.Collector, "Drone coletor", B, G, K.Robotics, 1, 55, 170, 0, 1, 10, 130, C(iron: 40, chips: 10), "Coleta e constrói. Não come: gasta 1 de energia.", sight: 6, energy: -1);
            Unit(K.Dog, "Cão-robô", B, G, K.Robotics, 1, 75, 240, 12, 1, 8, 110, C(iron: 35, chips: 10), "Rápido, morde de perto. Bom contra atiradores.", vi: 130, vv: 50, vb: 40, energy: -1);
            Unit(K.Humanoid, "Humanoide", B, G, K.Robotics, 1, 120, 130, 11, 5, 10, 150, C(iron: 60, chips: 15), "Soldado de IA. Mais resistente que o fuzileiro.", vi: 110, vv: 60, va: 80, vb: 70, energy: -1);
            Unit(K.HeavyBot, "Titã", B, G, K.Robotics, 2, 300, 95, 34, 6, 16, 260, C(iron: 120, chips: 35, graphene: 25), "Humanoide gigante com canhão rotativo.", vi: 120, vv: 90, va: 50, vb: 120, pop: 2, energy: -2);
            Unit(K.Spider, "Aranha de combate", B, G, K.Robotics, 2, 260, 145, 30, 6, 15, 240, C(iron: 110, chips: 30, graphene: 20), "Quatro pernas e dois canhões de plasma.", vi: 90, vv: 120, vb: 110, pop: 2, energy: -2);
            Unit(K.Siege, "Canhão de trilho", B, G, K.Robotics, 3, 240, 85, 140, 14, 50, 360, C(iron: 180, chips: 50, graphene: 70, uranium: 10), "Seis pernas. O tiro mais longo do jogo.", vi: 60, vv: 120, vb: 170, splash: 1, min: 4, pop: 3, energy: -4);
            // ar
            Unit(K.Gunship, "Helicóptero de ataque", A, Y, K.Airfield, 2, 200, 220, 24, 6, 14, 260, C(food: 20, iron: 100, gold: 40, graphene: 25, oil: 45), "Voa sobre tudo. Bom contra veículos.", vv: 130, va: 60, vb: 90, sight: 10, pop: 2);
            Unit(K.Fighter, "Caça", A, Y, K.Airfield, 2, 150, 380, 26, 6, 10, 240, C(food: 20, iron: 80, gold: 60, graphene: 25, oil: 40), "O mais rápido. Domina o céu.", vi: 30, vv: 40, va: 200, vb: 20, sight: 12, pop: 2);
            Unit(K.Drone, "Drone de ataque", A, Y, K.Airfield, 2, 80, 260, 12, 5, 9, 150, C(iron: 45, chips: 20), "Barato e ágil. Bom em enxame.", vi: 120, vv: 60, va: 90, vb: 35, sight: 9, energy: -1);
            Unit(K.AirLift, "Helicóptero de carga", A, Y, K.Airfield, 2, 260, 210, 0, 0, 10, 220, C(iron: 110, graphene: 15, oil: 40), "Leva 8 soldados ou robôs leves pelo ar.", cap: 8, pop: 2);
            // mar
            Unit(K.Patrol, "Lancha", S, W, K.Port, 1, 180, 200, 14, 6, 10, 180, C(wood: 60, iron: 60, oil: 20), "Barco rápido. Acerta aeronaves.", va: 100, vb: 50, sight: 9, pop: 2);
            Unit(K.Destroyer, "Destróier", S, W, K.Port, 2, 520, 120, 70, 11, 34, 340, C(iron: 220, gold: 80, graphene: 30, oil: 70), "Bombardeia a costa de longe.", vb: 140, va: 40, sight: 11, splash: 1, pop: 3);
            Unit(K.SeaLift, "Navio de transporte", S, W, K.Port, 1, 320, 150, 0, 0, 10, 200, C(wood: 100, iron: 60, oil: 20), "Leva 12 unidades, até tanques.", cap: 12, pop: 2);
            Build(K.Hq, "Centro de comando", 0, 4, 2400, 1200, C(wood: 400, stone: 300, iron: 300), 15, "Treina operários, recebe recursos e avança de era.", 10, 14, 7, 8, 10, 80, store: 600);
            Build(K.House, "Alojamento", 0, 2, 500, 180, C(wood: 60), 0, "Moradia: abriga 8 pessoas, e 10, 12 e 16 nas eras seguintes. Limite de 250.", 8);
            Build(K.Depot, "Armazém", 0, 2, 600, 150, C(wood: 80, stone: 20), 0, "Guarda mais 400 de cada recurso. Ponto de entrega: faça perto das minas.", store: 400);
            Build(K.Farm, "Plantação", 0, 3, 300, 150, C(wood: 70), 0, "Comida sem fim. Até 3 operários trabalham nela.");
            Build(K.Barracks, "Quartel", 0, 3, 1100, 300, C(wood: 120, stone: 40), 0, "Treina soldados humanos.");
            Build(K.Robotics, "Centro de robótica", 1, 3, 1200, 400, C(wood: 80, iron: 150, silicon: 100), -8, "Monta robôs com inteligência artificial.");
            Build(K.Factory, "Fábrica de veículos", 1, 4, 1500, 450, C(wood: 100, stone: 80, iron: 180), -10, "Produz tanques, transporte e artilharia.");
            Build(K.Airfield, "Base aérea", 2, 4, 1200, 450, C(stone: 120, iron: 220, silicon: 100), -15, "Produz helicópteros, caças e drones.");
            Build(K.Port, "Porto", 1, 3, 1200, 350, C(wood: 180, stone: 60, iron: 60), -5, "Produz navios. Precisa ficar na margem da água.");
            Build(K.Lab, "Laboratório", 1, 3, 900, 350, C(wood: 100, iron: 100, gold: 60), -8, "Pesquisa armas, blindagem e coleta melhores.");
            Build(K.Refinery, "Refinaria de grafeno", 1, 3, 900, 350, C(stone: 80, iron: 140, silicon: 40), -10, "Transforma 2 de grafite em 1 de grafeno.");
            Build(K.ChipFab, "Fábrica de chips", 1, 3, 1400, 500, C(stone: 100, iron: 200, gold: 150, silicon: 120), -14, "Só uma por nação. Transforma 2 de silício em 1 chip inteligente, o cérebro dos robôs.");
            Build(K.OilRig, "Poço de petróleo", 1, 2, 700, 250, C(wood: 60, iron: 60), -3, "Tira petróleo sem parar. Construa sobre uma nascente.");
            Build(K.Wind, "Turbina eólica", 0, 1, 300, 140, C(wood: 50, iron: 20), 8, "Energia barata que varia com o vento: de 4 a 12.");
            Build(K.Solar, "Painéis solares", 1, 2, 350, 160, C(iron: 40, silicon: 40), 14, "Energia limpa e constante: 14.");
            Build(K.Thermal, "Termelétrica", 1, 3, 900, 320, C(stone: 60, iron: 140), 45, "Energia: 45. Queima petróleo.");
            Build(K.Nuclear, "Usina nuclear", 3, 4, 1800, 700, C(stone: 250, iron: 350, gold: 200, graphene: 120), 160, "Energia: 160. Gasta urânio. Se for destruída, explode.");
            Build(K.Wall, "Muro", 0, 1, 1000, 50, C(stone: 8), 0, "Bloqueia o caminho. Arraste para fazer uma linha.", sight: 2);
            Build(K.Gate, "Portão", 0, 1, 1000, 80, C(stone: 15, iron: 10), 0, "Só as suas unidades passam.", sight: 3);
            Build(K.Turret, "Torre de defesa", 0, 1, 700, 220, C(wood: 30, stone: 70, iron: 20), 0, "Atira em quem chega perto.", 0, 16, 8, 9, 9, 40, 110, 70);
            Build(K.AntiAir, "Defesa antiaérea", 1, 2, 700, 240, C(stone: 40, iron: 90, silicon: 20), -5, "Só acerta aeronaves. Precisa de energia.", 0, 38, 11, 12, 12, 100, 0, 0);
            Build(K.Laser, "Torre laser", 2, 2, 1000, 350, C(stone: 80, iron: 100, silicon: 80, graphene: 40), -20, "Muito forte. Desliga se faltar energia.", 0, 70, 10, 18, 10, 60, 100, 130);
            Build(K.Radar, "Radar", 1, 2, 500, 220, C(iron: 80, silicon: 40), -6, "Enxerga muito longe.", sight: 24);
            Build(K.Firewall, "Firewall", 1, 2, 600, 220, C(iron: 70, gold: 40, silicon: 60), -8, "Protege contra invasão tudo a até 10 quadros. Só funciona com energia.");
            Build(K.Cyber, "Centro de AI Security", 2, 3, 1100, 450, C(stone: 80, iron: 150, gold: 120, chips: 60), -18, "Dificulta invasões no exército inteiro e fabrica a rara chave de invasão, que toma máquinas inimigas.");
            // só no modo Colônias
            Build(K.Colony, "Colônia", 0, 2, 900, 160, C(food: 20, wood: 20, stone: 20, gold: 20), 0, "Vale 1 ponto. Recebe dos três setores vizinhos.", 5, sight: 8, store: 160);
            Build(K.Metropolis, "Metrópole", 0, 4, 1800, 300, C(food: 40, iron: 60), 0, "Vale 2 pontos e recebe em dobro dos setores vizinhos.", 9, sight: 9, store: 260);
            Build(K.Road, "Estrada", 0, 1, 400, 80, C(wood: 20, stone: 20), 0, "Leva a sua rede até o próximo canto do tabuleiro.", sight: 3);
            Of(K.Cyber).Max = 1; Of(K.Commando).Max = 3; Of(K.ChipFab).Max = 1;
            const Kls N = Kls.Node, Z = Kls.Animal;
            Nature(K.Tree, "Árvore", N, 1, "Dá madeira."); Nature(K.StoneMine, "Pedreira", N, 1, "Dá pedra, para muros e torres."); Nature(K.IronMine, "Mina de ferro", N, 1, "Dá ferro."); Nature(K.GoldMine, "Mina de ouro", N, 1, "Dá ouro."); Nature(K.SiliconMine, "Jazida de silício", N, 1, "Dá silício, a matéria dos chips."); Nature(K.GraphiteMine, "Mina de grafite", N, 1, "Dá grafite, que a refinaria transforma em grafeno."); Nature(K.UraniumMine, "Mina de urânio", N, 1, "Dá urânio, para a usina nuclear.");
            Nature(K.OilSpring, "Nascente de petróleo", N, 1, "Construa um poço de petróleo em cima.", 2); Nature(K.Carcass, "Carne", N, 1, "Dá comida.");
            Nature(K.Deer, "Cervo", Z, 30, "Manso. Dá 120 de carne.", 1, 110); Nature(K.Boar, "Javali mutante", Z, 70, "Revida quando atacado. Dá 320 de carne.", 1, 125, 2); Nature(K.Wolf, "Lobo mutante", Z, 32, "Ataca quem chega perto. Dá 60 de carne.", 1, 165, 2);
            Nature(K.City, "Cidade-prisão", N, 1, "Reféns das IAs rebeldes. Leve soldados até a cerca para libertar.", 4);
            // A frota adicional mantém os identificadores das partidas antigas.
            Unit(K.Truck, "Caminhão de passageiros", V, G, K.Factory, 1, 170, 185, 0, 0, 10, 140, C(iron: 65, oil: 22), "Leva até 10 passageiros por terra.", cap: 10, pop: 2);
            Unit(K.Ferry, "Barco expresso", S, W, K.Port, 1, 185, 230, 0, 0, 10, 145, C(wood: 70, iron: 60, oil: 15), "Travessia rápida para 8 passageiros.", cap: 8, pop: 2);
            Unit(K.Airliner, "Avião de transporte", A, Y, K.Airfield, 2, 230, 275, 0, 0, 10, 235, C(iron: 135, oil: 65), "Transporte aéreo para 16 passageiros.", cap: 16, pop: 3);
            Unit(K.Shuttle, "Nave de transporte", A, Y, K.Airfield, 3, 355, 320, 0, 0, 10, 340, C(iron: 170, chips: 65, graphene: 55), "Transporte aéreo de tropas e blindados. 12 vagas.", cap: 12, pop: 3, energy: -3);
            Unit(K.Interceptor, "Nave interceptora", A, Y, K.Airfield, 3, 235, 355, 35, 7, 14, 320, C(iron: 145, chips: 50, graphene: 65), "Intercepta aeronaves e protege os transportes.", va: 170, vb: 30, pop: 3, energy: -3);
            Unit(K.HoverBus, "Transporte magnético", V, G, K.Factory, 2, 230, 240, 0, 0, 10, 240, C(iron: 100, chips: 20, graphene: 25), "Transporta 8 passageiros por terra.", cap: 8, pop: 2, energy: -1);
            Unit(K.HoverTank, "Tanque magnético", V, G, K.Factory, 3, 350, 200, 50, 7, 19, 340, C(iron: 180, chips: 40, graphene: 60), "Blindado móvel de canhões duplos.", vv: 130, pop: 3, energy: -3);
            Unit(K.Aurora, "Ciborgue Aurora", B, G, K.Robotics, 2, 165, 185, 22, 6, 14, 230, C(food: 40, iron: 65, chips: 24), "Infantaria cibernética de escolta.", va: 60, energy: -1);
            Unit(K.VectorBot, "Ciborgue Vetor", B, G, K.Robotics, 2, 135, 210, 28, 7, 20, 250, C(food: 40, iron: 65, chips: 28), "Reconhecimento de longo alcance.", sight: 12, energy: -1);
            Unit(K.Atlas, "Bípede Atlas", B, G, K.Robotics, 3, 520, 95, 64, 6, 24, 420, C(iron: 250, chips: 65, graphene: 70), "Bípede pesado para romper defesas.", vb: 145, pop: 4, energy: -5);
            Arm();
            foreach (var k in new[]{K.Aurora,K.VectorBot}) Of(k).Weapon="Fuzil de plasma";
            foreach (var k in new[]{K.Atlas,K.HoverTank,K.Interceptor}) Of(k).Weapon="Canhões duplos";
        }
        public static Res ResOf(K k) => k switch { K.Tree => Res.Wood, K.StoneMine => Res.Stone, K.IronMine => Res.Iron, K.GoldMine => Res.Gold, K.SiliconMine => Res.Silicon, K.GraphiteMine => Res.Graphite, K.UraniumMine => Res.Uranium, _ => Res.Food };
        public static IEnumerable<K> TrainedAt(K b) { for (var k = K.Worker; k <= K.Atlas; k++) if (Of(k).IsUnit && Of(k).At == b) yield return k; }
    }
}
