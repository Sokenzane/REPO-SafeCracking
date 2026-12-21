# Safe Cracking — design (draft 1, 2026-12-21)

R.E.P.O. mod by Sokenzane. GUID `Sokenzane.SafeCracking`, namespace `SafeCracking`, Photon event **164**,
dev key **Home** (F6–F11 are taken), DevHubEntry for the F9 hub.

Validated by Sokenzane on 2026-12-21: brief as proposed, plus a monster that appears *in the area* (never right
next to the players) and is drawn to the safe by the CLONK. 3D model by Astra (OpenAI GPT-6.3 Astra),
code by Claude.

## 1. Safes in the level
- 1 to 2 safes per level (`Safes.Min` 1, `Safes.Max` 2). Levels only: not the shop, lobby, truck or arena.
- The host picks spots from empty valuable volumes (Medium and bigger), at least 20 m from the truck,
  at least 15 m apart, with floor under them and room in front. Back to the nearest wall, door facing the room.
- Solid (box colliders), not grabbable, carves the navmesh so monsters walk around it.

## 2. Cracking
- Look at the dial within 1.6 m and hold **E** for half a second: you crouch on the dial.
- While cracking: you can't walk, the camera is locked on the dial and zooms in, the screen edges go dark
  (you see much less around you; your team has to keep watch).
- **Mouse left/right turns the dial** (0–99). Each number makes a soft tick.
- When the dial passes over the right number for the current step, it makes a different, heavier click
  (plus a small brass glint on the index mark, `Cracking.VisualCue`, on by default).
- **Left click** tries the number under the index. Right number: the bolt drops (thunk), go to the next one.
  Wrong number: **CLONK** (see 3), progress goes back to zero.
- 3 numbers by default (`Cracking.Digits` 3 or 4). Tolerance ±1 on 3 digits, exact on 4.
- Spinning the dial fast rattles: a small noise that nearby monsters can hear (`Noise.RattleRadius` 6 m).
- Each tick also makes a small noise (`Noise.ClickRadius`, default 3 m, 0 = off).
- Leave with E, Escape, or by taking damage. Found numbers stay on the safe: a teammate can take over.
- Two players can't crack the same safe at once.

## 3. The CLONK and the monster
- A wrong number makes a loud CLONK heard by everyone around (3D sound), and every monster within
  `Noise.ClonkRadius` (25 m) comes to investigate.
- On top of that, a monster **appears in the area** (`Monster.SummonOnMistake`, on):
  - It uses a monster of the level that is currently despawned, spawned the game's normal way at a
    level point at least `Monster.MinDistance` (18 m) from every player and at most `Monster.MaxDistance`
    (35 m). It never pops up next to the players.
  - Once it is up, it is sent to investigate the safe (it walks there; it is not told where the players are).
  - If every monster is already out, the nearest one that is farther than MinDistance is sent instead.
  - `Monster.Cooldown` (45 s) per safe between two summons, so a bad streak doesn't empty the map.

## 4. Loot
- Door swings open. 2 to 3 valuables (`Loot.Min`/`Loot.Max`) taken from the level's Medium/Big/Wide
  pools, value × `Loot.ValueMultiplier` (1.5), placed in front of the safe. Heavy ones need two people.
- With Cursed Valuables (1.2.0+): `Loot.CursedChance` 25 % that one item is cursed (via its public API).
- With Taxman Contracts (next version): a "Crack a safe" contract, using SafeCracking's public API.

## 5. Traps
- `Traps.Chance` 15 %, rolled by the host when the safe opens. Loot still drops. One of:
  - **Alarm**: red light + siren for 8 s, monsters within 40 m investigate, plus a summon (same rules as 3).
  - **Gas**: green cloud 3 m around the door for 6 s, small damage per second to players inside.
  - **Wake-up**: a monster summon, same distance rules as 3.

## 6. Network
- Host decides everything (placement, combination, traps, loot, summons). Snapshot "SCS" to clients
  (safes, state, digits found, who is cracking). Client actions "SCA" (start, stop, try number, rattle).
  Dial angle "SCD" at 10 Hz so others see it turn. Everyone needs the mod.

## 7. Config sections
General (Enabled) · Safes (Min, Max) · Cracking (Digits, VisualCue, HoldTime) · Noise (ClickRadius,
RattleRadius, ClonkRadius) · Monster (SummonOnMistake, MinDistance, MaxDistance, Cooldown) · Loot (Min, Max,
ValueMultiplier, CursedChance) · Traps (Chance, Alarm, Gas, WakeUp) · Dev (DevMenuEnabled, DevMenuKey).

## 8. Dev menu (Home)
Spawn a safe in front of me · Open nearest safe · Show combination · Force trap next open ·
Summon a monster now (test distances) · Reset safe.
