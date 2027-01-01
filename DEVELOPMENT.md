# AI Nation WAR developer guide

A 3D real-time strategy game: futuristic nations, AI robots, scarce energy, and hacking of enemy machines. To install and play, start with the [README](README.md). In-game help is under Menu > Como jogar (How to play).

Code, comments, script names and command options are in Portuguese. This guide keeps them exactly as you type them and explains what each one does.

| Folder | Contents |
|---|---|
| `Core/` | Game rules, integers only, no graphics engine |
| `Game/` | 3D layer in Godot 4.8 (.NET 10) |
| `Server/` | Server for up to 4 players |
| `Art/` | Scripts that generate models (Blender), textures, sounds and music. No third-party assets |
| `Sim/` | Automatic matches that measure balance |
| `Tests/` | Rule tests |
| `tutorial/` | The mini game from the article |

`env.sh` uses the `godot` and `dotnet` found on your PATH. To use another folder, create `env.local.sh` (ignored by git) as explained in that file.

## Common tasks

Run these from the repository root. `PLACA=1` makes the screenshot tests use the graphics card.

- **Build:** `. ./env.sh; cd Game; dotnet build`
- **Start a server:** `. ./env.sh; dotnet run --project Server -- 7777`. For players outside your home network, open TCP port 7777.
- **Test the rules:** `. ./env.sh; cd Tests; dotnet test`
- **Test mouse, keyboard and screens:** `PLACA=1 ./foto.sh 1280x720 comandos`
- **Photograph units up close:** `PLACA=1 ./foto.sh 1280x720 perto:<folder>[:gente|carros|ar|mar]` (people, ground vehicles, air, sea). For a battle with health and damage, use `combate:<folder>`.
- **Measure speed:** `PLACA=1 ./foto.sh 1920x1080 fps:9000`. Add `AINW_POP=250` to fill every army first. The test runs on a virtual display, which limits the result, so compare it with the `CONTROLE` (control) line.
- **Measure balance:** `./med.sh <matches per process> <nations>`
- **Record the clip:** `./filme.sh <folder>`, then `python3 Art/clipe.py <folder> <output.mp4>`
- **Build packages:** `./empacotar.sh linux windows mac servidor`. This needs the Godot 4.8 .NET export templates. Android also needs its SDK, and iPhone needs a Mac with Xcode.
- **Find untranslated text:** add `AINW_IDIOMA=en AINW_FALTA=1` to a screenshot test. All English strings are in `Game/src/Idioma.cs`.

If you change a rule or the map, increase `Marca` and `Versao` in `Core/Net.cs`. Otherwise, old saved matches open with the wrong state.

## Art

Run the first three commands inside `Art/`:

```sh
python3 texturas.py ../Game/tex
python3 sons.py ../Game/snd
blender -b -P modelos.py -- ../Game/models ../Game/ico
```

Buildings, the fleet and scenery have newer scripts. Run `predios_hd.py` and `frota_hd.py` after `modelos.py`, which still generates the old versions of those models. From the repository root:

```sh
blender -b --factory-startup -P Art/predios_hd.py -- [names]
blender -b --factory-startup -P Art/frota_hd.py -- [names]
```

- **Shape tools:** `organico.py`. `gente.py` makes people, robots and animals; `maquinas.py` makes vehicles, aircraft and ships.
- **Continuous-skin bodies:** `escultura.py` sculpts people (`pessoas.py`), animals (`bichos.py`) and humanoids (`androides.py`) and exports `.corpo` files, a skin with bones. The walk is computed in `Game/src/Visao.cs` (`Andar` and `Correr`).
- **Materials:** material numbers change when the list in `organico.py` changes. If that happens, regenerate every model.
- **Futuristic scenery** (skyline towers, lamps, obelisks): run `blender -b --factory-startup -P cenario_hd.py` inside `Art/`. The base's roads and plaza are drawn in `Game/shaders/terreno.gdshader`.
- **Country flags and colors:** `python3 icones.py` generates `Game/tex/bandeiras.png`. The colors are in `paleta`, in `Visao.cs`.
- **Only some models:** `SO="tanque lancha" blender ...`. For only some icons, add their names at the end.
- **Screenshots to check:** `passo:<folder>` (walk frames), `bases:<folder>` (one base per country), `perto:<folder>`.

## Building appearance by era

The command center, house, depot, farm, barracks, tower, wall and gate change appearance in each era. `Art/predios_hd.py` makes all the versions:

| File name | Era |
|---|---|
| `NAME_e0` | Survival |
| `NAME_e1` | Industry |
| `NAME` | Graphene |
| `NAME_e3` | Nuclear |

The change is visual only and does not affect rules or saved matches. An enemy base changes on your screen only when one of your units sees it. Check it with `eras:<folder>`.

## Repair and healing

Workers repair buildings, vehicles, robots, aircraft and ships. Medics heal humans. Right-click the damaged target, or press the hammer button and then choose the target. When they finish, both move on to the next damaged target nearby. An idle medic looks for wounded units on its own. Check it with `conserto:<folder>`.

