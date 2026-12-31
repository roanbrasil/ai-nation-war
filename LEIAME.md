# AI Nation WAR

Jogo de estratégia 3D em tempo real: nações futuristas, robôs com IA, energia escassa e invasão de máquinas inimigas.
Para jogar: atalho "AI Nation WAR" na área de trabalho, ou `./jogar.sh`. A ajuda fica em Menu > Como jogar.

| Pasta | O que é |
|---|---|
| `Core/` | Regras do jogo, só com números inteiros, sem motor gráfico |
| `Game/` | Parte 3D em Godot 4.8 (.NET 10) |
| `Server/` | Servidor para até 4 pessoas |
| `Art/` | Scripts que geram modelos (Blender), texturas, sons e trilha. Nada de terceiros |
| `Sim/` | Partidas automáticas para medir equilíbrio |
| `Tests/` | Testes das regras |

`env.sh` usa o `godot` e o `dotnet` do PATH. Para usar outra pasta, crie `env.local.sh` (fora do git) como explicado nele. O mini jogo do artigo fica em `tutorial/`.

- Compilar: `. env.sh; cd Game; dotnet build`
- Servidor: `. env.sh; dotnet run --project Server -- 7777`. Fora da rede de casa, a porta 7777 (TCP) precisa estar aberta para quem entra.
- Testar regras: `. env.sh; cd Tests; dotnet test`
- Testar mouse, teclado e telas: `PLACA=1 ./foto.sh 1280x720 comandos`
- Fotos de perto das unidades: `PLACA=1 ./foto.sh 1280x720 perto:<pasta>[:gente|carros|ar|mar]`; batalha com vida e dano: `combate:<pasta>`
- Medir velocidade: `PLACA=1 ./foto.sh 1920x1080 fps:9000`. O teste usa tela virtual, que limita o resultado; compare com a linha CONTROLE.
- Medir equilíbrio: `./med.sh <partidas por processo> <nações>`
- Filmar o clipe: `./filme.sh <pasta>` e `python3 Art/clipe.py <pasta> <saida.mp4>`
- Gerar pacotes: `./empacotar.sh linux windows mac servidor`. Exige os modelos de exportação do Godot 4.8 .NET; Android exige também o SDK, e iPhone exige um Mac com Xcode.
- Refazer a arte, dentro de `Art/`: `python3 texturas.py ../Game/tex`, `python3 sons.py ../Game/snd`, `blender -b -P modelos.py -- ../Game/models ../Game/ico`
- Construções no acabamento da base: `blender -b --factory-startup -P Art/predios_hd.py -- [nomes]` (rodar depois de `modelos.py`, que ainda gera as versões antigas)
- Inglês: tudo em `Game/src/Idioma.cs`. `AINW_IDIOMA=en AINW_FALTA=1` num teste de foto lista os textos sem tradução
  - `organico.py` tem as ferramentas de forma, `gente.py` pessoas, robôs e animais, `maquinas.py` veículos, aeronaves e navios
  - Pessoas (`pessoas.py`), animais (`bichos.py`) e humanoides (`androides.py`) são esculpidos por `escultura.py` e saem em `.corpo`: pele contínua com ossos. O andar é calculado em `Game/src/Visao.cs` (`Andar` e `Correr`)
  - Os números dos materiais mudam quando a lista de `organico.py` muda: refaça todos os modelos nesse caso
  - Cenário futurista (torres do horizonte, luminárias, obeliscos): `blender -b --factory-startup -P cenario_hd.py`; as vias e a praça da base são desenhadas em `Game/shaders/terreno.gdshader`
  - Bandeiras e cores dos países: `python3 icones.py` gera `Game/tex/bandeiras.png`; as cores ficam em `paleta`, no `Visao.cs`
  - Fotos para conferir: `passo:<pasta>` (quadros do andar), `bases:<pasta>` (uma base por país), `perto:<pasta>`
  - Só alguns modelos: `SO="tanque lancha" blender ...`; só alguns ícones: acrescente os nomes no fim

