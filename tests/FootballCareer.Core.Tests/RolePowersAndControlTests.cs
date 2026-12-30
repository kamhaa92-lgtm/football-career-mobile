using FootballCareer.Core.Data;
using FootballCareer.Core.Models;
using FootballCareer.Core.Simulation;
using Xunit;

namespace FootballCareer.Core.Tests;

public class RolePowersAndControlTests
{
    [Fact]
    public void ControlModes_MatchUserRulesAcrossAllFourCareers()
    {
        var engine = new CareerEngine(seed: 1);

        var playerSave = engine.StartNewCareer(CareerMode.Player, DatabaseLoader.CreateDefaultFictionalLeague(1), "cairo_pharaohs", "Striker Ziad", Position.ST);
        Assert.True(engine.SetMatchControlMode(playerSave, MatchControlMode.FullTeam).ok);
        Assert.True(engine.SetMatchControlMode(playerSave, MatchControlMode.LockToPlayer).ok);
        Assert.False(engine.SetMatchControlMode(playerSave, MatchControlMode.Spectate).ok);
        Assert.False(engine.SetMatchControlMode(playerSave, MatchControlMode.LockToGoalkeeper).ok);

        var gkSave = engine.StartNewCareer(CareerMode.Goalkeeper, DatabaseLoader.CreateDefaultFictionalLeague(2), "cairo_pharaohs", "Keeper Omar");
        Assert.True(engine.SetMatchControlMode(gkSave, MatchControlMode.FullTeam).ok);
        Assert.True(engine.SetMatchControlMode(gkSave, MatchControlMode.LockToGoalkeeper).ok);
        Assert.False(engine.SetMatchControlMode(gkSave, MatchControlMode.LockToPlayer).ok);

        var mgrSave = engine.StartNewCareer(CareerMode.Manager, DatabaseLoader.CreateDefaultFictionalLeague(3), "alex_harbor", "Coach Tarek");
        Assert.True(engine.SetMatchControlMode(mgrSave, MatchControlMode.FullTeam).ok);
        Assert.True(engine.SetMatchControlMode(mgrSave, MatchControlMode.Spectate).ok);
        Assert.False(engine.SetMatchControlMode(mgrSave, MatchControlMode.LockToPlayer).ok);

        var presSave = engine.StartNewCareer(CareerMode.President, DatabaseLoader.CreateDefaultFictionalLeague(4), "giza_obelisks", "President Adel");
        Assert.True(engine.SetMatchControlMode(presSave, MatchControlMode.FullTeam).ok);
        Assert.True(engine.SetMatchControlMode(presSave, MatchControlMode.Spectate).ok);
        Assert.False(engine.SetMatchControlMode(presSave, MatchControlMode.LockToGoalkeeper).ok);
    }

