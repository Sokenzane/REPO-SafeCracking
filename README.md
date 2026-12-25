<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-SafeCracking/main/icon.png" alt="" width="160">
</p>

# Safe Cracking

**Adds old safes to crack by ear. Miss a number and the CLONK brings the monsters.**

Every level has one or two cast-iron safes. Crouch on the dial, turn it with the mouse and listen for the click on the right number. After a CLONK, monsters nearby come to look, and one more shows up somewhere in the area and heads for the noise.

Every player needs the mod. The host's settings are used.

## How to crack a safe

1. Look at the dial and hold **E** for half a second. You crouch on it, the camera locks on the dial and the edges of the screen go dark. You can't see much around you, so have someone keep watch.
2. Move the **mouse left and right** to turn the dial (0 to 99). Every number ticks. Each number has its own direction: turn **right** for the first, **left** for the second, **right** for the third (the screen tells you which way). Turning the right way, the dial makes a heavier click on the right number and a small brass glint flashes on the mark. Turning the wrong way, there is no click.
3. **Left click** to try the number under the mark. Right number: a bolt drops and you go on to the next one. Wrong number, or a number tried after turning the wrong way: CLONK, and you start again from the first number.
4. Three numbers by default (one number of slack either way). Four numbers if the host picks the harder setting (exact).
5. **E** lets go. The numbers you found stay on the safe, so a teammate can take over. Getting hurt also makes you let go.

Spinning the dial fast rattles it, and monsters a few metres away can hear that. Don't take too long either: after 45 seconds on the same safe, the old lock starts to groan every few seconds, and 25 seconds later a monster comes for it.

## Noise, loot and traps

A wrong number calls every monster within 25 m, plus one more. So does taking too long. A safe holds 2 to 3 valuables, worth more as the run goes on, and about 15% of safes are trapped.

<details>
<summary>The CLONK: who hears it and who comes</summary>

A wrong number is loud. Every monster within 25 m comes to investigate. On top of that, a monster that was not on the map yet is brought in at least 18 m from every player (never right next to you) and walks to the safe. If every monster is already out, the closest one that is far enough away is sent instead. One summon per safe every 45 seconds at most.

</details>

<details>
<summary>Taking too long: the groaning lock</summary>

After 45 seconds of work on one safe, its lock groans every 6 seconds. Monsters within about 12 m hear it, and the range grows the longer it lasts; a bar under the dial shows how long you have left. After 25 seconds of groaning, a monster is brought into the area and sent to the safe, with the same rules as the CLONK (at least 18 m from every player, 45 seconds between two summons). The time goes back down at half speed while nobody is on the safe, so handing over to a teammate doesn't reset it.

</details>

<details>
<summary>What's inside, and the three traps</summary>

2 to 3 valuables. The loot grows with the run, so the first level doesn't hand you a fortune: on level 1 a safe holds medium valuables worth about a third of their full price, and $4K at most in total. The value climbs every level until it reaches 1.5 times a normal valuable on level 10, big valuables (most need two people to carry) show up from level 4, and the cap rises by $3K per level. With Cursed Valuables 1.2.0 or later installed, one of them can come out cursed (25 % by default).

About 15 % of safes are trapped. The loot still drops, but you also get one of:

- **Alarm**: a siren and a red light for 8 seconds. Monsters up to 40 m away come to look, and one more shows up in the area.
- **Gas**: a green cloud in front of the door for 6 seconds. It hurts while you stand in it.
- **Wake-up**: a monster appears in the area (same distance rule as the CLONK).

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx and REPOLib. By hand, copy `SafeCracking.dll` into `BepInEx/plugins/`.

## Configuration

All settings are in the BepInEx config (REPOConfig shows them in game).

<details>
<summary>All settings</summary>

| Section | Settings |
|---|---|
| General | Enabled, Volume |
| Safes | Min, Max per level |
| Cracking | Digits (3 or 4), AlternateDirections, VisualCue, HoldTime, DialSensitivity |
| Noise | ClickRadius, RattleRadius, ClonkRadius, TooLongAfter, GroanRadius, GroanEvery |
| Monster | SummonOnMistake, SummonWhenTooLong, TooLongSummonAfter, MinDistance, MaxDistance, Cooldown |
| Loot | Min, Max, ValueMultiplier, StartPercent, FullValueLevel, BigFromLevel, MaxTotalK, MaxTotalPerLevelK, CursedChance |
| Traps | Chance, Alarm, Gas, WakeUp |
| Dev | DevMenuEnabled, DevMenuKey (Home) |

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over.

</details>

<details>
<summary>Host test menu (off by default)</summary>

The host test menu (Home, or through the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**)) can spawn a safe in front of you, open it, show its combination (with the direction of each number), trap its next opening, summon a monster and re-roll the level's safes.

</details>

<details>
<summary>For other mods</summary>

`SafeCracking.SafeCrackingApi` has `IsEnabled()`, `SafeCount()` and `OpenedCount()` for the current level (host side).

</details>

## AI disclosure

This mod was made with generative AI. The code and texts were written by Anthropic's Claude. The 3D model of the safe was made by OpenAI GPT-6.3 Astra. Sokenzane designed, directed and tested it.

## Source and license

Source code: [github.com/Sokenzane/REPO-SafeCracking](https://github.com/Sokenzane/REPO-SafeCracking). MIT license. Made by Sokenzane.
