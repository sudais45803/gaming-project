using UnityEngine;
using UnityEngine.UI;

namespace Switchback
{
    public sealed class Minimap : MaskableGraphic
    {
        private RaceDirector race;

        public void Bind(RaceDirector owner) => race = owner;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (race == null)
                return;

            CircuitData track = race.Track;
            Rect rectangle = rectTransform.rect;
            Vector2 span = track.MapMax - track.MapMin;
            float scale = Mathf.Min(rectangle.width / span.x, rectangle.height / span.y) * .91f;
            Vector2 center = (track.MapMin + track.MapMax) * .5f;
            var ink = new Color32(75, 103, 106, 255);
            var road = new Color32(180, 203, 200, 255);

            const int stride = 3;
            for (int i = 0; i < track.Count; i += stride)
            {
                Vector2 a = Convert(track.Point(i));
                Vector2 b = Convert(track.Point(Mathf.Min(i + stride, track.Count)));
                Line(mesh, a, b, 6f, ink);
                Line(mesh, a, b, 2.8f, road);
            }

            Vector2 start = Convert(track.Point(0));
            Point(mesh, start, 3.4f, RaceScreen.Amber);
            if (race.Grid == null)
                return;
            for (int i = race.Grid.Length - 1; i >= 0; i--)
            {
                RaceDirector.Entry entry = race.Grid[i];
                Vector2 position = Convert(track.Position(entry.Progress.Distance));
                Point(mesh, position, i == 0 ? 4.6f : 2.7f, i == 0 ? RaceScreen.Mint : Color.white);
            }

            Vector2 Convert(Vector3 point) =>
                (new Vector2(point.x, point.z) - center) * scale + rectangle.center;
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 line = b - a;
            Vector2 normal = new Vector2(-line.y, line.x).normalized * width * .5f;
            int index = mesh.currentVertCount;
            mesh.AddVert(a-normal, color, Vector2.zero);
            mesh.AddVert(a+normal, color, Vector2.zero);
            mesh.AddVert(b+normal, color, Vector2.zero);
            mesh.AddVert(b-normal, color, Vector2.zero);
            mesh.AddTriangle(index, index+1, index+2);
            mesh.AddTriangle(index, index+2, index+3);
        }

        private static void Point(VertexHelper mesh, Vector2 center, float radius, Color32 color)
        {
            int root = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i <= 12; i++)
            {
                float angle = Mathf.PI * 2f * i / 12f;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
                if (i > 0)
                    mesh.AddTriangle(root, root + i, root + i + 1);
            }
        }
    }
}
