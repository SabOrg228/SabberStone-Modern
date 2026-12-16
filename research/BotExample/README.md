# C# bot SDK

Use .NET 8 and prepare the [card data](../../README.md) first. From the repository root:

```powershell
dotnet build research/BotExample -c Release
dotnet run --project research/BotExample -c Release --no-build -- research/BotExample/example.json
dotnet run --project research/BotExample -c Release --no-build -- research/BotExample/example.json --check
```

The example plays the first available non-end-turn action against a seeded random
opponent. Standard output contains a JSON summary with the action count, turn
changes and outcome. Exit 0 means completed, 3 means stopped by a limit, and 2
means an error with JSON on standard error. Use the supplied fixed seeds and
normal limits for `--check`. It compares two random bots with Lab's built-in random
policies, checks every decision and outcome, and exercises rejection, forks,
reset, disposal and all three limits.

## Write a bot

Reference the console project as in [BotExample.csproj](BotExample.csproj).
The SDK is part of that assembly and runs in process. Replace `PlayFirst` in
[Program.cs](Program.cs) with an implementation of `IBot`:

```csharp
using SabberStoneCoreConsole.Lab;

sealed class AttackFirst : IBot
{
    public BotAction Decide(BotDecision view)
    {
        var attack = view.Legal.FirstOrDefault(a => a.Type == "MINION_ATTACK");
        return view.Choose((attack ?? view.Legal.First()).ActionId);
    }
}
```

The host owns one [GameEnvironment](../Console/Lab/GameEnvironment.cs) per game.
Use it sequentially on one thread. The example uses the [Lab settings](../Console/Lab/README.md)
for decks, seeds and limits. Reset takes one game, with A in seat 1 and B in
seat 2. Both keep the opening hand. Supply a game seed for reproducibility.
The host selects the bots, independently of Lab policy names. The example
uses B's seed for its random bot, defaulting to zero.

- Call `Reset(options)` before use. While `Outcome` is null, call `Observe()`
  and dispatch by `Seat` on every decision. A player can act repeatedly.
  `LegalActions()` returns the same options as the view's `Legal`.
- Pass only the detached view to the bot. It contains the same fields as a Lab
  decision before the choice, excluding the label. Entity IDs link actions to
  entities in the snapshot. Use the dataset encoder for model features.
- Submit `view.Choose(actionId)` to `Step`. A choice belongs to that decision
  alone. Invalid, stale and cross-game actions throw `ArgumentException` before
  processing. An engine processing failure requires a reset.
- `TurnEnded` reports a change of turn number. Inspect `Outcome` independently.
  Results are from seat 1's perspective. Only `Completed` counts as a finished
  game. A limit gives an incomplete result. Time includes bot thinking and is
  checked between operations. After a stop, observing or stepping throws
  `InvalidOperationException`. Reset to play again or dispose the environment.
- Only a trusted host may call `Fork()` on the concrete environment. The copy
  includes **both hands, deck order and game RNG**, retains the action count and
  shares the original deadline. Observe it afresh. Bot memory and bot RNG are
  external. Never give a live game fork to a player for hidden-information
  search. In-process execution cannot sandbox untrusted code.
