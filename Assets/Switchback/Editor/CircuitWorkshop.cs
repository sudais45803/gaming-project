using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Rand = System.Random;

namespace Switchback.Editor
{
    internal sealed class CircuitWorkshop
    {
        private const string Root = "Assets/Switchback";
        private readonly Theme theme;
        private readonly CircuitData circuit;
        private readonly Rand random;
        private readonly Transform world;
        private readonly Material asphalt, edge, line, hazard, ground, accent, dark, bright, gravel, extra, steel;
        private readonly Material[] accents;

        internal static CircuitData Create(int round)
        {
            Theme design = Themes[round];
            Vector3[] points = SampleLoop(design.Points, out float step);
            string path = $"{Root}/Tracks/{design.Scene}.asset";
            var track = AssetDatabase.LoadAssetAtPath<CircuitData>(path);
            if (track == null)
            {
                track = ScriptableObject.CreateInstance<CircuitData>();
                AssetDatabase.CreateAsset(track, path);
            }

            int checks = Mathf.RoundToInt(points.Length * step / 71f);
            track.Configure(points, step, design.Width, design.Name, design.Region, design.Laps, round, checks);
            EditorUtility.SetDirty(track);
            return track;
        }

        internal CircuitWorkshop(CircuitData track)
        {
            circuit = track;
            theme = Themes[track.Round];
            random = new Rand(50729 + track.Round * 147);
            world = new GameObject("Circuit geometry and scenery").transform;
            string tag = $"R{track.Round + 1}";
            asphalt = Material(tag + " Asphalt", theme.Road, 0f, .21f);
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Asphalt.png");
            asphalt.mainTexture = map;
            asphalt.mainTextureScale = new Vector2(.90f, .72f);
            edge = Material(tag + " Curb light", "EFE5CB");
            hazard = Material(tag + " Curb accent", theme.Stripe);
            line = Material(tag + " Painted edges", "F3EEE4");
            ground = Material(tag + " Terrain", theme.Ground);
            gravel = Material(tag + " Runoff", theme.Runoff);
            accent = Material(tag + " Signs", theme.Stripe, .09f, .39f);
            dark = Material(tag + " Graphite", "27353C", .16f, .52f);
            bright = Material(tag + " Reflective sign paint", theme.Highlight, 0, .4f, .23f);
            extra = Material(tag + " Fence rails", theme.Building);
            steel = Material(tag + " Structural steel", "627482", .28f, .40f);
            accents = new[]
            {
                Material(tag + " Terrain A", theme.DecorA), Material(tag + " Terrain B", theme.DecorB),
                Material(tag + " Terrain C", theme.DecorC)
            };
        }

        internal static string TrackName(int index) => Themes[index].Name;

