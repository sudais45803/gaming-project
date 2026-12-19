using UnityEngine;
using UnityEngine.InputSystem;

namespace Switchback
{
    public sealed class PlayerDriver : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;
        private InputActionMap map;
        private InputAction steer, throttle, brake, drift, boost, reset, pause, view;
        private RaceDirector race;

        public DriverInput Command => new(steer.ReadValue<float>(), throttle.ReadValue<float>(),
            brake.ReadValue<float>(), drift.IsPressed(), boost.IsPressed());

        public void Configure(InputActionAsset asset) => controls = asset;
        public void Bind(RaceDirector owner) => race = owner;

        private void Awake()
        {
            map = controls.FindActionMap("Drive", true);
            steer = map.FindAction("Steer", true);
            throttle = map.FindAction("Throttle", true);
            brake = map.FindAction("Brake", true);
            drift = map.FindAction("Handbrake", true);
            boost = map.FindAction("Nitro", true);
            reset = map.FindAction("Recover", true);
            pause = map.FindAction("Pause", true);
            view = map.FindAction("Camera", true);
        }

        private void OnEnable() => map.Enable();
        private void OnDisable() => map.Disable();

        private void Update()
        {
            if (race == null)
                return;
            if (pause.WasPressedThisFrame())
                race.TogglePause();
            if (reset.WasPressedThisFrame())
                race.RecoverPlayer();
            if (view.WasPressedThisFrame() && !race.Paused)
                race.NextCamera();
        }
    }
}
