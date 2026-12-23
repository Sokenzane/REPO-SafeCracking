using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace SafeCracking
{
    /// <summary>
    /// Photon event 164. "SCS" host snapshot, "SCA" client action, "SCE" one-shot cue from the host,
    /// "SCD" dial position from the player cracking. The host decides everything.
    /// </summary>
    internal static class Net
    {
        internal const byte Code = 164;
        const int Protocol = 2;
        const int IntsPer = 12, FloatsPer = 4;

        internal static bool Online => SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom;
        internal static double Clock => Online ? PhotonNetwork.Time : Time.timeAsDouble;
        internal static int Local => SemiFunc.IsMultiplayer() && PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : 1;

        static void Raise(object[] data, ReceiverGroup to, bool reliable = true) =>
            PhotonNetwork.RaiseEvent(Code, data, new RaiseEventOptions { Receivers = to },
                reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable);

        public static void Snapshot(int level, List<Safe> safes)
        {
            if (!Online || !PhotonNetwork.IsMasterClient) return;
            var ints = new int[safes.Count * IntsPer];
            var floats = new float[safes.Count * FloatsPer];
            var ends = new double[safes.Count];
            for (int i = 0; i < safes.Count; i++)
            {
                var s = safes[i];
                int o = i * IntsPer;
                ints[o] = s.Id; ints[o + 1] = s.Digits;
                for (int d = 0; d < 4; d++) ints[o + 2 + d] = d < s.Digits ? s.Combo[d] : 0;
                ints[o + 6] = s.Found; ints[o + 7] = s.Open ? 1 : 0; ints[o + 8] = s.Cracker; ints[o + 9] = (int)s.Effect;
                ints[o + 10] = Mathf.RoundToInt(s.Strain * 1000f); ints[o + 11] = s.Alternate ? 1 : 0;
                int f = i * FloatsPer;
                floats[f] = s.Pos.x; floats[f + 1] = s.Pos.y; floats[f + 2] = s.Pos.z; floats[f + 3] = s.Yaw;
                ends[i] = s.EffectEnd;
            }
            Raise(new object[] { "SCS", Protocol, level, ints, floats, ends }, ReceiverGroup.Others);
        }

        public static void Action(int level, int safe, Act act, int arg)
        {
            if (!Online) return;
            Raise(new object[] { "SCA", Protocol, level, safe, (int)act, arg }, ReceiverGroup.MasterClient);
        }

        public static void CueAll(int level, int safe, Cue cue)
        {
            if (!Online || !PhotonNetwork.IsMasterClient) return;
            Raise(new object[] { "SCE", Protocol, level, safe, (int)cue, 0 }, ReceiverGroup.Others);
        }

        public static void Dial(int level, int safe, float reading)
        {
            if (!Online) return;
            Raise(new object[] { "SCD", Protocol, level, safe, reading }, ReceiverGroup.Others, false);
        }

        public static void Receive(SafeManager m, EventData e)
        {
            if (e.Code != Code || !(e.CustomData is object[] p) || p.Length < 4 || !(p[0] is string tag) ||
                !(p[1] is int version) || version != Protocol || !(p[2] is int level)) return;
            bool fromHost = PhotonNetwork.MasterClient != null && e.Sender == PhotonNetwork.MasterClient.ActorNumber;
            switch (tag)
            {
                case "SCS":
                    if (!fromHost || SafeManager.Host || p.Length != 6 || !(p[3] is int[] ints) || !(p[4] is float[] floats) ||
                        !(p[5] is double[] ends) || ints.Length % IntsPer != 0) return;
                    int n = ints.Length / IntsPer;
                    if (n > 8 || floats.Length != n * FloatsPer || ends.Length != n) return;
                    var list = new List<Safe>();
                    for (int i = 0; i < n; i++)
                    {
                        int o = i * IntsPer, f = i * FloatsPer;
                        int digits = Mathf.Clamp(ints[o + 1], 3, 4);
                        var s = new Safe
                        {
                            Id = ints[o], Combo = new int[digits], Found = Mathf.Clamp(ints[o + 6], 0, digits),
                            Open = ints[o + 7] != 0, Cracker = ints[o + 8], Effect = (Effect)Mathf.Clamp(ints[o + 9], 0, 3),
                            Pos = new Vector3(floats[f], floats[f + 1], floats[f + 2]), Yaw = floats[f + 3], EffectEnd = ends[i],
                            Strain = Mathf.Clamp(ints[o + 10], 0, 2000) / 1000f, Alternate = ints[o + 11] != 0
                        };
                        for (int d = 0; d < digits; d++) s.Combo[d] = ((ints[o + 2 + d] % 100) + 100) % 100;
                        if (float.IsNaN(s.Pos.x) || s.Pos.sqrMagnitude > 1e10f) return;
                        list.Add(s);
                    }
                    m.Accept(level, list);
                    break;
                case "SCA":
                    if (!SafeManager.Host || p.Length != 6 || !(p[3] is int safe) || !(p[4] is int act) || !(p[5] is int arg) ||
                        act < 0 || act > (int)Act.Noise) return;
                    m.HostAction(e.Sender, level, safe, (Act)act, arg);
                    break;
                case "SCE":
                    if (!fromHost || p.Length != 6 || !(p[3] is int safe2) || !(p[4] is int cue)) return;
                    m.PlayCue(level, safe2, (Cue)cue);
                    break;
                case "SCD":
                    if (p.Length != 5 || !(p[3] is int safe3) || !(p[4] is float reading) || float.IsNaN(reading)) return;
                    m.RemoteDial(level, safe3, e.Sender, reading);
                    break;
            }
        }
    }
}
