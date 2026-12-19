using UnityEngine;

namespace Switchback
{
    public enum ItemKind { Nitro, Repair, BoostPad, Oil }

    /// <summary>Something on the road that reacts when any car drives over it.</summary>
    public sealed class TrackItem : MonoBehaviour
    {
        private static readonly int CollectedFlag = Animator.StringToHash("Collected");
        private const float RespawnDelay = 7f;

        [SerializeField] private ItemKind kind;
        [SerializeField] private Vector2 size = new(2f, 2f);
        [SerializeField] private Animator animator;
        [SerializeField] private float distance;
        [SerializeField] private float lane;
        private TrackItemZone zone;
        private float returnsAt;

        public ItemKind Kind => kind;
        public float Distance => distance;
        public float Lane => lane;
        public bool Available { get; private set; } = true;
        public event System.Action<CarMotor> Touched;
        private bool Collectable => kind == ItemKind.Nitro || kind == ItemKind.Repair;

        public void Configure(ItemKind type, Vector2 area, Animator motion)
        {
            kind = type;
            size = area;
            animator = motion;
        }

        public void Place(float along, float across)
        {
            distance = along;
            lane = across;
        }

        private void Awake()
        {
            // Car physics runs on a flat XY plane, so each item owns a matching 2D trigger there.
            var area = new GameObject(name + " / trigger zone", typeof(BoxCollider2D), typeof(TrackItemZone));
            area.transform.SetPositionAndRotation(new Vector3(transform.position.x, transform.position.z, 0f),
                Quaternion.Euler(0f, 0f, -transform.eulerAngles.y));
            var box = area.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            zone = area.GetComponent<TrackItemZone>();
            zone.Item = this;
        }

        private void OnDestroy()
        {
            if (zone != null)
                Destroy(zone.gameObject);
        }

        private void Update()
        {
            if (!Available && Time.time >= returnsAt)
                SetAvailable(true);
        }

        internal void Touch(CarMotor car)
        {
            if (!Available)
                return;
            if (car.Use(kind) && Collectable)
            {
                returnsAt = Time.time + RespawnDelay;
                SetAvailable(false);
            }
            Touched?.Invoke(car);
        }

        private void SetAvailable(bool ready)
        {
            Available = ready;
            if (animator != null)
                animator.SetBool(CollectedFlag, !ready);
        }
    }
}
