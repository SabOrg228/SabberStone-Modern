# SabberStone Lab

Local preview for Wild build 255130. Keep this bundle private. It includes
locally prepared game resources in the engine, two HearthAI modules and the
console's Silverfish dependency. See THIRD_PARTY_SOURCE.md in the bundle.
The distribution terms of the referenced Silverfish adaptation remain unresolved.

## Start

Install Python 3.11 or later and the .NET 8 runtime. No IDE, SDK, Python
packages, source checkout or network connection is needed to run the bundle.

- Windows x64: double-click Start.cmd with python on PATH.
- Linux x64: run `python3 -B lab.py` from the extracted directory with dotnet on PATH.
- Keep the terminal open. If the browser does not open, use the full local
  link printed there. Treat the link as private. Ctrl+C stops the server.

Paste two Wild deck codes or HDT exports, choose Basic Aggro or Random for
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
- Read a completed dataset with HearthAI or the bundled reader. From the
  bundle directory, replace RUN with the absolute path to the run folder.

```python
from pathlib import Path
from codec.lab_dataset import batches
run = Path("RUN")
for batch in batches(run / "jsonl", run / "plan.json", "train", "basic-aggro"):
    print(len(batch))
    break
```

## Lab command-line coverage

The browser uses the [Lab console](../Console/Lab/README.md) for deck checks
and matches. Both accept Wild codes, Random and Basic Aggro, explicit game
and bot seeds, seat swapping and all six limits. Statistics supports odd
game counts. Dataset mode adds package verification, selection and splits
on top of the console's raw decision export.

Use the console directly for Silverfish, numeric deck lists, omitted or
negative seeds, a per-run registry or raw samples without paired games.
The browser uses the registry chosen at build time. An experiment file
wraps the console configuration in its config field. Packet-local game
indices restart at zero.

## Build a local bundle

From the Modern checkout, prepare the pinned card data as described in the
root README. Use an empty output directory outside the source tree. Replace
PARSER with the src/parser directory from HearthAI revision 57f0d9d.
Only lab_dataset.py and lab_build.py are copied. The builder checks their
SHA-256 digests. Both are needed only at build time as external inputs.

```sh
dotnet publish core-extensions/SabberStoneCoreConsole -c Release -r win-x64 --self-contained false -m:1 -p:DebugType=None -o OUT/engine
python research/LabUI/bundle.py OUT PARSER --registry support.json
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
with random or basic-aggro, starting with that seat's original seed. The other
bot keeps its state. A new branch-*.json in the run stores the parent game,
record digest, one-based decision, changed side, bot, original options,
build and separate continuation including the shared prefix. Player metadata
describes the starting seats. Use recorded view to inspect a branch.

Stdout is one JSON object with Mode and Match or a selected position.
Exit 0 means success, 3 means a game limit, 2 means invalid input or a
mismatch (JSON error on stderr). Wall-clock cutoffs may be irreproducible.
