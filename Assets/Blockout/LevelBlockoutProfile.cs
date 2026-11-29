#if UNITY_EDITOR
using System;
using UnityEngine;

namespace TwoTails.Blockout
{
    public sealed class LevelBlockoutProfile : ScriptableObject
    {
        public enum Level { Tutorial, Sanctuary, Level1Forest, Level2Riverside, Level3HumanHabitat, Custom }

        [Serializable]
        public sealed class EnvironmentDefaults
        {
            public string timeOfDay = "TBD";
            public string weather = "TBD";
            public string lighting = "TBD";
            public string visibilityMode = "TBD";
            public string environmentTheme = "TBD";
            public string artStyle = "Cozy Stylized 3D";
            public string vegetationDensity = "TBD";
            public string[] assetCategories = Array.Empty<string>();
            public string environmentalVfx = "TBD";
            public string boundaryDefaults = "TBD";
        }

        public string profileId;
        public string version = "1";
        public Level level;
        public EnvironmentDefaults defaults = new();
        public bool allowCosmeticEnvironmentInference = true;
        [TextArea] public string additionalDesignNotes;
        public string handoffSource;
        public string handoffVersion;
        [TextArea] public string confirmedGameplayConstraints;
        [TextArea] public string unresolvedSettings;

        public void Initialize(Level preset)
        {
            level = preset;
            profileId = Guid.NewGuid().ToString("N");
            handoffSource = "https://app.notion.com/p/4240be84637f81ffa0c3d10663e843c9";
            handoffVersion = "2026-11-29";
            unresolvedSettings = "Any defaults labeled TBD and any unspecified gameplay details require confirmation.";
            switch (preset)
            {
                case Level.Tutorial:
                    defaults.timeOfDay = "Approximately 6 PM";
                    defaults.weather = "Rainy dusk with thunder";
                    defaults.lighting = "Readable storm dusk in unmarked playable areas";
                    defaults.environmentalVfx = "Rain and thunder";
                    defaults.visibilityMode = "ReadableToAllExceptExplicitOrConfirmedDarkAreas";
                    defaults.environmentTheme = "Storm tutorial";
                    confirmedGameplayConstraints = "Intro to separate Fox and Monkey routes. Cave and shaft lead to trunk bridge reunion, then the dark fallen-log maze, two river log seesaws, cave rock bridges, and Sanctuary. Only explicit Dark Zones and confirmed caves / fallen-log maze use Fox Night Vision and ordinary visibility. Never infer darkness from enclosure. Restore surrounding visibility on exit and preserve per-player view independence.";
                    unresolvedSettings += " Detailed geometry and first arrival cutscene staging and trigger are open.";
                    break;
                case Level.Level1Forest:
                    defaults.timeOfDay = "Night";
                    defaults.environmentTheme = "Night forest";
                    defaults.lighting = "Night baseline with intentional local Light Zones";
                    defaults.visibilityMode = "ExistingFoxAndOrdinaryNightVision";
                    confirmedGameplayConstraints = "Use existing per-player night vision. Unmarked areas inherit the night forest baseline. Light Zones represent intentional local illumination.";
                    break;
                case Level.Sanctuary:
                    defaults.environmentTheme = "Vegetated refuge and central gathering hub";
                    confirmedGameplayConstraints = "Support animal swapping, collectibles, and return routes for Levels 1–3.";
                    unresolvedSettings += " Proposed markout, Explore, End / Boss Gate, unlocks, return spawns and first cutscene timing require confirmation.";
                    break;
            }
        }
    }
}
#endif
