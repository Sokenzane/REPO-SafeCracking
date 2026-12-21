# Safe Cracking — development notes

## Build
- `scripts\build.ps1` builds against the game's DLLs (`REPOManagedDir`) and the Taxman Dev profile's BepInEx core,
  then installs `BepInEx\plugins\Sokenzane-SafeCracking\` in that profile and keeps `mods.yml` in sync
  (backup `mods.yml.bak-safe`). `scripts\package.ps1` writes `dist\SafeCracking-<version>.zip`.
- In a Linux container: `dotnet build -c Release -p:REPOManagedDir=<dir> -p:BepInExCoreDir=<dir>` with the same DLLs.

## Files
- `Plugin.cs` config (sections 1–8). `SafeManager.cs` level lifecycle, host rules, Photon event 164.
  `Summon.cs` the monster after a CLONK. `Placement.cs` where safes go. `Loot.cs` valuables + Cursed Valuables link.
  `Cracking.cs` local player (prompt, hold E, dial, HUD). `SafeView.cs` model, colliders, lights, sounds, gas.
  `SafeModel.cs` loads `assets\safe_mesh.bin.gz` + `safe_atlas.bin.gz` (BMV1/BMA1, embedded) or a primitive stand-in.
  `Sfx.cs` synthesized sounds. `SafeCrackingApi.cs` public API. `DevMenu.cs` + `DevHubEntry.cs`.

## Game hooks used (decompiled Assembly-CSharp)
- Placement: empty `ValuableVolume`s (Medium and up) and `LevelGenerator.LevelPathPoints`, >= 20 m from
  `LevelPathTruck`, floor + wall raycasts on the Default layer, `NavMesh.SamplePosition` in front.
- Noise: `EnemyDirector.SetInvestigate(pos, radius)` (host).
- Summon: a despawned `EnemyParent` gets `firstSpawnPointUsed = true; DespawnedTimer = 0`; its host `Logic()` coroutine
  spawns it and the enemy's spawn state calls `SemiFunc.EnemySpawn` (level point 18–35 m from players).
  If it still lands closer than MinDistance, `Enemy.EnemyTeleported` moves it to a point from
  `SemiFunc.LevelPointsGetPlayerDistance(min, max)`. Then `Enemy.StateInvestigate.Set(safe front)` every 2.5 s
  for up to 40 s unless `Enemy.CheckChase()`.
- Loot: `ValuableDirector.bigValuables / wideValuables / mediumValuables` (PrefabRef), spawned like the director does
  (`PhotonNetwork.InstantiateRoomObject(ResourcePath)`), value through `ValuableObject.dollarValueOverride`
  set before its `DollarValueSet` coroutine runs.
- Cracking input: `InputManager.DisableControlsExcept/DisableAiming`, `CameraAim.AimTargetSet`,
  `CameraZoom.OverrideZoomSet`, `PlayerController.CrouchOverride`; dial from `Mouse.current.delta`.
- Gas: each player calls `PlayerHealth.Hurt(5, true)` on themselves once a second inside the cloud.

## Model conventions (see MODEL.md from Astra)
Unity metres from the floor centre, front +Z. Door pivot (-0.31, 0.50, 0.40), opens to yaw -105.
Dial (0.32, 0.12, 0.05) and Handle (0.48, -0.12, 0.05) relative to the door. Lamp (0.28, 1.02, 0.30).
Dial reading R is shown with local Z rotation R * -3.6 (0 at the top, numbers clockwise from the front).
