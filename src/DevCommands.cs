using System;
using System.Collections.Generic;
using static SafeCracking.DevCommand;

namespace SafeCracking
{
    // The same commands, for the Dev Menu's F9 window.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Level() => !SafeManager.Host ? Lang.T("Host only.", "Hôte seulement.")
                : !SafeManager.InLevel || SafeManager.Instance == null || !PlayerAvatar.instance ? Lang.T("Only inside a level.", "Seulement dans un niveau.") : null;
            string Safe() => Level() ?? (SafeManager.Instance.Safes.Count == 0 ? Lang.T("No safe in this level.", "Aucun coffre dans ce niveau.") : null);
            Dictionary<string, object> Line(string id, string category, int row, string en, string fr, Func<string> blocked, Func<string> value = null, Action<int> change = null) =>
                Make(id, category, () => Lang.T(en, fr), () => status = Run(row), value, change, null, blocked);

            yield return Line("go", Moves, 7, "Teleport to the nearest safe", "Me téléporter au coffre le plus proche", Safe);
            yield return Line("summon", Monsters, 4, "Summon a monster for the nearest safe", "Invoquer un monstre pour le coffre", Safe);
            yield return Line("spawn", Items, 0, "Spawn a safe in front of me", "Faire apparaître un coffre devant moi", Level);
            yield return Line("open", Actions, 1, "Open the nearest safe", "Ouvrir le coffre le plus proche", Safe);
            yield return Line("trap", Actions, 3, "Trap its next opening", "Piéger sa prochaine ouverture", Safe, () => TrapNames[trap], step => trap = (trap - 1 + step + 3) % 3 + 1);
            yield return Line("reset", Settings, 5, "Reset the safe (new combination)", "Réinitialiser le coffre (nouvelle combinaison)", Safe);
            yield return Line("reroll", Draws, 6, "Re-roll this level's safes", "Refaire le tirage des coffres du niveau", Level);
            yield return Line("combo", Display, 2, "Show the combination", "Afficher la combinaison", Safe);
        }

        internal IEnumerable<string> Info()
        {
            if (!SafeManager.InLevel || SafeManager.Instance == null) yield break;
            int open = 0;
            foreach (var s in SafeManager.Instance.Safes) if (s.Open) open++;
            yield return Lang.T($"Safes in this level: {SafeManager.Instance.Safes.Count}, open: {open}", $"Coffres dans ce niveau : {SafeManager.Instance.Safes.Count}, ouverts : {open}");
        }
    }
}