Comparação com outros jogos: `COMPARACAO.md`.

## Conserto e cura

As construções principais (centro de comando, casa, armazém, plantação, quartel, torre, muro e portão) mudam de aparência a cada era: `NOME_e0` (Sobrevivência), `NOME_e1` (Indústria), `NOME` (Grafeno) e `NOME_e3` (Nuclear), todas feitas em `Art/predios_hd.py`. É só visual: não altera regras nem partidas salvas. A base inimiga só muda na tela quando alguém a vê. Teste na tela: `eras:<pasta>`.

O operário conserta prédios, veículos, robôs, aeronaves e navios; o médico cura humanos. Botão direito no alvo danificado, ou botão do martelo e depois o alvo. Ao terminar, os dois seguem para o próximo danificado por perto. Médico parado procura feridos sozinho. Teste na tela: `conserto:<pasta>`.

Mudou regra ou mapa? Aumente `Marca` e `Versao` em `Core/Net.cs`, senão partidas salvas abrem erradas.

## Frota e passageiros

Selecione a tropa e clique com o botão direito em um transporte próprio com espaço. Selecione o veículo para consultar os ocupantes, escolha a ação de desembarque e indique o destino. Barcos precisam de terra acessível por perto. A balsa de desembarque e a nave de transporte também aceitam tanques.

A frota inclui caminhão, barco, avião, nave e transporte por levitação, além do interceptor e do tanque flutuante. Aurora, Vetor e Atlas saem da robótica.

Veículos terrestres, aeronaves e embarcações têm cinco níveis, com promoções em 2, 5, 9 e 15 pontos. Em combate, a pontuação depende da população da unidade derrotada. Transportes ganham pontos pelo peso desembarcado a pelo menos seis casas do embarque. Cada promoção acrescenta 12% da vida e do dano básicos.

Transporte magnético, tanque magnético, barco expresso, avião, nave de transporte e interceptora são feitos em `Art/frota_hd.py`: `blender -b --factory-startup -P Art/frota_hd.py -- [nomes]` (rodar depois de `modelos.py`, que ainda gera as versões antigas). A torre do tanque magnético mira no alvo e as hélices da nave giram. Conferir: `PLACA=1 ./foto.sh 1280x720 frota:<pasta>`.

Para gerar as 12 poses de referência, execute na raiz do projeto com Blender disponível no PATH.

```sh
blender -b --factory-startup --python-exit-code 1 -P Art/passageiros.py -- /tmp/ainw-passageiros
```

As poses de embarque, assento e pilotagem são modelos estáticos para o estúdio. Durante o transporte, o jogo oculta as unidades embarcadas.

## Tropas por era

Operário e fuzileiro mudam de roupa e arma nas quatro eras; foguete, atirador e médico, no Grafeno e no Nuclear; comando, só no Nuclear. A mudança é visual e não altera vida nem dano.

- Arte: `Art/tropas_era.py`, sobre os mesmos ossos de `pessoas.py`. Arquivos `_e0`, `_e2` e `_e3`; sem sufixo é a Indústria (no comando, o Grafeno).
- Refazer: `SO="soldado_e0 operario_e3" blender -b -P modelos.py -- <pasta de modelos> <pasta de ícones>`. Os ícones do jogo têm 128 px.
- Conferir: `PLACA=1 LIM=280 ./foto.sh 1280x720 eras:<pasta>` (fotos `tropa0` a `tropa3`).

## Movimento na base

Fumaça, vapor, solda e peças móveis seguem o que o prédio está fazendo: a termelétrica só solta fumaça com óleo; quartel, robótica e fábrica, só com alguém em produção; radar, bomba de petróleo e anéis da AI Security param sem energia. Na qualidade gráfica mínima não há fumaça.

