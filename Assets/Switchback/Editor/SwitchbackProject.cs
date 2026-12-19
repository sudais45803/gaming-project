using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Switchback.Editor
{
    public static class SwitchbackProject
    {
        internal const string Root = "Assets/Switchback";
        private const string InputPath = Root + "/Drive.inputactions";
        private static readonly string[] Scenes = { "MainMenu", "01-Redline", "02-Dockside", "03-Northpass", "Results" };
        private static readonly string[] Paints = { "008F84", "F19042", "EDE8DD", "587CCA", "E85163", "C7C259" };

        [MenuItem("Switchback/Rebuild Race Scenes")]
        public static void Assemble()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            ImportArt();
            var input = Controls();
            NewScene();
            SavePrefab(Car());
            SavePrefab(Flag());
            SavePrefab(Checkpoint());
            SavePrefab(RecoveryMarker());
            foreach (GameObject item in ItemWorkshop.Prefabs())
                SavePrefab(item);
            AssetDatabase.SaveAssets();

            NewScene();
            ScreenCamera();
            MakeScreen(ScreenKind.Title);
            Save(Scenes[0]);

            for (int round = 0; round < Championship.Tracks.Length; round++)
            {
                NewScene();
                CircuitData circuit = CircuitWorkshop.Create(round);
                var level = new CircuitWorkshop(circuit);
                level.Build();
                level.SaveDetailMeshes();
                var root = new GameObject("Starting grid").transform;

                var grid = new CarMotor[Championship.Names.Length];
                for (int i = 0; i < grid.Length; i++)
                    grid[i] = BuildDriver(root, circuit, i, input);

                var bank = new GameObject("Timing and race audio", typeof(AudioSource)).GetComponent<AudioSource>();
                bank.playOnAwake = false;
                var race = bank.gameObject.AddComponent<RaceDirector>();
                var driver = grid[0].GetComponent<PlayerDriver>();
                race.Configure(circuit, grid, driver, bank,
                    new[] { "Beep", "Green", "Lap", "Finish", "Recovery" }.Select(Clip).ToArray());

                var cam = new GameObject("Game camera", typeof(Camera), typeof(AudioListener), typeof(ChaseCamera));
                var view = cam.GetComponent<Camera>();
                view.nearClipPlane = .14f;
                view.farClipPlane = 920;
                view.clearFlags = CameraClearFlags.Skybox;
                var chase = cam.GetComponent<ChaseCamera>();
                chase.Configure(grid[0], circuit);
                race.ConfigureExtras(ItemWorkshop.Populate(circuit), ItemWorkshop.Ghost(), chase,
                    new[] { 1f, .80f, .86f }[round]);
                ItemWorkshop.Weather(round, cam.transform);
                var music = new GameObject("Music").AddComponent<AudioSource>();
                music.clip = Clip("Music");
                music.loop = true;
                music.volume = .20f;
                MakeScreen(ScreenKind.Race, race);
                Save(Scenes[round + 1]);
            }

            NewScene();
            ScreenCamera();
            MakeScreen(ScreenKind.Results);
            Save(Scenes[^1]);
            EditorBuildSettings.scenes = Scenes.Select(name => new EditorBuildSettingsScene(PathForScene(name), true)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(PathForScene(Scenes[0]));
            Debug.Log("Switchback created title, three race circuits and results.");
        }

        [MenuItem("Switchback/Build Windows x64")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/SwitchbackCircuit.exe");

        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/SwitchbackCircuit.x86_64");

        private static void Build(BuildTarget platform, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(Scenes.Select(PathForScene).ToArray(), path, platform, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Switchback build failed: {report.summary.result}");
            Debug.Log($"Switchback build succeeded: {path} ({report.summary.totalSize:N0} bytes).");
        }

        private static GameObject Car()
        {
            var root = new GameObject("Circuit GT");
            const string materialPath = Root + "/Materials/Car Contact 2D.asset";
            var grip = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(materialPath);
            if (grip == null)
            {
                grip = new PhysicsMaterial2D("Car Contact") { friction = .03f, bounciness = .085f };
                AssetDatabase.CreateAsset(grip, materialPath);
            }

            var visual = new GameObject("Vehicle model").transform;
            visual.SetParent(root.transform, false);
            var paint = CircuitWorkshop.Material("Default body paint", Paints[0], .25f, .50f);
            var white = CircuitWorkshop.Material("Ivory racing livery", "E8E4CE", .09f, .57f);
            var black = CircuitWorkshop.Material("Vehicle graphite", "19262B", .16f, .47f);
            var glass = CircuitWorkshop.Material("Dark windscreen", "223B4B", .28f, .76f);
            var rubber = CircuitWorkshop.Material("Track tyre rubber", "141B21", 0, .21f);
            var alloy = CircuitWorkshop.Material("Wheel metal", "77848C", .53f, .51f);
            var brake = CircuitWorkshop.Material("Tail lights", "F74B54", .03f, .78f, .68f);
            var head = CircuitWorkshop.Material("Headlights", "D5FFF8", .04f, .86f, .77f);

            Loft(visual, "Painted body", new[]
            {
                new Slice(-2.22f, .86f, -.15f, .34f), new Slice(-1.56f, 1.08f, -.16f, .56f),
                new Slice(-.28f, 1.05f, -.17f, .54f), new Slice(1.43f, 1.02f, -.13f, .44f),
                new Slice(2.20f, .80f, -.15f, .18f)
            }, paint, "Body");
            Loft(visual, "Cockpit glazing", new[]
            {
                new Slice(-1.37f, .74f, .50f, .60f), new Slice(-.61f, .64f, .53f, 1.02f),
                new Slice(.31f, .63f, .48f, .98f), new Slice(1.09f, .74f, .39f, .53f)
            }, glass, "Cockpit");

            CircuitWorkshop.BoxVisual(visual, "Roof livery", new Vector3(0, .992f, -.16f), new Vector3(1.10f, .071f, .88f), white);
            CircuitWorkshop.BoxVisual(visual, "Rear air diffuser", new Vector3(0, -.13f, -2.17f), new Vector3(1.89f, .24f, .25f), black);
            CircuitWorkshop.BoxVisual(visual, "Rear light housing", new Vector3(0, .21f, -2.218f), new Vector3(1.57f, .21f, .07f), black);
            CircuitWorkshop.BoxVisual(visual, "Front splitter", new Vector3(0, -.115f, 2.21f), new Vector3(1.76f, .14f, .18f), black);
            CircuitWorkshop.BoxVisual(visual, "Rear wing aerofoil", new Vector3(0, .782f, -1.89f), new Vector3(1.99f, .082f, .46f), black);
            CircuitWorkshop.BoxVisual(visual, "Rear wing livery", new Vector3(0, .818f, -1.89f), new Vector3(1.96f, .018f, .43f), white);
            for (int side = -1; side <= 1; side += 2)
            {
                CircuitWorkshop.BoxVisual(visual, "Windshield pillar stripe", new Vector3(side*.604f, .79f, .03f),
                    new Vector3(.048f, .25f, .32f), white);
                CircuitWorkshop.BoxVisual(visual, "Rear wing stanchion", new Vector3(side * .70f, .60f, -1.86f),
                    new Vector3(.085f, .36f, .13f), black);
                CircuitWorkshop.BoxVisual(visual, "Rear brake lamp", new Vector3(side * .594f, .218f, -2.266f),
                    new Vector3(.55f, .092f, .032f), brake);
                CircuitWorkshop.BoxVisual(visual, "Headlamp", new Vector3(side * .59f, .09f, 2.208f),
                    new Vector3(.43f, .066f, .05f), head);
                CircuitWorkshop.BoxVisual(visual, "Venturi tunnel", new Vector3(side * .54f, -.13f, -2.32f),
                    new Vector3(.22f, .105f, .045f), alloy);
                CircuitWorkshop.BoxVisual(visual, "Side racing skirt", new Vector3(side * 1.051f, -.048f, -.04f),
                    new Vector3(.11f, .107f, 2.04f), white);
                CircuitWorkshop.BoxVisual(visual, "Mirror", new Vector3(side * .98f, .62f, .66f),
                    new Vector3(.30f, .11f, .23f), paint);
            }

            var wheels = new Transform[4];
            var pivots = new Transform[2];
            var trails = new TrailRenderer[2];
            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                bool front = i < 2;
                var steerPivot = new GameObject("Steering axle").transform;
                steerPivot.SetParent(visual, false);
                steerPivot.localPosition = new Vector3(side * 1.015f, -.034f, front ? 1.43f : -1.43f);
                var roller = new GameObject("Wheel roller").transform;
                roller.SetParent(steerPivot, false);
                Cylinder(roller, "Performance tyre", Vector3.zero, new Vector3(.896f, .205f, .896f), rubber);
                Cylinder(roller, "Forged wheel", new Vector3(side * .218f, 0, 0), new Vector3(.58f, .024f, .58f), alloy);
                Cylinder(roller, "Wheel hub", new Vector3(side * .245f, 0, 0), new Vector3(.205f, .03f, .205f), black);
                wheels[i] = roller;
                if (front)
                    pivots[i] = steerPivot;
                else
                {
                    var mark = new GameObject("Drift tyre marks").AddComponent<TrailRenderer>();
                    mark.transform.SetParent(root.transform, false);
                    mark.transform.localPosition = new Vector3(side * .91f, -.413f, -1.43f);
                    mark.time = 2.4f;
                    mark.minVertexDistance = .19f;
                    mark.startWidth = .22f;
                    mark.endWidth = .15f;
                    mark.startColor = new Color(.07f, .08f, .10f, .56f);
                    mark.endColor = new Color(.07f, .08f, .10f, 0f);
                    mark.sharedMaterial = CircuitWorkshop.Material("Tyre trail", "FFFFFF", shader: "Sprites/Default");
                    mark.emitting = false;
                    trails[i - 2] = mark;
                }
            }

            var engine = root.AddComponent<AudioSource>();
            engine.clip = Clip("Engine");
            engine.loop = true;
            engine.playOnAwake = false;
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            root.AddComponent<CarMotor>().Configure(visual, wheels, pivots, trails, engine, audio, Clip("Impact"), grip);
            ItemWorkshop.AddCarEffects(root, Clip);
            return root;
        }

        private static CarMotor BuildDriver(Transform grid, CircuitData track, int index, InputActionAsset input)
        {
            var car = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Circuit GT"), grid);
            car.name = index == 0 ? "Player car" : Championship.Names[index] + " car";
            float distance = RaceDirector.GridDistance(index);
            Vector3 point = track.Position(distance) + track.Right(distance) * RaceDirector.GridLane(index) + Vector3.up * .48f;
            car.transform.SetPositionAndRotation(point, Quaternion.LookRotation(track.Direction(distance)));
            var shell = car.transform.Find("Vehicle model/Painted body").GetComponent<MeshRenderer>();
            shell.sharedMaterial = CircuitWorkshop.Material($"Race livery {Championship.Names[index]}", Paints[index], .20f, .59f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(car);
            PrefabUtility.RecordPrefabInstancePropertyModifications(car.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shell);
            if (index == 0)
                car.AddComponent<PlayerDriver>().Configure(input);
            return car.GetComponent<CarMotor>();
        }

        private static GameObject Flag()
        {
            var flag = new GameObject("Race Flag");
            var steel = CircuitWorkshop.Material("Flag support", "5F737C", .20f, .41f);
            var lime = CircuitWorkshop.Material("Flag fabric", "59D9B3");
            CircuitWorkshop.BoxVisual(flag.transform, "Pole", new Vector3(0, 2.15f, 0), new Vector3(.13f, 4.3f, .13f), steel);
            CircuitWorkshop.BoxVisual(flag.transform, "Bunting", new Vector3(0, 3.5f, .61f), new Vector3(.10f, 1.20f, 1.18f), lime);
            return flag;
        }

        private static GameObject Checkpoint()
        {
            var board = new GameObject("Checkpoint Board");
            var steel = CircuitWorkshop.Material("Marker support", "687E88", .17f);
            var dark = CircuitWorkshop.Material("Marker chassis", "182930");
            var lime = CircuitWorkshop.Material("Marker reflector", "65D9B4", 0, .3f, .23f);
            CircuitWorkshop.BoxVisual(board.transform, "Post", new Vector3(0, .96f, 0), new Vector3(.17f, 1.95f, .18f), steel);
            CircuitWorkshop.BoxVisual(board.transform, "Board", new Vector3(0, 2.0f, 0), new Vector3(1.48f, .93f, .32f), dark);
            CircuitWorkshop.BoxVisual(board.transform, "Reflector", new Vector3(0, 1.54f, -.17f), new Vector3(1.50f, .12f, .04f), lime);
            return board;
        }

        private static GameObject RecoveryMarker()
        {
            var root = new GameObject("Safety Bollard");
            var black = CircuitWorkshop.Material("Bollard black", "1C2D34");
            var amber = CircuitWorkshop.Material("Bollard reflective", "FFC477", 0f, .30f, .24f);
            CircuitWorkshop.BoxVisual(root.transform, "Bollard body", Vector3.up * .75f, new Vector3(.31f, 1.5f, .31f), black);
            CircuitWorkshop.BoxVisual(root.transform, "Reflective band", Vector3.up * 1.12f, new Vector3(.33f, .34f, .33f), amber);
            return root;
        }

        private static void Loft(Transform parent, string label, Slice[] slices, Material color, string pathName)
        {
            string path = $"{Root}/Art/GT-{pathName}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                var points = new Vector3[slices.Length * 6];
                int[] faces = new int[(slices.Length - 1) * 36 + 24];
                for (int i = 0; i < slices.Length; i++)
                {
                    Slice s = slices[i];
                    int start = i * 6;
                    points[start] = new Vector3(-s.X * .80f, s.Low, s.Z);
                    points[start + 1] = new Vector3(-s.X, Mathf.Lerp(s.Low, s.High, .42f), s.Z);
                    points[start + 2] = new Vector3(-s.X * .78f, s.High, s.Z);
                    points[start + 3] = new Vector3(s.X * .78f, s.High, s.Z);
                    points[start + 4] = new Vector3(s.X, Mathf.Lerp(s.Low, s.High, .42f), s.Z);
                    points[start + 5] = new Vector3(s.X * .8f, s.Low, s.Z);
                }
                int t = 0;
                for (int i = 0; i < slices.Length - 1; i++)
                    for (int side = 0; side < 6; side++)
                    {
                        int a = i * 6 + side;
                        int b = i * 6 + (side + 1) % 6;
                        faces[t++] = a; faces[t++] = a + 6; faces[t++] = b;
                        faces[t++] = b; faces[t++] = a + 6; faces[t++] = b + 6;
                    }
                int last = (slices.Length - 1) * 6;
                for (int side = 1; side < 5; side++)
                {
                    faces[t++] = 0; faces[t++] = side; faces[t++] = side + 1;
                    faces[t++] = last; faces[t++] = last + side + 1; faces[t++] = last + side;
                }
                mesh.vertices = points;
                mesh.triangles = faces;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }

            var child = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(parent, false);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            child.GetComponent<MeshRenderer>().sharedMaterial = color;
        }

        private static void Cylinder(Transform parent, string name, Vector3 point, Vector3 size, Material color)
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            UnityEngine.Object.DestroyImmediate(wheel.GetComponent<Collider>());
            wheel.name = name;
            wheel.transform.SetParent(parent, false);
            wheel.transform.localPosition = point;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = size;
            wheel.GetComponent<MeshRenderer>().sharedMaterial = color;
        }

        private static void ImportArt()
        {
            var cover = (TextureImporter)AssetImporter.GetAtPath(Root + "/Art/Cover.jpg");
            cover.textureType = TextureImporterType.Sprite;
            cover.spriteImportMode = SpriteImportMode.Single;
            cover.mipmapEnabled = false;
            cover.textureCompression = TextureImporterCompression.Uncompressed;
            cover.SaveAndReimport();
            var road = (TextureImporter)AssetImporter.GetAtPath(Root + "/Art/Asphalt.png");
            road.textureType = TextureImporterType.Default;
            road.wrapMode = TextureWrapMode.Repeat;
            road.filterMode = FilterMode.Trilinear;
            road.anisoLevel = 8;
            road.SaveAndReimport();
            var dot = (TextureImporter)AssetImporter.GetAtPath(Root + "/Art/SoftDot.png");
            dot.alphaIsTransparency = true;
            dot.wrapMode = TextureWrapMode.Clamp;
            dot.SaveAndReimport();
        }

        private static InputActionAsset Controls()
        {
            if (!File.Exists(InputPath))
            {
                var asset = ScriptableObject.CreateInstance<InputActionAsset>();
                var driving = asset.AddActionMap("Drive");
                var steer = driving.AddAction("Steer", InputActionType.Value, expectedControlLayout: "Axis");
                steer.AddCompositeBinding("1DAxis").With("negative", "<Keyboard>/a").With("positive", "<Keyboard>/d");
                steer.AddCompositeBinding("1DAxis").With("negative", "<Keyboard>/leftArrow").With("positive", "<Keyboard>/rightArrow");
                steer.AddBinding("<Gamepad>/leftStick/x");
                var gas = driving.AddAction("Throttle", InputActionType.Value, "<Keyboard>/w", expectedControlLayout: "Axis");
                gas.AddBinding("<Keyboard>/upArrow");
                gas.AddBinding("<Gamepad>/rightTrigger");
                var brake = driving.AddAction("Brake", InputActionType.Value, "<Keyboard>/s", expectedControlLayout: "Axis");
                brake.AddBinding("<Keyboard>/downArrow");
                brake.AddBinding("<Gamepad>/leftTrigger");
                driving.AddAction("Handbrake", InputActionType.Button, "<Keyboard>/space").AddBinding("<Gamepad>/buttonSouth");
                var nitro = driving.AddAction("Nitro", InputActionType.Button, "<Keyboard>/leftShift");
                nitro.AddBinding("<Keyboard>/rightShift");
                nitro.AddBinding("<Gamepad>/rightShoulder");
                driving.AddAction("Recover", InputActionType.Button, "<Keyboard>/r").AddBinding("<Gamepad>/select");
                driving.AddAction("Camera", InputActionType.Button, "<Keyboard>/c").AddBinding("<Gamepad>/buttonNorth");
                driving.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape").AddBinding("<Gamepad>/start");
                File.WriteAllText(InputPath, asset.ToJson());
                UnityEngine.Object.DestroyImmediate(asset);
            }
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        internal static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{name}.prefab");

        private static void SavePrefab(GameObject root)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/{root.name}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void MakeScreen(ScreenKind mode, RaceDirector race = null)
        {
            new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var view = new GameObject("Switchback Interface").AddComponent<RaceScreen>();
            var cover = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Cover.jpg");
            view.Configure(mode, cover, race);
        }

        private static void ScreenCamera()
        {
            var cam = new GameObject("Screen Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(10, 21, 25, 255);
            cam.cullingMask = 0;
        }

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{name}.wav");
        private static string PathForScene(string name) => $"{Root}/Scenes/{name}.unity";
        private static void NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        private static void Save(string name)
        {
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), PathForScene(name)))
                throw new IOException($"Unable to save {name}");
        }

        private readonly struct Slice
        {
            public readonly float Z, X, Low, High;
            public Slice(float z, float x, float low, float high) { Z = z; X = x; Low = low; High = high; }
        }
    }
}
