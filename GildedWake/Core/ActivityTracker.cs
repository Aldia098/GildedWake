using Source = Saucy.Stats.Source;

namespace Saucy;

// The game can pay after the round has disappeared, notably when leaving Leap.
// Only attribute a wallet change if there is evidence of actual play or a transaction.
internal sealed class ActivityTracker
{
    internal readonly record struct Receipt(Source Game, int Mgp, int Games);

    private ulong player;
    private int balance = -1;
    private Source? recent;
    private long settlementDeadline;
    private bool changingArea;
    private Source? lastGate;
    private long lastRound;

    internal void Reset()
    {
        player = 0;
        balance = -1;
        recent = lastGate = null;
        settlementDeadline = lastRound = 0;
        changingArea = false;
    }

    // A long loading screen can outlast the normal payout window. Only allow
    // an extension if the transition began during an eligible duty settlement.
    internal void BeginAreaChange(long now)
    {
        if (recent is Source.Leap or Source.Mahjong && now <= settlementDeadline)
            changingArea = true;
    }

    internal Receipt? Observe(ulong owner, long now, int current, Source? active = null,
        long round = 0, bool otherGame = false)
    {
        if (player != owner)
        {
            Reset();
            player = owner;
        }
        if (owner == 0 || current is < 0 or > 9_999_999) return null;
        var change = balance < 0 ? 0 : current - balance;
        balance = current;

        // Use the previous context only for late settlements. A different game
        // immediately closes that window, even if it has its own result reader.
        if (changingArea && now - settlementDeadline <= 45_000)
            settlementDeadline = System.Math.Max(settlementDeadline, now + 3000);
        changingArea = false;
        if (otherGame || now > settlementDeadline) recent = null;
        var games = 0;
        if (active is { } game)
        {
            if (game is Source.Slice or Source.Wind or Source.Rescue or Source.Leap)
            {
                // Rejoining after a fall is still the same GATE.
                if (round > 0 ? lastGate != game || lastRound != round : recent != game)
                    games = 1;
                if (round > 0)
                {
                    lastGate = game;
                    lastRound = round;
                }
            }
            recent = game;
            settlementDeadline = now + GracePeriod(game);
        }
        if (recent is not { } source) return null;

        // Arcade and card game rewards come from their result readers. Observe
        // only the fee here so the wallet and the reader can't both add a win.
        if (change > 0 && source is Source.Triad or Source.Cuff or Source.Limb or
            Source.Miner or Source.Striker or Source.Toss or Source.Paw)
            change = 0;
        if (change < 0)
        {
            var fee = -change;
            switch (source)
            {
                case Source.Mini when fee == 10:
                    games = 1;
                    break;
                case Source.Jumbo when fee is 100 or 150 or 200 or 250 or 350 or 450:
                    games = fee switch { 450 => 3, 250 or 350 => 2, _ => 1 };
                    break;
                case Source.Triad when fee <= 100:
                case Source.Cuff or Source.Limb or Source.Miner or Source.Striker or Source.Toss or Source.Paw when fee <= 10:
                    break;
                default:
                    // A temporary zero on zone entry must neither count the whole
                    // wallet as income nor hide a payout on the next valid read.
                    if (current == 0) balance = -change;
                    change = 0;
                    break;
            }
        }
        return change != 0 || games != 0 ? new(source, change, games) : null;
    }

    private static int GracePeriod(Source source) => source switch
    {
        Source.Leap => 20_000,
        Source.Slice or Source.Wind or Source.Rescue or Source.Mahjong => 8_000,
        Source.Mini or Source.Jumbo or Source.Cup or Source.Cards => 3_000,
        _ => 1_000
    };
}
