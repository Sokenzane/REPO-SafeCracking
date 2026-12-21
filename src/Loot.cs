using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Photon.Pun;
using UnityEngine;

namespace SafeCracking
{
    /// <summary>Spawns the safe's valuables in front of the door (host).</summary>
    internal static class Loot
    {
        public static void Spawn(Safe s)
        {
            var vd = ValuableDirector.instance;
            if (!vd) return;
            // Run progress: levelsCompleted is 0 on the first level.
            int done = RunManager.instance ? Mathf.Max(0, RunManager.instance.levelsCompleted) : 0;
            bool bigAllowed = done + 1 >= ModConfig.LootBigFromLevel.Value;
            var pools = (bigAllowed
                    ? new[] { vd.bigValuables, vd.wideValuables, vd.mediumValuables }
                    : new[] { vd.mediumValuables, vd.smallValuables })
                .Where(p => p != null && p.Count > 0).ToList();
            if (pools.Count == 0) pools = new[] { vd.mediumValuables, vd.wideValuables, vd.bigValuables }.Where(p => p != null && p.Count > 0).ToList();
            float ramp = ModConfig.LootFullLevel.Value <= 1 ? 1f : Mathf.Clamp01(done / (float)(ModConfig.LootFullLevel.Value - 1));
            float factor = ModConfig.ValueMultiplier.Value * Mathf.Lerp(ModConfig.LootStartPercent.Value / 100f, 1f, ramp);
            int capK = ModConfig.LootCapStartK.Value;
            int cap = capK <= 0 ? int.MaxValue : (capK + ModConfig.LootCapPerLevelK.Value * done) * 1000;
            var priced = new List<ValuableObject>();
            var values = new List<float>();
            if (pools.Count == 0) { Plugin.Log.LogWarning("No valuable pool to fill the safe."); return; }
            int min = Mathf.Min(ModConfig.LootMin.Value, ModConfig.LootMax.Value), max = Mathf.Max(ModConfig.LootMin.Value, ModConfig.LootMax.Value);
            int count = UnityEngine.Random.Range(min, max + 1);
            var spawned = new List<GameObject>();
            var right = s.Rot * Vector3.right;
            for (int i = 0; i < count; i++)
            {
                // Bigger pieces first, then whatever is left.
                var pool = i == 0 ? pools[0] : pools[UnityEngine.Random.Range(0, pools.Count)];
                var prefab = pool[UnityEngine.Random.Range(0, pool.Count)];
                float side = (i - (count - 1) * .5f) * .75f;
                var at = s.Pos + s.Forward * (1.0f + (i % 2) * .35f) + right * side + Vector3.up * .45f;
                try
                {
                    var go = SemiFunc.IsMultiplayer()
                        ? PhotonNetwork.InstantiateRoomObject(prefab.ResourcePath, at, s.Rot, 0)
                        : UnityEngine.Object.Instantiate(prefab.Prefab, at, s.Rot);
                    if (!go) continue;
                    var v = go.GetComponent<ValuableObject>();
                    if (v && v.valuePreset)
                    {
                        float baseValue = UnityEngine.Random.Range(v.valuePreset.valueMin, v.valuePreset.valueMax);
                        priced.Add(v);
                        values.Add(baseValue * factor);
                    }
                    spawned.Add(go);
                }
                catch (Exception e) { Plugin.Log.LogWarning("Could not spawn safe loot " + prefab.ResourcePath + ": " + e.Message); }
            }
            // Keep the whole safe under the level's limit (all pieces shrink alike).
            float total = values.Sum();
            float shrink = total > cap ? cap / total : 1f;
            int paid = 0;
            for (int i = 0; i < priced.Count; i++)
            {
                int value = Mathf.Max(100, Mathf.FloorToInt(values[i] * shrink / 100f) * 100);
                priced[i].dollarValueOverride = value;
                paid += value;
            }
            Plugin.Log.LogInfo($"Safe loot: {priced.Count} valuables worth ${paid} (level {done + 1}, value x{factor:0.00}, limit {(cap == int.MaxValue ? "none" : "$" + cap)}).");
            if (spawned.Count > 0 && UnityEngine.Random.Range(0, 100) < ModConfig.CursedChance.Value)
                CursedLink.TryCurse(spawned[UnityEngine.Random.Range(0, spawned.Count)]);
        }
    }

    /// <summary>Optional link to Cursed Valuables (1.2.0+): CursedApi.Curse(GameObject). No reference, found at runtime.</summary>
    internal static class CursedLink
    {
        static bool looked;
        static MethodInfo curse;

        public static void TryCurse(GameObject go)
        {
            if (!looked)
            {
                looked = true;
                foreach (var info in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
                {
                    var type = info.Instance ? info.Instance.GetType().Assembly.GetType("CursedValuables.CursedApi") : null;
                    if (type == null) continue;
                    curse = type.GetMethod("Curse", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(GameObject) }, null);
                    break;
                }
            }
            if (curse == null) return;
            // Wait for the valuable to finish its own setup before the curse is applied.
            SafeManager.Instance.StartCoroutine(Later(go));
        }

        static System.Collections.IEnumerator Later(GameObject go)
        {
            yield return new WaitForSeconds(1.5f);
            if (!go) yield break;
            try { curse.Invoke(null, new object[] { go }); }
            catch (Exception e) { Plugin.Log.LogWarning("Cursed Valuables link failed: " + e.Message); }
        }
    }
}
