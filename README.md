# SabberStone Modern

SabberStone Modern is a C# rules engine for building Hearthstone simulators. It continues the work of HearthSim/SabberStone with the same focus on AI research and game-playing bots. The engine tracks game state, enumerates legal actions, and resolves card effects and triggers so agents can play matches and compare policies under the same starting conditions.

## Card data and coverage

The newest card-data snapshot used by this release is **Hearthstone build 255130 (37.0.0)**, pinned from HearthstoneJSON. The snapshot provides reference data for card stats, minion types, card text, and Assemble templates. [Pinned inputs](setup_public_data.py)

The engine implements mechanics such as Excavate, Titans, Starships, and Assemble. Support for individual card effects varies. Some edge cases involving Morphing Card and Kindred still need confirmation against server play.

## Windows x64

Choose a file from [Releases](https://github.com/SabOrg228/SabberStone-Modern/releases). Check its SHA-256 against `SHA256SUMS.txt`.

- **SabberStone Lab** is an offline desktop installer. Launch Lab from the Start menu to play Wild matches, export CSV statistics and prepare synthetic decision packages. Python, the .NET runtime and the WebView2 offline installer are included.
- **SabberStone Modern** is a portable console executable. Run `.\SabberStone-Modern-v1.0-win-x64.exe --help` in PowerShell. Use the same arguments as the source examples below, starting after the standalone `--` separator.

See the [Lab guide](research/LabUI/README.md) for desktop builds, the browser interface and the experiment CLI. Both Windows builds include game data and the Silverfish dependency. Review the [third-party notices](NOTICE.md) before redistribution.

## Early access from staging

The [staging branch](https://github.com/SabOrg228/SabberStone-Modern/tree/staging) includes fixes before they reach a release. It can change between builds. For a packaged Windows version, use [Releases](https://github.com/SabOrg228/SabberStone-Modern/releases).

Install Git and the [build prerequisites](#build-and-test). In PowerShell, clone staging into a separate folder and build the console with the updated engine.

```powershell
git clone --branch staging --single-branch https://github.com/SabOrg228/SabberStone-Modern.git SabberStone-staging
cd SabberStone-staging
python setup_public_data.py
dotnet build core-extensions/SabberStoneCoreConsole/SabberStoneCoreConsole.csproj -c Release
dotnet run --project core-extensions/SabberStoneCoreConsole -c Release --no-build -- --help
```

For the Lab interface, follow the [browser bundle](research/LabUI/README.md#build-a-local-bundle) or [Windows installer](research/LabUI/README.md#build-a-windows-release) instructions from this checkout. Building the console leaves an installed copy of Lab unchanged.

To update later, run `git pull --ff-only` inside `SabberStone-staging`, then repeat the setup and build steps for your chosen app. Include the output of `git rev-parse --short HEAD` when reporting a staging bug.

## Build and test

Install the .NET 9 SDK selected by [global.json](global.json) and Python 3.10 or later. The tests and headless runner also require the .NET 8 runtime. For a fresh checkout, allow access to the data sources and NuGet so setup and restore can fetch their inputs. The commands below were verified on Windows.

From the repository root, run

```powershell
python setup_public_data.py
dotnet build SabberStoneCore/SabberStoneCore.csproj -c Release
dotnet test SabberStoneCoreTest/SabberStoneCoreTest.csproj -c Release -- RunConfiguration.MaxCpuCount=1
```

The setup script verifies the SHA-256 checksum of each input and prepares resources in `.hearthstone-data/`. It generates card text, Assemble templates, and the minion-type test fixture. The engine embeds its resources during the build. Rerun setup after updating the source so it can regenerate the required resources.

If the English card snapshot endpoint is unavailable, supply a local copy of the exact pinned build 255130 JSON. The setup script checks the same checksum.

```powershell
python setup_public_data.py --cards-json path/to/enUS.cards.json
```

Build and test the projects above directly. The root solution also includes legacy tooling projects with older framework requirements.

## Run a match

The headless console can run a seeded match without a GUI. This runs the random policy with seed `42`.

```powershell
dotnet run --project core-extensions/SabberStoneCoreConsole/SabberStoneCoreConsole.csproj -c Release -- --headless --seed 42 --policy random
```

Run the same command with `--help` in place of `--headless --seed 42 --policy random` to see the available options. The console supports `random`, `basic-aggro`, and `silverfish` policies.

### Run or validate two Wild lists

Build a custom [C# bot](research/BotExample/README.md) and play a match in process.

[Lab](research/Console/Lab/README.md) accepts deck codes and saved lists. Check both decks before the opening draw with the [example configuration](research/Console/Lab/example.json).

```powershell
dotnet run --project core-extensions/SabberStoneCoreConsole -c Release -- --lab research/Console/Lab/example.json --check
```

Remove `--check` to play both seats and print one JSON record per game.

## Work with the engine

The Core library targets .NET Standard 2.0. In an integration or regression test, configure and start a `Game`, get the current player's legal actions with `Controller.Options()`, and pass a selected action to `Game.Process(...)`. Inspect the resulting state before choosing the next action. Use `Game.Clone(resetRandomSeed: false)` to branch an existing game while preserving its random state.

| Path | Purpose |
| --- | --- |
| [SabberStoneCore](SabberStoneCore/) | Game model, action processing, card definitions, and mechanics. |
| [SabberStoneCoreTest](SabberStoneCoreTest/) | xUnit tests for card effects, game rules, cloning, and policy integration. |
| [SabberStoneCoreConsole](core-extensions/SabberStoneCoreConsole/) | Headless matches, batch runs, and research commands. |
| [SabberStoneSilverfish](core-extensions/SabberStoneSilverfish/) | Optional Silverfish-based heuristic policy. |
| [research](research/) | Benchmarking, trajectory export, semantic evaluation, and benchmark deck validation. The Console and Silverfish projects compile these sources. |

Some research commands require operator-supplied deck manifests, reference labels, or model profiles. See `--help` for the inputs to each command.

## Contributing

Include the card IDs or names, game mode, action sequence, and expected and observed behavior when reporting a card interaction. For a fix, exercise the interaction through a legal game action in a regression test. [Contribution guide](CONTRIBUTING.md)

## Credits and license

SabberStone Modern continues HearthSim/SabberStone from upstream commit `1db6e2711a13b9061a5de2cd6fc4a00827203d6b` (2021-01-15). This modified source snapshot was prepared for publication on 2026-12-09. Thanks to darkfriend77, rnilva, Milva, and the upstream contributors. The original project's acknowledgements also thank Brimstone, Pattux, Patashu, Katy, Citiral, and BertP. [Upstream source and credits](https://github.com/HearthSim/SabberStone/tree/1db6e2711a13b9061a5de2cd6fc4a00827203d6b)

The upstream history also credits Olivier, Olivier de Schaetzen, Bert Proesmans, Martijn Vegter, riQQ, winnowerhs, Istvan Fehervari, Linus Juhlin, Nicolas Roy, cedric.decoster, Josiah Ross, Michael Walsh, Topher, avilewin, Chuck Lu, Tailen, brettseton, and odkken.

The SabberStone engine is available under the GNU Affero General Public License, version 3 or later. The Silverfish adapter credits noHero123, Chuck Lu, and the Silverfish contributors. [License](LICENSE) · [Third-party notices](NOTICE.md) · [Silverfish source notice](core-extensions/SabberStoneSilverfish/THIRD_PARTY_SOURCE.md)

Hearthstone game data, including card names and text, © Blizzard Entertainment. All rights reserved. SabberStone Modern is an independent fan project with no affiliation with Blizzard Entertainment. [HearthSim/hsdata](https://github.com/HearthSim/hsdata) · [HearthstoneJSON](https://hearthstonejson.com/)
