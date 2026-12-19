using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Switchback
{
    /// <summary>A recorded lap. Each sample stores x, z and the heading angle.</summary>
    [Serializable]
    public sealed class LapRecording
    {
        public float time;
        public List<Vector3> samples = new();
    }

    /// <summary>Saves the best lap of each circuit as a JSON file so it survives closing the game.</summary>
    public static class LapRecords
    {
        /// <summary>The automated test changes this so it never overwrites the player's own records.</summary>
        public static string Profile { get; set; } = "player";

        public static string PathFor(int round) =>
            Path.Combine(Application.persistentDataPath, $"{Profile}-best-lap-{round + 1}.json");

        public static LapRecording Load(int round)
        {
            try
            {
                string path = PathFor(round);
                if (!File.Exists(path))
                    return null;
                var lap = JsonUtility.FromJson<LapRecording>(File.ReadAllText(path));
                return lap != null && lap.time > 0f && lap.samples.Count > 1 ? lap : null;
            }
            catch (Exception problem)
            {
                Debug.LogWarning($"Could not read the saved lap: {problem.Message}");
                return null;
            }
        }

        public static void Save(int round, LapRecording lap)
        {
            try
            {
                File.WriteAllText(PathFor(round), JsonUtility.ToJson(lap));
            }
            catch (Exception problem)
            {
                Debug.LogWarning($"Could not save the lap: {problem.Message}");
            }
        }
    }
}
