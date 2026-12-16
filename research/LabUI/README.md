# SabberStone Lab

Lab runs locally with Wild build 255130. The engine includes prepared game
resources and the console's Silverfish dependency. The distribution terms
of the referenced Silverfish adaptation remain unresolved. See the
[third-party notices](../../NOTICE.md).

## Windows desktop

Run the Lab setup EXE and open SabberStone Lab from the Start menu.
The Tauri window connects to a local server that stops when you close the
app. No separate browser, SDK or runtime installation is needed.
The release has no support registry evidence. A card marked no_data has
unknown coverage.

The installer also includes the engine CLI. From the Lab installation
directory, run these PowerShell commands without starting the GUI.

```powershell
& .\backend\_internal\engine\SabberStoneCoreConsole.exe --help
& .\backend\_internal\engine\SabberStoneCoreConsole.exe --lab config.json --check
```

Use a [Lab configuration](../Console/Lab/example.json) for `config.json`.
The portable Modern EXE accepts the same arguments. The Python experiment
tools below use the source bundle.

### Build a Windows release

On Windows x64 install the SDK in global.json, Python 3.13, Node.js with
npm, stable Rust MSVC and Visual Studio C++ build tools with a Windows SDK.
Run from the repository root in a clean checkout.

```powershell
python setup_public_data.py
python -m pip install pyinstaller==6.22.2
python research/LabUI/release_windows.py v1.0
```

The build checks both apps against the same decks and writes the installer,
console and SHA256SUMS.txt under `research/LabUI/desktop/target/assets`.
The [Windows release workflow](../../.github/workflows/release.yml) accepts
a manual build without publication. Pushing a tag like `v1.0` or `v1.0.1`
publishes both unsigned binaries and checksums after the checks pass.
The file version for `v1.0` is 1.0.0.

## Start the browser bundle

Install Python 3.11 or later and the .NET 8 runtime. No IDE, SDK, Python
packages, source checkout or network connection is needed to run the bundle.

- Windows x64: double-click Start.cmd with python on PATH.
- Linux x64: run `python3 -B lab.py` from the extracted directory with dotnet on PATH.
- Keep the terminal open. If the browser does not open, use the full local
  link printed there. Treat the link as private. Ctrl+C stops the server.

Paste two Wild deck codes or HDT exports, choose Basic Aggro, Random or Silverfish for
each side and select **Check decks**. Expand each check for coverage.
A successful import checks construction and preserves the reserve. It does
not certify effect accuracy. Missing evidence appears as no_data.
Saved codes live in the SabberStone Lab directory under your home folder.

**Statistics** accepts 1–1000 games. Set game and policy seeds, swap seats
if desired, and choose a writable local folder. **Dataset** requires complete
mirror pairs. Allocate pairs to validation and test. The rest go to train.
For transfer use all pairs in a separate run with decks held out of training.
The app cannot detect overlap between separate runs. Use generous time limits
for deterministic comparisons. Each packet contains up to four games.

**Run series** creates a fresh directory, even on repeat. Save settings to
reuse them or load the run's experiment.json. **Stop** discards the active
partial packet. **Resume** uses the original output location and settings,
checks the saved plan and verifies the dataset prefix before continuing.
Keep a trusted copy of plan.json separate from the data.

- statistics.csv lists seats, opening side, game seed, turns, actions and
  result by configured side. The matches directory holds statistics JSONL.
- Dataset runs write jsonl/00000 and subsequent packages. A package includes
  games, completed decisions, metrics and a manifest. Selection by side and
  policy applies to examples at read time. Raw trajectories keep both seats
  for verification. Incomplete games have no training rows.
- Use the bundled reader for datasets containing Silverfish. From the
  bundle directory, replace RUN with the absolute path to the run folder.

```python
from pathlib import Path
from codec.lab_dataset import batches
run = Path("RUN")
for batch in batches(run / "jsonl", run / "plan.json", "train", "basic-aggro"):
    print(len(batch))
    break
```

## Run without a browser

Run these commands from the finished bundle. They use the same local session,
deck checks, packet writer, filters and resume checks as the browser.
No web server is required. Start with `experiment.example.json` or load a
saved experiment from either interface. Replace RUN with the run directory
printed in the JSON field `folder`. Use quotes for paths containing spaces.

```sh
python experiment.py prepare experiment.example.json settings.json --output ./results
python experiment.py check settings.json
python experiment.py plan experiment.example.json
python experiment.py run experiment.example.json --output ./results --progress --stop-file ./stop.flag
python experiment.py verify RUN --partial
python experiment.py resume RUN/experiment.json --progress
python experiment.py verify RUN
python experiment.py csv RUN export.csv
python experiment.py save-deck Warrior "DECK_CODE"
python experiment.py decks
```

