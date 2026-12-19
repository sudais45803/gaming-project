using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Switchback
{
    public static class Championship
    {
        public static readonly string[] Tracks = { "01-Redline", "02-Dockside", "03-Northpass" };
        public static readonly string[] Names = { "YOU", "VEGA", "KNOX", "MARA", "JUNO", "ION" };
        private static readonly int[] Award = { 10, 7, 5, 3, 2, 1 };
        private static readonly int[] points = new int[Names.Length];

        public static bool Practice { get; private set; }
        public static int Round { get; private set; }
        public static bool HasResult { get; private set; }
        public static bool Dnf { get; private set; }
        public static float Time { get; private set; }
        public static float BestLap { get; private set; }
        public static bool NewRecord { get; private set; }
        public static int[] Order { get; private set; }
        public static int Position => Array.IndexOf(Order, 0) + 1;
        public static bool Final => Practice || Round == Tracks.Length - 1;

        public static void Start(int round = 0, bool practice = false)
        {
            Array.Clear(points, 0, points.Length);
            Practice = practice;
            HasResult = false;
            Load(round);
        }

        public static void Submit(int round, int[] order, bool dnf, float elapsed, float bestLap, bool record)
        {
            Round = round;
            Order = order;
            Dnf = dnf;
            Time = elapsed;
            BestLap = bestLap;
            NewRecord = record;
            HasResult = true;
            if (!Practice)
            {
                for (int i = 0; i < order.Length; i++)
                {
                    int driver = order[i];
                    if (driver != 0 || !dnf)
                        points[driver] += Award[i];
                }
            }
        }

        public static int[] Standings() =>
            Enumerable.Range(0, Names.Length)
                .OrderByDescending(i => points[i])
                .ThenBy(i => Array.IndexOf(Order, i))
                .ToArray();

        public static int Points(int driver) => points[driver];
        public static int Earned(int place, int driver) => driver == 0 && Dnf ? 0 : Award[place];

        public static void Next() => Load(Round + 1);

        public static void Retry()
        {
            if (HasResult && !Practice)
                for (int i = 0; i < Order.Length; i++)
                    points[Order[i]] -= Earned(i, Order[i]);
            Load(Round);
        }

        private static void Load(int round)
        {
            Round = round;
            HasResult = false;
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene(Tracks[round]);
        }

        public static void Menu()
        {
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
