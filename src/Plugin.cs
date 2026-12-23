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
        public const string Version = "1.1.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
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
        internal static ConfigEntry<bool> Enabled, VisualCue, AlternateDirections, SummonOnMistake, SummonWhenTooLong, TrapAlarm, TrapGas, TrapWakeUp, DevMenuEnabled;
        internal static ConfigEntry<int> SafesMin, SafesMax, Digits, LootMin, LootMax, CursedChance, TrapChance,
            LootStartPercent, LootFullLevel, LootBigFromLevel, LootCapStartK, LootCapPerLevelK;
        internal static ConfigEntry<float> HoldTime, DialSensitivity, ClickRadius, RattleRadius, ClonkRadius,
            MinDistance, MaxDistance, Cooldown, ValueMultiplier, Volume,
            TooLongAfter, TooLongSummonAfter, GroanRadius, GroanEvery;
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
            AlternateDirections = f.Bind("3. Cracking", "AlternateDirections", true, "Each number is dialled in its own direction: right (clockwise) for the 1st, left for the 2nd, right for the 3rd, left for a 4th. Turning the wrong way gives no click, and trying a number after turning the wrong way is a mistake.");
            HoldTime = F("3. Cracking", "HoldTime", 0.5f, 0f, 3f, "Seconds to hold Interact (E) to crouch on the dial.");
            DialSensitivity = F("3. Cracking", "DialSensitivity", 1f, 0.2f, 4f, "How fast the mouse turns the dial (this computer only).");

            ClickRadius = F("4. Noise", "ClickRadius", 3f, 0f, 15f, "Monsters within this many metres can hear the dial ticking. 0 = silent.");
            RattleRadius = F("4. Noise", "RattleRadius", 6f, 0f, 25f, "Spinning the dial fast rattles it; monsters within this range come to look.");
            ClonkRadius = F("4. Noise", "ClonkRadius", 25f, 0f, 60f, "A wrong number CLONKs; monsters within this range come to investigate.");

            TooLongAfter = F("4. Noise", "TooLongAfter", 45f, 0f, 300f, "After this many seconds of work on one safe, its old lock starts to groan every few seconds, and monsters nearby hear it. The time drops back slowly while nobody is on the safe. 0 = never.");
            GroanRadius = F("4. Noise", "GroanRadius", 12f, 0f, 40f, "Monsters within this many metres hear the safe groan. The range grows the longer it lasts.");
            GroanEvery = F("4. Noise", "GroanEvery", 6f, 2f, 30f, "Seconds between two groans.");

            SummonOnMistake = f.Bind("5. Monster", "SummonOnMistake", true, "A wrong number also brings a monster into the area, then sends it to the safe.");
            SummonWhenTooLong = f.Bind("5. Monster", "SummonWhenTooLong", true, "When the safe has groaned for TooLongSummonAfter seconds, a monster is brought into the area and sent to the safe (same distance rules and cooldown as a mistake).");
            TooLongSummonAfter = F("5. Monster", "TooLongSummonAfter", 25f, 5f, 300f, "Seconds of groaning before that monster comes.");
            MinDistance = F("5. Monster", "MinDistance", 18f, 10f, 60f, "The summoned monster appears at least this far from every player.");
            MaxDistance = F("5. Monster", "MaxDistance", 35f, 15f, 100f, "...and no farther than this from the nearest player.");
            Cooldown = F("5. Monster", "Cooldown", 45f, 0f, 600f, "Seconds between two summons from the same safe.");

            LootMin = I("6. Loot", "Min", 2, 1, 5, "Fewest valuables in a safe.");
            LootMax = I("6. Loot", "Max", 3, 1, 5, "Most valuables in a safe.");
            ValueMultiplier = F("6. Loot", "ValueMultiplier", 1.5f, 0.5f, 5f, "Safe valuables are worth this many times a normal one, once the run reaches FullValueLevel.");
            LootStartPercent = I("6. Loot", "StartPercent", 30, 5, 100, "On level 1 the loot is worth this percentage of its full value; it climbs level after level up to 100 %.");
            LootFullLevel = I("6. Loot", "FullValueLevel", 10, 1, 30, "Level from which the loot is worth its full value.");
            LootBigFromLevel = I("6. Loot", "BigFromLevel", 4, 1, 20, "Big valuables only appear in safes from this level on. Before it, safes hold medium ones.");
            LootCapStartK = I("6. Loot", "MaxTotalK", 4, 0, 100, "Most a safe can hold in total on level 1, in thousands ($K). 0 = no limit.");
            LootCapPerLevelK = I("6. Loot", "MaxTotalPerLevelK", 3, 0, 50, "The total limit grows by this much ($K) with every level completed.");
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
