// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using SabberStoneCoreConsole.Lab;

static class Checks
{
    static void Require(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException(description);
    }

    static void Reject<T>(Action operation) where T : Exception
    {
        try { operation(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    static string Json(object value) => JsonSerializer.Serialize(value);

    public static int Run(LabOptions config)
    {
        using var env = new GameEnvironment();
        Reject<InvalidOperationException>(() => env.Observe());
        env.Reset(config);
        var start = env.Observe();
        var before = Json(start);
        var move = start.Choose(start.Legal[0].ActionId);
        start.Legal[0].ActionId = "invalid";
        start.Observation.CurrentMana = -1;
        Reject<ArgumentException>(() => env.Step(start.Choose("invalid")));
        Require(Json(env.Observe()) == before, "Changed after mutation or rejection");
        env.Reset(config);
        Reject<ArgumentException>(() => env.Step(move));
        Require(Json(env.Observe()) == before, "Reset mismatch");
        using (var fork = env.Fork())
        {
            var view = fork.Observe();
            Require(Json(view) == before, "Fork mismatch");
            var branchMove = view.Choose(view.Legal[0].ActionId);
            Reject<ArgumentException>(() => env.Step(branchMove));
            fork.Step(branchMove);
            Require(Json(env.Observe()) == before, "Fork changed original");
        }

        var randomConfig = config with
        {
            A = config.A with { Policy = "random", Seed = config.A.Seed ?? 0 },
            B = config.B with { Policy = "random", Seed = config.B.Seed ?? 0 }
        };
        var first = new RandomBot(randomConfig.A.Seed.Value);
        var second = new RandomBot(randomConfig.B.Seed.Value);
        var expected = LabRunner.Run(randomConfig, samples: true).Single();
        Require(expected.Status == "completed", expected.Error ?? expected.Status);
        using var copy = env.Fork();
        foreach (var id in expected.Actions)
        {
            var view = env.Observe();
            var other = copy.Observe();
            Require(Json(view) == Json(other), $"Fork diverged at {view.Index}");
            Require(Json(env.LegalActions()) == Json(view.Legal), "Legal mismatch");
            var sample = JsonSerializer.SerializeToNode(expected.Decisions[view.Index]);
            sample.AsObject().Remove("Chosen");
            Require(Json(view) == sample.ToJsonString(), $"Lab diverged at {view.Index}");
            var action = (view.Seat == 1 ? first : second).Decide(view);
            Require(action.ActionId == id, $"Random policy mismatch at {view.Index}");
            var result = env.Step(action);
            copy.Step(other.Choose(id));
            if (result.Outcome == null)
            {
                var next = Json(env.Observe());
                Reject<ArgumentException>(() => env.Step(action));
                Require(Json(env.Observe()) == next, "Stale action changed game");
                Require(result.TurnEnded == (view.Observation.Turn != env.Observe().Observation.Turn), "Turn");
            }
        }
        Require(Json(env.Outcome) == Json(expected.Outcome) && Json(copy.Outcome) == Json(expected.Outcome), "Outcome");
        Reject<InvalidOperationException>(() => env.Step(move));
        env.Reset(config with { MaxActions = 1 });
        Require(env.Step(new PlayFirst().Decide(env.Observe())).Outcome is
            { Completed: false, TerminationReason: "action_limit" }, "Action limit");
        env.Reset(config with { MaxTurns = 1 });
        var turn = env.Observe();
        Require(env.Step(turn.Choose(turn.Legal.Single(a => a.Type == "END_TURN").ActionId)) is
            { TurnEnded: true, Outcome: { Completed: false, TerminationReason: "turn_limit" } }, "Turn limit");
        env.Reset(config with { MaxSeconds = 1 });
        var expired = new PlayFirst().Decide(env.Observe());
        Thread.Sleep(1050);
        Reject<InvalidOperationException>(() => env.Step(expired));
        Require(env.Outcome.TerminationReason == "game_time_limit", "Clock limit");
        env.Dispose();
        Reject<ObjectDisposedException>(() => env.Reset(config));
        Console.WriteLine(Json(new { verified = expected.Actions.Count, expected.Outcome }));
        return 0;
    }
}
