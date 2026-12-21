namespace SafeCracking
{
    /// <summary>
    /// Small read-only API for other mods (Taxman Contracts reads it through reflection, so neither mod needs
    /// the other). Meaningful on the host. Keep names and signatures stable.
    /// </summary>
    public static class SafeCrackingApi
    {
        /// <summary>Bumped if a member changes meaning.</summary>
        public const int Version = 1;

        /// <summary>True when the mod is turned on in its config.</summary>
        public static bool IsEnabled() => ModConfig.Enabled.Value;

        /// <summary>Safes in the current level, or -1 before they are placed (or outside a level).</summary>
        public static int SafeCount()
        {
            var m = SafeManager.Instance;
            return m != null && m.Placed && SafeManager.InLevel ? m.Safes.Count : -1;
        }

        /// <summary>Safes cracked open in the current level.</summary>
        public static int OpenedCount()
        {
            var m = SafeManager.Instance;
            return m != null && SafeManager.InLevel ? m.OpenedCount : 0;
        }
    }
}
