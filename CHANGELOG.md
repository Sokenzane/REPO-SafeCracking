# Changelog

## 1.1.3

- Safes no longer stand where a door swings, on either side of it.
- With [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0, the test commands are lines of its **F9** menu. Without it, the mod's own test menu works as before.

## 1.1.2

- New first line and introduction on the mod page. The mod itself is the same as 1.1.1.

## 1.1.1

- New on-screen texts: the game's own font, no more boxes, and your real key in yellow.
- Holding the key fills a ring around the crosshair.
- While you turn the dial you see the number, one square per number to find, and which way to turn. The controls go away after your first try.
- No network change: plays with 1.1.0.

## 1.1.0

- Each number of the combination has its own direction: right, then left, then right (left again for a 4th number). An arrow on screen shows which way to turn. Turning the wrong way gives no click, and trying a number after turning the wrong way is a CLONK. Setting: AlternateDirections (on by default).
- Taking too long makes noise. After 45 seconds on the same safe its lock groans every 6 seconds, and monsters nearby hear it. After 25 seconds of groaning a monster is brought into the area (never right next to the players) and sent to the safe. A bar under the dial shows the time left. Settings: TooLongAfter, GroanRadius, GroanEvery, SummonWhenTooLong, TooLongSummonAfter.
- The test menu shows the direction of each number with the combination.
- Every player needs 1.1.0: older versions can't talk to it.

## 1.0.2

- Test menu: when you are dead, safes now appear in front of your ghost or camera instead of next to your body.
- Test menu: "Open the nearest safe" skips safes that are already open, and new safes no longer pile up on the same spot.

## 1.0.1

- The test menu has the same look as the other Sokenzane mods: same place, same layout, only the accent colour changes. Values and ON / OFF states line up on the right, and the panel scales with the screen height.
- The test menu lists the last commands used, across all the Sokenzane test menus.

## 1.0.0
- First release: 1 to 2 safes per level, a 3- or 4-number dial, the CLONK that brings a monster into the area, 2 to 3 valuables per safe, three traps (alarm, gas, wake-up), host test menu on Home.
- English and French texts: `Language` setting (Auto, English, French) in "1. General", Auto follows the game's language.
- In French, the option names in REPOConfig and the option descriptions in the config file are translated too.
- Loot grows with the run: on level 1 a safe holds medium valuables worth about a third of their full price, capped at $4K in total. Value climbs every level (full value from level 10), big valuables show up from level 4 and the cap rises by $3K per level. New `6. Loot` settings: StartPercent, FullValueLevel, BigFromLevel, MaxTotalK, MaxTotalPerLevelK.
