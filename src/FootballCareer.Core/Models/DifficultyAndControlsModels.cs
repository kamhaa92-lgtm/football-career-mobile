using System;
using System.Collections.Generic;

namespace FootballCareer.Core.Models
{
    /// <summary>
    /// Four calibrated difficulty tiers controlling both live 22-player AI and match simulation balance.
    /// </summary>
    public enum DifficultyLevel
    {
        Amateur,      // مبتدئ
        SemiPro,      // شبه محترف
        Professional, // محترف
        Legendary     // أسطوري
    }

    public class DifficultyProfile
    {
        public DifficultyLevel Level { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;

        // Live 22-player AI tuning parameters
        public float ReactionTimeSeconds { get; set; }       // Lower = faster AI response
        public float PassAccuracy { get; set; }              // 0.0 - 1.0
        public float ShotPrecision { get; set; }             // 0.0 - 1.0
        public float PressingAggression { get; set; }        // 0.0 - 1.0
        public float InterceptionIQ { get; set; }            // 0.0 - 1.0
        public float GoalkeeperReflexMultiplier { get; set; }
        public float SprintSpeedMultiplier { get; set; }
        public float SimulationStrengthOffset { get; set; }  // Applied to AI opponent in MatchEngine

        public static DifficultyProfile ForLevel(DifficultyLevel level) => level switch
        {
            DifficultyLevel.Amateur => new DifficultyProfile
            {
                Level = DifficultyLevel.Amateur,
                NameAr = "مبتدئ",
                NameEn = "Amateur",
                ReactionTimeSeconds = 0.55f,
                PassAccuracy = 0.68f,
                ShotPrecision = 0.56f,
                PressingAggression = 0.35f,
                InterceptionIQ = 0.35f,
                GoalkeeperReflexMultiplier = 0.78f,
                SprintSpeedMultiplier = 0.88f,
                SimulationStrengthOffset = -7.0f
            },
            DifficultyLevel.SemiPro => new DifficultyProfile
            {
                Level = DifficultyLevel.SemiPro,
                NameAr = "شبه محترف",
                NameEn = "Semi-Pro",
                ReactionTimeSeconds = 0.36f,
                PassAccuracy = 0.78f,
                ShotPrecision = 0.68f,
                PressingAggression = 0.55f,
                InterceptionIQ = 0.55f,
                GoalkeeperReflexMultiplier = 0.92f,
                SprintSpeedMultiplier = 0.95f,
                SimulationStrengthOffset = -2.5f
            },
            DifficultyLevel.Professional => new DifficultyProfile
            {
                Level = DifficultyLevel.Professional,
                NameAr = "محترف",
                NameEn = "Professional",
                ReactionTimeSeconds = 0.22f,
                PassAccuracy = 0.88f,
                ShotPrecision = 0.80f,
                PressingAggression = 0.74f,
                InterceptionIQ = 0.76f,
                GoalkeeperReflexMultiplier = 1.05f,
                SprintSpeedMultiplier = 1.00f,
                SimulationStrengthOffset = 2.0f
            },
            DifficultyLevel.Legendary => new DifficultyProfile
            {
                Level = DifficultyLevel.Legendary,
                NameAr = "أسطوري",
                NameEn = "Legendary",
                ReactionTimeSeconds = 0.12f,
                PassAccuracy = 0.95f,
                ShotPrecision = 0.90f,
                PressingAggression = 0.92f,
                InterceptionIQ = 0.93f,
                GoalkeeperReflexMultiplier = 1.18f,
                SprintSpeedMultiplier = 1.06f,
                SimulationStrengthOffset = 7.0f
            },
            _ => ForLevel(DifficultyLevel.SemiPro)
        };
    }

    public enum ControlContext
    {
        Shared,
        Attack,
        Defense,
        Goalkeeper
    }

    /// <summary>
    /// FC Mobile-style control buttons across Attack, Defense, Goalkeeper, and shared Joystick.
    /// </summary>
    public enum ControlButtonId
    {
        Joystick,
        // Attack (in possession)
        Pass,
        Through,
        Shoot,
        SprintSkill,
        // Defense (out of possession)
        SwitchPlayer,
        Tackle,
        SprintContain,
        SecondDefender,
        // Goalkeeper (LockToGoalkeeper)
        GkDiveLeft,
        GkDiveRight,
        GkRush,
        GkClaimHigh,
        GkDistribute
    }

    public class ButtonLayoutEntry
    {
        public ControlButtonId ButtonId { get; set; }
        public ControlContext Context { get; set; }
        public float AnchorX { get; set; } = 0.5f;   // Normalized 0..1 screen X
        public float AnchorY { get; set; } = 0.5f;   // Normalized 0..1 screen Y
        public float Scale { get; set; } = 1.0f;     // Clamped 0.6..1.6
        public float Opacity { get; set; } = 0.85f;  // Clamped 0.3..1.0
        public bool IsVisible { get; set; } = true;
    }

