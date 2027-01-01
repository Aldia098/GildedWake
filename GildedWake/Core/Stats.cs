using System;
using System.Collections.Generic;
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

    // Keep historical totals as the source of truth. The detail list starts with
    // real result events after the update and never synthesizes older purchases.
    public sealed record Change(DateTime Time, string Activity, int Mgp, int Gil);
    public List<Change> Ledger { get; set; } = [];
    public long SpentMgp { get; set; }
    public long SpentGil { get; set; }
    internal long Income => (long)MGPWon + TournamentMGP + CuffMGP + LimbMGP + MinerMGP +
        StrikerMGP + TossMGP + PawMGP + AirForceMGP + BrawlerMGP + ChocoboRaceMGP;

    internal void Record(string name, int mgp, int gil = 0)
    {
        if (mgp == 0 && gil == 0) return;
        if (mgp < 0) SpentMgp -= mgp;
        if (gil < 0) SpentGil -= gil;
        Ledger.Insert(0, new(DateTime.UtcNow, name, mgp, gil));
        if (Ledger.Count > 100) Ledger.RemoveRange(100, Ledger.Count - 100);
    }

    internal void Apply(Action<Stats> update)
    {
        var old = (MGPWon, TournamentMGP, CuffMGP, LimbMGP, MinerMGP, StrikerMGP,
            TossMGP, PawMGP, AirForceMGP, BrawlerMGP, ChocoboRaceMGP);
        update(this);
        Record("九宫幻卡", MGPWon - old.MGPWon);
        Record("公开赛", TournamentMGP - old.TournamentMGP);
        Record("重击伽美什", CuffMGP - old.CuffMGP);
        Record("孤树无援", LimbMGP - old.LimbMGP);
        Record("矿脉探索", MinerMGP - old.MinerMGP);
        Record("强袭水晶塔", StrikerMGP - old.StrikerMGP);
        Record("怪物投篮", TossMGP - old.TossMGP);
        Record("莫古抓球机", PawMGP - old.PawMGP);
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
