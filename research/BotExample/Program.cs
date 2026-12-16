// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Serialization;
using SabberStoneCoreConsole.Lab;

try
{
    if (args.Length is < 1 or > 2 || args.Length == 2 && args[1] != "--check")
        throw new ArgumentException("Usage: BotExample config.json [--check]");
    var config = JsonSerializer.Deserialize<LabOptions>(File.ReadAllText(args[0]),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow })
        ?? throw new ArgumentException("Missing config.");
    if (args.Length == 2) return Checks.Run(config);

    using IGameEnvironment env = new GameEnvironment();
    env.Reset(config);
    IBot first = new PlayFirst();
    IBot second = new RandomBot(config.B.Seed ?? 0);
    int actions = 0, turnsEnded = 0;
    try
    {
        while (env.Outcome == null)
        {
            var decision = env.Observe();
            var bot = decision.Seat == 1 ? first : second;
            var result = env.Step(bot.Decide(decision));
            actions++;
            if (result.TurnEnded) turnsEnded++;
        }
    }
    catch (InvalidOperationException) when (env.Outcome?.TerminationReason == "game_time_limit")
    {
        // The budget can expire between observing and submitting a move.
    }
    Console.WriteLine(JsonSerializer.Serialize(new { actions, turnsEnded, env.Outcome }));
    return env.Outcome.Completed ? 0 : 3;
}
catch (Exception error)
{
    Console.Error.WriteLine(JsonSerializer.Serialize(new { error = error.Message }));
    return 2;
}

sealed class PlayFirst : IBot
{
    public BotAction Decide(BotDecision view)
    {
        var action = view.Legal.FirstOrDefault(a => a.Type != "END_TURN") ?? view.Legal.First();
        return view.Choose(action.ActionId);
    }
}

sealed class RandomBot(int seed) : IBot
{
    private readonly Random random = new(seed);

    public BotAction Decide(BotDecision view) =>
        view.Choose(view.Legal[random.Next(view.Legal.Length)].ActionId);
}
