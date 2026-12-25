using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace SafeCracking
{
    /// <summary>
    /// Picks where safes go: empty valuable spots (Medium and bigger) away from the truck, with floor under
    /// them, a wall behind and room in front, then backs the safe against the wall.
    /// </summary>
    internal static class Placement
    {
        internal static readonly Vector3 Half = new Vector3(.42f, .5f, .4f);
        static int Solid => LayerMask.GetMask("Default");
        static int Blocking => Solid | SemiFunc.LayerMaskGetPhysGrabObject().value | LayerMask.GetMask("Player", "Enemy", "PhysGrabObject", "StaticGrabObject");

        public static List<(Vector3 pos, float yaw)> Find(int want)
        {
            var result = new List<(Vector3, float)>();
            var truck = LevelGenerator.Instance.LevelPathTruck ? LevelGenerator.Instance.LevelPathTruck.transform.position : Vector3.zero;
            var candidates = new List<Vector3>();
            foreach (var v in Object.FindObjectsByType<ValuableVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (v && v.VolumeType >= ValuableVolume.Type.Medium) candidates.Add(v.transform.position);
            // Path points as a backup (room middles), pushed to the side later by the wall search.
            foreach (var p in LevelGenerator.Instance.LevelPathPoints)
                if (p && !p.inStartRoom && !(p.Room && p.Room.Truck)) candidates.Add(p.transform.position);
            Doors.Find();
            candidates = candidates.OrderBy(_ => Random.value).ToList();
            foreach (var c in candidates)
            {
                if (result.Count >= want) break;
                if (truck != Vector3.zero && Vector3.Distance(c, truck) < 20f) continue;
                if (result.Any(r => Vector3.Distance(r.Item1, c) < 15f)) continue;
                if (Try(c, out var pos, out var yaw)) result.Add((pos, yaw));
            }
            return result;
        }

        /// <summary>Finds floor near <paramref name="near"/>, faces the open side and backs onto a wall.</summary>
        public static bool Try(Vector3 near, out Vector3 pos, out float yaw, bool needWall = true)
        {
            pos = default; yaw = 0;
            if (!Physics.Raycast(near + Vector3.up * .6f, Vector3.down, out var floor, 2.5f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (floor.normal.y < .9f) return false;
            Vector3 origin = floor.point + Vector3.up * .5f;
            float bestFree = 0, bestYaw = 0;
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                float free = Physics.Raycast(origin, dir, out var h, 4f, Solid, QueryTriggerInteraction.Ignore) ? h.distance : 4f;
                if (free > bestFree) { bestFree = free; bestYaw = a; }
            }
            if (bestFree < 1.8f) return false;
            // Snap the facing to the wall behind when there is one.
            var back = Quaternion.Euler(0, bestYaw, 0) * Vector3.back;
            Vector3 spot = floor.point;
            if (Physics.Raycast(origin, back, out var wall, 2.2f, Solid, QueryTriggerInteraction.Ignore) && Mathf.Abs(wall.normal.y) < .3f)
            {
                var n = Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
                bestYaw = Quaternion.LookRotation(n).eulerAngles.y;
                spot = wall.point + n * (Half.z + .06f);
                spot.y = floor.point.y;
            }
            else if (needWall) return false;
            var rot = Quaternion.Euler(0, bestYaw, 0);
            if (Physics.CheckBox(spot + Vector3.up * (Half.y + .06f), Half, rot, Blocking, QueryTriggerInteraction.Ignore)) return false;
            if (Doors.Hit(spot, rot, Half)) return false;
            // Floor under all four feet.
            foreach (var c in new[] { new Vector3(-.35f, 0, -.32f), new Vector3(.35f, 0, -.32f), new Vector3(-.35f, 0, .32f), new Vector3(.35f, 0, .32f) })
                if (!Physics.Raycast(spot + rot * c + Vector3.up * .3f, Vector3.down, .6f, Solid, QueryTriggerInteraction.Ignore)) return false;
            // Players can stand in front of the dial, and the loot has somewhere to land.
            var front = spot + rot * Vector3.forward * 1.1f;
            if (!NavMesh.SamplePosition(front, out var nav, 1f, NavMesh.AllAreas)) return false;
            if (Physics.CheckBox(front + Vector3.up * .6f, new Vector3(.4f, .45f, .4f), rot, Solid, QueryTriggerInteraction.Ignore)) return false;
            pos = spot;
            yaw = bestYaw;
            return true;
        }

        /// <summary>Where the player looks from: their body, or the camera (ghost, spectator) once they are dead,
        /// because the avatar stays where it died.</summary>
        internal static Vector3 Viewer(PlayerAvatar me) =>
            (me.isDisabled || me.deadSet) && Camera.main ? Camera.main.transform.position : me.transform.position;

        /// <summary>Dev: on the floor in front of the player's view, never behind a wall or on another safe.</summary>
        public static bool InFrontOf(PlayerAvatar me, out Vector3 pos, out float yaw)
        {
            pos = default; yaw = 0;
            var cam = Camera.main ? Camera.main.transform : me.transform;
            var flat = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            if (flat.sqrMagnitude < .001f) flat = Vector3.ProjectOnPlane(cam.up, Vector3.up);
            flat.Normalize();
            if (!Physics.Raycast(Viewer(me) + Vector3.up * .3f, Vector3.down, out var ground, 5f, Solid, QueryTriggerInteraction.Ignore)) return false;
            Doors.Find();
            var turns = new[] { 0f, 30f, -30f, 60f, -60f };
            foreach (bool strict in new[] { true, false })
                foreach (float distance in new[] { 1.8f, 2.8f })
                    foreach (float turn in turns)
                    {
                        var dir = Quaternion.Euler(0, turn, 0) * flat;
                        if (Physics.Raycast(ground.point + Vector3.up * .8f, dir, distance, Solid, QueryTriggerInteraction.Ignore)) continue;
                        var near = ground.point + dir * distance;
                        if (strict)
                        {
                            if (Try(near, out pos, out yaw, false)) return true;
                            continue;
                        }
                        if (!Physics.Raycast(near + Vector3.up, Vector3.down, out var floor, 3f, Solid, QueryTriggerInteraction.Ignore)) continue;
                        if (SafeManager.Instance.Safes.Any(x => Vector3.Distance(x.Pos, floor.point) < 1.2f)) continue;
                        pos = floor.point;
                        yaw = Quaternion.LookRotation(-dir).eulerAngles.y;
                        return true;
                    }
            return false;
        }
    }
}
