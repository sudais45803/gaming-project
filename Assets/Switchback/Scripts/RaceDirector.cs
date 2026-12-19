using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Switchback
{
    public sealed class RaceDirector : MonoBehaviour
    {
        public sealed class Entry
        {
            public CarMotor Car { get; }
            public RaceProgress Progress { get; }
            public RivalDriver AI { get; }
            public int Id { get; }

            public Entry(CarMotor car, RaceProgress progress, int id)
            {
                Car = car;
                Progress = progress;
                Id = id;
                AI = id == 0 ? null : new RivalDriver(id);
            }
        }

        [SerializeField] private CircuitData track;
        [SerializeField] private CarMotor[] gridCars;
        [SerializeField] private PlayerDriver controls;
        [SerializeField] private AudioSource audioBank;
        [SerializeField] private AudioClip countdownTone, startTone, lapTone, finishTone, recoverTone;

        [SerializeField] private TrackItem[] items;
        [SerializeField] private GhostLap ghost;
        [SerializeField] private ChaseCamera chase;
        [SerializeField, Range(.5f, 1f)] private float weatherGrip = 1f;

        private bool lapClean = true;
        private bool newRecord;
        private Entry[] grid;
        private Entry[] ranking;
        private int[] finalOrder;
        private float remainingCountdown = 3.1f;
        private int lastCountdown;
        private float racePenalty;
        private float hintUntil;
        private string hint = string.Empty;
        private float rankingTimer;
        private float recoveryAt;
        private bool hasFinished;
        private bool drafting;
        private float firstRivalFinish = -1f;

#if UNITY_EDITOR
        public static Func<DriverInput> EditorTestInput { get; set; }
#endif

        private DriverInput PlayerCommand
        {
            get
            {
#if UNITY_EDITOR
                if (EditorTestInput != null)
                    return EditorTestInput();
#endif
                return controls.Command;
            }
        }

        public CircuitData Track => track;
        public Entry[] Grid => grid;
        public Entry[] Ranking => ranking;
        public Entry Player => grid[0];
        public float TimeElapsed { get; private set; }
        public float OfficialTime => TimeElapsed + racePenalty;
        public bool Paused { get; private set; }
        public bool Running => remainingCountdown <= 0f && !hasFinished;
        public bool Ended => hasFinished;
        public bool Drafting => drafting;
        public TrackItem[] Items => items;
        public GhostLap Ghost => ghost;
        public ChaseCamera Chase => chase;
        public float WeatherGrip => weatherGrip;
        public int Countdown => Mathf.CeilToInt(remainingCountdown);
        public int Position => Array.IndexOf(ranking, Player) + 1;
        public string Hint => UnityEngine.Time.time < hintUntil ? hint : DefaultHint();
        public float StartFlash => Running && TimeElapsed < 1.15f ? 1 - TimeElapsed / 1.15f : 0f;
        public float TimeLimit => firstRivalFinish < 0f ? (track.Laps == 2 ? 175f : 240f) : firstRivalFinish + 62f;

        public void Configure(CircuitData circuit, CarMotor[] cars, PlayerDriver driver,
            AudioSource sound, AudioClip[] cues)
        {
            track = circuit;
            gridCars = cars;
            controls = driver;
            audioBank = sound;
            countdownTone = cues[0];
            startTone = cues[1];
            lapTone = cues[2];
            finishTone = cues[3];
            recoverTone = cues[4];
        }

        public void ConfigureExtras(TrackItem[] roadItems, GhostLap ghostCar, ChaseCamera view, float roadGrip)
        {
            items = roadItems;
            ghost = ghostCar;
            chase = view;
            weatherGrip = roadGrip;
        }

        public void NextCamera()
        {
            chase.NextView();
            Say($"CAMERA  /  {chase.View.ToString().ToUpperInvariant()}", 1.2f);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            controls.Bind(this);
            gridCars[0].MarkPlayer();
            grid = new Entry[gridCars.Length];
            for (int i = 0; i < grid.Length; i++)
            {
                float distance = GridDistance(i);
                Vector3 position = track.Position(distance) + track.Right(distance) * GridLane(i) + Vector3.up * .48f;
                gridCars[i].Grip = weatherGrip;
                gridCars[i].ResetAt(position, Quaternion.LookRotation(track.Direction(distance)));
                grid[i] = new Entry(gridCars[i], new RaceProgress(track, distance, position), i);
            }
            Physics2D.SyncTransforms();
            ranking = grid.ToArray();
            UpdateRanking();
            ghost.Begin(track.Round);
        }

        private void FixedUpdate()
        {
            if (hasFinished)
            {
                foreach (var driver in grid)
                    driver.Car.Halt();
                return;
            }

            float step = Time.fixedDeltaTime;
            if (remainingCountdown > 0f)
            {
                remainingCountdown = Mathf.Max(0f, remainingCountdown - step);
                int current = Countdown;
                if (current != lastCountdown)
                    Play(current == 0 ? startTone : countdownTone);
                lastCountdown = current;
                foreach (var driver in grid)
                    driver.Car.Halt();
                return;
            }

            TimeElapsed += step;
            foreach (var driver in grid)
            {
                bool pass = driver.Progress.Update(driver.Car.Position, TimeElapsed);
                if (driver.Id == 0 && pass && driver.Progress.NextGate == 1)
                {
                    Play(lapTone);
                    bool record = ghost.FinishLap(driver.Progress.LastLap, lapClean);
                    newRecord |= record;
                    lapClean = true;
                    if (record)
                        Say($"NEW LAP RECORD  /  {driver.Progress.LastLap:0.00} SEC", 3f);
                    else if (!driver.Progress.Finished)
                        Say(driver.Progress.CompletedLaps == track.Laps - 1 ? "FINAL LAP" : $"LAP {driver.Progress.CompletedLaps + 1} STARTED");
                }
                if (driver.Id != 0 && driver.Progress.Finished && firstRivalFinish < 0f)
                    firstRivalFinish = TimeElapsed;
            }

            if (Player.Progress.Finished || OfficialTime >= TimeLimit)
            {
                Finish(!Player.Progress.Finished);
                return;
            }

            ghost.Tick(TimeElapsed - Player.Progress.LapStarted, Player.Car);
            drafting = IsDrafting();
            foreach (var driver in grid)
                Drive(driver);

            rankingTimer -= step;
            if (rankingTimer <= 0f)
            {
                UpdateRanking();
                rankingTimer = .09f;
            }
        }

        public void TogglePause()
        {
            if (hasFinished)
                return;
            Paused = !Paused;
            Time.timeScale = Paused ? 0f : 1f;
        }

        public void Resume()
        {
            if (Paused)
                TogglePause();
        }

        public void RestartRace()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(Championship.Tracks[track.Round]);
        }

        public void RecoverPlayer()
        {
            if (!Running || Paused || Time.time < recoveryAt)
                return;
            recoveryAt = Time.time + .65f;
            racePenalty += 3f;
            lapClean = false;
            Player.Car.RepairTo(.6f);
            Recover(Player, 0f);
            Say("RECOVERED  /  +3 SEC TO RACE TIME");
            Play(recoverTone);
        }

        public static float GridDistance(int index)
        {
            int slot = index == 0 ? 3 : index <= 3 ? index - 1 : index;
            return -7.5f - (slot / 2) * 6.0f;
        }

        public static float GridLane(int index)
        {
            int slot = index == 0 ? 3 : index <= 3 ? index - 1 : index;
            return slot % 2 == 0 ? -2.35f : 2.35f;
        }

        private void Drive(Entry driver)
        {
            if (driver.Progress.Finished)
            {
                driver.Car.Retire();
                return;
            }

            float distance = driver.Progress.Distance;
            Vector3 off = driver.Car.Position - track.Position(distance);
            bool offroad = Mathf.Abs(Vector3.Dot(off, track.Right(distance))) > track.HalfWidth + .1f;
            if (driver.AI == null)
            {
                driver.Car.Drive(PlayerCommand, offroad, drafting, 43f, true);
                if (off.sqrMagnitude > 55f * 55f)
                    RecoverPlayer();
            }
            else
            {
                var command = driver.AI.Decide(track, driver, grid, items, TimeElapsed);
                driver.Car.Drive(command, offroad, false, (39.5f + driver.Id * .53f) * RaceSettings.RivalPace, false);
                if (driver.AI.NeedsRecovery || off.sqrMagnitude > 38f * 38f)
                {
                    Recover(driver, driver.Id % 2 == 0 ? -3.8f : 3.8f);
                    driver.AI.Recovered();
                }
            }
        }

        private void Recover(Entry entry, float lane)
        {
            float distance = entry.Progress.RespawnDistance;
            Vector3 point = track.Position(distance) + track.Right(distance) * lane + Vector3.up * .48f;
            entry.Car.ResetAt(point, Quaternion.LookRotation(track.Direction(distance)));
            entry.Progress.ResetAt(distance, point);
        }

        private bool IsDrafting()
        {
            if (Player.Car.Speed < 12f)
                return false;

            foreach (var rival in grid)
            {
                if (rival.Id == 0 || rival.Car.Speed < 9f || rival.Progress.Finished)
                    continue;
                Vector3 delta = rival.Car.Position - Player.Car.Position;
                float front = Vector3.Dot(delta, Player.Car.Heading);
                if (front > 4 && front < 17f && Mathf.Abs(Vector3.Dot(delta, Player.Car.Side)) < 2.5f)
                    return true;
            }
            return false;
        }

        private void UpdateRanking()
        {
            Array.Sort(ranking, (a, b) =>
            {
                if (a.Progress.Finished != b.Progress.Finished)
                    return a.Progress.Finished ? -1 : 1;
                if (a.Progress.Finished)
                {
                    int finish = a.Progress.FinishTime.CompareTo(b.Progress.FinishTime);
                    if (finish != 0)
                        return finish;
                }
                int distance = b.Progress.OrderDistance.CompareTo(a.Progress.OrderDistance);
                return distance != 0 ? distance : a.Id.CompareTo(b.Id);
            });
        }

        private void Finish(bool dnf)
        {
            hasFinished = true;
            UpdateRanking();
            finalOrder = ranking.Select(driver => driver.Id).ToArray();
            if (dnf)
                finalOrder = finalOrder.Where(id => id != 0).Append(0).ToArray();

            Championship.Submit(track.Round, finalOrder, dnf, OfficialTime, Player.Progress.BestLap, newRecord);
            Say(dnf ? "OUT OF TIME" : "CHEQUERED FLAG", 3f);
            Play(finishTone);
            StartCoroutine(Debrief());
        }

        private IEnumerator Debrief()
        {
            yield return new WaitForSeconds(1.15f);
            SceneManager.LoadScene("Results");
        }

        private string DefaultHint()
        {
            if (Player.Progress.MissedGate)
                return "CHECKPOINT MISSED  /  TURN BACK OR PRESS R";
            if (Player.Car.Speed > 5f && Vector3.Dot(Player.Car.Heading, track.Direction(Player.Progress.Distance)) < -.35f)
                return "WRONG WAY  /  TURN AROUND";
            if (Player.Car.Slipping)
                return "OIL  /  HOLD IT STEADY";
            if (Player.Car.OnBoostPad)
                return "BOOST PAD";
            if (Player.Car.Condition < .35f)
                return "CAR DAMAGED  /  FIND A REPAIR KIT";
            if (drafting)
                return "SLIPSTREAM  /  NITRO CHARGING";
            if (Player.Car.Sliding)
                return "DRIFT  /  NITRO CHARGING";
            return string.Empty;
        }

        private void Say(string message, float seconds = 2.4f)
        {
            hint = message;
            hintUntil = Time.time + seconds;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null)
                audioBank.PlayOneShot(clip, .5f);
        }
    }
}
