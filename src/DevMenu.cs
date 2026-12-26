using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SafeCracking
{
    /// <summary>Host test menu (default key Home, also listed in the Sokenzane Dev Hub on F9).</summary>
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance { get; private set; }
        public bool IsOpen { get; set; }
        int index, trap = 1;
        string status = "";
        void Awake() => Instance = this;

        static string[] TrapNames => Lang.French ? new[] { "", "Alarme", "Gaz", "Réveil" } : new[] { "", "Alarm", "Gas", "Wake-up" };

        string[] Rows => Lang.French ? new[]
        {
            "Faire apparaître un coffre devant moi", "Ouvrir le coffre le plus proche", "Afficher sa combinaison",
            "Piéger sa prochaine ouverture", "Invoquer un monstre pour lui", "Le réinitialiser (verrou, nouvelle combinaison)",
            "Refaire le tirage des coffres du niveau", "Me téléporter au coffre le plus proche",
        } : new[]
        {
            "Spawn a safe in front of me", "Open the nearest safe", "Show its combination",
            "Trap its next opening", "Summon a monster for it", "Reset it (lock, new combination)",
            "Re-roll this level's safes", "Teleport to the nearest safe",
        };

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !ModConfig.DevMenuEnabled.Value || !SafeManager.Host) { IsOpen = false; return; }
            if (kb[KeyChoices.Parse(ModConfig.DevMenuKey.Value, Key.Home)].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            int n = Rows.Length;
            if (kb.upArrowKey.wasPressedThisFrame) index = (index + n - 1) % n;
            if (kb.downArrowKey.wasPressedThisFrame) index = (index + 1) % n;
            if (index == 3 && kb.leftArrowKey.wasPressedThisFrame) trap = trap == 1 ? 3 : trap - 1;
            if (index == 3 && kb.rightArrowKey.wasPressedThisFrame) trap = trap == 3 ? 1 : trap + 1;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                DevPanel.Remember("Safe Cracking", Rows[index] + (index == 3 ? "  " + TrapNames[trap] : ""));
                try { status = Run(index); }
                catch (System.Exception e) { status = Lang.T("Failed, see the log.", "Échec, voir le log."); Plugin.Log.LogError(e); }
            }
        }

        string Run(int i)
        {
            var m = SafeManager.Instance;
            var me = PlayerAvatar.instance;
            if (!SafeManager.InLevel || m == null || !me) return Lang.T("Only inside a level.", "Seulement dans un niveau.");
            var from = Placement.Viewer(me);
            // Rows 1 to 4 act on a locked safe; an open one next to it must not take the command.
            var s = m.Safes.OrderBy(x => i >= 1 && i <= 4 && x.Open).ThenBy(x => Vector3.Distance(x.Pos, from)).FirstOrDefault();
            switch (i)
            {
                case 0:
                    if (m.Safes.Count >= 8) return Lang.T("8 safes at most. Re-roll to clear them.", "8 coffres au maximum. Refais le tirage pour les retirer.");
                    if (!Placement.InFrontOf(me, out var pos, out var yaw)) return Lang.T("No room in front of you.", "Pas de place devant toi.");
                    var added = m.AddSafe(pos, yaw);
                    return Lang.T("Safe " + added.Id + " placed.", "Coffre " + added.Id + " posé.");
                case 6:
                    foreach (var old in m.Safes) old.View?.Dispose();
                    m.Safes.Clear(); m.Placed = false; m.Level = 0;
                    return Lang.T("Re-rolling...", "Nouveau tirage...");
            }
            if (s == null) return Lang.T("No safe in this level.", "Aucun coffre dans ce niveau.");
            switch (i)
            {
                case 1:
                    if (s.Open) return Lang.T("Every safe is already open.", "Tous les coffres sont déjà ouverts.");
                    m.OpenSafe(s);
                    return Lang.T("Safe " + s.Id + " opened.", "Coffre " + s.Id + " ouvert.");
                case 2: return Lang.T("Safe ", "Coffre ") + s.Id + " :  " + string.Join(" - ", s.Combo.Select((c, k) => (s.Alternate ? (Safe.TurnRight(k) ? Lang.T("R ", "D ") : Lang.T("L ", "G ")) : "") + c.ToString("00"))) + Lang.T("   (found ", "   (trouvés : ") + s.Found + ")";
                case 3: s.ForcedTrap = (Effect)trap; return Lang.T(TrapNames[trap] + " on safe " + s.Id + "'s next opening.", TrapNames[trap] + " à la prochaine ouverture du coffre " + s.Id + ".");
                case 4: return m.DebugSummon(s);
                case 5:
                    s.Open = false; s.LootDone = false; s.Found = 0; s.Cracker = 0; s.Combo = SafeManager.NewCombo(); s.Effect = Effect.None; s.WorkTime = 0; s.Strain = 0;
                    m.MarkDirty();
                    return Lang.T("Safe " + s.Id + " locked again.", "Coffre " + s.Id + " reverrouillé.");
                case 7:
                    if (me.deadSet || me.isDisabled) return Lang.T("Not while you are dead.", "Pas pendant que tu es mort.");
                    var to = s.Pos + s.Forward * 1.3f + Vector3.up * .2f;
                    me.transform.position = to;
                    if (PlayerController.instance) PlayerController.instance.transform.position = to;
                    return Lang.T("Moved next to safe " + s.Id + ".", "Déplacé à côté du coffre " + s.Id + ".");
            }
            return "";
        }

        internal static readonly Color Accent = new Color(.62f, .75f, .87f);
        void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            var labels = Rows;
            var rows = new DevPanel.Row[labels.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = i == 3 ? DevPanel.Row.Choice(labels[i], TrapNames[trap]) : labels[i];
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Safe Cracking", Accent, null, rows, index, null, status, null,
                Lang.T($"Up/Down: choose   Left/Right: trap   Enter: run   {key}: close", $"Haut/Bas : choisir   Gauche/Droite : piège   Entrée : lancer   {key} : fermer"));
        }
    }
}
