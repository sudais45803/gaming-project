using UnityEngine;

namespace Switchback
{
    public sealed class CarMotor : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private Transform[] steeringPivots;
        [SerializeField] private TrailRenderer[] skid;
        [SerializeField] private AudioSource engine;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip impact;
        [SerializeField] private PhysicsMaterial2D contactMaterial;
        [SerializeField] private ParticleSystem[] flames;
        [SerializeField] private ParticleSystem tyreSmoke, damageSmoke, sparks;
        [SerializeField] private AudioClip pickupSound, padSound, oilSound, repairSound;
        private Rigidbody2D body;
        private const float RideHeight = .48f;
        private float steering;
        private float wheelSpin;
        private float collisionCooldown;
        private float padTime;
        private float slipTime;

        public Vector3 Position => body == null ? transform.position : World(body.position);
        public Vector3 Heading => body == null ? transform.forward : new Vector3(GroundForward.x, 0f, GroundForward.y);
        public Vector3 Side => Vector3.Cross(Vector3.up, Heading);
        public float Speed => body == null ? 0f : body.linearVelocity.magnitude;
        public float ForwardSpeed => body == null ? 0f : Vector2.Dot(body.linearVelocity, GroundForward);
        public float Nitro { get; private set; } = .52f;
        public bool Boosting { get; private set; }
        public bool Sliding { get; private set; }
        public bool IsPlayer { get; private set; }
        public float LastImpact { get; private set; } = -10f;
        /// <summary>1 is a perfect car. Crashes lower it, and a damaged car has a lower top speed.</summary>
        public float Condition { get; private set; } = 1f;
        public bool OnBoostPad => padTime > 0f;
        public bool Slipping => slipTime > 0f;
        /// <summary>Set by the race for the weather: 1 is a dry road.</summary>
        public float Grip { get; set; } = 1f;

        public void Configure(Transform model, Transform[] rollers, Transform[] steering, TrailRenderer[] rubber,
            AudioSource motor, AudioSource bank, AudioClip crash, PhysicsMaterial2D material)
        {
            visual = model;
            wheels = rollers;
            steeringPivots = steering;
            skid = rubber;
            engine = motor;
            effects = bank;
            impact = crash;
            contactMaterial = material;
        }

        public void ConfigureEffects(ParticleSystem[] exhaust, ParticleSystem smoke, ParticleSystem broken,
            ParticleSystem crashSparks, AudioClip[] sounds)
        {
            flames = exhaust;
            tyreSmoke = smoke;
            damageSmoke = broken;
            sparks = crashSparks;
            pickupSound = sounds[0];
            padSound = sounds[1];
            oilSound = sounds[2];
            repairSound = sounds[3];
        }

        private Vector2 GroundForward
        {
            get
            {
                float angle = body.rotation * Mathf.Deg2Rad;
                return new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
            }
        }

        private static Vector3 World(Vector2 world) => new Vector3(world.x, RideHeight, world.y);

        private void Awake()
        {
            // The race is rendered in XZ. A separate XY physics rig simulates its flat driving plane.
            var rig = new GameObject(name + " / ground physics", typeof(Rigidbody2D), typeof(BoxCollider2D),
                typeof(CarContact));
            body = rig.GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.mass = 1120f;
            body.angularDamping = 6f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var collider = rig.GetComponent<BoxCollider2D>();
            collider.size = new Vector2(2.11f, 4.32f);
            collider.edgeRadius = .15f;
            collider.sharedMaterial = contactMaterial;
            rig.GetComponent<CarContact>().Owner = this;
            ResetAt(transform.position, transform.rotation);
        }

        private void OnDestroy()
        {
            if (body != null)
                Destroy(body.gameObject);
        }

        public void MarkPlayer()
        {
            IsPlayer = true;
            engine.spatialBlend = 0f;
            engine.Play();
        }

        public void Drive(DriverInput command, bool offroad, bool draft, float maxSpeed, bool allowReverse)
        {
            float dt = Time.fixedDeltaTime;
            Vector2 forward = GroundForward;
            var right = new Vector2(forward.y, -forward.x);
            Vector2 velocity = body.linearVelocity;
            float along = Vector2.Dot(velocity, forward);
            float across = Vector2.Dot(velocity, right);
            float speedLimit = (offroad ? 18f : maxSpeed) * Mathf.Lerp(.78f, 1f, Condition);
            padTime = Mathf.Max(0f, padTime - dt);
            slipTime = Mathf.Max(0f, slipTime - dt);

            Sliding = command.Drift && Mathf.Abs(command.Steer) > .10f && along > 10f;
            Boosting = command.Boost && Nitro > .01f && along > 6f && !offroad;
            if (Boosting)
            {
                Nitro = Mathf.Max(0f, Nitro - dt * .26f);
                speedLimit += IsPlayer ? 11f : 6f;
            }
            else
            {
                float earned = (Sliding && Mathf.Abs(across) > 1.2f ? .22f : 0f) + (draft ? .16f : .021f);
                Nitro = Mathf.Min(1f, Nitro + earned * dt);
            }

            if (OnBoostPad)
                along = Mathf.MoveTowards(along, maxSpeed + 13f, 30f * dt);
            else if (command.Brake > .05f)
            {
                float target = allowReverse ? -8.5f : 0f;
                float rate = along > .75f ? 25f : 8.2f;
                along = Mathf.MoveTowards(along, target, command.Brake * rate * dt);
            }
            else if (command.Throttle > .05f)
            {
                float rate = Boosting ? 17f : Mathf.Lerp(13.4f, 7.3f, Mathf.Clamp01(along / speedLimit));
                along = Mathf.MoveTowards(along, speedLimit, command.Throttle * rate * dt);
            }
            else
                along = Mathf.MoveTowards(along, 0f, (offroad ? 10f : 4f) * dt);

            if (Sliding)
                along = Mathf.MoveTowards(along, 0f, dt * 3.8f);

            steering = Mathf.MoveTowards(steering, command.Steer, dt * (IsPlayer ? 6.6f : 11f));
            float speedWeight = Mathf.Clamp01(Mathf.Abs(along) / 5f);
            float yaw = Mathf.Lerp(107f, 73f, Mathf.Clamp01(Mathf.Abs(along) / 45f));
            if (Sliding)
                yaw *= 1.35f;
            if (Slipping)
                yaw *= .5f;
            float motion = Mathf.Sign(along);
            body.MoveRotation(body.rotation - steering * yaw * speedWeight * motion * dt);

            float grip = (Slipping ? .9f : Sliding ? 2.15f : offroad ? 4f : 11f) * Grip;
            across = Mathf.Lerp(across, 0f, 1f - Mathf.Exp(-grip * dt));
            body.linearVelocity = forward * along + right * across;
        }

