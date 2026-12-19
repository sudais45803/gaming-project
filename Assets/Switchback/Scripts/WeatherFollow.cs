using UnityEngine;

namespace Switchback
{
    /// <summary>Keeps the rain, snow or dust emitter in front of the camera.</summary>
    public sealed class WeatherFollow : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private Vector3 offset;

        public void Configure(Transform target, Vector3 ahead)
        {
            view = target;
            offset = ahead;
        }

        private void LateUpdate()
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            transform.position = view.position + forward * offset.z + Vector3.up * offset.y;
        }
    }
}
