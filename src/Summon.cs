using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SafeCracking
{
    /// <summary>
    /// Brings a monster into the area after a CLONK and sends it to the safe.
    /// It wakes one of the level's despawned monsters, which the game spawns at a level point 18-35 m from
    /// the players (SemiFunc.EnemySpawn). If it lands closer than MinDistance to anyone, it is moved to a
    /// point that respects MinDistance/MaxDistance. Then it is told to investigate the safe, not to chase.
    /// </summary>
    internal sealed partial class SafeManager
    {
        sealed class Pending
        {
            public EnemyParent Parent;
            public Safe Safe;
            public bool Up;          // spawned and checked
            public float Started, NextPoke, Until;
            public int Kicks;
        }

        readonly List<Pending> Summons = new List<Pending>();

        internal bool Summon(Safe s)
        {
            var director = EnemyDirector.instance;
            if (!director || !Host) return false;
            var busy = new HashSet<EnemyParent>(Summons.Select(x => x.Parent));
            var asleep = director.enemiesSpawned.Where(e => e && !busy.Contains(e) && !e.Spawned && e.Enemy && e.Enemy.HasStateInvestigate).ToList();
            float now = Time.time;
            if (asleep.Count > 0)
            {
                var pick = asleep[Random.Range(0, asleep.Count)];
                pick.firstSpawnPointUsed = true;   // spawn near the players' area, not at the far "first" point
                pick.DespawnedTimer = 0f;          // the host's EnemyParent.Logic spawns it next frame
                Summons.Add(new Pending { Parent = pick, Safe = s, Started = now, Until = now + 40f });
                Plugin.Log.LogInfo($"Safe {s.Id}: waking {pick.enemyName} in the area.");
                return true;
            }
            // Everyone is already out: send the nearest one that is not too close.
            EnemyParent best = null;
            float bestD = float.MaxValue;
            foreach (var e in director.enemiesSpawned)
            {
                if (!e || busy.Contains(e) || !e.Spawned || !e.Enemy || !e.Enemy.HasStateInvestigate) continue;
                float d = Vector3.Distance(e.Enemy.transform.position, s.Pos);
                if (d >= ModConfig.MinDistance.Value * .8f && d < bestD) { best = e; bestD = d; }
            }
            if (!best) return false;
            Summons.Add(new Pending { Parent = best, Safe = s, Up = true, Started = now, Until = now + 30f });
            Plugin.Log.LogInfo($"Safe {s.Id}: calling {best.enemyName} from {bestD:0} m.");
            return true;
        }

        void SummonTick()
        {
            float now = Time.time;
            for (int i = Summons.Count - 1; i >= 0; i--)
            {
                var p = Summons[i];
                if (!p.Parent || !p.Parent.Enemy || now > p.Until || !Safes.Contains(p.Safe)) { Summons.RemoveAt(i); continue; }
                var enemy = p.Parent.Enemy;
                if (!p.Up)
                {
                    if (!p.Parent.Spawned)
                    {
                        // Spawn failed (no free point): the game re-despawns it; nudge it again a few times.
                        if (now - p.Started > 3f * (p.Kicks + 1) && p.Kicks < 3) { p.Kicks++; p.Parent.firstSpawnPointUsed = true; p.Parent.DespawnedTimer = 0f; }
                        continue;
                    }
                    if (now < p.NextPoke) continue;
                    if (p.NextPoke == 0) { p.NextPoke = now + 1.2f; continue; } // let its spawn teleport finish
                    KeepAway(p.Parent);
                    p.Up = true;
                    p.NextPoke = now + .5f;
                    continue;
                }
                if (!p.Parent.Spawned) { Summons.RemoveAt(i); continue; }
                if (now < p.NextPoke) continue;
                p.NextPoke = now + 2.5f;
                if (Vector3.Distance(enemy.transform.position, p.Safe.Pos) < 4f) { Summons.RemoveAt(i); continue; }
                if (enemy.CheckChase()) continue; // it found someone on the way: leave it to the game
                enemy.StateInvestigate.Set(p.Safe.Pos + p.Safe.Forward * 1.2f, false);
            }
        }

        /// <summary>If the game spawned it too close to a player, move it to a level point in range.</summary>
        static void KeepAway(EnemyParent parent)
        {
            float min = ModConfig.MinDistance.Value, max = Mathf.Max(ModConfig.MaxDistance.Value, min + 5f);
            if (NearestPlayer(parent.Enemy.transform.position) >= min) return;
            var points = SemiFunc.LevelPointsGetPlayerDistance(parent.Enemy.transform.position, min, max);
            if (points.Count == 0) points = SemiFunc.LevelPointsGetPlayerDistance(parent.Enemy.transform.position, min, max * 2f);
            if (points.Count == 0) return;
            var point = points[Random.Range(0, points.Count)];
            parent.Enemy.EnemyTeleported(point.transform.position);
            Plugin.Log.LogInfo($"Moved {parent.enemyName} away from the players ({NearestPlayer(point.transform.position):0} m).");
        }

        internal static float NearestPlayer(Vector3 pos)
        {
            float best = float.MaxValue;
            foreach (var a in SemiFunc.PlayerGetAll())
                if (a && !a.isDisabled) best = Mathf.Min(best, Vector3.Distance(a.transform.position, pos));
            return best;
        }

        /// <summary>Dev: summon for the nearest safe, or a temporary one at the player.</summary>
        internal string DebugSummon()
        {
            var me = PlayerAvatar.instance;
            var s = Safes.OrderBy(x => Vector3.Distance(x.Pos, me.transform.position)).FirstOrDefault();
            if (s == null) return Lang.T("No safe in this level.", "Aucun coffre dans ce niveau.");
            return Summon(s) ? Lang.T("Summoning a monster for safe " + s.Id + ".", "Invocation d'un monstre pour le coffre " + s.Id + ".") : Lang.T("No monster available.", "Aucun monstre disponible.");
        }
    }
}