        internal void Build()
        {
            SetupLighting();
            var terrain = new GameObject("Terrain").transform;
            terrain.SetParent(world, false);
            Block(terrain, "Ground plane", new Vector3(120, -.93f, -18), new Vector3(1900, 1.78f, 1900), ground);
            BuildRoad();
            BuildRaceFurniture();
            BuildSurroundings(terrain);
            foreach (var model in world.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(model.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private void BuildRoad()
        {
            var track = new GameObject("Asphalt, runoffs and painted road markings").transform;
            track.SetParent(world, false);
            float w = circuit.HalfWidth;
            Ribbon(track, "Gravel runoff", -w - 4.0f, w + 4.0f, -.028f, gravel);
            Ribbon(track, "Racing surface", -w, w, .018f, asphalt);
            Ribbon(track, "Inner lane marking", -w + .21f, -w + .37f, .033f, line);
            Ribbon(track, "Outer lane marking", w - .37f, w - .21f, .033f, line);

            for (int side = -1; side <= 1; side += 2)
            {
                float inner = side * (w + .02f);
                float outer = side * (w + .93f);
                for (int i = 0; i < circuit.Count; i += 3)
                {
                    float near = i * circuit.Step;
                    float end = Mathf.Min(circuit.Length, near + circuit.Step * 3);
                    float curve = Mathf.Abs(Vector3.SignedAngle(circuit.Direction(near - 5f), circuit.Direction(near + 18f), Vector3.up));
                    if (curve > 12f || i < 15 || i > circuit.Count - 18)
                    {
                        Patch(track, "Striped kerb", near, end, Mathf.Min(inner, outer), Mathf.Max(inner, outer), .046f,
                            ((i / 3) % 2 == 0) ? edge : hazard);
                    }
                }
            }

            float finish = circuit.Length - 1.4f;
            for (int row = 0; row < 2; row++)
                for (int band = 0; band < 12; band++)
                {
                    float x = Mathf.Lerp(-w + .2f, w - .2f, band / 12f);
                    float next = Mathf.Lerp(-w + .2f, w - .2f, (band + 1f) / 12f);
                    Patch(track, "Start finish checker", finish + row * .74f, finish + (row + 1) * .74f, x, next,
                        .051f, (row + band) % 2 == 0 ? line : dark);
                }

            for (int i = 0; i < 6; i++)
            {
                double distance = RaceDirector.GridDistance(i);
                for (int side = -1; side <= 1; side += 2)
                {
                    float lane = RaceDirector.GridLane(i) + side * 1.55f;
                    Patch(track, "Starting grid bay", (float)distance - 1.7f, (float)distance + 2.2f,
                        lane - .095f, lane + .095f, .048f, line);
                }
            }

            var safety = new GameObject("Collision barriers").transform;
            safety.SetParent(world, false);
            for (int i = 0; i < circuit.Count; i += 5)
            {
                float a = circuit.Step * i;
                float b = Mathf.Min(circuit.Length, a + circuit.Step * 5);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Gap(i, side))
                        continue;

                    Rail(safety, a, b, side, w + 2.73f);
                }
            }
        }

        private bool Gap(int index, int side)
        {
            int quarter = circuit.Count / 4;
            return side < 0 && index > quarter && index < quarter + 12 ||
                   side > 0 && index > quarter * 3 && index < quarter * 3 + 12;
        }

        private void Rail(Transform parent, float from, float to, int side, float offset)
        {
            Vector3 a = circuit.Position(from) + circuit.Right(from) * side * offset;
            Vector3 b = circuit.Position(to) + circuit.Right(to) * side * offset;
            Vector3 forward = b - a;
            var frame = new GameObject("Barrier segment").transform;
            frame.SetParent(parent, false);
            Quaternion direction = Quaternion.LookRotation(forward);
            Vector3 center = (a + b) * .5f;
            frame.SetPositionAndRotation(center + Vector3.up * .62f, direction);
            var collider = new GameObject("Planar barrier").AddComponent<BoxCollider2D>();
            collider.transform.SetParent(parent, false);
            collider.transform.SetPositionAndRotation(new Vector3(center.x, center.z, 0f),
                Quaternion.Euler(0f, 0f, -direction.eulerAngles.y));
            collider.size = new Vector2(.38f, forward.magnitude + .16f);
            BoxVisual(frame, "Upper rail", new Vector3(0, .22f, 0),
                new Vector3(.30f, .24f, forward.magnitude + .16f), extra);
            BoxVisual(frame, "Lower rail", new Vector3(0, -.33f, 0),
                new Vector3(.22f, .16f, forward.magnitude + .16f), dark);
            BoxVisual(frame, "Anchor post", new Vector3(0, 0, forward.magnitude * .40f),
                new Vector3(.34f, 1.27f, .40f), steel);
            BoxVisual(frame, "Reflector", new Vector3(0, .36f, 0), new Vector3(.32f, .085f, .85f), bright);
        }

        private void BuildRaceFurniture()
        {
            var signage = new GameObject("Race furniture and gantries").transform;
            signage.SetParent(world, false);
            float startAt = 1.2f;
            var gantry = At(signage, "Start / finish gantry", startAt, 0);
            float w = circuit.HalfWidth;
            for (int side = -1; side <= 1; side += 2)
            {
                BoxVisual(gantry, "Gantry column", new Vector3(side * (w + .8f), 3.3f, 0), new Vector3(.83f, 6.6f, 1.48f), dark);
                BoxVisual(gantry, "Gantry column marker", new Vector3(side * (w + .8f), 2.21f, -.77f), new Vector3(.50f, 3.4f, .05f), accent);
            }
            BoxVisual(gantry, "Main advertising beam", new Vector3(0, 6.28f, 0), new Vector3(w * 2 + 2.25f, 2.35f, 1.75f), dark);
            BoxVisual(gantry, "Beam accent", new Vector3(0, 5.15f, -.92f), new Vector3(w * 2 + 2.2f, .23f, .07f), bright);
            Text(gantry, "SWITCHBACK   /   " + theme.Name.ToUpperInvariant(), new Vector3(0, 6.28f, -.91f), .21f, Palette("F6EEDB"));
            for (int i = 0; i < 5; i++)
                BoxVisual(gantry, "Grid light", new Vector3((i - 2) * .67f, 4.86f, -.71f), new Vector3(.34f, .28f, .32f), bright);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float dist = -56f + i * 8.3f;
                    var flag = Prop(signage, "Race Flag", dist, side * (w + 4.3f));
                    var fabric = flag.Find("Bunting").GetComponent<MeshRenderer>();
                    fabric.sharedMaterial = i % 2 == 0 ? accent : bright;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(fabric);
                }
            }

