using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Switchback.Editor
{
    /// <summary>Authors track items, their Animator clips, car particle effects, weather and the ghost car.</summary>
    internal static class ItemWorkshop
    {
        private const string Root = SwitchbackProject.Root;

        internal static GameObject[] Prefabs() => new[] { Nitro(), Repair(), Pad(), Oil() };

        private static GameObject Nitro()
        {
            var root = new GameObject("Nitro Cell");
            var body = Child(root.transform, "Artwork", Vector3.up * .95f);
            var glow = CircuitWorkshop.Material("Nitro glow", "45F0C0", .1f, .7f, .85f);
            var cap = CircuitWorkshop.Material("Item casing", "1B2D35", .3f, .6f);
            Round(body, "Canister", Vector3.zero, new Vector3(.72f, .58f, .72f), glow);
            Round(body, "Top cap", Vector3.up * .62f, new Vector3(.5f, .09f, .5f), cap);
            Round(body, "Base cap", Vector3.down * .62f, new Vector3(.78f, .09f, .78f), cap);
            return Finish(root, ItemKind.Nitro, new Vector2(2.1f, 2.1f), Spinner());
        }

        private static GameObject Repair()
        {
            var root = new GameObject("Repair Kit");
            var body = Child(root.transform, "Artwork", Vector3.up * .95f);
            var box = CircuitWorkshop.Material("Repair case", "F3EEE4", .05f, .5f, .15f);
            var cross = CircuitWorkshop.Material("Repair cross", "FF5A4F", 0f, .5f, .7f);
            CircuitWorkshop.BoxVisual(body, "Case", Vector3.zero, new Vector3(1.1f, .85f, .5f), box);
            CircuitWorkshop.BoxVisual(body, "Cross bar", Vector3.zero, new Vector3(.66f, .2f, .56f), cross);
            CircuitWorkshop.BoxVisual(body, "Cross post", Vector3.zero, new Vector3(.2f, .62f, .56f), cross);
            return Finish(root, ItemKind.Repair, new Vector2(2.2f, 2.1f), Spinner());
        }

        private static GameObject Pad()
        {
            var root = new GameObject("Boost Pad");
            CircuitWorkshop.BoxVisual(root.transform, "Base", Vector3.up * .035f, new Vector3(3f, .05f, 5f),
                CircuitWorkshop.Material("Boost pad base", "FF8A1F", 0f, .6f, .75f));
            var body = Child(root.transform, "Artwork", Vector3.up * .075f);
            var glow = CircuitWorkshop.Material("Boost arrows", "FFF6DC", 0f, .6f, 1f);
            for (int row = -1; row <= 1; row++)
                for (int side = -1; side <= 1; side += 2)
                    CircuitWorkshop.BoxVisual(body, "Arrow", new Vector3(side * .52f, 0f, row * 1.35f), new Vector3(.3f, .04f, 1.4f), glow)
                        .localRotation = Quaternion.Euler(0f, side * -45f, 0f);
            var pulse = Controller("Boost Pad", Clip("PadPulse", true,
                ("Artwork", "m_LocalPosition.z", new[] { (0f, -.22f), (.5f, .22f), (.51f, -.22f) }),
                ("Artwork", "m_LocalScale.x", new[] { (0f, .9f), (.25f, 1.06f), (.5f, .9f) })), null);
            return Finish(root, ItemKind.BoostPad, new Vector2(3f, 5f), pulse);
        }

        private static GameObject Oil()
        {
            var root = new GameObject("Oil Slick");
            var slick = CircuitWorkshop.Material("Oil film", "0A0D14", .75f, .95f);
            Round(root.transform, "Pool", new Vector3(0f, .045f, 0f), new Vector3(2.9f, .012f, 3.5f), slick);
            Round(root.transform, "Edge splash", new Vector3(1f, .04f, 1.3f), new Vector3(1.6f, .012f, 1.5f), slick);
            Round(root.transform, "Tail splash", new Vector3(-.9f, .04f, -1.5f), new Vector3(1.4f, .012f, 1.8f), slick);
            return Finish(root, ItemKind.Oil, new Vector2(2.7f, 3.4f), null);
        }

        private static GameObject Finish(GameObject root, ItemKind kind, Vector2 size, AnimatorController motion)
        {
            Animator animator = null;
            if (motion != null)
            {
                animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = motion;
            }
            root.AddComponent<TrackItem>().Configure(kind, size, animator);
            return root;
        }

        // ---------- Animator assets ----------

        private static AnimatorController Spinner()
        {
            AnimationClip idle = Clip("ItemSpin", true,
                ("Artwork", "localEulerAnglesRaw.y", new[] { (0f, 0f), (2f, 360f) }),
                ("Artwork", "m_LocalPosition.y", new[] { (0f, .95f), (1f, 1.2f), (2f, .95f) }),
                ("Artwork", "m_LocalScale.x", new[] { (0f, 1f), (2f, 1f) }),
                ("Artwork", "m_LocalScale.y", new[] { (0f, 1f), (2f, 1f) }),
                ("Artwork", "m_LocalScale.z", new[] { (0f, 1f), (2f, 1f) }));
            AnimationClip taken = Clip("ItemCollected", false,
                ("Artwork", "m_LocalPosition.y", new[] { (0f, 1.1f), (.28f, 2.6f) }),
                ("Artwork", "m_LocalScale.x", new[] { (0f, 1f), (.08f, 1.35f), (.28f, 0f) }),
                ("Artwork", "m_LocalScale.y", new[] { (0f, 1f), (.08f, 1.35f), (.28f, 0f) }),
                ("Artwork", "m_LocalScale.z", new[] { (0f, 1f), (.08f, 1.35f), (.28f, 0f) }));
            return Controller("Track Item", idle, taken);
        }

        private static AnimatorController Controller(string name, AnimationClip idle, AnimationClip taken)
        {
            string path = $"{Root}/Animation/{name}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
                return existing;
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState ready = machine.AddState("Ready");
            ready.motion = idle;
            controller.AddParameter("Collected", AnimatorControllerParameterType.Bool);
            if (taken != null)
            {
                AnimatorState gone = machine.AddState("Taken");
                gone.motion = taken;
                AnimatorStateTransition take = ready.AddTransition(gone);
                take.hasExitTime = false;
                take.duration = 0f;
                take.AddCondition(AnimatorConditionMode.If, 0f, "Collected");
                AnimatorStateTransition back = gone.AddTransition(ready);
                back.hasExitTime = false;
                back.duration = .2f;
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Collected");
            }
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip Clip(string name, bool loop,
            params (string path, string property, (float time, float value)[] keys)[] curves)
        {
            Directory.CreateDirectory($"{Root}/Animation");
            string path = $"{Root}/Animation/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            foreach (var (target, property, keys) in curves)
            {
                var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.time, k.value)).ToArray());
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(Transform), property), curve);
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        // ---------- Placement ----------

        internal static TrackItem[] Populate(CircuitData track)
        {
            var parent = new GameObject("Track items").transform;
            var list = new List<TrackItem>();
            foreach (float at in new[] { .20f, .47f, .76f })
            {
                Put("Nitro Cell", at, -2.4f);
                Put("Nitro Cell", at, 2.4f);
            }
            Put("Repair Kit", .36f, 0f);
            Put("Repair Kit", .84f, 0f);
            Put("Boost Pad", .12f, track.Round % 2 == 0 ? 2.1f : -2.1f, true);
            Put("Boost Pad", .60f, track.Round % 2 == 0 ? -2.1f : 2.1f, true);
            Put("Oil Slick", .28f, 2.3f);
            Put("Oil Slick", .68f, -2.3f);
            return list.ToArray();

            void Put(string prefab, float fraction, float lane, bool straight = false)
            {
                float distance = track.Length * fraction;
                if (straight)
                    distance = Enumerable.Range(-9, 19).Select(i => track.Length * fraction + i * 5f)
                        .OrderBy(d => Mathf.Abs(Vector3.SignedAngle(track.Direction(d), track.Direction(d + 45f), Vector3.up))).First();
                var item = (GameObject)PrefabUtility.InstantiatePrefab(SwitchbackProject.Prefab(prefab), parent);
                item.name = $"{prefab} {list.Count + 1}";
                item.transform.SetPositionAndRotation(track.Position(distance) + track.Right(distance) * lane,
                    Quaternion.LookRotation(track.Direction(distance)));
                var logic = item.GetComponent<TrackItem>();
                logic.Place(distance, lane);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(logic);
                list.Add(logic);
            }
        }

        // ---------- Particles ----------

        internal static void AddCarEffects(GameObject car, Func<string, AudioClip> sound)
        {
            var flames = new[] { -1, 1 }.Select(side =>
            {
                ParticleSystem flame = Particles(car.transform, "Nitro flame", new Vector3(side * .54f, -.1f, -2.4f),
                    new Color(.35f, 1f, .85f, .95f), new Color(.2f, .45f, 1f, 0f), 110f, .2f, 9f, .5f, 4f);
                flame.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                // Local space keeps the flame solid at high speed instead of leaving a dotted trail.
                ParticleSystem.MainModule jet = flame.main;
                jet.simulationSpace = ParticleSystemSimulationSpace.Local;
                return flame;
            }).ToArray();
            ParticleSystem tyres = Particles(car.transform, "Tyre smoke", new Vector3(0f, -.3f, -1.7f),
                new Color(.85f, .87f, .88f, .34f), new Color(.8f, .82f, .84f, 0f), 42f, .9f, 1.2f, 1.1f, 45f);
            ParticleSystem broken = Particles(car.transform, "Damage smoke", new Vector3(0f, .55f, 1.5f),
                new Color(.13f, .13f, .15f, .6f), new Color(.2f, .2f, .22f, 0f), 20f, 1.1f, 1.6f, .85f, 14f);
            broken.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem sparks = Particles(car.transform, "Crash sparks", Vector3.zero,
                new Color(1f, .86f, .42f, 1f), new Color(1f, .35f, .1f, 0f), 0f, .45f, 8f, .13f, 80f);
            sparks.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = sparks.main;
            main.gravityModifier = 1.4f;
            car.GetComponent<CarMotor>().ConfigureEffects(flames, tyres, broken, sparks,
                new[] { "Pickup", "BoostPad", "Oil", "Repair" }.Select(sound).ToArray());
        }

        private static ParticleSystem Particles(Transform parent, string name, Vector3 at, Color from, Color to,
            float rate, float life, float speed, float size, float spread)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.SetParent(parent, false);
            system.transform.localPosition = at;
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = spread;
            shape.radius = spread > 30f ? .6f : .07f;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(from.a, 0f), new GradientAlphaKey(to.a, 1f) });
            fade.color = gradient;
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = Soft();
            return system;
        }

        private static Material Soft()
        {
            Material soft = CircuitWorkshop.Material("Soft particle", "FFFFFF", shader: "Sprites/Default");
            soft.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/SoftDot.png");
            return soft;
        }

        /// <summary>Dust in the canyon, rain at the docks and snow on the ridge.</summary>
        internal static void Weather(int round, Transform view)
        {
            Color tint = round == 0 ? new Color(.93f, .66f, .46f, .22f) : round == 1 ? new Color(.72f, .84f, .95f, .42f) : new Color(1f, 1f, 1f, .85f);
            string name = new[] { "Canyon dust", "Dockside rain", "Mountain snow" }[round];
            ParticleSystem system = Particles(null, name, Vector3.zero, tint, tint,
                new[] { 45f, 1100f, 850f }[round], new[] { 4f, .75f, 3.4f }[round], 0f, new[] { 1.1f, .08f, .24f }[round], 0f);
            ParticleSystem.MainModule main = system.main;
            main.maxParticles = 3500;
            main.prewarm = true;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, round == 0 ? 7f : 3f, 46f);
            ParticleSystem.VelocityOverLifetimeModule wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = round == 0 ? 6f : round == 1 ? 3f : 2.2f;
            wind.y = round == 0 ? .2f : round == 1 ? -26f : -4.5f;
            wind.z = round == 0 ? 2f : 0f;
            if (round == 1)
            {
                var streak = system.GetComponent<ParticleSystemRenderer>();
                streak.renderMode = ParticleSystemRenderMode.Stretch;
                streak.velocityScale = .035f;
                streak.lengthScale = 1f;
            }
            system.gameObject.AddComponent<WeatherFollow>().Configure(view, new Vector3(0f, round == 0 ? 1f : 10f, 16f));
        }

        internal static GhostLap Ghost()
        {
            var root = new GameObject("Best lap ghost");
            Transform source = SwitchbackProject.Prefab("Circuit GT").transform.Find("Vehicle model");
            var model = UnityEngine.Object.Instantiate(source.gameObject, root.transform);
            model.name = "Ghost car";
            Material film = CircuitWorkshop.Material("Ghost hologram", "FFFFFF", shader: "Sprites/Default");
            film.color = new Color(.45f, 1f, .86f, .20f);
            foreach (MeshRenderer part in model.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterial = film;
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                part.receiveShadows = false;
            }
            var ghost = root.AddComponent<GhostLap>();
            ghost.Configure(model.transform);
            return ghost;
        }

        private static Transform Child(Transform parent, string name, Vector3 at)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        private static void Round(Transform parent, string name, Vector3 at, Vector3 size, Material material)
        {
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = at;
            shape.transform.localScale = size;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
