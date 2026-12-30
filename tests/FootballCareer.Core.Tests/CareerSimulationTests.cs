using FootballCareer.Core.Data;
using FootballCareer.Core.Models;
using FootballCareer.Core.Persistence;
using FootballCareer.Core.Simulation;
using Xunit;

namespace FootballCareer.Core.Tests;

public class CareerSimulationTests
{
    [Fact]
    public void DoubleRoundRobin_EightClubs_Generates56FixturesAnd14Rounds()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 1);
        var fixtures = LeagueScheduler.GenerateDoubleRoundRobin(db.Clubs);

        Assert.Equal(56, fixtures.Count);
        Assert.Equal(14, fixtures.Max(f => f.Round));
        foreach (var club in db.Clubs)
        {
            Assert.Equal(7, fixtures.Count(f => f.HomeClubId == club.Id));
            Assert.Equal(7, fixtures.Count(f => f.AwayClubId == club.Id));
        }
    }

    [Fact]
    public void FullSeasonSimulation_UpdatesStandingsAndPlayerStats()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 7);
        var engine = new CareerEngine(seed: 7);
        var save = engine.StartNewCareer(CareerMode.Manager, db, "cairo_pharaohs", "Coach Karim");

        for (int i = 0; i < 14; i++)
        {
            var results = engine.SimulateCurrentRound(save);
            Assert.Equal(4, results.Count);
        }

        var standings = engine.GetStandings(save);
        Assert.All(standings, row => Assert.Equal(14, row.Played));
        Assert.Equal(56, save.MatchHistory.Count);
        Assert.True(save.PersonalFunds > 100_000);
    }

    [Fact]
    public void GoalkeeperCareer_CreatesHeroGkAndTrainsAttributes()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 11);
        var engine = new CareerEngine(seed: 11);
        var save = engine.StartNewCareer(CareerMode.Goalkeeper, db, "alex_harbor", "Keeper Omar");

        var hero = engine.GetControlledPlayer(save);
        Assert.NotNull(hero);
        Assert.Equal(Position.GK, hero!.Position);
        int reflexesBefore = hero.Attributes.Reflexes;

        engine.RunTrainingSession(save, TrainingFocus.GoalkeepingReflexes);
        Assert.True(hero.Attributes.Reflexes > reflexesBefore);
    }

    [Fact]
    public void PresidentCareer_StadiumSponsorAndTransferWork()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 15);
        var engine = new CareerEngine(seed: 15);
        var save = engine.StartNewCareer(CareerMode.President, db, "cairo_pharaohs", "President Adel");

        var club = engine.GetControlledClub(save);
        long initialBudget = club.Budget;

        var (sOk, _) = engine.SignSponsorDeal(save, new SponsorDeal
        {
            Id = "test_sp",
            SponsorName = "Desert Telecom",
            SigningBonus = 2_000_000,
            WeeklyIncome = 600_000,
            RequiredReputation = 70
        });
        Assert.True(sOk);
        Assert.Equal(initialBudget + 2_000_000, club.Budget);

        int levelBefore = club.StadiumLevel;
        var (uOk, _) = engine.UpgradeStadium(save);
        Assert.True(uOk);
        Assert.Equal(levelBefore + 1, club.StadiumLevel);

        var seller = save.Clubs.First(c => c.Id == "alex_harbor");
        var targetPlayer = seller.Squad.First();
        var (tOk, _) = engine.ExecuteTransfer(save, seller.Id, club.Id, targetPlayer.Id, 1_500_000);
        Assert.True(tOk);
        Assert.Contains(club.Squad, p => p.Id == targetPlayer.Id);
        Assert.DoesNotContain(seller.Squad, p => p.Id == targetPlayer.Id);
    }

    [Fact]
    public void LocalSaveService_RoundTripsFullCareerState()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"fc_test_{Guid.NewGuid():N}");
        try
        {
            var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 99);
            var engine = new CareerEngine(seed: 99);
            var save = engine.StartNewCareer(CareerMode.Player, db, "giza_obelisks", "Striker Youssef", Position.ST);
            engine.SimulateCurrentRound(save);

            var storage = new LocalSaveService(tempDir);
            storage.Save(save, slot: 2);
            Assert.Contains(2, storage.ListSlots());

            var loaded = storage.Load(slot: 2);
            Assert.Equal(CareerMode.Player, loaded.Mode);
            Assert.Equal(save.CurrentRound, loaded.CurrentRound);
            Assert.Equal(save.MatchHistory.Count, loaded.MatchHistory.Count);
            Assert.Equal("Striker Youssef", loaded.ControlledPersonName);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void AdvanceToNextSeason_IncrementsAgeAndResetsStats()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 22);
        var engine = new CareerEngine(seed: 22);
        var save = engine.StartNewCareer(CareerMode.Player, db, "luxor_eagles", "Youth Fares", Position.CAM);

        engine.SimulateCurrentRound(save);
        int ageBefore = engine.GetControlledPlayer(save)!.Age;

        engine.AdvanceToNextSeason(save);
        var hero = engine.GetControlledPlayer(save)!;

        Assert.Equal(2, save.Season);
        Assert.Equal(1, save.CurrentRound);
        Assert.Equal(ageBefore + 1, hero.Age);
        Assert.Equal(0, hero.Appearances);
        Assert.All(save.Fixtures, f => Assert.False(f.Played));
    }
}