        public void Halt()
        {
            body.linearVelocity = Vector2.zero;
            Boosting = false;
            Sliding = false;
            padTime = slipTime = 0f;
        }

        public void ResetAt(Vector3 point, Quaternion direction)
        {
            body.position = new Vector2(point.x, point.z);
            body.rotation = -direction.eulerAngles.y;
            body.transform.SetPositionAndRotation(body.position, Quaternion.Euler(0f, 0f, body.rotation));
            transform.SetPositionAndRotation(World(body.position), direction);
            Halt();
            foreach (var trail in skid)
                trail.Clear();
        }

        /// <summary>Applies a track item. Returns false when the car does not need it.</summary>
        internal bool Use(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Nitro:
                    if (Nitro >= .995f)
                        return false;
                    Nitro = Mathf.Min(1f, Nitro + .4f);
                    Play(pickupSound);
                    return true;
                case ItemKind.Repair:
                    if (Condition >= .995f)
                        return false;
                    Condition = Mathf.Min(1f, Condition + .45f);
                    Play(repairSound);
                    return true;
                case ItemKind.BoostPad:
                    padTime = .7f;
                    Play(padSound);
                    return true;
                default:
                    slipTime = 1.1f;
                    Play(oilSound);
                    return true;
            }
        }

        /// <summary>Pressing Recover also does a basic repair, so a wrecked car can still finish.</summary>
        internal void RepairTo(float minimum) => Condition = Mathf.Max(Condition, minimum);

        private void Play(AudioClip clip)
        {
            if (IsPlayer && clip != null)
                effects.PlayOneShot(clip, .55f);
        }

        private static void Emit(ParticleSystem system, bool active)
        {
            ParticleSystem.EmissionModule emission = system.emission;
            if (emission.enabled != active)
                emission.enabled = active;
        }

        public void Retire()
        {
            body.simulated = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            Vector3 proxy = body.transform.position;
            transform.SetPositionAndRotation(World(proxy), Quaternion.Euler(0f, -body.transform.eulerAngles.z, 0f));
            float kmSpeed = ForwardSpeed;
            wheelSpin += kmSpeed * (Mathf.Rad2Deg / .43f) * Time.deltaTime;
            foreach (Transform wheel in wheels)
                wheel.localRotation = Quaternion.Euler(wheelSpin, 0f, 0f);
            foreach (Transform wheel in steeringPivots)
                wheel.localRotation = Quaternion.Euler(0f, steering * 24f, 0f);

            float roll = -steering * Mathf.Min(1f, Speed / 27f) * (Sliding ? 5f : 3f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0f, 0f, roll), Time.deltaTime * 9);
            engine.pitch = .61f + Mathf.Abs(kmSpeed) * .033f + (Boosting ? .12f : 0f);
            engine.volume = IsPlayer ? .24f + Mathf.Clamp01(Speed / 38f) * .13f : 0f;
            foreach (TrailRenderer mark in skid)
                mark.emitting = (Sliding || Slipping) && Speed > 11f;
            foreach (ParticleSystem flame in flames)
                Emit(flame, Boosting || OnBoostPad);
            Emit(tyreSmoke, (Sliding || Slipping) && Speed > 11f);
            Emit(damageSmoke, Condition < .5f);
        }

        internal void Impact(float speed, Vector3 point)
        {
            if (Time.time < collisionCooldown || speed < 3.2f)
                return;
            LastImpact = Time.time;
            collisionCooldown = Time.time + .30f;
            float harm = Mathf.Clamp((speed - 2.5f) * .012f, .01f, .24f);
            Condition = Mathf.Max(IsPlayer ? .05f : .35f, Condition - harm * (IsPlayer ? RaceSettings.DamageScale : .5f));
            sparks.transform.position = point;
            sparks.Emit(Mathf.Clamp(Mathf.RoundToInt(speed * 1.6f), 6, 30));
            if (!IsPlayer)
                return;
            effects.PlayOneShot(impact, Mathf.Clamp(speed * .038f, .18f, .68f));
        }
    }
}