- `prepare` saves a new browser-compatible experiment without starting games.
  Optionally use `--deck-a NAME` and `--deck-b NAME` to select saved decks.
  Omitted selection defaults to both sides, including Random. Omitted
  validation, test and transfer counts default to zero, with remaining pairs
  assigned to train. Dataset preparation reports the same size estimate as
  the browser. Output files must be new.
- `check` imports the decks and returns the support report. `plan` previews
  the jobs and build fingerprints without playing or checking deck contents.
  `run` always creates a new run. Its output override is saved for resume.
  Keep the original plan separately and use `verify RUN --plan COPY` for a
  trusted comparison. Verification is for datasets. Use `--partial` to
  allow a complete prefix of packets.
- Set `mode` to `stats` or `dataset`. The latter requires `config.Swap=true`.
  Split counts are **pairs**, summing to half of `config.Games`. Use all
  or no pairs for transfer. Set `sides` to A, B or AB. `excludeRandom`
  removes random policies from that selection. At least one side must remain.
  These fields are ignored for statistics. The example uses two train pairs,
  one validation pair and one test pair.
- Use Ctrl+C or create the specified stop file from a second terminal
  (PowerShell `New-Item ./stop.flag`, Linux `touch ./stop.flag`). The marker
  must be absent at launch and is never deleted. Resume with the saved
  experiment, without the marker option or with a fresh path. Run only one
  writer per folder. A completed resume checks the existing packets.
