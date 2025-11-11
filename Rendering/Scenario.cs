using OpenTK.Mathematics;
using System.Collections.Generic;

namespace OpenTK_Sprite_Animation
{
    /// <summary>
    /// Represents a game level/scenario with background and boundaries
    /// </summary>
    public class Scenario
    {
        public string Name { get; set; }
        public string BackgroundPath { get; set; }
        public Vector2 WorldSize { get; set; }
        public Vector2 SpawnPoint { get; set; }
        public Color4 BackgroundColor { get; set; }
        public bool HasBackground => !string.IsNullOrEmpty(BackgroundPath);

        public Scenario(string name, Vector2 worldSize, Vector2 spawnPoint, Color4 backgroundColor, string backgroundPath = null)
        {
            Name = name;
            WorldSize = worldSize;
            SpawnPoint = spawnPoint;
            BackgroundColor = backgroundColor;
            BackgroundPath = backgroundPath;
        }
    }

    /// <summary>
    /// Manages different game scenarios/levels
    /// </summary>
    public class ScenarioManager
    {
        private List<Scenario> scenarios;
        private int currentScenarioIndex;

        public Scenario CurrentScenario => scenarios[currentScenarioIndex];
        public int ScenarioCount => scenarios.Count;
        public int CurrentIndex => currentScenarioIndex;

        public ScenarioManager()
        {
            scenarios = new List<Scenario>();
            currentScenarioIndex = 0;
            InitializeScenarios();
        }

        private void InitializeScenarios()
        {
            // Scenario 1: Castle Grounds
            // The background is 574x324, spawn character at ground level (bottom ~20% of image)
            scenarios.Add(new Scenario(
                "Castle Grounds",
                new Vector2(1600, 900),  // Larger world size for better camera movement
                new Vector2(400, 200),   // Spawn point: lower Y value = closer to ground
                new Color4(0.2f, 0.3f, 0.4f, 1.0f),
                "Backgrounds/background 1.png"
            ));

            // Scenario 2: Medium forest level
            scenarios.Add(new Scenario(
                "Mystic Forest",
                new Vector2(3200, 800),
                new Vector2(400, 200),   // Adjusted spawn height
                new Color4(0.15f, 0.25f, 0.2f, 1.0f),
                null  // No background for this one yet
            ));

            // Scenario 3: Large open world
            scenarios.Add(new Scenario(
                "Open Plains",
                new Vector2(4800, 1200),
                new Vector2(600, 300),   // Adjusted spawn height
                new Color4(0.3f, 0.4f, 0.5f, 1.0f),
                null  // No background for this one yet
            ));
        }

        /// <summary>
        /// Switch to next scenario
        /// </summary>
        public void NextScenario()
        {
            currentScenarioIndex = (currentScenarioIndex + 1) % scenarios.Count;
        }

        /// <summary>
        /// Switch to previous scenario
        /// </summary>
        public void PreviousScenario()
        {
            currentScenarioIndex--;
            if (currentScenarioIndex < 0)
                currentScenarioIndex = scenarios.Count - 1;
        }

        /// <summary>
        /// Switch to specific scenario by index
        /// </summary>
        public bool SetScenario(int index)
        {
            if (index >= 0 && index < scenarios.Count)
            {
                currentScenarioIndex = index;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Add a custom scenario
        /// </summary>
        public void AddScenario(Scenario scenario)
        {
            scenarios.Add(scenario);
        }
    }
}