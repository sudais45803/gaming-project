using UnityEngine;

namespace Switchback
{
    public enum CameraView { Chase, Wide, Bonnet }

    [RequireComponent(typeof(Camera))]
    public sealed class ChaseCamera : MonoBehaviour
    {
        [SerializeField] private CarMotor target;
        [SerializeField] private CircuitData track;
        private Camera cameraView;
        private Vector3 velocity;
        private Vector3 look;
        private Vector3 heading;
        private int sample;

        public CameraView View { get; private set; }

        public void NextView() => View = (CameraView)(((int)View + 1) % 3);

        public void Configure(CarMotor player, CircuitData circuit)
        {
            target = player;
            track = circuit;
            sample = circuit.SampleIndex(RaceDirector.GridDistance(0));
        }

        private void Start()
        {
            cameraView = GetComponent<Camera>();
            sample = track.SampleIndex(RaceDirector.GridDistance(0));
            heading = target.transform.forward;
            look = target.transform.position + heading * 9f;
            transform.position = target.transform.position - heading * 7.35f + Vector3.up * 3.7f;
        }

        private void LateUpdate()
        {
            float speed = target.Speed;
            Vector3 position = target.transform.position;
            Vector3 forward = target.transform.forward;
            if ((transform.position - position).sqrMagnitude > 45f * 45f)
            {
                heading = forward;
                transform.position = position - heading * 7.4f + Vector3.up * 3.7f;
                velocity = Vector3.zero;
                sample = track.SampleIndex(RaceDirector.GridDistance(0));
            }
            float step = Time.deltaTime;
            if (step <= 0)
                return;

            float shake = Mathf.Clamp01(1f - (Time.time - target.LastImpact) / .35f) * .22f;
            if (View == CameraView.Bonnet)
            {
                heading = forward;
                transform.position = position + forward * .95f + Vector3.up * .78f + Random.insideUnitSphere * (shake * .35f);
                transform.rotation = Quaternion.LookRotation(forward + Vector3.down * .04f, Vector3.up);
                look = position + forward * 9f;
                velocity = Vector3.zero;
                cameraView.fieldOfView = Mathf.Lerp(cameraView.fieldOfView, 68f + (target.Boosting ? 6f : 0f), step * 4f);
                return;
            }

            heading = Vector3.Slerp(heading, forward, 1f - Mathf.Exp(-step * 6.3f));
            float away = View == CameraView.Wide ? 1.55f : 1f;
            Vector3 goal = position - heading * ((7.0f + speed * .022f) * away) + Vector3.up * ((3.55f + speed * .015f) * away);
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, .11f);
            Vector3 focus = position + heading * (7.2f + speed * .077f) + Vector3.up * .54f;
            transform.position += Random.insideUnitSphere * shake;
            look = Vector3.Lerp(look, focus, 1f - Mathf.Exp(-step * 7.4f));
            transform.rotation = Quaternion.LookRotation(look - transform.position, Vector3.up);
            float lens = 57f + Mathf.Clamp01(speed / 50f) * 8f + (target.Boosting || target.OnBoostPad ? 5.5f : 0f);
            cameraView.fieldOfView = Mathf.Lerp(cameraView.fieldOfView, lens, step * 4f);
        }
    }
}