- Pontos de saída: `Fumo` em `Game/src/Visao.cs`. `Art/predios_hd.py` imprime a posição das chaminés (linhas `CHAMINES`).
- Efeito: `Sopro` em `Game/src/Efeitos.cs`.
- Conferir: `PLACA=1 LIM=170 ./foto.sh 1280x720 vida:<pasta>`. Custo com e sem fumaça na mesma partida: `AINW_FUMO=1 PLACA=1 LIM=170 ./foto.sh 1920x1080 fps:9000`.

## Energia e muralha

Painéis solares, eólica, firewall, muro, pilar e portão são feitos em `Art/predios_hd.py`. A muralha é paliçada na Sobrevivência, alvenaria com arame na Indústria, blindada no Grafeno e com barreira de energia no Nuclear. Cada trecho reto é uma peça de 3,06 de comprimento; nas pontas e quinas entram meias peças e um pilar (`Vizinhos` e `Lances` em `Game/src/Visao.cs`). O molde verde de construção mostra o modelo da era atual.

- Conferir: `PLACA=1 ./foto.sh 1280x720 defesa:<pasta>`.
- Custo de 100 lances na tela: `AINW_MURO=1 PLACA=1 LIM=170 ./foto.sh 1920x1080 fps:3000`.

## Eras na luta

Cada era do dono dá às construções 15% a mais de resistência (dano dividido por 1,15, 1,30 e 1,45) e às tropas 15% a mais de dano contra construções. Entre lados na mesma era, os dois efeitos se anulam. Dano entre unidades não muda; rebeldes e explosão nuclear ficam de fora. Os números são `EraWall` e `EraSiege` em `Core/Defs.cs`; a conta é `World.Siege`.

Comparar variações com as mesmas sementes: `dotnet run -c Release --project Sim -- eras <partidas> <linhas de execução> 0,0 15,15`. Medido em 2026-12-31 com 24 partidas de 2 nações por variação: 42,0 min sem a regra e 42,5 com ela; só 5 e 4 terminaram antes do limite de 45 minutos.

## Como o adversário ataca

Ele reúne a tropa a uns 11 quadrados da base, sai em grupo, faz os da frente esperarem os atrasados, conta tropas e torres à vista e recua quando a luta está perdida. Na porta inimiga, sem defesa por perto, vai direto ao centro de comando. Guarda material raro para artilharia e canhão de trilho e abre mais fábricas quando sobra ferro. O nível fácil tem menos operários, eras mais tarde e exército limitado. Tudo em `Core/Bot.cs`.

Medido em 2026-12-31 em 24 mapas que não foram usados nos ajustes (sementes 201 a 224, 2 nações, limite de 45 minutos): o antigo terminava 11 partidas, 38,5 min em média; o novo termina 23, 26,0 min. Novo contra antigo: 12 vitórias, 7 derrotas, 5 sem fim. Para repetir: `dotnet run -c Release --project Sim -- novo 201 24 4` (ou `antigo`, `duelo`, `facil`; o quinto número é o nível).

Difícil contra normal, medido em 2026-12-31 em 24 mapas (sementes 301 a 324): 16 vitórias do difícil, 4 do normal e 4 sem fim em 45 minutos; 30,7 min em média. Para repetir: `dotnet run -c Release --project Sim -- dificil 301 24 4`.

Quando o difícil para no meio das eras: com exército pequeno, `Think` apaga a reserva e gasta tudo em tropa, então falta comida ou ferro para avançar. É raro: 7 de 120 partidas (sementes 601 a 720; placar 81 a 22, 17 sem fim). Cinco variações foram testadas em 60 mapas (guardar para a era, operários trocarem de tarefa mais rápido) e nenhuma foi melhor. A sexta, manter para os operários a lista do que falta, foi a melhor nos 60 (40 a 8), mas não se confirmou nos 120 mapas novos (79 a 22). Nada foi mudado. Para ver uma partida passo a passo: `dotnet run -c Release --project Sim -- parou 315`.
