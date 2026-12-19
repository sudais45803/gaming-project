using UnityEngine;

namespace Switchback
{
    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>The chosen difficulty, saved between sessions.</summary>
    public static class RaceSettings
    {
        private const string Key = "Switchback.Difficulty";
        private static readonly float[] Pace = { .90f, 1f, 1.07f };
        private static readonly float[] Damage = { .55f, 1f, 1.35f };

        public static Difficulty Level
        {
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Difficulty.Normal), 0, 2);
            set
            {
                PlayerPrefs.SetInt(Key, (int)value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Multiplies how fast the rivals drive.</summary>
        public static float RivalPace => Pace[(int)Level];
        /// <summary>Multiplies how much the player is hurt by a crash.</summary>
        public static float DamageScale => Damage[(int)Level];

        public static void Cycle() => Level = (Difficulty)(((int)Level + 1) % 3);
    }
}