            for (int i = 1; i < circuit.GateCount; i++)
            {
                float distance = circuit.GateDistance(i);
                float turn = Vector3.SignedAngle(circuit.Direction(distance - 10), circuit.Direction(distance + 28), Vector3.up);
                int side = turn >= 0 ? -1 : 1;
                var sign = Prop(signage, "Checkpoint Board", distance, side * (w + 3.75f));
                Prop(signage, "Safety Bollard", distance + 3.3f, side * (w + 2.3f));
                Text(sign, $"{i:00}", new Vector3(0, 2.0f, -.18f), .10f, Palette("EDEEDD"));
            }

            for (float distance = 50f; distance < circuit.Length - 50f; distance += 16f)
            {
                float turn = Vector3.SignedAngle(circuit.Direction(distance - 8), circuit.Direction(distance + 18), Vector3.up);
                if (Mathf.Abs(turn) < 37f)
                    continue;
                int side = turn >= 0 ? -1 : 1;
                var arrow = At(signage, "Corner warning board", distance - 9f, side * (w + 3.40f));
                BoxVisual(arrow, "Marking post", new Vector3(0, .73f, 0), new Vector3(.16f, 1.50f, .21f), dark);
                BoxVisual(arrow, "Chevron backing", new Vector3(0, 1.7f, 0), new Vector3(2.6f, 1.15f, .23f), bright);
                Text(arrow, turn > 0 ? ">>>" : "<<<", new Vector3(0, 1.70f, -.135f), .16f, Palette("152221"));
            }
        }

        private void BuildSurroundings(Transform terrain)
        {
            float w = circuit.HalfWidth;
            for (int i = 0; i < 112; i++)
            {
                float distance = (float)random.NextDouble() * circuit.Length;
                int side = random.Next(2) == 0 ? -1 : 1;
                float depth = w + 8f + (float)random.NextDouble() * 80f;
                Vector3 point = circuit.Position(distance) + circuit.Right(distance) * side * depth;
                float route = NearestCentre(point);
                if (route < w + 9f)
                    continue;

                switch (circuit.Round)
                {
                    case 0: CanyonProp(terrain, point, route, i); break;
                    case 1: DocksProp(terrain, point, route, i); break;
                    default: AlpineProp(terrain, point, route, i); break;
                }
            }

            // The starting vista has a distinctive landmark on each course.
            Transform vista = At(terrain, "Starting-line landmark", 37, -(w + 18));
            switch (circuit.Round)
            {
                case 0:
                    Rock(vista, new Vector3(-15, 0, 22), new Vector3(22, 34, 26), accents[1], 7);
                    Rock(vista, new Vector3(-28, 0, 33), new Vector3(31, 46, 30), accents[0], 6);
                    Rock(vista, new Vector3(-1, 0, 37), new Vector3(12, 23, 17), accents[2], 5);
                    break;
                case 1:
                    Crane(vista, Vector3.zero, 28f);
                    Crane(vista, new Vector3(-16, 0, 25), 34f);
                    DocksProp(vista, new Vector3(-8, 0, 14), 70, 4);
                    break;
                default:
                    Rock(vista, new Vector3(-46, 0, 54), new Vector3(58, 61, 55), accents[2], 5);
                    for (int i = 0; i < 14; i++)
                        Tree(vista, new Vector3(-6 - i % 4 * 8, 0, i * 3), 6 + i % 4 * 2);
                    break;
            }

            for (int j = 0; j < 25; j++)
            {
                float angle = Mathf.PI * 2f * j / 25;
                float radial = 290f + (float)random.NextDouble() * 105f;
                Vector3 p = new(144f + Mathf.Sin(angle) * radial, 0f, -24f + Mathf.Cos(angle) * radial);
                if (circuit.Round == 1)
                {
                    float h = 18f + (float)random.NextDouble() * 68f;
                    Block(terrain, "Port skyline", p + Vector3.up * h * .5f, new Vector3(16, h, 21), accents[j % 3]);
                }
                else
                {
                    float h = circuit.Round == 0 ? 45f + j % 5 * 11f : 61f + j % 8 * 13f;
                    Rock(terrain, p, new Vector3(54, h, 61), accents[j % 3], circuit.Round == 0 ? 6 : 5);
                }
            }
        }

