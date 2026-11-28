namespace Raccooninja
{
    /// <summary>
    /// Dev/testing switches shared across scenes (they survive run restarts and scene reloads).
    /// Toggled with function keys via DebugHUD, or from the dev sandbox panel.
    /// </summary>
    public static class DevSettings
    {
        /// <summary>Player takes hits normally (knockback, hit-stop, i-frames) but never loses health. F1.</summary>
        public static bool InfiniteHealth;
    }
}
