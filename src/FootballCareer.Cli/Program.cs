using System.Text;
using FootballCareer.Core.Data;
using FootballCareer.Core.Models;
using FootballCareer.Core.Persistence;
using FootballCareer.Core.Simulation;

var engine = new CareerEngine(seed: 2026);

// 1. Optional export mode: generate starter JSON/CSV files for data/ & Google Sheets
if (args.Length >= 2 && args[0] == "--export-data")
{
    var dataDir = args[1];
    Directory.CreateDirectory(dataDir);
    var exportDb = DatabaseLoader.CreateDefaultFictionalLeague(seed: 42);
    DatabaseLoader.SaveToFile(exportDb, Path.Combine(dataDir, "league_alpha.json"));

    var clubsCsv = new StringBuilder();
    clubsCsv.AppendLine("Id,Name,ShortCode,City,Stadium,Reputation,BudgetUSD,StadiumLevel,TrainingLevel,AcademyLevel,WeeklySponsorUSD,WeeklyWagesUSD,TargetPosition,Tactics,ManagerName,ManagerRating");
    foreach (var c in exportDb.Clubs)
    {
        clubsCsv.AppendLine($"{c.Id},{c.Name},{c.ShortCode},{c.City},{c.StadiumName},{c.Reputation},{c.Budget},{c.StadiumLevel},{c.TrainingFacilityLevel},{c.YouthAcademyLevel},{c.SponsorIncomePerWeek},{c.WeeklyWageBill},{c.TargetLeaguePosition},{c.Tactics},{c.Manager.Name},{c.Manager.Rating}");
    }
    File.WriteAllText(Path.Combine(dataDir, "clubs.csv"), clubsCsv.ToString(), Encoding.UTF8);

    var playersCsv = new StringBuilder();
    playersCsv.AppendLine("Id,ClubId,ClubName,Name,Age,Position,Overall,Potential,Pace,Shooting,Passing,Dribbling,Defending,Physical,Diving,Handling,Reflexes,Positioning,Kicking,WeeklyWageUSD,MarketValueUSD,ContractYears");
    foreach (var c in exportDb.Clubs)
    {
        foreach (var p in c.Squad)
        {
            var a = p.Attributes;
            playersCsv.AppendLine($"{p.Id},{c.Id},{c.Name},{p.Name},{p.Age},{p.Position},{p.Overall},{p.Potential},{a.Pace},{a.Shooting},{a.Passing},{a.Dribbling},{a.Defending},{a.Physical},{a.Diving},{a.Handling},{a.Reflexes},{a.Positioning},{a.Kicking},{p.WeeklyWage},{p.EstimateMarketValue()},{p.ContractYears}");
        }
    }
    File.WriteAllText(Path.Combine(dataDir, "players.csv"), playersCsv.ToString(), Encoding.UTF8);
    Console.WriteLine($"Exported database JSON & CSV files to {dataDir}");
    return;
}

Console.WriteLine("=== Football Career Mobile - Core Simulation Demo (Offline C# / Unity & Godot Ready) ===\n");

// Demo 1: Full Season President + Manager Hybrid Snapshot
var mgrDb = DatabaseLoader.CreateDefaultFictionalLeague(seed: 101);
var presSave = engine.StartNewCareer(CareerMode.President, mgrDb, "alex_harbor", "Tariq Al-Masry");
var (_, sponsorMsg) = engine.SignSponsorDeal(presSave, new SponsorDeal
{
    Id = "sp_nile_air",
    SponsorName = "Mediterranean Air",
    SigningBonus = 3_000_000,
    WeeklyIncome = 520_000,
    RequiredReputation = 70
});
Console.WriteLine($"[President] {sponsorMsg}");
var (_, stadMsg) = engine.UpgradeStadium(presSave);
Console.WriteLine($"[President] {stadMsg}");
engine.SetClubTactics(presSave, TacticalStyle.HighPress);

for (int r = 0; r < 14; r++)
{
    engine.SimulateCurrentRound(presSave);
}

Console.WriteLine($"\n--- League Standings after 14 rounds ({presSave.LeagueName}) ---");
Console.WriteLine($"{"Pos",-4} {"Club",-24} {"P",3} {"W",3} {"D",3} {"L",3} {"GF",3} {"GA",3} {"GD",4} {"Pts",4}");
var table = engine.GetStandings(presSave);
for (int i = 0; i < table.Count; i++)
{
    var row = table[i];
    Console.WriteLine($"{i + 1,-4} {row.ClubName,-24} {row.Played,3} {row.Won,3} {row.Drawn,3} {row.Lost,3} {row.GoalsFor,3} {row.GoalsAgainst,3} {row.GoalDifference,4} {row.Points,4}");
}

// Demo 2: Goalkeeper Career Highlights
Console.WriteLine("\n--- Goalkeeper Career Snapshot ---");
var gkDb = DatabaseLoader.CreateDefaultFictionalLeague(seed: 202);
var gkSave = engine.StartNewCareer(CareerMode.Goalkeeper, gkDb, "cairo_pharaohs", "Ziad El-Sherbiny");
Console.WriteLine(engine.RunTrainingSession(gkSave, TrainingFocus.GoalkeepingReflexes));
var roundMatches = engine.SimulateCurrentRound(gkSave);
var heroMatch = roundMatches.First(m => m.HomeClubId == "cairo_pharaohs" || m.AwayClubId == "cairo_pharaohs");
Console.WriteLine($"Match Result: {heroMatch.HomeClubId} {heroMatch.HomeGoals} - {heroMatch.AwayGoals} {heroMatch.AwayClubId} (xG {heroMatch.HomeXg} - {heroMatch.AwayXg}, Poss {heroMatch.HomePossession}% - {heroMatch.AwayPossession}%)");
foreach (var h in heroMatch.Highlights.Take(6))
{
    Console.WriteLine($"  * {h.Description}");
}

// Demo 3: Offline Save / Load verification
var tmpSaves = Path.Combine(Path.GetTempPath(), "football_career_demo_saves");
var saveService = new LocalSaveService(tmpSaves);
var savedPath = saveService.Save(presSave, slot: 1);
var loaded = saveService.Load(slot: 1);
Console.WriteLine($"\n[Offline Save] Saved & reloaded slot 1 ({savedPath}) -> {loaded.SaveName}, Round {loaded.CurrentRound}, Matches stored: {loaded.MatchHistory.Count}");
Directory.Delete(tmpSaves, recursive: true);
