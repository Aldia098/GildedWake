using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy;

public class Stats
{
    public int AirForceGamesPlayed = 0;

    public int AirForceMGP = 0;
    public int BrawlerGamesPlayed = 0;
    public int BrawlerMGP = 0;
    public int BrawlerMGC = 0;
    public int ChocoboRaceMGP = 0;
    public int ChocoboRacesRun = 0;
    public int ChocoboRaceWins = 0;
    public int MahjongMatches = 0;
    public int MahjongWins = 0;
    public int CardsDroppedWithSaucy = 0;

    public Dictionary<uint, int> CardsWon = [];

    public int CupMatches = 0;
    public int CupWins = 0;
    public int CupPoints = 0;

    public int CuffBruisings = 0;

    public int CuffBrutals = 0;

    public int CuffGamesPlayed = 0;

    public int CuffMGP = 0;

    public int CuffPunishings = 0;

    public int GamesDrawnWithSaucy = 0;

    public int GamesLostWithSaucy = 0;
    public int GamesPlayedWithSaucy = 0;

    public int GamesWonWithSaucy = 0;

    public int LimbGamesPlayed = 0;

    public int LimbMGP = 0;

    public int MGPWon = 0;

    public int StrikerGamesPlayed = 0;
    public int StrikerMGP = 0;
    public int TossGamesPlayed = 0;
    public int TossMGP = 0;
    public int PawGamesPlayed = 0;
    public int PawMGP = 0;

    public int MinerGamesPlayed = 0;

    public int MinerMGP = 0;

    public Dictionary<string, int> NPCsPlayed = [];

    public int TournamentFirstPlaces = 0;

    public int TournamentMGP = 0;

    public int TournamentsPlayed = 0;

    public int TournamentTopThrees = 0;

    // Preserve existing counters when loading older configurations. New rewards and
    // ticket costs have separate totals and never depend on retaining ledger rows.
    public enum Source
    {
        Slice, Wind, Leap, Rescue, Mini, Jumbo, Mahjong, Cup, Cards, Verminion,
        Triad, Cuff, Limb, Miner, Striker, Toss, Paw
    }
    public readonly record struct Totals(int Games, long Income, long Spent);
    public Dictionary<Source, Totals> Activities { get; set; } = [];
    internal Totals For(Source source) => Activities.GetValueOrDefault(source);
    internal static string Title(Source source) => source switch
    {
        Source.Slice => "快刀斩魔",
        Source.Wind => "喷风中的幸存者",
        Source.Leap => "虚景跳跳乐大挑战",
        Source.Rescue => "小雏鸟的营救者",
        Source.Mini => "仙人微彩",
        Source.Jumbo => "仙人彩",
        Source.Mahjong => "多玛方城战",
        Source.Cup => "幻卡对战室大赛",
        Source.Cards => "出售多余幻卡",
        Source.Verminion => "萌宠之王",
        Source.Triad => "九宫幻卡",
        Source.Cuff => "重击伽美什",
        Source.Limb => "孤树无援",
        Source.Miner => "矿脉探索",
        Source.Striker => "强袭水晶塔",
        Source.Toss => "怪物投篮",
        Source.Paw => "莫古抓球机",
        _ => throw new ArgumentOutOfRangeException(nameof(source))
    };

    internal const int LedgerLimit = 50;
    internal const int PageSize = 5;
    public sealed record Change(DateTime Time, string Activity, int Mgp, int Gil);
    internal readonly record struct LedgerPage(int Index, int Pages, int Count, Change[] Rows);
    public List<Change> Ledger { get; set; } = [];
    public long SpentMgp { get; set; }
    public long SpentGil { get; set; }
    internal long Income
    {
        get
        {
            long sum = (long)MGPWon + TournamentMGP + CuffMGP + LimbMGP + MinerMGP +
                StrikerMGP + TossMGP + PawMGP + AirForceMGP + BrawlerMGP + ChocoboRaceMGP;
            foreach (var entry in Activities.Values) sum += entry.Income;
            return sum;
        }
    }

    // In earlier versions the only recorded expenses were training and breeding.
    internal long BreedingMgp
    {
        get
        {
            long sum = SpentMgp;
            foreach (var entry in Activities.Values) sum -= entry.Spent;
            return Math.Max(0, sum);
        }
    }

    internal void Activity(Source source, int mgp, int games = 0)
    {
        if (mgp == 0 && games == 0) return;
        var old = For(source);
        Activities[source] = new(old.Games + games, old.Income + Math.Max(0, mgp), old.Spent + Math.Max(0, -mgp));
        Record(Title(source), mgp);
    }

    internal void TrimLedger()
    {
        if (Ledger.Count > LedgerLimit) Ledger.RemoveRange(LedgerLimit, Ledger.Count - LedgerLimit);
    }

    internal LedgerPage ReadPage(int filter, int index)
    {
        var matches = Ledger.Where(row => filter switch
        {
            1 => row.Mgp > 0,
            2 => row.Mgp < 0 || row.Gil < 0,
            _ => true
        }).ToArray();
        int pages = Math.Max(1, (matches.Length + PageSize - 1) / PageSize);
        index = Math.Clamp(index, 0, pages - 1);
        return new(index, pages, matches.Length, [.. matches.Skip(index * PageSize).Take(PageSize)]);
    }

    internal void Record(string name, int mgp, int gil = 0)
    {
        if (mgp == 0 && gil == 0) return;
        if (mgp < 0) SpentMgp -= mgp;
        if (gil < 0) SpentGil -= gil;
        Ledger.Insert(0, new(DateTime.UtcNow, name, mgp, gil));
        TrimLedger();
    }

    internal void Apply(Action<Stats> update)
    {
        var old = (MGPWon, TournamentMGP, CuffMGP, LimbMGP, MinerMGP, StrikerMGP,
            TossMGP, PawMGP, AirForceMGP, BrawlerMGP, ChocoboRaceMGP);
        update(this);
        Record(Title(Source.Triad), MGPWon - old.MGPWon);
        Record("公开赛", TournamentMGP - old.TournamentMGP);
        Record(Title(Source.Cuff), CuffMGP - old.CuffMGP);
        Record(Title(Source.Limb), LimbMGP - old.LimbMGP);
        Record(Title(Source.Miner), MinerMGP - old.MinerMGP);
        Record(Title(Source.Striker), StrikerMGP - old.StrikerMGP);
        Record(Title(Source.Toss), TossMGP - old.TossMGP);
        Record(Title(Source.Paw), PawMGP - old.PawMGP);
        Record("空军装甲驾驶员", AirForceMGP - old.AirForceMGP);
        Record("魔光键影", BrawlerMGP - old.BrawlerMGP);
        Record("陆行鸟竞赛", ChocoboRaceMGP - old.ChocoboRaceMGP);
    }

    public void AddCardDrop(uint cardId)
    {
        CardsDroppedWithSaucy++;
        CardsWon[cardId] = CardsWon.GetValueOrDefault(cardId) + 1;
    }
}
