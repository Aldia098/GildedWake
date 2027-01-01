using System;
using System.Linq;
using System.Text.Json;
using Source = Saucy.Stats.Source;
using Receipt = Saucy.ActivityTracker.Receipt;

namespace Saucy;

public partial class PluginUI
{
    private static void CheckAccounting(Action<bool, string> check)
    {
        var tracker = new ActivityTracker();
        var session = new Stats();
        var total = new Stats { AirForceGamesPlayed = 13, AirForceMGP = 52000, ChocoboRacesRun = 42, ChocoboRaceMGP = 40763 };
        var reports = ProjectReports(total);
        check(total.Income == 92763 && reports.Length == 2 &&
            Math.Round(reports[0].Share(total.Income), 1) == 56.1 && Math.Round(reports[1].Share(total.Income), 1) == 43.9,
            "shares must use total income");
        void Save(Receipt r)
        {
            session.Apply(s => s.Activity(r.Game, r.Mgp, r.Games));
            total.Apply(s => s.Activity(r.Game, r.Mgp, r.Games));
        }

        int balance = 700_000;
        long now = 0;
        void Step(Source? game, int delta, Receipt? expected, long round = 0, int ms = 100, bool other = false)
        {
            now += ms;
            var receipt = tracker.Observe(9, now, balance += delta, game, round, other);
            check(receipt == expected, $"{now}ms {game} {delta}: {receipt} vs {expected}");
            if (receipt is { } r) Save(r);
        }

        Step(null, 0, null);
        Step(null, 500, null);
        foreach (var game in new[] { Source.Slice, Source.Wind, Source.Rescue })
        {
            Step(game, 0, new(game, 0, 1), 42);
            Step(game, 0, null, 42);
            Step(null, 0, null, ms: 15200);
            Step(game, 0, null, 42);
            Step(null, 3200, new(game, 3200, 0), ms: 3000);
            Step(null, 0, null);
            Step(null, 9000, null, ms: 9000);
            Step(game, 0, new(game, 0, 1), 43);
            Step(null, 4000, null, other: true);
            Step(null, 500, null);
            check(total.For(game) == new Stats.Totals(2, 3200, 0), $"counts on retries {game}");
        }
        Step(Source.Leap, 0, new(Source.Leap, 0, 1));
        Step(Source.Leap, 0, null);
        check(tracker.Observe(9, now + 1, -1) == null, "invalid inventory");
        Step(null, 3100, new(Source.Leap, 3100, 0), ms: 15000);
        Step(null, 0, null);
        Step(null, 123, null, ms: 6000);
        Step(Source.Leap, 0, new(Source.Leap, 0, 1));
        Step(null, 0, null, other: true);
        Step(null, 1009, null);
        Step(Source.Leap, 0, new(Source.Leap, 0, 1));
        tracker.BeginAreaChange(now + 100);
        tracker.BeginAreaChange(now + 23000);
        check(tracker.Observe(9, now + 30000, 0) == null, "empty wallet after loading");
        Step(null, 3200, new(Source.Leap, 3200, 0), ms: 31000);
        Step(null, 4000, null, ms: 3500);
        Step(Source.Mahjong, 0, null);
        tracker.BeginAreaChange(now + 100);
        Step(null, 8000, null, ms: 80000);
        Step(Source.Mahjong, 0, null);
        tracker.BeginAreaChange(now + 10000);
        Step(null, 10000, null, ms: 14000);
        Step(Source.Mini, -10, new(Source.Mini, -10, 1));
        Step(null, 10000, new(Source.Mini, 10000, 0));
        Step(Source.Jumbo, -100, new(Source.Jumbo, -100, 1));
        Step(Source.Jumbo, -350, new(Source.Jumbo, -350, 2));
        Step(null, 300, new(Source.Jumbo, 300, 0));
        Step(null, -250, null, ms: 3500);
        foreach (var game in new[] { Source.Triad, Source.Cuff, Source.Striker, Source.Limb, Source.Miner, Source.Paw, Source.Toss })
        {
            Step(game, -5, new(game, -5, 0));
            Step(game, 230, null);
            Step(game, -1000, null);
        }
        foreach (var game in new[] { Source.Cup, Source.Mahjong, Source.Cards })
            Step(game, 333, new(game, 333, 0));
        Save(new(Source.Verminion, 250, 1));
        check(tracker.Observe(10, now + 50, 950_000) == null && tracker.Observe(0, now + 51, 0) == null &&
            tracker.Observe(9, now + 52, balance) == null, "account transition");
        Step(Source.Wind, 0, new(Source.Wind, 0, 1), 55);
        check(tracker.Observe(9, now + 1, 0, Source.Wind, 55) == null, "loading zero");
        Step(Source.Wind, 0, null, 55);
        check(session.Income == 4 * 3200 + 3100 + 10000 + 300 + 3 * 333 + 250 &&
            session.SpentMgp == 495 && session.BreedingMgp == 0 && total.Income - session.Income == 92763,
            "incorrect account or scope");
        total.Apply(s =>
        {
            s.CuffMGP += 230;
            s.CuffGamesPlayed++;
            s.TournamentMGP += 1500;
            s.BrawlerMGP += 700;
            s.Record("培养", -250);
            s.Record("配种", 0, -3480);
        });
        reports = ProjectReports(total);
        check(reports.Length == 22 && reports.Sum(r => r.Earnings) == total.Income &&
            reports.Sum(r => r.Fees) == total.SpentMgp && reports.Sum(r => r.Gil) == total.SpentGil &&
            reports.Single(r => r.Id == "ReportChocoboBreeding").Fees == 250 &&
            reports.Single(r => r.Id == "ReportJumboCactpot").Games == 3 &&
            reports.Single(r => r.Id == "ReportCuffACur").Games == 1, "projects must reconcile exactly");
        var many = new Stats();
        for (int i = 1; i <= 153; i++) many.Activity(Source.Wind, i, 1);
        for (int i = 0; i < 6; i++) many.Activity(Source.Mini, -10, 1);
        many.Record("配种", 0, -3480);
        var first = many.ReadPage(0, -1);
        var last = many.ReadPage(0, 20);
        var rewards = many.ReadPage(1, 8);
        var fees = many.ReadPage(2, 9);
        check(first is { Rows.Length: 5, Index: 0, Pages: 10, Count: 50 } && first.Rows[0].Gil == -3480 &&
            last is { Rows.Length: 5, Index: 9 } && last.Rows[^1].Mgp == 111, "newest 50 and page boundaries");
        check(rewards is { Rows.Length: 3, Pages: 9, Count: 43 } && rewards.Rows[0].Mgp == 113 &&
            fees is { Rows.Length: 2, Pages: 2, Count: 7, Index: 1 }, "filter before pagination");
        var json = new JsonSerializerOptions { IncludeFields = true };
        var saved = JsonSerializer.Deserialize<Stats>(JsonSerializer.Serialize(many, json), json)!;
        check(saved.Income == 153 * 154 / 2 && saved.For(Source.Wind).Games == 153 &&
            saved.SpentMgp == 60 && saved.SpentGil == 3480 && saved.Ledger.Count == 50,
            "summary must survive eviction and reload");
        saved.Ledger.AddRange(saved.Ledger.ToArray());
        saved.TrimLedger();
        check(saved.Ledger.SequenceEqual(many.Ledger) && saved.Income == many.Income,
            "previous 100-entry ledger migration");
        check(new Stats().ReadPage(1, 9) is { Pages: 1, Index: 0, Rows.Length: 0 }, "empty page");
        Console.WriteLine("Statistics: 22 projects, delayed payments, retries, fees, scopes, save/reload and newest 50 passed.");
    }
}
