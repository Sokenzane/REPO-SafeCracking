using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SafeCracking
{
    /// <summary>Host test menu (default key Home, also listed in the Sokenzane Dev Hub on F9).</summary>
    internal sealed class DevMenu : MonoBehaviour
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
            "Piéger sa prochaine ouverture   <  " + TrapNames[trap] + "  >", "Invoquer un monstre pour lui", "Le réinitialiser (verrou, nouvelle combinaison)",
            "Refaire le tirage des coffres du niveau", "Me téléporter au coffre le plus proche",
        } : new[]
        {
            "Spawn a safe in front of me", "Open the nearest safe", "Show its combination",
            "Trap its next opening   <  " + TrapNames[trap] + "  >", "Summon a monster for it", "Reset it (lock, new combination)",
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
                try { status = Run(index); }
                catch (System.Exception e) { status = "Failed, see the log."; Plugin.Log.LogError(e); }
            }
        }

        string Run(int i)
        {
            var m = SafeManager.Instance;
            var me = PlayerAvatar.instance;
            if (!SafeManager.InLevel || m == null || !me) return Lang.T("Only inside a level.", "Seulement dans un niveau.");
            var s = m.Safes.OrderBy(x => Vector3.Distance(x.Pos, me.transform.position)).FirstOrDefault();
            switch (i)
            {
                case 0:
                    if (!Placement.InFrontOf(me, out var pos, out var yaw)) return Lang.T("No floor in front of you.", "Pas de sol devant toi.");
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
                case 1: m.OpenSafe(s); return Lang.T("Safe " + s.Id + " opened.", "Coffre " + s.Id + " ouvert.");
                case 2: return Lang.T("Safe ", "Coffre ") + s.Id + " :  " + string.Join(" - ", s.Combo.Select(c => c.ToString("00"))) + Lang.T("   (found ", "   (trouvés : ") + s.Found + ")";
                case 3: s.ForcedTrap = (Effect)trap; return Lang.T(TrapNames[trap] + " on safe " + s.Id + "'s next opening.", TrapNames[trap] + " à la prochaine ouverture du coffre " + s.Id + ".");
                case 4: return m.DebugSummon();
                case 5:
                    s.Open = false; s.LootDone = false; s.Found = 0; s.Cracker = 0; s.Combo = SafeManager.NewCombo(); s.Effect = Effect.None;
                    m.MarkDirty();
                    return Lang.T("Safe " + s.Id + " locked again.", "Coffre " + s.Id + " reverrouillé.");
                case 7:
                    var to = s.Pos + s.Forward * 1.3f + Vector3.up * .2f;
                    me.transform.position = to;
                    if (PlayerController.instance) PlayerController.instance.transform.position = to;
                    return Lang.T("Moved next to safe " + s.Id + ".", "Déplacé à côté du coffre " + s.Id + ".");
            }
            return "";
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            var rows = Rows;
            float x = Screen.width - 384, h = 120 + rows.Length * 27;
            Cracking.Panel(x, 68, 365, h);
            Cracking.Label(x + 14, 76, 336, 26, Lang.T("SAFE CRACKING    /    HOST", "SAFE CRACKING    /    HÔTE"), 15, new Color(1f, .8f, .42f), true);
            for (int i = 0; i < rows.Length; i++)
                Cracking.Label(x + 14, 110 + i * 27, 336, 25, (i == index ? ">  " : "    ") + rows[i], 14, i == index ? new Color(1f, .8f, .42f) : Color.white, true);
            Cracking.Label(x + 14, 68 + h - 58, 336, 24, Lang.T("Arrows to select, Enter to run", "Flèches pour choisir, Entrée pour lancer"), 13, Color.gray, true);
            Cracking.Label(x + 14, 68 + h - 32, 336, 24, status, 13, Color.cyan, true);
        }
    }
}
