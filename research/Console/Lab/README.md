# Wild matches on build 255130

Build a custom [C# bot](../../BotExample/README.md) and play a match in process.

The console and other .NET clients use `LabRunner.Run(LabOptions, checkOnly, cancellationToken)`.
Run these commands from the repository root after preparing card data.

```powershell
dotnet build core-extensions/SabberStoneCoreConsole -c Release
dotnet run --project core-extensions/SabberStoneCoreConsole -c Release --no-build -- --lab research/Console/Lab/example.json --check
dotnet run --project core-extensions/SabberStoneCoreConsole -c Release --no-build -- --lab research/Console/Lab/example.json > matches.jsonl
```

The [example](example.json) pairs Pirate Warrior with Boarlock. Each side takes either
a deck code (including an HDT export with comments) or a saved list with
`Format` set to `Wild`, a numeric `Hero` DBF ID and a `Main` array of DBF IDs, repeated
once per copy. Supply `Band` with three distinct DBF IDs for E.T.C.
A checked result's Hero, Main, Band and Format can be reused as a saved list.

The check constructs both decks with automatic filling disabled. It compares
the hero and every DBF count in the deck and E.T.C. reserve before the opening draw.
It checks class access, Tourist, copy limits across both zones, runes, deck size
modifiers and explicit Fabled companions. Include all companion cards.
Recipes, Azalina, Beatrix, King of the Underbelly, modular Zilliax and sideboard
owners other than E.T.C. are rejected. Validation covers the simulator's known
rules and cannot certify server eligibility.

## Match settings

- A and B have independent `Policy` values (`random`, `basic-aggro` or `silverfish`)
  and integer `Seed` values. The top-level `Seed` controls the game. Omitted
  seeds are sampled once per run. Zero is a valid seed.
- `Games` counts individual matches (1–1000). With `Swap` enabled, alternate seats
  with the same seeds, then increment all three seeds for the next pair.
  Otherwise increment each game. Player 1 starts unless a card changes the
  starting player. Both players keep the full opening hand.
- `MaxTurns` (100), `MaxActions` (2000) and `MaxSeconds` (60) stop a game.
  `SearchWidth` (32), `SearchNodes` (5000) and `SearchDepth` (10 actions per
  turn) bound search. Time and Ctrl+C are checked between operations. An
  in-flight decision is not interrupted. Use generous time limits for replay.
- Each JSON line contains the input options and the actual seat assignments,
  seeds, ordered action IDs and outcome from player 1's perspective. Use
  `FirstSide` to distinguish the opening side from the seat. A limit produces
  an incomplete result. A draw requires a completed game. To replay a single
  game use its actual seeds, decks and policies in seat order with Games set to 1.
- Exit codes are 0 for successful checks or completed games, 2 for invalid
  input or game errors, 3 for limits and 130 for cancellation. Validation errors
  go to stderr. A game error or cancellation stops the batch.

## Optional support data

Pass `--registry support.json` for a standalone snapshot. Without it both
support fields read `no_data`. The JSON object contains numeric Build (255130)
and three string maps. Effects maps card IDs to the weakest reviewed rule
status. Pools maps IDs to local membership counts or unverified status.
Server weights remain unknown. Combinations maps an exact list key
`hero/sorted,main,dbfs/sorted,band,dbfs` to passed/reviewed scenario counts.
A missing entry conveys no evidence. These fields do not affect legality or
grant admission to the separate trajectory exporter.

Silverfish is available in Lab. See the [source notice](../../../core-extensions/SabberStoneSilverfish/THIRD_PARTY_SOURCE.md)
before redistribution. The legacy benchmark and trajectory exporter have
separate data and admission requirements.

## Synthetic decision export

Add `--samples` to a match run to include `Match.Decisions`. Each row contains
the acting seat, pre-action observation, public hero and location details,
own secrets, offered choices, the ordered legal actions and the selected action
key. The console records a decision only after the engine accepts the action.
Discard all decisions from unfinished matches. Use `--registry` to attach
effect, interaction and pool coverage. Exported identifiers and list order
are for auditing. Use visible slots and canonical candidate order for learning.

The synthetic package format `sabberstone.lab.v2` requires these fields and
the actual starting side. To migrate a legacy trajectory, replay its inputs
with the matching engine and validate the action sequence and result.
Regenerate when inputs are missing. Legacy rows alone cannot recover offered
card identities or power entity IDs. The legacy exporter remains unchanged.