        private float NearestCentre(Vector3 position)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < circuit.Count; i += 3)
                best = Mathf.Min(best, (position - circuit.Point(i)).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        private void CanyonProp(Transform parent, Vector3 position, float clearance, int index)
        {
            float radius = clearance > 27 ? Range(6, 13) : Range(2.2f, 4.9f);
            float height = radius * (clearance > 27 ? Range(1.4f, 3.1f) : Range(.65f, 1.7f));
            Rock(parent, position, new Vector3(radius, height, radius * Range(.75f, 1.2f)), accents[index % 3], 5 + index % 4);
            if (index % 3 == 0)
                Rock(parent, position + new Vector3(2.9f, 0, -3.7f), new Vector3(2.1f, 3.8f, 2.7f), accents[(index + 1) % 3], 5);
        }

        private void DocksProp(Transform parent, Vector3 position, float clearance, int index)
        {
            if (index % 9 == 0 && clearance > 25f)
            {
                Crane(parent, position, Range(19f, 27f));
                return;
            }

            var stack = new GameObject("Freight container stack").transform;
            stack.SetParent(parent, false);
            stack.localPosition = position;
            stack.localRotation = Quaternion.Euler(0f, 90 * (index % 3), 0f);
            int layers = clearance > 20f ? random.Next(1, 4) : 1;
            for (int layer = 0; layer < layers; layer++)
            {
                Material color = accents[(index + layer) % 3];
                BoxVisual(stack, "ISO container", new Vector3(0f, 1.5f + layer * 3f, 0f), new Vector3(3.45f, 2.95f, 10.32f), color);
                for (int rib = -4; rib <= 4; rib += 2)
                {
                    BoxVisual(stack, "Container rib", new Vector3(-1.75f, 1.50f + layer * 3f, rib), new Vector3(.11f, 2.74f, .12f), dark);
                    BoxVisual(stack, "Container rib", new Vector3(1.75f, 1.50f + layer * 3f, rib), new Vector3(.11f, 2.74f, .12f), dark);
                }
                BoxVisual(stack, "Container doors", new Vector3(0f, 1.50f + layer * 3f, 5.17f), new Vector3(3.1f, 2.75f, .11f), dark);
            }
        }

        private void Crane(Transform parent, Vector3 position, float height)
        {
            var p = new GameObject("Shipyard crane").transform;
            p.SetParent(parent, false);
            p.localPosition = position;
            p.localRotation = Quaternion.Euler(0, -38f, 0);
            BoxVisual(p, "Crane base", new Vector3(0, 1.4f, 0), new Vector3(6.5f, 2.8f, 6.4f), dark);
            BoxVisual(p, "Crane mast", new Vector3(0, height / 2f, 0), new Vector3(2.1f, height, 2.1f), steel);
            BoxVisual(p, "Crane jib", new Vector3(0, height, 5), new Vector3(2.03f, 1.5f, 27f), accent);
            BoxVisual(p, "Crane cable", new Vector3(0, height - 5.5f, 13f), new Vector3(.16f, 10f, .16f), steel);
            BoxVisual(p, "Crane payload", new Vector3(0, height - 11f, 13f), new Vector3(2.7f, 2.2f, 4.1f), accents[2]);
        }

        private void AlpineProp(Transform parent, Vector3 position, float clearance, int index)
        {
            if (index % 7 == 0 && clearance > 34f)
            {
                Rock(parent, position, new Vector3(11, Range(18f, 31f), 14), accents[2], 5);
                return;
            }
            Tree(parent, position, Range(5.3f, 12.2f));
            if (clearance > 19f && index % 3 != 0)
                Tree(parent, position + new Vector3(2.3f, 0, 4.4f), Range(4.3f, 9.2f));
        }

        private void Tree(Transform parent, Vector3 at, float h)
        {
            Block(parent, "Pine trunk", at + Vector3.up * h * .26f, new Vector3(h * .11f, h * .52f, h * .11f), dark);
            Rock(parent, at + Vector3.up * h * .24f, new Vector3(h * .35f, h * .58f, h * .34f), accents[0], 6, true);
            Rock(parent, at + Vector3.up * h * .48f, new Vector3(h * .24f, h * .53f, h * .20f), accents[1], 6, true);
        }

        private void Rock(Transform parent, Vector3 position, Vector3 scale, Material color, int sides, bool cone = false)
        {
            string key = cone ? "Pine" : "Rock";
            string file = $"{Root}/Tracks/{key}-{sides}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if (mesh == null)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    float next = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 a = new(Mathf.Cos(angle) * .95f, 0, Mathf.Sin(angle) * .95f);
                    Vector3 b = new(Mathf.Cos(next) * .95f, 0, Mathf.Sin(next) * .95f);
                    Vector3 c = new(Mathf.Cos(angle) * .68f, .70f + i % 3 * .07f, Mathf.Sin(angle) * .61f);
                    Vector3 d = new(Mathf.Cos(next) * .68f, .70f + ((i + 1) % sides) % 3 * .07f, Mathf.Sin(next) * .61f);
                    Vector3 top = new(.14f, 1f, -.18f);
                    if (cone)
                        AddTri(vertices, triangles, a, top, b);
                    else
                    {
                        AddTri(vertices, triangles, a, c, b);
                        AddTri(vertices, triangles, b, c, d);
                        AddTri(vertices, triangles, c, top, d);
                    }
                }

                mesh = new Mesh { name = key };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh, file);
            }

            var model = MeshVisual(parent, cone ? "Pine crown" : "Faceted terrain", mesh, color);
            model.localPosition = position;
            model.localRotation = Quaternion.Euler(0, (float)random.NextDouble() * 360, 0);
            model.localScale = scale;
        }

        private void SetupLighting()
        {
            var sky = Material($"R{circuit.Round + 1} Sky", theme.Sky, shader: "Skybox/Procedural");
            sky.SetColor("_SkyTint", Palette(theme.Sky));
            sky.SetColor("_GroundColor", Palette(theme.Ground));
            sky.SetFloat("_AtmosphereThickness", circuit.Round == 1 ? .74f : 1.04f);
            sky.SetFloat("_Exposure", circuit.Round == 1 ? .87f : 1.13f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Palette(theme.Sky), Palette("74818B"), .56f);
            RenderSettings.ambientEquatorColor = Palette("73838D");
            RenderSettings.ambientGroundColor = Palette("617174");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette(theme.Fog);
            RenderSettings.fogDensity = circuit.Round == 1 ? .0034f : .0030f;
            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(circuit.Round == 1 ? 24 : 34, -38 + circuit.Round * 37, 0);
            sun.color = Palette(theme.Sun);
            sun.intensity = circuit.Round == 1 ? .94f : .98f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .78f;
            RenderSettings.sun = sun;
        }

        private Transform Prop(Transform parent, string asset, float distance, float lane)
        {
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(SwitchbackProject.Prefab(asset), parent);
            prop.transform.SetPositionAndRotation(circuit.Position(distance) + circuit.Right(distance) * lane,
                Quaternion.LookRotation(circuit.Direction(distance)));
            PrefabUtility.RecordPrefabInstancePropertyModifications(prop.transform);
            return prop.transform;
        }

        private Transform At(Transform parent, string name, float distance, float lane)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(circuit.Position(distance) + circuit.Right(distance) * lane,
                Quaternion.LookRotation(circuit.Direction(distance)));
            return t;
        }

        private void Ribbon(Transform parent, string label, float low, float high, float height, Material color)
        {
            var vertices = new Vector3[(circuit.Count + 1) * 2];
            var uvs = new Vector2[vertices.Length];
            var faces = new int[circuit.Count * 6];
            for (int i = 0; i <= circuit.Count; i++)
            {
                float d = i * circuit.Step;
                Vector3 right = circuit.Right(d);
                Vector3 p = circuit.Point(i) + Vector3.up * height;
                vertices[i * 2] = p + right * low;
                vertices[i * 2 + 1] = p + right * high;
                uvs[i * 2] = new Vector2(0, d / 12f);
                uvs[i * 2 + 1] = new Vector2(1, d / 12f);
                if (i == circuit.Count)
                    continue;
                int a = i * 2;
                for (int j = 0; j < 6; j++)
                    faces[i * 6 + j] = a + Quad[j];
            }
            string path = $"{Root}/Tracks/R{circuit.Round + 1}-{label.Replace(' ', '-')}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }
            Fill(mesh, vertices, uvs, faces);
            EditorUtility.SetDirty(mesh);
            MeshVisual(parent, label, mesh, color);
        }

        private void Patch(Transform parent, string label, float from, float to, float low, float high, float height, Material material)
        {
            // Flat quad geometry is projected along the smoothed path at both ends.
            Vector3 a = circuit.Position(from) + Vector3.up * height;
            Vector3 b = circuit.Position(to) + Vector3.up * height;
            Vector3 rightA = circuit.Right(from);
            Vector3 rightB = circuit.Right(to);
            var mesh = new Mesh { name = label };
            Fill(mesh, new[] { a + rightA * low, a + rightA * high, b + rightB * low, b + rightB * high }, null, Quad);
            pendingPatches.Add(new MeshPatch(material, mesh));
            if (label == "Start finish checker" || label == "Starting grid bay" || label == "Striped kerb")
                FlushAtEnd(parent);
        }

        private readonly List<MeshPatch> pendingPatches = new();
        private Transform patchParent;

        private void FlushAtEnd(Transform parent) => patchParent = parent;

        // All repeated markings are packed into a few saved meshes per scene.
        internal void SaveDetailMeshes()
        {
            foreach (Material material in new[] { line, dark, edge, hazard })
            {
                var pieces = new List<CombineInstance>();
                foreach (MeshPatch patch in pendingPatches)
                    if (patch.Material == material)
                        pieces.Add(new CombineInstance { mesh = patch.Mesh, transform = Matrix4x4.identity });
                if (pieces.Count == 0)
                    continue;
                string path = $"{Root}/Tracks/R{circuit.Round + 1}-Marks-{material.name.Replace(' ', '-')}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = new Mesh();
                    AssetDatabase.CreateAsset(mesh, path);
                }
                mesh.Clear();
                mesh.CombineMeshes(pieces.ToArray());
                EditorUtility.SetDirty(mesh);
                MeshVisual(patchParent, "Paint and kerb detail", mesh, material);
            }
            foreach (MeshPatch patch in pendingPatches)
                UnityEngine.Object.DestroyImmediate(patch.Mesh);
            pendingPatches.Clear();
        }

        private static readonly int[] Quad = { 0, 2, 1, 1, 2, 3 };

        private static void Fill(Mesh mesh, Vector3[] points, Vector2[] uv, int[] faces)
        {
            mesh.Clear();
            mesh.vertices = points;
            if (uv != null)
                mesh.uv = uv;
            mesh.triangles = faces;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static void AddTri(List<Vector3> vertices, List<int> faces, Vector3 a, Vector3 b, Vector3 c)
        {
            int index = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            faces.Add(index);
            faces.Add(index + 1);
            faces.Add(index + 2);
        }

        internal static Transform Block(Transform parent, string name, Vector3 point, Vector3 size, Material material) =>
            BoxVisual(parent, name, point, size, material);

        internal static Transform BoxVisual(Transform parent, string name, Vector3 point, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = point;
            cube.transform.localScale = size;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
            return cube.transform;
        }

        private static Transform MeshVisual(Transform parent, string name, Mesh mesh, Material material)
        {
            var model = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(parent, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material;
            return model.transform;
        }

        internal static void Text(Transform parent, string message, Vector3 position, float scale, Color color)
        {
            var text = new GameObject(message, typeof(TextMesh)).GetComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = position;
            text.font = Resources.Load<Font>("TrackFonts/BarlowCondensed-Bold");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = message;
            text.fontSize = 80;
            text.characterSize = scale;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
        }

        internal static Color Palette(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        internal static Material Material(string name, string hex, float metal = 0, float smooth = .19f, float glow = 0,
            string shader = "Standard")
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            if (shader == "Standard")
            {
                material.color = Palette(hex);
                material.SetFloat("_Metallic", metal);
                material.SetFloat("_Glossiness", smooth);
                if (glow > 0)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", Palette(hex) * glow);
                }
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private static Vector3[] SampleLoop(Vector2[] markers, out float step)
        {
            var raw = new List<Vector3>();
            for (int i = 0; i < markers.Length; i++)
            {
                Vector2 p0 = markers[(i + markers.Length - 1) % markers.Length];
                Vector2 p1 = markers[i];
                Vector2 p2 = markers[(i + 1) % markers.Length];
                Vector2 p3 = markers[(i + 2) % markers.Length];
                for (int j = 0; j < 24; j++)
                {
                    float t = j / 24f;
                    Vector2 p = .5f * ((2 * p1) + (p2 - p0) * t +
                        (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - 3 * p2 + p3 - p0) * t * t * t);
                    raw.Add(new Vector3(p.x, 0f, p.y));
                }
            }
            raw.Add(raw[0]);
            var lengths = new float[raw.Count];
            for (int i = 1; i < raw.Count; i++)
                lengths[i] = lengths[i - 1] + Vector3.Distance(raw[i], raw[i - 1]);
            int count = Mathf.CeilToInt(lengths[^1] / 2.8f);
            step = lengths[^1] / count;
            var result = new Vector3[count];
            int jRaw = 1;
            for (int i = 0; i < count; i++)
            {
                float distance = i * step;
                while (lengths[jRaw] < distance)
                    jRaw++;
                float amount = Mathf.InverseLerp(lengths[jRaw - 1], lengths[jRaw], distance);
                result[i] = Vector3.Lerp(raw[jRaw - 1], raw[jRaw], amount);
            }
            return result;
        }

        private readonly struct MeshPatch
        {
            public readonly Material Material;
            public readonly Mesh Mesh;
            public MeshPatch(Material material, Mesh mesh) { Material = material; Mesh = mesh; }
        }

        private sealed class Theme
        {
            public string Scene, Name, Region, Road, Ground, Runoff, Stripe, Highlight, Building, DecorA, DecorB, DecorC, Sky, Fog, Sun;
            public int Laps;
            public float Width;
            public Vector2[] Points;
        }

        private static Vector2[] Points(params float[] raw)
        {
            var result = new Vector2[raw.Length / 2];
            for (int i = 0; i < result.Length; i++)
                result[i] = new Vector2(raw[i * 2], raw[i * 2 + 1]);
            return result;
        }

        private static readonly Theme[] Themes =
        {
            new Theme
            {
                Scene = "01-Redline", Name = "Redline Canyon", Region = "DESERT ROUTE", Laps = 2, Width = 8.15f,
                Road = "575C62", Ground = "AA674B", Runoff = "874830", Stripe = "D65237", Highlight = "FFBA6D",
                Building = "975E46", DecorA = "AA5540", DecorB = "D17C5B", DecorC = "83452F",
                Sky = "D9A979", Fog = "E8AB84", Sun = "FFE2C0",
                Points = Points(0,-115, 0,-18, 11,78, 78,146, 179,148, 249,71, 222,-8, 163,-41,
                    157,-124, 215,-198, 157,-260, 63,-253, 3,-194)
            },
            new Theme
            {
                Scene = "02-Dockside", Name = "Dockside Rush", Region = "INDUSTRIAL PORT", Laps = 3, Width = 7.7f,
                Road = "4F5A64", Ground = "445765", Runoff = "637582", Stripe = "E47C32", Highlight = "FFE2A0",
                Building = "455A6A", DecorA = "396F79", DecorB = "92554B", DecorC = "B07A38",
                Sky = "697E9E", Fog = "7D95AE", Sun = "FFE8CA",
                Points = Points(0,-90, 0,30, 0,140, 62,210, 150,205, 175,140, 137,70, 210,23,
                    295,34, 347,-42, 306,-155, 215,-181, 125,-263, 30,-246, 0,-169)
            },
            new Theme
            {
                Scene = "03-Northpass", Name = "Northpass Ridge", Region = "ALPINE CLIMB", Laps = 3, Width = 7.35f,
                Road = "485962", Ground = "B1BDC1", Runoff = "788A94", Stripe = "CF4A52", Highlight = "D6F5F7",
                Building = "8093A0", DecorA = "274C58", DecorB = "3D6973", DecorC = "BCCBD5",
                Sky = "AED2EB", Fog = "B7D3E3", Sun = "F3F7FF",
                Points = Points(0,-135, 0,-45, -55,25, -112,130, -46,223, 45,210, 119,137, 154,53,
                    215,8, 284,82, 369,18, 350,-88, 247,-134, 167,-91, 110,-174, 60,-236, 3,-223)
            }
        };
    }
}
