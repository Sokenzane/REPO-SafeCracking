using UnityEngine;

namespace SafeCracking
{
    internal enum Effect { None, Alarm, Gas, WakeUp }
    internal enum Act { Start, Stop, Try, Noise }
    internal enum Cue { Clonk, Bolt, Open, Rattle, Groan }

    /// <summary>One safe in the level. The host owns the truth; clients get copies from snapshots.</summary>
    internal sealed class Safe
    {
        public int Id;
        public Vector3 Pos;
        public float Yaw;
        public int[] Combo = new int[3];
        public int Found;
        public bool Open;
        public int Cracker;
        public Effect Effect;
        public double EffectEnd;
        public bool Alternate = true;   // numbers alternate right, left, right (host setting, sent in snapshots)
        public float Strain;            // 0-1 time before the safe groans, 1-2 groaning until a monster comes (host value)

        // Host only.
        public float LastSummon = -999f;
        public float NextAlarmPing;
        public Effect ForcedTrap = Effect.None;
        public bool LootDone;
        public float WorkTime;          // seconds of work on this safe; drops slowly when nobody is on it
        public float NextGroan;

        // Local view.
        public SafeView View;
        public float RemoteDial;

        public Quaternion Rot => Quaternion.Euler(0, Yaw, 0);
        public Vector3 Forward => Rot * Vector3.forward;
        public Vector3 Front => Pos + Forward * 1.1f + Vector3.up * .4f;
        public int Digits => Combo.Length;
        public int Target => Found < Combo.Length ? Combo[Found] : -1;

        /// <summary>Number index 0, 2 are dialled turning right (clockwise), 1, 3 turning left.</summary>
        public static bool TurnRight(int index) => index % 2 == 0;
        public bool WantRight => TurnRight(Found);

        public static bool Matches(int tried, int wanted, int digits)
        {
            int d = Mathf.Abs(((tried - wanted) % 100 + 100) % 100);
            d = Mathf.Min(d, 100 - d);
            return digits <= 3 ? d <= 1 : d == 0;
        }
    }
}
