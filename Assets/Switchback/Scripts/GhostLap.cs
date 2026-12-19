using UnityEngine;

namespace Switchback
{
    /// <summary>Records the current lap and replays the best saved lap as a transparent car.</summary>
    public sealed class GhostLap : MonoBehaviour
    {
        private const float Interval = .1f;
        [SerializeField] private Transform model;
        private LapRecording best;
        private LapRecording current = new();
        private int round;

        public bool HasGhost => best != null;
        public float BestTime => best?.time ?? 0f;
        public bool Visible => model.gameObject.activeSelf;

        public void Configure(Transform ghostModel) => model = ghostModel;

        public void Begin(int circuit)
        {
            round = circuit;
            best = LapRecords.Load(circuit);
            model.gameObject.SetActive(false);
        }

        public void Tick(float lapTime, CarMotor car)
        {
            // Fixed sample spacing means a time can be turned into a list index without searching.
            while (current.samples.Count * Interval <= lapTime)
                current.samples.Add(new Vector3(car.Position.x, car.Position.z, car.transform.eulerAngles.y));
            Replay(lapTime, car.Position);
        }

        /// <summary>Returns true when the finished lap is a new record. Laps with a recovery do not count.</summary>
        public bool FinishLap(float time, bool clean)
        {
            bool record = clean && (best == null || time < best.time);
            if (record)
            {
                current.time = time;
                best = current;
                LapRecords.Save(round, best);
            }
            current = new LapRecording();
            return record;
        }

        private void Replay(float lapTime, Vector3 player)
        {
            float sample = lapTime / Interval;
            int index = Mathf.FloorToInt(sample);
            bool show = best != null && index + 1 < best.samples.Count;
            if (show)
            {
                Vector3 a = best.samples[index], b = best.samples[index + 1];
                float blend = sample - index;
                var point = new Vector3(Mathf.Lerp(a.x, b.x, blend), .48f, Mathf.Lerp(a.y, b.y, blend));
                model.SetPositionAndRotation(point, Quaternion.Euler(0f, Mathf.LerpAngle(a.z, b.z, blend), 0f));
                show = (point - player).sqrMagnitude > 16f;
            }
            if (model.gameObject.activeSelf != show)
                model.gameObject.SetActive(show);
        }
    }
}