## Fleet and passengers

Select the troops and right-click one of your transports that has room. Select the vehicle to see who is aboard, choose the unload action and pick a destination. Boats need reachable land nearby. The landing barge and the dropship also carry tanks.

The fleet includes a truck, boat, plane, dropship and hover transport, plus the interceptor and the hover tank. Aurora, Vetor and Atlas are built at the robotics building.

Ground vehicles, aircraft and vessels have five levels, with promotions at 2, 5, 9 and 15 points. In combat, points depend on the population cost of the defeated unit. Transports earn points for the weight they unload at least six tiles from where it boarded. Each promotion adds 12% of base health and base damage.

`Art/frota_hd.py` makes the maglev transport, maglev tank, express boat, plane, dropship and interceptor. The maglev tank's turret aims at its target, and the dropship's propellers spin. Check them with `PLACA=1 ./foto.sh 1280x720 frota:<folder>`.

To generate the 12 reference poses, run this from the repository root with Blender on your PATH:

```sh
blender -b --factory-startup --python-exit-code 1 -P Art/passageiros.py -- /tmp/ainw-passageiros
```

The boarding, seated and piloting poses are static studio models. During transport, the game hides the units aboard.

## Troops by era

Workers and riflemen change clothes and weapons in all four eras. Rocket soldiers, snipers and medics change in Graphene and Nuclear, and commandos only in Nuclear. The change is visual and does not affect health or damage.

- **Art:** `Art/tropas_era.py`, on the same bones as `pessoas.py`. Files end in `_e0`, `_e2` and `_e3`. No suffix means Industry, or Graphene for the commando.
- **Regenerate**, inside `Art/`: `SO="soldado_e0 operario_e3" blender -b -P modelos.py -- <models folder> <icons folder>`. Game icons are 128 px.
- **Check:** `PLACA=1 LIM=280 ./foto.sh 1280x720 eras:<folder>` (screenshots `tropa0` to `tropa3`).

## Movement in the base

Smoke, steam, welding and moving parts follow what each building is doing. The thermal plant smokes only when it has oil. The barracks, robotics building and factory move only while producing. The radar, oil pump and AI Security rings stop without power. The lowest graphics setting has no smoke.

- **Emission points:** `Fumo` in `Game/src/Visao.cs`. `Art/predios_hd.py` prints the chimney positions on its `CHAMINES` lines.
- **Effect:** `Sopro` in `Game/src/Efeitos.cs`.
- **Check:** `PLACA=1 LIM=170 ./foto.sh 1280x720 vida:<folder>`.
- **Cost with and without smoke in the same match:** `AINW_FUMO=1 PLACA=1 LIM=170 ./foto.sh 1920x1080 fps:9000`.

## Energy and walls

`Art/predios_hd.py` makes the solar panels, wind turbine, firewall, wall, pillar and gate. The wall is a palisade in Survival, masonry with wire in Industry, armored in Graphene, and an energy barrier in Nuclear. Each straight section is one piece 3.06 units long. Ends and corners use half pieces and a pillar (`Vizinhos` and `Lances` in `Game/src/Visao.cs`). The green construction preview shows the model for the current era.

- **Check:** `PLACA=1 ./foto.sh 1280x720 defesa:<folder>`.
- **Cost of 100 sections on screen:** `AINW_MURO=1 PLACA=1 LIM=170 ./foto.sh 1920x1080 fps:3000`.

## Eras in combat

Each era the owner advances gives buildings 15% more resistance (damage is divided by 1.15, 1.30 and 1.45) and troops 15% more damage against buildings. Between sides in the same era, the two effects cancel out. Damage between units does not change, and rebels and nuclear explosions are excluded. The numbers are `EraWall` and `EraSiege` in `Core/Defs.cs`; the calculation is `World.Siege`.

To compare variations on the same seeds:

```sh
dotnet run -c Release --project Sim -- eras <matches> <threads> 0,0 15,15
```

Measured on 2026-12-31 with 24 two-nation matches per variation: the average was 42.0 minutes without the rule and 42.5 with it. Only 5 and 4 matches, respectively, finished before the 45-minute limit.

## How the computer opponent attacks

The bot gathers its troops about 11 tiles from its base and leaves as a group. The front units wait for the ones behind. It counts visible troops and towers, and retreats when the fight is lost. At an enemy base with no defense nearby, it goes straight for the command center. It saves rare materials for artillery and the railgun, and opens more factories when it has spare iron. The easy level has fewer workers, later eras and a limited army. All of this is in `Core/Bot.cs`.

### New bot against old bot

Measured on 2026-12-31 on 24 maps that were not used for tuning (seeds 201 to 224, 2 nations, 45-minute limit):

| Bot | Matches finished | Average length |
|---|---|---|
| Old | 11 of 24 | 38.5 min |
| New | 23 of 24 | 26.0 min |

