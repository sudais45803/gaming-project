using UnityEngine;

namespace Switchback
{
    [CreateAssetMenu(menuName = "Switchback/Circuit")]
    public sealed class CircuitData : ScriptableObject
    {
        [SerializeField] private Vector3[] centre;
        [SerializeField] private float halfWidth;
        [SerializeField] private string title;
        [SerializeField] private string region;
        [SerializeField] private int laps;
        [SerializeField] private int round;
        [SerializeField] private float interval;
        [SerializeField] private int gates;
        [SerializeField] private Vector2 mapMin, mapMax;

        public int Count => centre.Length;
        public float Length => Count * interval;
        public float Step => interval;
        public float HalfWidth => halfWidth;
        public string Title => title;
        public string Region => region;
        public int Laps => laps;
        public int Round => round;
        public int GateCount => gates;
        public Vector2 MapMin => mapMin;
        public Vector2 MapMax => mapMax;

        public void Configure(Vector3[] points, float step, float width, string name, string subtitle,
            int requiredLaps, int index, int checkpoints)
        {
            centre = points;
            interval = step;
            halfWidth = width;
            title = name;
            region = subtitle;
            laps = requiredLaps;
            round = index;
            gates = checkpoints;
            mapMin = Vector2.one * float.PositiveInfinity;
            mapMax = Vector2.one * float.NegativeInfinity;

            foreach (Vector3 pos in centre)
            {
                var ground = new Vector2(pos.x, pos.z);
                mapMin = Vector2.Min(mapMin, ground);
                mapMax = Vector2.Max(mapMax, ground);
            }
        }

        public Vector3 Point(int index) => centre[Wrap(index)];

        public Vector3 Position(float distance)
        {
            float sample = Mathf.Repeat(distance, Length) / interval;
            int baseIndex = Mathf.FloorToInt(sample);
            return Vector3.Lerp(Point(baseIndex), Point(baseIndex + 1), sample - baseIndex);
        }

        public Vector3 Direction(float distance) =>
            (Position(distance + 2.5f) - Position(distance - 2.5f)).normalized;

        public Vector3 Right(float distance) => Vector3.Cross(Vector3.up, Direction(distance));

        public float GateDistance(int gate) => Length * gate / GateCount;

        public float FindDistance(Vector3 world, ref int hint)
        {
            world.y = 0f;
            float best = float.PositiveInfinity;
            float where = hint;
            for (int i = -12; i <= 22; i++)
            {
                int index = Wrap(hint + i);
                Vector3 a = centre[index];
                Vector3 delta = Point(index + 1) - a;
                float along = Mathf.Clamp01(Vector3.Dot(world - a, delta) / delta.sqrMagnitude);
                float score = (world - (a + delta * along)).sqrMagnitude;
                if (score >= best)
                    continue;
                best = score;
                where = index + along;
            }

            hint = Wrap(Mathf.FloorToInt(where));
            return Mathf.Repeat(where * interval, Length);
        }

        public int SampleIndex(float distance) => Wrap(Mathf.FloorToInt(distance / interval));

        private int Wrap(int index)
        {
            int remainder = index % centre.Length;
            return remainder < 0 ? remainder + centre.Length : remainder;
        }
    }
}
