using UnityEngine;

namespace Switchback
{
    public sealed class RaceProgress
    {
        private readonly CircuitData track;
        private Vector3 previous;
        private int hint;
        private float lapStarted;
        private float lastOrderDistance;
        private bool onFirstSector = true;

        public RaceProgress(CircuitData circuit, float spawnDistance, Vector3 position)
        {
            track = circuit;
            hint = track.SampleIndex(spawnDistance);
            previous = position;
            Distance = Mathf.Repeat(spawnDistance, track.Length);
            OrderDistance = spawnDistance;
        }

        public float Distance { get; private set; }
        public float OrderDistance { get; private set; }
        public float BestLap { get; private set; }
        public float LastLap { get; private set; }
        public float LapStarted => lapStarted;
        public float FinishTime { get; private set; }
        public int CompletedLaps { get; private set; }
        public int NextGate { get; private set; } = 1;
        public int GatePasses { get; private set; }
        public bool Finished => CompletedLaps >= track.Laps;
        public bool MissedGate { get; private set; }
        public float RespawnDistance => GatePasses == 0 ? -9f : track.GateDistance((NextGate + track.GateCount - 1) % track.GateCount) + 2.4f;

        public bool Update(Vector3 position, float time)
        {
            if (Finished)
                return false;

            Distance = track.FindDistance(position, ref hint);
            float needed = track.GateDistance(NextGate);
            Vector3 target = track.Position(needed);
            Vector3 heading = track.Direction(needed);
            float oldSide = Vector3.Dot(previous - target, heading);
            float newSide = Vector3.Dot(position - target, heading);
            bool crossedLine = oldSide < 0f && newSide >= 0f;
            bool passed = false;
            if (crossedLine)
            {
                float blend = -oldSide / (newSide - oldSide);
                Vector3 crossing = Vector3.Lerp(previous, position, blend);
                float lateral = Mathf.Abs(Vector3.Dot(crossing - target, track.Right(needed)));
                if (lateral <= track.HalfWidth + 1f)
                {
                    passed = true;
                    MissedGate = false;
                    GatePasses++;
                    onFirstSector = false;
                    if (NextGate == 0)
                    {
                        CompletedLaps++;
                        LastLap = time - lapStarted;
                        BestLap = BestLap <= 0f ? LastLap : Mathf.Min(BestLap, LastLap);
                        lapStarted = time;
                        if (Finished)
                            FinishTime = time;
                    }
                    NextGate = (NextGate + 1) % track.GateCount;
                }
                else
                    MissedGate = true;
            }

            previous = position;
            float start = track.GateDistance((NextGate + track.GateCount - 1) % track.GateCount);
            float sector = track.Length / track.GateCount;
            float local = Mathf.Repeat(Distance - start + sector * .5f, track.Length) - sector * .5f;
            if (onFirstSector)
                local = Distance > track.Length * .85f ? Distance - track.Length : Distance;
            lastOrderDistance = Mathf.Clamp(local, -sector * .5f, sector - .01f);
            OrderDistance = CompletedLaps * track.Length + start + lastOrderDistance;
            return passed;
        }

        public void ResetAt(float distance, Vector3 position)
        {
            hint = track.SampleIndex(distance);
            Distance = Mathf.Repeat(distance, track.Length);
            previous = position;
            MissedGate = false;
        }
    }
}