Head to head, the new bot won 12, lost 7 and left 5 unfinished. To repeat the measurement, run `dotnet run -c Release --project Sim -- novo 201 24 4`. Replace `novo` (new) with `antigo` (old), `duelo` (head to head) or `facil` (easy). A fifth number sets the level.

### Hard against normal

Measured on 2026-12-31 on 24 maps (seeds 301 to 324): hard won 16, normal won 4, and 4 were unfinished at 45 minutes. The average was 30.7 minutes. To repeat it, run `dotnet run -c Release --project Sim -- dificil 301 24 4`.

### Known weakness: the hard bot can stall between eras

When its army is small, `Think` clears the reserve and spends everything on troops, so it lacks the food or iron to advance. This is rare: 7 of 120 matches (seeds 601 to 720; hard won 81, normal won 22, and 17 were unfinished).

Six variations were tested, and none was adopted:

- Five, including saving for the next era and letting workers change tasks sooner, were no better on 60 maps.
- The sixth kept the list of missing resources available to workers. It was the best on those 60 maps (40 to 8), but 120 new maps did not confirm the gain (79 to 22).

To follow one match step by step, run `dotnet run -c Release --project Sim -- parou 315`.

## Building the installers

Install the Godot 4.8 .NET export templates in `~/.local/share/godot/export_templates/4.8.stable.mono` and NSIS (`makensis`), then:

```bash
./empacotar.sh linux windows servidor     # exports to pacotes/
instalador/gerar.sh 0.3.1                 # installers and SHA256SUMS.txt in pacotes/release/
```

If NSIS is not on your PATH, set `MAKENSIS` and `NSISDIR`. Compressing the Windows installer takes a few minutes. The version also appears in `Game/export_presets.cfg`.

## Batch orders

`Core/Receitas.cs` lists what each building can make to order. The position in the list is the network order number, so add new entries only at the end. A building pauses its automatic production while it works on a batch. The computer opponent does not use batches yet, and their prices have not been balanced against human play.

## Game modes

`World.Modo` selects the rules: 0 Conquest, 1 Out of Control (`Core/Controle.cs`), 2 Colonies (`Core/Colonias.cs`, computer player in `Core/BotColono.cs`). Panels, market and help are in `Game/src/Modos.cs`; menu icons come from `Art/icones_modos.py`.

The start line of a match is now `COMECA9` and carries the mode. Matches saved with `COMECA8` or `COMECA7` still open and keep the old population limit of 120; `COMECA7` opens as Conquest. The limit is now 250 (`World.MaxPop`). At the limit, orders are paid and wait in the queue (`World.EsperaVaga`); the next unit starts when there is room. Conquest itself did not change: in four 6,000-tick bot matches, the state hashes were identical before and after this work. The network version is 9, so older clients cannot join newer rooms.

Bot-only matches, normal difficulty, on 2026-12-31:

| Mode | Matches | Result | Average length |
|---|---|---|---|
| Out of Control, 2 nations | 12 | 10 won, 2 lost | 17.8 min |
| Colonies, 4 nations | 60 | all finished; wins per seat 15/11/15/19 | 12.3 min |

These measure bots, not people. The Out of Control sample is small.

Screen tests: `PLACA=1 ./foto.sh 1280x720 modos:<folder>[:menu|controle|colonias]`.

## More documents

- [Comparison with other games](COMPARISON.md)
- [First design draft](DESIGN_v1.md), kept for history

## Logo

The mark is the letters "AI" drawn as a war helmet (A) split by a sword (I): the cyan eye is the nations, the red eye is the machine. The lettering is drawn in code, so no third-party font is involved.

- `Art/logo/forma.py` draws every shape and writes the SVG files (needs `shapely`).
- `Art/logo/metal.py` renders the metal version in Blender; `Art/logo/brilho.py` adds the eye glow.
- `docs/logo.png`, `Game/ico/logo.png` and `Game/icone.png` are exports of those files.

## Real-time effects

| Effect | Where |
|---|---|
| HDR sky with procedural clouds | `Game/shaders/ceu.gdshader` |
| Ground haze and volumetric light | `Game/shaders/bruma.gdshader`, `Terreno.Luz` |
| Planar water reflection (High only) | `Reflexo` in `Game/src/Cinema.cs`, `agua.gdshader` |
| Motion blur (Medium and High, can be turned off) | `Desfoque` in `Game/src/Cinema.cs` |
| Airborne particles per planet | `Ar` in `Game/src/Cinema.cs` |
| Color correction per planet | `Terreno.Luz` |
| Light through leaves | `folha` in `peca.gdshader` |

`AINW_TESTE=cinema:<folder>` checks the reflection and measures that the blur acts only while the camera moves. In Godot 4.8 C#, pass `false` explicitly to `GetColorLayer(0, false)` and `GetVelocityLayer(0, false)`; the one-argument call returned the multisampled texture.