    [Fact]
    public void Manager_CanChangeFormationTacticsPositionsAndSubstitutions()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 10);
        var engine = new CareerEngine(seed: 10);
        var save = engine.StartNewCareer(CareerMode.Manager, db, "cairo_pharaohs", "Coach Karim");
        var club = engine.GetControlledClub(save);

        var (tacOk, _) = engine.UpdateTacticalPlan(save, new TacticalInstructions
        {
            Formation = Formation.F4231,
            Style = TacticalStyle.Possession,
            Mentality = Mentality.Attacking,
            Pressing = PressingIntensity.HighPress,
            Passing = PassingDirectness.Short,
            Tempo = 65,
            Width = 70
        });
        Assert.True(tacOk);
        Assert.Equal(Formation.F4231, club.TacticalPlan.Formation);
        Assert.Equal(TacticalStyle.Possession, club.Tactics);

        var target = club.Lineup.First(l => l.IsStarter && l.AssignedPosition != Position.GK);
        var (posOk, _) = engine.ChangePlayerPosition(save, target.PlayerId, Position.CAM);
        Assert.True(posOk);
        Assert.Equal(Position.CAM, club.Squad.First(p => p.Id == target.PlayerId).Position);

        var starter = club.Lineup.First(l => l.IsStarter && l.AssignedPosition != Position.GK);
        var bench = club.Lineup.First(l => !l.IsStarter);
        var (subOk, _) = engine.SubstitutePlayer(save, starter.PlayerId, bench.PlayerId);
        Assert.True(subOk);
        Assert.False(starter.IsStarter);
        Assert.True(bench.IsStarter);
    }

    [Fact]
    public void President_CanHireAndFireManager_SignSponsor_SetTickets_AndPromoteYouth()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 20);
        var engine = new CareerEngine(seed: 20);
        var save = engine.StartNewCareer(CareerMode.President, db, "cairo_pharaohs", "President Rami");
        var club = engine.GetControlledClub(save);

        var candidate = save.AvailableManagers.First();
        var (hireOk, _) = engine.HireManager(save, candidate.Id);
        Assert.True(hireOk);
        Assert.Equal(candidate.Name, club.Manager.Name);

        var sponsor = save.AvailableSponsors.First();
        var (spOk, _) = engine.SignSponsorFromMarket(save, sponsor.Id);
        Assert.True(spOk);
        Assert.Contains(sponsor.SponsorName, club.ActiveSponsorNames);

        var oldRev = club.MatchdayRevenue;
        var (tkOk, _) = engine.SetTicketPriceTier(save, 4);
        Assert.True(tkOk);
        Assert.True(club.MatchdayRevenue > oldRev);

        var (acOk, _) = engine.UpgradeYouthAcademy(save);
        Assert.True(acOk);
        var (ymOk, _, youth) = engine.PromoteYouthProspect(save, Position.LW);
        Assert.True(ymOk);
        Assert.NotNull(youth);
        Assert.Contains(club.Squad, p => p.Id == youth!.Id);

        var (fireOk, _) = engine.FireManager(save);
        Assert.True(fireOk);
        Assert.Equal("Interim Coach", club.Manager.Name);
    }

    [Fact]
    public void PlayerAndGoalkeeper_CoachTrustRespondsToTrainingAndInstructions()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 30);
        var engine = new CareerEngine(seed: 30);
        var save = engine.StartNewCareer(CareerMode.Goalkeeper, db, "alex_harbor", "Keeper Hassan");

        int trustStart = save.CoachTrust;
        engine.RunTrainingSession(save, TrainingFocus.GoalkeepingPositioning);
        Assert.Equal(1, save.TrainingStreak);
        Assert.True(save.CoachTrust > trustStart);

        var firstIns = save.CoachInstructions.First();
        var (followOk, _) = engine.ResolveCoachInstruction(save, firstIns.Id, followed: true);
        Assert.True(followOk);
        int trustAfterFollow = save.CoachTrust;
        Assert.True(trustAfterFollow > trustStart + 3);

        var nextIns = engine.IssueNextCoachInstruction(save);
        var (ignoreOk, _) = engine.ResolveCoachInstruction(save, nextIns.Id, followed: false);
        Assert.True(ignoreOk);
        Assert.True(save.CoachTrust < trustAfterFollow);
    }

    [Fact]
    public void Localization_SupportsArabicAndEnglishWithRtlFlag()
    {
        Assert.Equal("FOOTBALL EMPIR", FootballCareer.Core.Localization.LocalizationService.GameTitle);
        Assert.True(FootballCareer.Core.Localization.LocalizationService.IsRightToLeft(FootballCareer.Core.Localization.AppLanguage.Arabic));
        Assert.False(FootballCareer.Core.Localization.LocalizationService.IsRightToLeft(FootballCareer.Core.Localization.AppLanguage.English));
        Assert.Equal("مسيرة حارس مرمى", FootballCareer.Core.Localization.LocalizationService.GetCareerModeName(CareerMode.Goalkeeper, FootballCareer.Core.Localization.AppLanguage.Arabic));
        Assert.Equal("Goalkeeper Career", FootballCareer.Core.Localization.LocalizationService.GetCareerModeName(CareerMode.Goalkeeper, FootballCareer.Core.Localization.AppLanguage.English));
    }
}
