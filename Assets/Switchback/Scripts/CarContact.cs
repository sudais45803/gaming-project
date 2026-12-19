using UnityEngine;

namespace Switchback
{
    public sealed class CarContact : MonoBehaviour
    {
        public CarMotor Owner { private get; set; }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Owner == null || collision.contactCount == 0)
                return;
            // Only the speed going into the surface counts, so scraping along a wall hurts less than a head-on hit.
            ContactPoint2D contact = collision.GetContact(0);
            float direct = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, contact.normal));
            Owner.Impact(direct, new Vector3(contact.point.x, .6f, contact.point.y));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Owner != null && other.TryGetComponent(out TrackItemZone zone))
                zone.Item.Touch(Owner);
        }
    }
}
