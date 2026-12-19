using UnityEngine;

namespace Switchback
{
    public enum RivalState { Racing, Overtaking, Defending, Collecting, Avoiding }

    /// <summary>Chooses what one rival wants to do, then turns that plan into steering, throttle and brake.</summary>
    public sealed class RivalDriver
    {
        /// <summary>Personality values from 0 to 1.</summary>
        private readonly struct Style
        {
            public readonly float Aggression, Caution, NitroLove;
            public Style(float aggression, float caution, float nitroLove)
            {
                Aggression = aggression;
                Caution = caution;
                NitroLove = nitroLove;
            }
        }

        // Same order as Championship.Names: YOU, VEGA, KNOX, MARA, JUNO, ION.
        private static readonly Style[] Styles =
        {
            new(0f, 0f, 0f), new(.60f, .30f, .55f), new(.95f, .10f, .45f),
            new(.40f, .35f, .95f), new(.20f, .90f, .30f), new(.70f, .25f, .75f)
        };

        private readonly int id;
        private readonly Style style;
        private float stallTime;
        private float lane;
        private float targetLane;
        private float nextChoice;
        private bool boosting;

        public RivalDriver(int driver)
        {
            id = driver;
            style = Styles[driver];
        }

        public RivalState State { get; private set; }
        public bool NeedsRecovery => stallTime > 2.8f;

        public DriverInput Decide(CircuitData track, RaceDirector.Entry racer, RaceDirector.Entry[] grid,
            TrackItem[] items, float time)
        {
            CarMotor car = racer.Car;
            float speed = car.Speed;
            float distance = racer.Progress.Distance;
            if (time >= nextChoice)
            {
                nextChoice = time + .28f + id * .03f;
                ChoosePlan(track, racer, grid, items, distance);
            }

            if (State == RivalState.Racing)
                targetLane = (id - 3) * .43f + Mathf.Sin(distance * .014f + id * 2.41f) * .67f;
            float limit = track.HalfWidth - 1.6f;
            lane = Mathf.MoveTowards(lane, Mathf.Clamp(targetLane, -limit, limit), Time.fixedDeltaTime * 3.1f);

            // Steer towards a point further down the road. Faster cars look further ahead.
            Vector3 forward = car.Heading;
            float aim = distance + 9.6f + speed * .36f;
            Vector3 toTarget = track.Position(aim) + track.Right(aim) * lane - car.Position;
            toTarget.y = 0f;
            float angle = Vector3.SignedAngle(forward, toTarget, Vector3.up);
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);

            // Compare the road direction now and later to find out how sharp the next corner is.
            float curvature = Mathf.Abs(Vector3.SignedAngle(track.Direction(distance + 7f),
                track.Direction(distance + 45f), Vector3.up));
            float corner = Mathf.Clamp01(curvature / 92f);
            float cornerPace = 16.6f + id * .30f - style.Caution * 1.4f;
            float pace = Mathf.Lerp(36.6f + id * .69f, cornerPace, corner) * RaceSettings.RivalPace;
            if (Mathf.Abs(angle) > 46f)
                pace = Mathf.Min(16f, pace);

            bool straight = curvature < 11f && Mathf.Abs(angle) < 9f && speed > 20f;
            if (!straight || car.Nitro < .04f)
                boosting = false;
            else if (car.Nitro > Mathf.Lerp(.95f, .42f, style.NitroLove))
                boosting = true;
            if (boosting)
                pace += 6f;

            float brake = Mathf.Clamp01((speed - pace - 1.8f) / 8f);
            float throttle = brake > 0f ? 0f : Mathf.Clamp((pace - speed) / 5f, .14f, 1f);
            stallTime = speed < 3.6f ? stallTime + Time.fixedDeltaTime : 0f;
            return new DriverInput(steer, throttle, brake, false, boosting);
        }

        /// <summary>Checks the most urgent situation first. The first one that applies becomes the plan.</summary>
        private void ChoosePlan(CircuitData track, RaceDirector.Entry racer, RaceDirector.Entry[] grid,
            TrackItem[] items, float distance)
        {
            foreach (TrackItem item in items)
            {
                float ahead = Mathf.Repeat(item.Distance - distance, track.Length);
                if (item.Kind == ItemKind.Oil && ahead < 32f && Mathf.Abs(item.Lane - lane) < 2.7f)
                {
                    Plan(RivalState.Avoiding, item.Lane + (item.Lane > 0f ? -3.4f : 3.4f));
                    return;
                }
            }

            foreach (RaceDirector.Entry other in grid)
            {
                if (ReferenceEquals(racer, other) || other.Progress.Finished)
                    continue;
                Vector3 delta = other.Car.Position - racer.Car.Position;
                float front = Vector3.Dot(delta, racer.Car.Heading);
                float side = Vector3.Dot(delta, racer.Car.Side);
                if (front > 1.4f && front < 15f && Mathf.Abs(side) < 3.2f)
                {
                    float theirLane = LaneOf(track, other);
                    Plan(RivalState.Overtaking, theirLane + (theirLane > 0f ? -3f : 3f));
                    return;
                }
                if (other.Id == 0 && style.Aggression > .55f && front < -3f && front > -13f && Mathf.Abs(side) < 5f)
                {
                    Plan(RivalState.Defending, LaneOf(track, other) * .8f);
                    return;
                }
            }

            foreach (TrackItem item in items)
            {
                float ahead = Mathf.Repeat(item.Distance - distance, track.Length);
                bool wanted = item.Kind == ItemKind.BoostPad ||
                    item.Kind == ItemKind.Nitro && racer.Car.Nitro < .7f ||
                    item.Kind == ItemKind.Repair && racer.Car.Condition < .65f;
                if (wanted && item.Available && ahead > 8f && ahead < 48f)
                {
                    Plan(RivalState.Collecting, item.Lane);
                    return;
                }
            }

            State = RivalState.Racing;
        }

        private void Plan(RivalState next, float wantedLane)
        {
            State = next;
            targetLane = wantedLane;
        }

        private static float LaneOf(CircuitData track, RaceDirector.Entry entry)
        {
            float at = entry.Progress.Distance;
            return Vector3.Dot(entry.Car.Position - track.Position(at), track.Right(at));
        }

        public void Recovered()
        {
            stallTime = 0f;
            boosting = false;
            State = RivalState.Racing;
        }
    }
}