    public class ControlLayoutConfig
    {
        public const float MinScale = 0.6f;
        public const float MaxScale = 1.6f;
        public const float MinOpacity = 0.3f;
        public const float MaxOpacity = 1.0f;

        public bool IsLeftHanded { get; set; } = false;
        public List<ButtonLayoutEntry> Buttons { get; set; } = new List<ButtonLayoutEntry>();

        public static ControlLayoutConfig CreateDefaultFcMobileLayout(bool leftHanded = false)
        {
            float Mirror(float x) => leftHanded ? (1.0f - x) : x;

            return new ControlLayoutConfig
            {
                IsLeftHanded = leftHanded,
                Buttons = new List<ButtonLayoutEntry>
                {
                    // Shared left-side floating joystick
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.Joystick, Context = ControlContext.Shared, AnchorX = Mirror(0.15f), AnchorY = 0.28f, Scale = 1.05f, Opacity = 0.80f },

                    // FC Mobile Attack cluster (right side)
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.Pass,        Context = ControlContext.Attack, AnchorX = Mirror(0.76f), AnchorY = 0.19f, Scale = 1.00f, Opacity = 0.88f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.Through,     Context = ControlContext.Attack, AnchorX = Mirror(0.79f), AnchorY = 0.38f, Scale = 0.95f, Opacity = 0.88f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.Shoot,       Context = ControlContext.Attack, AnchorX = Mirror(0.89f), AnchorY = 0.36f, Scale = 1.10f, Opacity = 0.92f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.SprintSkill, Context = ControlContext.Attack, AnchorX = Mirror(0.89f), AnchorY = 0.16f, Scale = 1.12f, Opacity = 0.90f },

                    // FC Mobile Defense cluster (mirrors exact Attack positions for muscle memory!)
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.SwitchPlayer,   Context = ControlContext.Defense, AnchorX = Mirror(0.76f), AnchorY = 0.19f, Scale = 1.00f, Opacity = 0.88f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.SecondDefender, Context = ControlContext.Defense, AnchorX = Mirror(0.79f), AnchorY = 0.38f, Scale = 0.95f, Opacity = 0.88f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.Tackle,         Context = ControlContext.Defense, AnchorX = Mirror(0.89f), AnchorY = 0.36f, Scale = 1.10f, Opacity = 0.92f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.SprintContain,  Context = ControlContext.Defense, AnchorX = Mirror(0.89f), AnchorY = 0.16f, Scale = 1.12f, Opacity = 0.90f },

                    // Goalkeeper Lock cluster
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.GkDiveLeft,   Context = ControlContext.Goalkeeper, AnchorX = Mirror(0.72f), AnchorY = 0.24f, Scale = 1.05f, Opacity = 0.90f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.GkDiveRight,  Context = ControlContext.Goalkeeper, AnchorX = Mirror(0.88f), AnchorY = 0.24f, Scale = 1.05f, Opacity = 0.90f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.GkRush,       Context = ControlContext.Goalkeeper, AnchorX = Mirror(0.80f), AnchorY = 0.41f, Scale = 1.00f, Opacity = 0.90f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.GkClaimHigh,  Context = ControlContext.Goalkeeper, AnchorX = Mirror(0.91f), AnchorY = 0.43f, Scale = 0.95f, Opacity = 0.88f },
                    new ButtonLayoutEntry { ButtonId = ControlButtonId.GkDistribute, Context = ControlContext.Goalkeeper, AnchorX = Mirror(0.80f), AnchorY = 0.14f, Scale = 0.95f, Opacity = 0.88f }
                }
            };
        }

        public ButtonLayoutEntry? GetButton(ControlButtonId id)
        {
            return Buttons.Find(b => b.ButtonId == id);
        }

        public void UpdateButton(ControlButtonId id, float anchorX, float anchorY, float scale, float opacity = 0.88f, bool isVisible = true)
        {
            var entry = GetButton(id);
            if (entry == null)
            {
                entry = new ButtonLayoutEntry { ButtonId = id };
                Buttons.Add(entry);
            }

            entry.AnchorX = Clamp(anchorX, 0.05f, 0.95f);
            entry.AnchorY = Clamp(anchorY, 0.05f, 0.95f);
            entry.Scale = Clamp(scale, MinScale, MaxScale);
            entry.Opacity = Clamp(opacity, MinOpacity, MaxOpacity);
            entry.IsVisible = isVisible;
        }

        public void ResetToDefault(bool leftHanded = false)
        {
            var defaults = CreateDefaultFcMobileLayout(leftHanded);
            IsLeftHanded = defaults.IsLeftHanded;
            Buttons = defaults.Buttons;
        }

        private static float Clamp(float value, float min, float max) =>
            value < min ? min : (value > max ? max : value);
    }
}
