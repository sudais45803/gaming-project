namespace Switchback
{
    public readonly struct DriverInput
    {
        public readonly float Steer, Throttle, Brake;
        public readonly bool Drift, Boost;

        public DriverInput(float steer, float throttle, float brake, bool drift, bool boost)
        {
            Steer = steer;
            Throttle = throttle;
            Brake = brake;
            Drift = drift;
            Boost = boost;
        }
    }
}
