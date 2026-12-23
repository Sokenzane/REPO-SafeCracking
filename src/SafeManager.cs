using System;
using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace SafeCracking
{
    /// <summary>Owns the safes of the current level: placement, host rules, network, monsters, loot and traps.</summary>
    internal sealed partial class SafeManager : MonoBehaviour, IOnEventCallback
    {
        internal static SafeManager Instance;
        internal static bool Host => GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
        internal static bool InLevel => GameManager.instance && RunManager.instance && SemiFunc.RunIsLevel() &&
            LevelGenerator.Instance && LevelGenerator.Instance.Generated && GameDirector.instance &&
            GameDirector.instance.currentState == GameDirector.gameState.Main && RoundDirector.instance &&
            EnemyDirector.instance && ValuableDirector.instance && PlayerAvatar.instance;

        internal readonly List<Safe> Safes = new List<Safe>();
        internal int Level;
        internal bool Placed;
        internal int OpenedCount;
        RoundDirector session;
        bool listening, dirty;
        float placeAt, publishAt, errorAt;
        int attempts;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (listening) PhotonNetwork.RemoveCallbackTarget(this);
            Clear();
        }

        public void OnEvent(EventData e)
        {
            if (e.Code != Net.Code || !ModConfig.Enabled.Value && !Placed) return;
            try { Net.Receive(this, e); }
            catch (Exception ex) { Error(ex); }
        }

        internal void Error(Exception e)
        {
            if (Time.unscaledTime < errorAt) return;
            errorAt = Time.unscaledTime + 5;
            Plugin.Log.LogWarning(e);
        }

        void Update()
        {
            try { Step(); }
            catch (Exception e) { Error(e); }
        }

        void Step()
        {
            if (!listening && GameManager.instance)
            {
                PhotonNetwork.AddCallbackTarget(this);
                listening = true;
            }
            bool inLevel = InLevel;
            var current = inLevel ? RoundDirector.instance : null;
            if (current != session)
            {
                Clear();
                session = current;
                placeAt = Time.time + 3f;
                attempts = 0;
            }
            if (!inLevel) return;

            if (Host)
            {
                if (!Placed && ModConfig.Enabled.Value && Time.time >= placeAt && attempts < 5) PlaceAll();
                HostTick();
                if (dirty || Time.time >= publishAt)
                {
                    Net.Snapshot(Level, Safes);
                    publishAt = Time.time + (Safes.Any(x => x.Cracker != 0) ? 1f : 2f);
                    dirty = false;
                }
            }
            foreach (var s in Safes)
            {
                if (s.View == null) s.View = new SafeView(s);
                s.View.Tick(s);
            }
            GasTick();
        }

        void Clear()
        {
            foreach (var s in Safes) s.View?.Dispose();
            Safes.Clear();
            Summons.Clear();
            Placed = false;
            OpenedCount = 0;
            Level = 0;
        }

        internal Safe Find(int id) => Safes.FirstOrDefault(s => s.Id == id);
        internal void MarkDirty() => dirty = true;

        // ---------- Host: placement ----------

        void PlaceAll()
        {
            attempts++;
            int min = Mathf.Min(ModConfig.SafesMin.Value, ModConfig.SafesMax.Value);
            int max = Mathf.Max(ModConfig.SafesMin.Value, ModConfig.SafesMax.Value);
            int want = UnityEngine.Random.Range(min, max + 1);
            Level = UnityEngine.Random.Range(1, int.MaxValue);
            Placed = true;
            if (want <= 0) { dirty = true; return; }
            var spots = Placement.Find(want);
            if (spots.Count == 0 && attempts < 5)
            {
                Placed = false;
                placeAt = Time.time + 2f;
                return;
            }
            foreach (var (pos, yaw) in spots) AddSafe(pos, yaw);
            Plugin.Log.LogInfo($"Placed {Safes.Count} safe(s) this level.");
            dirty = true;
        }

        internal Safe AddSafe(Vector3 pos, float yaw)
        {
            if (Level == 0) { Level = UnityEngine.Random.Range(1, int.MaxValue); Placed = true; }
            var s = new Safe { Id = Safes.Count == 0 ? 1 : Safes.Max(x => x.Id) + 1, Pos = pos, Yaw = yaw, Combo = NewCombo() };
            Safes.Add(s);
            dirty = true;
            return s;
        }

        internal static int[] NewCombo()
        {
            int n = Mathf.Clamp(ModConfig.Digits.Value, 3, 4);
            var c = new int[n];
            for (int i = 0; i < n; i++)
            {
                int tries = 0;
                do c[i] = UnityEngine.Random.Range(0, 100);
                while (i > 0 && tries++ < 50 && Mathf.Min(Mathf.Abs(c[i] - c[i - 1]), 100 - Mathf.Abs(c[i] - c[i - 1])) < 12);
            }
            return c;
        }

        // ---------- Clients ----------

        internal void Accept(int level, List<Safe> incoming)
        {
            if (!InLevel || Host) return;
            if (level != Level)
            {
                foreach (var s in Safes) s.View?.Dispose();
                Safes.Clear();
                Level = level;
                Placed = true;
            }
            foreach (var inc in incoming)
            {
                var s = Find(inc.Id);
                if (s == null) { Safes.Add(inc); continue; }
                s.Pos = inc.Pos; s.Yaw = inc.Yaw; s.Combo = inc.Combo; s.Found = inc.Found;
                s.Open = inc.Open; s.Cracker = inc.Cracker; s.Effect = inc.Effect; s.EffectEnd = inc.EffectEnd;
                s.Strain = inc.Strain; s.Alternate = inc.Alternate;
            }
            for (int i = Safes.Count - 1; i >= 0; i--)
                if (!incoming.Any(x => x.Id == Safes[i].Id)) { Safes[i].View?.Dispose(); Safes.RemoveAt(i); }
            OpenedCount = Safes.Count(x => x.Open);
        }

        internal void PlayCue(int level, int id, Cue cue)
        {
            if (level != Level) return;
            var s = Find(id);
            if (s == null) return;
            s.View?.Play(cue);
            Cracking.Instance?.OnCue(s, cue);
        }

        internal void RemoteDial(int level, int id, int sender, float reading)
        {
            if (level != Level) return;
            var s = Find(id);
            if (s != null && s.Cracker == sender) s.RemoteDial = reading;
        }

        /// <summary>Local player's request. Goes straight to the host logic when we are the host.</summary>
        internal void Request(Safe s, Act act, int arg)
        {
            if (Host) HostAction(Net.Local, Level, s.Id, act, arg);
            else Net.Action(Level, s.Id, act, arg);
        }

        void Cue(Safe s, Cue cue)
        {
            Net.CueAll(Level, s.Id, cue);
            PlayCue(Level, s.Id, cue);
        }

        // ---------- Host: rules ----------

        internal void HostAction(int actor, int level, int id, Act act, int arg)
        {
            if (!Host || level != Level) return;
            var s = Find(id);
            if (s == null) return;
            var who = Avatar(actor);
            switch (act)
            {
                case Act.Start:
                    if (s.Open || !who || who.deadSet || Vector3.Distance(who.transform.position, s.Pos) > 3.5f) return;
                    if (s.Cracker != 0 && s.Cracker != actor && Avatar(s.Cracker)) return;
                    s.Cracker = actor;
                    break;
                case Act.Stop:
                    if (s.Cracker == actor) s.Cracker = 0;
                    break;
                case Act.Try:
                    if (s.Open || s.Cracker != actor) return;
                    // arg = number + 100 x way the dial was last turned (1 right, 2 left, 0 not turned yet).
                    int number = ((arg % 100) + 100) % 100, way = arg / 100;
                    bool rightWay = !s.Alternate || way == (s.WantRight ? 1 : 2);
                    if (Safe.Matches(number, s.Target, s.Digits) && rightWay)
                    {
                        s.Found++;
                        if (s.Found >= s.Digits) OpenSafe(s);
                        else Cue(s, SafeCracking.Cue.Bolt);
                    }
                    else Mistake(s);
                    break;
                case Act.Noise:
                    if (s.Cracker != actor) return;
                    float radius = Mathf.Clamp(arg / 10f, 0f, Mathf.Max(ModConfig.ClickRadius.Value, ModConfig.RattleRadius.Value));
                    if (radius > .5f) EnemyDirector.instance.SetInvestigate(s.Pos + s.Forward * .8f, radius);
                    if (arg / 10f >= ModConfig.RattleRadius.Value - .01f && ModConfig.RattleRadius.Value > 0) Cue(s, SafeCracking.Cue.Rattle);
                    return;
            }
            dirty = true;
        }

        void Mistake(Safe s)
        {
            s.Found = 0;
            Cue(s, SafeCracking.Cue.Clonk);
            if (ModConfig.ClonkRadius.Value > 0) EnemyDirector.instance.SetInvestigate(s.Pos + s.Forward * .8f, ModConfig.ClonkRadius.Value);
            if (ModConfig.SummonOnMistake.Value && Time.time - s.LastSummon >= ModConfig.Cooldown.Value)
            {
                if (Summon(s)) s.LastSummon = Time.time;
            }
            Plugin.Log.LogInfo($"Safe {s.Id}: wrong number, CLONK.");
        }

        internal void OpenSafe(Safe s)
        {
            if (s.Open) return;
            s.Open = true;
            s.Found = s.Digits;
            s.Cracker = 0;
            s.WorkTime = 0; s.Strain = 0;
            OpenedCount++;
            Cue(s, SafeCracking.Cue.Open);
            if (!s.LootDone) { s.LootDone = true; Loot.Spawn(s); }
            var trap = s.ForcedTrap != Effect.None ? s.ForcedTrap : RollTrap();
            s.ForcedTrap = Effect.None;
            if (trap != Effect.None) Trigger(s, trap);
            Plugin.Log.LogInfo($"Safe {s.Id} cracked" + (trap != Effect.None ? $", trap: {trap}." : "."));
            dirty = true;
        }

        static Effect RollTrap()
        {
            if (UnityEngine.Random.Range(0, 100) >= ModConfig.TrapChance.Value) return Effect.None;
            var kinds = new List<Effect>();
            if (ModConfig.TrapAlarm.Value) kinds.Add(Effect.Alarm);
            if (ModConfig.TrapGas.Value) kinds.Add(Effect.Gas);
            if (ModConfig.TrapWakeUp.Value) kinds.Add(Effect.WakeUp);
            return kinds.Count == 0 ? Effect.None : kinds[UnityEngine.Random.Range(0, kinds.Count)];
        }

        void Trigger(Safe s, Effect trap)
        {
            s.Effect = trap;
            s.EffectEnd = Net.Clock + (trap == Effect.Alarm ? 8 : trap == Effect.Gas ? 6 : 2);
            if (trap == Effect.Alarm || trap == Effect.WakeUp) { Summon(s); s.LastSummon = Time.time; }
            s.NextAlarmPing = 0;
            dirty = true;
        }

        void HostTick()
        {
            float now = Time.time;
            foreach (var s in Safes)
            {
                s.Alternate = ModConfig.AlternateDirections.Value;
                TooLongTick(s, now);
                if (s.Cracker != 0)
                {
                    var p = Avatar(s.Cracker);
                    if (!p || p.deadSet || p.isDisabled || Vector3.Distance(p.transform.position, s.Pos) > 3.5f) { s.Cracker = 0; dirty = true; }
                }
                if (s.Effect != Effect.None && Net.Clock >= s.EffectEnd) { s.Effect = Effect.None; dirty = true; }
                if (s.Effect == Effect.Alarm && now >= s.NextAlarmPing)
                {
                    s.NextAlarmPing = now + 2f;
                    EnemyDirector.instance.SetInvestigate(s.Pos + s.Forward, 40f);
                }
            }
            SummonTick();
        }

        /// <summary>
        /// Taking too long: after TooLongAfter seconds of work the old lock groans (monsters nearby hear it),
        /// and after TooLongSummonAfter more seconds a monster is brought into the area, never next to the players.
        /// Time drops back at half speed while nobody is on the safe, so taking turns doesn't reset it.
        /// </summary>
        void TooLongTick(Safe s, float now)
        {
            float before = s.Strain;
            float limit = ModConfig.TooLongAfter.Value;
            if (s.Open || limit <= 0f) { s.WorkTime = 0; s.Strain = 0; if (before != 0) dirty = true; return; }
            if (s.Cracker != 0) s.WorkTime += Time.deltaTime;
            else s.WorkTime = Mathf.Max(0f, s.WorkTime - Time.deltaTime * .5f);
            float grace = Mathf.Max(1f, ModConfig.TooLongSummonAfter.Value);
            s.Strain = s.WorkTime < limit ? s.WorkTime / limit : 1f + Mathf.Clamp01((s.WorkTime - limit) / grace);
            if (Mathf.Abs(s.Strain - before) > .2f) dirty = true;
            if (s.Cracker == 0 || s.WorkTime < limit) return;

            if (now >= s.NextGroan)
            {
                s.NextGroan = now + Mathf.Max(2f, ModConfig.GroanEvery.Value);
                Cue(s, SafeCracking.Cue.Groan);
                float radius = ModConfig.GroanRadius.Value * Mathf.Lerp(.6f, 1.2f, s.Strain - 1f);
                if (radius > .5f) EnemyDirector.instance.SetInvestigate(s.Pos + s.Forward * .8f, radius);
            }
            if (s.WorkTime >= limit + grace)
            {
                s.WorkTime = limit;   // groaning starts over; the next monster needs another full wait (and the cooldown)
                if (ModConfig.SummonWhenTooLong.Value && now - s.LastSummon >= ModConfig.Cooldown.Value && Summon(s))
                {
                    s.LastSummon = now;
                    Plugin.Log.LogInfo($"Safe {s.Id}: taking too long, a monster is coming.");
                }
                dirty = true;
            }
        }

        internal static PlayerAvatar Avatar(int actor)
        {
            if (!SemiFunc.IsMultiplayer()) return actor == 1 ? PlayerAvatar.instance : null;
            foreach (var a in SemiFunc.PlayerGetAll())
                if (a && a.photonView && a.photonView.Owner != null && a.photonView.Owner.ActorNumber == actor) return a;
            return null;
        }

        // ---------- Gas (each player hurts themselves) ----------

        float gasHurtAt;
        void GasTick()
        {
            var me = PlayerAvatar.instance;
            if (!me || me.deadSet || !me.playerHealth) return;
            foreach (var s in Safes)
            {
                if (s.Effect != Effect.Gas || Net.Clock >= s.EffectEnd) continue;
                if (Vector3.Distance(me.transform.position, s.Pos + s.Forward * 1f) > 3f) continue;
                if (Time.time < gasHurtAt) return;
                gasHurtAt = Time.time + 1f;
                me.playerHealth.Hurt(5, true);
                return;
            }
        }
    }
}
