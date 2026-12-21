using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace SafeCracking
{
    [BepInPlugin(Guid, "SafeCracking", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "Sokenzane.SafeCracking";
        public const string Version = "1.0.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            var go = new GameObject("SafeCracking.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<SafeManager>();
            go.AddComponent<Cracking>();
            go.AddComponent<DevMenu>();
            Log.LogInfo("Safe Cracking " + Version + " loaded.");
        }
    }

    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled, VisualCue, SummonOnMistake, TrapAlarm, TrapGas, TrapWakeUp, DevMenuEnabled;
        internal static ConfigEntry<int> SafesMin, SafesMax, Digits, LootMin, LootMax, CursedChance, TrapChance;
        internal static ConfigEntry<float> HoldTime, DialSensitivity, ClickRadius, RattleRadius, ClonkRadius,
            MinDistance, MaxDistance, Cooldown, ValueMultiplier, Volume;
        internal static ConfigEntry<string> DevMenuKey;

        public static void Bind(ConfigFile f)
        {
            ConfigEntry<int> I(string s, string n, int v, int min, int max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<int>(min, max)));
            ConfigEntry<float> F(string s, string n, float v, float min, float max, string d) =>
                f.Bind(s, n, v, new ConfigDescription(d, new AcceptableValueRange<float>(min, max)));

            Enabled = f.Bind("1. General", "Enabled", true, "Put safes in levels. Every player needs the mod; the host's settings are used.");
            Volume = F("1. General", "Volume", 1f, 0f, 2f, "Volume of the safe's sounds on this computer (dial ticks, clicks, CLONK, alarm).");

            SafesMin = I("2. Safes", "Min", 1, 0, 4, "Fewest safes per level.");
            SafesMax = I("2. Safes", "Max", 2, 0, 4, "Most safes per level.");

            Digits = I("3. Cracking", "Digits", 3, 3, 4, "Numbers in a combination. 3 allows one number of slack either side; 4 must be exact.");
            VisualCue = f.Bind("3. Cracking", "VisualCue", true, "A brass glint on the index mark when the dial passes the right number (helps if you can't hear the click).");
            HoldTime = F("3. Cracking", "HoldTime", 0.5f, 0f, 3f, "Seconds to hold Interact (E) to crouch on the dial.");
            DialSensitivity = F("3. Cracking", "DialSensitivity", 1f, 0.2f, 4f, "How fast the mouse turns the dial (this computer only).");

            ClickRadius = F("4. Noise", "ClickRadius", 3f, 0f, 15f, "Monsters within this many metres can hear the dial ticking. 0 = silent.");
            RattleRadius = F("4. Noise", "RattleRadius", 6f, 0f, 25f, "Spinning the dial fast rattles it; monsters within this range come to look.");
            ClonkRadius = F("4. Noise", "ClonkRadius", 25f, 0f, 60f, "A wrong number CLONKs; monsters within this range come to investigate.");

            SummonOnMistake = f.Bind("5. Monster", "SummonOnMistake", true, "A wrong number also brings a monster into the area, then sends it to the safe.");
            MinDistance = F("5. Monster", "MinDistance", 18f, 10f, 60f, "The summoned monster appears at least this far from every player.");
            MaxDistance = F("5. Monster", "MaxDistance", 35f, 15f, 100f, "...and no farther than this from the nearest player.");
            Cooldown = F("5. Monster", "Cooldown", 45f, 0f, 600f, "Seconds between two summons from the same safe.");

            LootMin = I("6. Loot", "Min", 2, 1, 5, "Fewest valuables in a safe.");
            LootMax = I("6. Loot", "Max", 3, 1, 5, "Most valuables in a safe.");
            ValueMultiplier = F("6. Loot", "ValueMultiplier", 1.5f, 0.5f, 5f, "Safe valuables are worth this many times a normal one.");
            CursedChance = I("6. Loot", "CursedChance", 25, 0, 100, "With Cursed Valuables installed: chance in percent that one item in the safe is cursed.");

            TrapChance = I("7. Traps", "Chance", 15, 0, 100, "Chance in percent that a safe is trapped. The loot still drops.");
            TrapAlarm = f.Bind("7. Traps", "Alarm", true, "Siren and red light; monsters far around come to look, and one more shows up.");
            TrapGas = f.Bind("7. Traps", "Gas", true, "A green cloud in front of the door that hurts for a few seconds.");
            TrapWakeUp = f.Bind("7. Traps", "WakeUp", true, "Opening the safe wakes a monster in the area (never right next to you).");

            DevMenuEnabled = f.Bind("8. Dev", "DevMenuEnabled", false, "Host test menu.");
            DevMenuKey = f.Bind("8. Dev", "DevMenuKey", "Home", KeyChoices.Describe("Opens the test menu (also reachable from the Sokenzane Dev Hub, F9)."));
        }
    }
}
