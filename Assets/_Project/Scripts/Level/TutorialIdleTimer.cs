namespace GasSafari.Level
{
    // Cuenta el tiempo sin entrada del paso actual.
    public struct TutorialIdleTimer
    {
        public float Seconds { get; private set; }
        public bool IsIdle => Seconds >= TutorialGuide.IDLE_SECONDS;

        public bool Tick(float deltaTime, bool hadInput)
        {
            Seconds = hadInput ? 0f : Seconds + deltaTime;
            return IsIdle;
        }

        public void Reset() => Seconds = 0f;
    }
}
