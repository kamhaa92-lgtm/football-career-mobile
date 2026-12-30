using FootballCareer.Core.AI;
using FootballCareer.Core.Data;
using FootballCareer.Core.Models;
using FootballCareer.Core.Persistence;
using FootballCareer.Core.Simulation;
using Xunit;

namespace FootballCareer.Core.Tests;

public class AIAndControlsTests
{
    [Fact]
    public void Formations_AllSixReturn11ValidPitchAnchors()
    {
        foreach (Formation formation in Enum.GetValues(typeof(Formation)))
        {
            var anchors = PitchFormationAndAI.GetBaseFormationAnchors(formation);
            Assert.Equal(11, anchors.Length);
            Assert.All(anchors, a =>
            {
                Assert.InRange(a.X, 0f, PitchFormationAndAI.PitchLength);
                Assert.InRange(a.Y, 0f, PitchFormationAndAI.PitchWidth);
            });
        }
    }

    [Fact]
    public void DifficultyProfiles_FourLevelsScaleMonotonically()
    {
        var amateur = DifficultyProfile.ForLevel(DifficultyLevel.Amateur);
        var semiPro = DifficultyProfile.ForLevel(DifficultyLevel.SemiPro);
        var pro = DifficultyProfile.ForLevel(DifficultyLevel.Professional);
        var legend = DifficultyProfile.ForLevel(DifficultyLevel.Legendary);

        Assert.True(amateur.ReactionTimeSeconds > semiPro.ReactionTimeSeconds);
        Assert.True(semiPro.ReactionTimeSeconds > pro.ReactionTimeSeconds);
        Assert.True(pro.ReactionTimeSeconds > legend.ReactionTimeSeconds);

        Assert.True(amateur.PassAccuracy < semiPro.PassAccuracy);
        Assert.True(semiPro.PassAccuracy < pro.PassAccuracy);
        Assert.True(pro.PassAccuracy < legend.PassAccuracy);

        Assert.True(amateur.SimulationStrengthOffset < legend.SimulationStrengthOffset);
    }

    [Fact]
    public void TacticalAI_StrikerShootsCloseToGoalAndDefenderPressesBall()
    {
        var diff = DifficultyProfile.ForLevel(DifficultyLevel.Professional);
        var tactics = new TacticalInstructions { Formation = Formation.F433, Pressing = PressingIntensity.HighPress };

        var striker = new AiAgentState { SlotIndex = 9, PlayerId = "H_9", IsHomeTeam = true, Position = Position.ST, WorldPos = new Vec2(92, 34), HasBall = true };
        var gkOpp = new AiAgentState { SlotIndex = 0, PlayerId = "A_0", IsHomeTeam = false, Position = Position.GK, WorldPos = new Vec2(101, 34) };
        var shotDecision = PitchFormationAndAI.DecideForAgent(striker, new[] { striker }, new[] { gkOpp }, striker.WorldPos, true, tactics, diff);
        Assert.Equal(AiDecisionType.Shoot, shotDecision.Action);

        var cb1 = new AiAgentState { SlotIndex = 2, PlayerId = "H_2", IsHomeTeam = true, Position = Position.CB, WorldPos = new Vec2(32, 34) };
        var cb2 = new AiAgentState { SlotIndex = 3, PlayerId = "H_3", IsHomeTeam = true, Position = Position.CB, WorldPos = new Vec2(45, 40) };
        var ball = new Vec2(34, 34);
        var pressDecision = PitchFormationAndAI.DecideForAgent(cb1, new[] { cb1, cb2 }, new[] { gkOpp }, ball, false, tactics, diff);
        var coverDecision = PitchFormationAndAI.DecideForAgent(cb2, new[] { cb1, cb2 }, new[] { gkOpp }, ball, false, tactics, diff);
        Assert.Equal(AiDecisionType.PressBall, pressDecision.Action);
        Assert.Equal(AiDecisionType.SecondDefenderCover, coverDecision.Action);
    }

    [Fact]
    public void ControlLayout_SupportsFcMobileClusters_Resizing_Dragging_Mirror_AndPersistence()
    {
        var db = DatabaseLoader.CreateDefaultFictionalLeague(seed: 5);
        var engine = new CareerEngine(seed: 5);
        var save = engine.StartNewCareer(CareerMode.Manager, db, "cairo_pharaohs", "Coach Ziad");

        // Verify all 4 contexts exist
        Assert.NotNull(save.ControlLayout.GetButton(ControlButtonId.Joystick));
        Assert.NotNull(save.ControlLayout.GetButton(ControlButtonId.Shoot));
        Assert.NotNull(save.ControlLayout.GetButton(ControlButtonId.Tackle));
        Assert.NotNull(save.ControlLayout.GetButton(ControlButtonId.GkDiveLeft));

        // Test clamping & drag/resize
        engine.UpdateControlButtonLayout(save, ControlButtonId.Shoot, 0.82f, 0.44f, scale: 2.5f, opacity: 0.1f);
        var shootBtn = save.ControlLayout.GetButton(ControlButtonId.Shoot)!;
        Assert.Equal(0.82f, shootBtn.AnchorX);
        Assert.Equal(0.44f, shootBtn.AnchorY);
        Assert.Equal(ControlLayoutConfig.MaxScale, shootBtn.Scale);
        Assert.Equal(ControlLayoutConfig.MinOpacity, shootBtn.Opacity);

        // Save/Load round trip preserves layout and difficulty
        engine.SetDifficultyLevel(save, DifficultyLevel.Legendary);
        var tmpDir = Path.Combine(Path.GetTempPath(), $"fc_ctrl_{Guid.NewGuid():N}");
        try
        {
            var svc = new LocalSaveService(tmpDir);
            svc.Save(save, slot: 3);
            var loaded = svc.Load(slot: 3);
            Assert.Equal(DifficultyLevel.Legendary, loaded.Difficulty);
            Assert.Equal(0.82f, loaded.ControlLayout.GetButton(ControlButtonId.Shoot)!.AnchorX);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, recursive: true);
        }

        // Left-handed mirror flips joystick to right side
        engine.ResetControlLayout(save, leftHanded: true);
        Assert.True(save.ControlLayout.IsLeftHanded);
        Assert.True(save.ControlLayout.GetButton(ControlButtonId.Joystick)!.AnchorX > 0.5f);
    }
}
