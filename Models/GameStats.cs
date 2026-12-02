namespace Regicide.Models;

public class GameStats
{
    public int SoloGoldWins { get; set; }
    public int SoloSilverWins { get; set; }
    public int SoloBronzeWins { get; set; }
    public int SoloLosses { get; set; }

    public int MultiWins { get; set; }
    public int MultiLosses { get; set; }

    public int TotalEnemiesDefeated { get; set; }
    public int TotalExactKills { get; set; }

    public int TotalSoloWins => SoloGoldWins + SoloSilverWins + SoloBronzeWins;
    public int TotalSoloGames => TotalSoloWins + SoloLosses;
    public int TotalMultiGames => MultiWins + MultiLosses;
    public int TotalGames => TotalSoloGames + TotalMultiGames;
    public int TotalWins => TotalSoloWins + MultiWins;

    public string WinRateText => TotalGames == 0
        ? "0%"
        : $"{(int)Math.Round(TotalWins * 100.0 / TotalGames)}%";
}