- The folder contains `statistics.csv` and either `matches` or `jsonl`.
  The csv command copies the current table to a new file. The decks command
  returns the same saved name-to-code mapping used in the browser. Copy a
  value into `config.A.Code` or `config.B.Code`. Use `--replace` for an
  existing name. See [review](#review-a-saved-run) for playback and branching.
- Commands print one JSON result to stdout. Exit 0 means success, 3 means
  at least one match reached a limit, 130 means stopped, and 2 means error
  (diagnostic on stderr). `--progress` streams JSON updates to stderr.

The [Lab console](../Console/Lab/README.md) runs individual matches for
both interfaces. Both accept Wild codes, Random, Basic Aggro and Silverfish, explicit
game and bot seeds, seat swapping and all six limits. Statistics supports
odd game counts.

Use the console directly for numeric deck lists, omitted or
negative seeds, a per-run registry or raw samples without paired games.
The browser uses the registry chosen at build time. An experiment file
wraps the console configuration in its config field. Packet-local game
indices restart at zero.

## Build a local bundle

From the Modern checkout, prepare the pinned card data as described in the
root README. Use an empty output directory outside the source tree. The two
modules in [codec](codec) are based on HearthAI revision 57f0d9d. The local
dataset reader also accepts Silverfish. The builder checks SHA-256 after
normalizing line endings to LF before copying the modules.

```sh
dotnet publish core-extensions/SabberStoneCoreConsole -c Release -r win-x64 --self-contained false -m:1 -p:DebugType=None -o OUT/engine
python research/LabUI/bundle.py OUT research/LabUI/codec --registry support.json
```

Use linux-x64 for the Linux build. Omit --registry to create a registry
with no coverage evidence. For an extracted source archive supply --base
with its full Modern commit hash. Build from the same prepared resources
that the packager hashes. The v2 plan uses logical build paths for DLL and
resource fingerprints. At runtime the app checks the four engine DLLs and
the bundled support registry. Raw card files are unnecessary.

## Review a saved run

From the bundle, point to the run containing matches/ or jsonl/. Game,
decision and turn numbers start at one. Use the same engine, bot assemblies
and data as the run. The console reader can be newer.

```sh
python review.py RUN --game 1 --view
python review.py RUN --game 1
python review.py RUN --game 1 --turn 3
python review.py RUN --game 1 --decision 16
python review.py RUN --game 1 --fork 16 --bot random
python review.py RUN/branch-ID.json --view
```

Default mode checks the plan against recorded options, restores the decks
and seeds, runs both bots, compares each chosen action before applying it
and checks the final status, turns and outcome. Dataset decisions also
require matching observations and legal options. A position filter selects
one row from the full replay. After uses the acting player's perspective.
Recorded view skips verification and needs no engine. Statistics alone only
contain action IDs and results. Dataset rows include the acting hand.
Treat the full file as private to the analyst.

A fork checks the prefix, then replaces the acting bot before that decision
with another policy (random, basic-aggro or silverfish), starting with that seat's original seed. The other
bot keeps its state. A new branch-*.json in the run stores the parent game,
record digest, one-based decision, changed side, bot, original options,
build and separate continuation including the shared prefix. Player metadata
describes the starting seats. Use recorded view to inspect a branch.

Stdout is one JSON object with Mode and Match or a selected position.
Exit 0 means success, 3 means a game limit, 2 means invalid input or a
mismatch (JSON error on stderr). Wall-clock cutoffs may be irreproducible.

## Tournaments

From the bundle, use a UTF-8 JSON file like tournament.example.json.

```sh
python tournament.py plan tournament.example.json
python tournament.py run tournament.example.json > results.json
python tournament.py csv results.json --pair Warrior Rogue > games.csv
```

Use a UTF-8 shell (PowerShell 7.4+ on Windows). Omit --pair for all games.
Plan checks settings and lists seats without importing cards. Run validates the
engine and uses the normal Wild importer for each game. Exit 0 means success,
2 invalid input or setup, 3 a finished schedule with errors or limits, 130
interrupted. Save stdout even on 3. A run returns the settings, build, game
rows and matrix. Errors have a separate status and never count as losses.

With mode "decks", use one fixed bot on both sides. Each unordered deck pair
plays twice per round. With mode "bots", select two or three distinct bots from `basic-aggro`, `random` and `silverfish`.
Each bot pair plays both seats on every listed deck, using identical lists
on both sides. Each round uses seed + round index for the game and both bots
across all pairings. Supply distinct names and codes, full Wild decks and
positive limits. The schedule allows up to 1000 games. Time limits can vary
with machine load. Only the named policies and simulation rules are measured.

Each row reports wins, draws and losses against the column. The 95% Wilson
interval estimates wins / completed, with draws counted as non-wins. No
completed games gives null. This descriptive interval ignores correlation
within mirrored rounds. First and firstWins count completed games where the
row actually started and how many it won. CSV uses entrant names for seats,
first and winner. An empty winner on a completed game means draw.

In Lab choose Tournaments to edit the example, add saved decks or open the
same settings file. Select Run tournament, then click any off-diagonal cell
for the individual game rows and Pair CSV. Save results before starting
another task. Stop discards the unfinished tournament. The tournament
report contains game summaries, without decision traces.

## Bot benchmark

Run these commands from a fresh bundle built from one source revision.

```sh
python benchmark.py plan control
python benchmark.py run tuning > tuning.json
python benchmark.py run control > control.json
python benchmark.py score control.json > checked.json
python tournament.py csv control.json > games.csv
```

The two profiles in benchmark.json share bots and limits. Tune only on
Warrior (101). Freeze changes before control on Rogue and Warlock (7001
through 7006). This is a small reproducibility check using public examples.
It cannot establish general playing strength. Plan prints the schedule.
Run returns one JSON report. Score validates the profile, order and series
identifier and recomputes statistics from its rows. The digest identifies
conditions, not authenticity. Keep original results and the bundle together.
Exit codes match tournaments. Each run starts fresh. Never pool different
series. The series hashes the split, ordered schedule, profile, build
(including rules, DLLs and registry), hardware, OS, Python and method.
Production comparisons should use matching machines and runtime versions.

Read CSV in game order. Skip limits and errors. Start each bot at 1500.
For seat 1 use E = 1 / (1 + 10^((R2 - R1)/400)), S = 1, 0.5 or 0 for
win, draw or loss. Add 32*(S-E) to R1 and subtract it from R2 using the
same pregame ratings. Round only for display. Reverse Elo repeats this
calculation from scratch in reverse game order. With no completed games
both ratings are null. Incomplete runs are diagnostic only.

The descriptive 95% Elo interval uses 1000 bootstrap schedules (Python
Random seed 17, choices with replacement over sorted seeds, nearest ranks
25 and 975). Each sampled seed replaces an entire round across both seats
and all decks. Omit the interval for incomplete schedules or fewer than
two seeds. Identical results can collapse it to a point. Limited evidence
flags fewer than ten seeds, missing games or a single observed outcome.
This warning is a heuristic. Even a narrow interval does not establish
superiority outside these decks and conditions.

ms1 and ms2 hold per-seat milliseconds for SelectAction, including selection
and validation after legal moves are listed, before game processing. Each
game starts a fresh process. Cold decisions count. For each bot pool all
completed decisions, use the median and the nearest rank ceil(0.95*N).
Compare timing distributions separately from deterministic outcomes.

In Lab open Tournaments and choose Tune or Control. Both buttons run
the bundled profile regardless of the editable round robin settings.
Save results exports the JSON accepted by score. All games CSV includes
the seat timings. Save before starting another run.
