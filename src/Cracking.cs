using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SafeCracking
{
    /// <summary>The local player's side: the look prompt, hold E, then turning the dial and trying numbers.</summary>
    internal sealed class Cracking : MonoBehaviour
    {
        internal static Cracking Instance;
        enum Mode { Idle, Waiting, Active }

        Mode mode;
        Safe looked, safe;
        float hold, waitUntil, enteredAt, lockUntil, noiseAt, dialSendAt, speed, flashUntil;
        bool triedWrongWay, knowsKeys;
        float flashAt = -10, foundAt = -10;
        readonly Hud hud = new Hud();
        int lastHealth, lastNumber, way;   // way: last turn, 1 right (clockwise), 2 left, 0 not turned yet
        float reading;
        string flash = "";
        Color flashColor;
        Texture2D vignette;

        static readonly List<InputKey> Allowed = new List<InputKey>
            { InputKey.Interact, InputKey.Menu, InputKey.Back, InputKey.Chat, InputKey.ChatConfirm, InputKey.ChatDelete, InputKey.PushToTalk, InputKey.ToggleMute };

        void Awake() => Instance = this;

        void Update()
        {
            try { Step(); }
            catch (System.Exception e) { SafeManager.Instance?.Error(e); }
        }

        SafeManager M => SafeManager.Instance;

        void Step()
        {
            var me = PlayerAvatar.instance;
            if (!SafeManager.InLevel || M == null || M.Safes.Count == 0 || !me || me.deadSet)
            {
                if (mode != Mode.Idle) Leave(false);
                looked = null;
                return;
            }
            if (mode == Mode.Active) { Active(me); return; }
            looked = Look();
            if (mode == Mode.Waiting)
            {
                if (safe != null && M.Safes.Contains(safe) && safe.Cracker == Net.Local) Enter(safe, me);
                else if (Time.time > waitUntil) { mode = Mode.Idle; safe = null; Flash(Lang.T("Someone else is on it.", "Quelqu'un d'autre s'en occupe."), Hud.Ink); }
                return;
            }
            if (looked == null || looked.Open || Busy(looked) || !SemiFunc.NoTextInputsActive() || Menu()) { hold = 0; return; }
            if (SemiFunc.InputHold(InputKey.Interact))
            {
                hold += Time.deltaTime;
                if (hold >= ModConfig.HoldTime.Value)
                {
                    hold = 0;
                    M.Request(looked, Act.Start, 0);
                    if (SafeManager.Host && looked.Cracker == Net.Local) Enter(looked, me);
                    else { mode = Mode.Waiting; safe = looked; waitUntil = Time.time + 2f; }
                }
            }
            else hold = 0;
        }

        static bool Menu() => MenuManager.instance && MenuManager.instance.currentMenuPage;
        static bool Busy(Safe s) => s.Cracker != 0 && s.Cracker != Net.Local;

        Safe Look()
        {
            var cam = Camera.main;
            if (!cam) return null;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 2.2f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore)) return null;
            var tag = hit.collider.GetComponentInParent<SafeTag>();
            if (!tag) return null;
            var s = M.Find(tag.Id);
            if (s == null || s.View == null) return null;
            return Vector3.Distance(cam.transform.position, s.View.DialPos) <= 1.9f ? s : null;
        }

        void Enter(Safe s, PlayerAvatar me)
        {
            safe = s;
            mode = Mode.Active;
            enteredAt = Time.time;
            lastHealth = me.playerHealth ? me.playerHealth.health : 0;
            reading = s.View.Reading;
            lastNumber = Mathf.RoundToInt(reading) % 100;
            way = 0;
            knowsKeys = false;
            s.View.LocalControl = true;
        }

        void Leave(bool tell)
        {
            if (safe != null)
            {
                if (tell && SafeManager.InLevel) M.Request(safe, Act.Stop, 0);
                if (safe.View != null) safe.View.LocalControl = false;
            }
            safe = null;
            mode = Mode.Idle;
            hold = 0;
        }

        void Active(PlayerAvatar me)
        {
            var s = safe;
            if (s == null || s.View == null || !M.Safes.Contains(s) || s.Open || (s.Cracker != Net.Local && Time.time - enteredAt > 1f)) { Leave(false); return; }
            int hp = me.playerHealth ? me.playerHealth.health : 0;
            bool hurt = hp < lastHealth;
            lastHealth = hp;
            bool quit = Time.time - enteredAt > .4f && SemiFunc.NoTextInputsActive() && SemiFunc.InputDown(InputKey.Interact);
            if (hurt || quit || Menu() || me.isDisabled || Vector3.Distance(me.transform.position, s.Pos) > 3f || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                if (hurt) Flash(Lang.T("Ouch! You let go of the dial.", "Aïe ! Tu as lâché le cadran."), Hud.Low);
                Leave(true);
                return;
            }

            // Hold still, look at the dial, zoom in.
            InputManager.instance.DisableControlsExcept(.15f, Allowed);
            InputManager.instance.DisableAiming(.15f);
            if (CameraAim.Instance) CameraAim.Instance.AimTargetSet(s.View.DialPos, .2f, 4f, gameObject, 95);
            if (CameraZoom.Instance) CameraZoom.Instance.OverrideZoomSet(38f, .2f, 2f, 2f, gameObject, 95);
            if (PlayerController.instance) PlayerController.instance.CrouchOverride(.2f);

            // Turn the dial. Mouse right turns it clockwise, so the number under the mark goes down.
            float dx = 0;
            if (Mouse.current != null) dx = Mouse.current.delta.ReadValue().x;
            if (Gamepad.current != null) dx += Gamepad.current.rightStick.ReadValue().x * 420f * Time.deltaTime;
            float step = -dx * .06f * ModConfig.DialSensitivity.Value;
            float before = reading;
            reading = Mathf.Repeat(reading + step, 100f);
            speed = Mathf.Lerp(speed, Mathf.Abs(step) / Mathf.Max(Time.deltaTime, .001f), Time.deltaTime * 10f);
            int now = Mathf.RoundToInt(reading) % 100;
            bool ticked = now != lastNumber;
            if (ticked)
            {
                int dir = step > 0 ? 1 : -1;
                way = dir > 0 ? 2 : 1;            // reading goes down when turning right
                bool rightWay = !s.Alternate || (way == 1) == s.WantRight;
                int span = Mathf.Abs(((now - lastNumber) * dir % 100 + 100) % 100);
                if (rightWay)
                    for (int j = 1; j <= Mathf.Min(span, 50); j++)
                        if (((lastNumber + dir * j) % 100 + 100) % 100 == s.Target) { s.View.Click(); break; }
                lastNumber = now;
            }
            s.View.SetDial(reading, ticked);
            if (Time.time >= dialSendAt && !Mathf.Approximately(before, reading)) { dialSendAt = Time.time + .1f; Net.Dial(M.Level, s.Id, reading); }

            // Noise: fast spins rattle, ticks are quiet.
            if (Time.time >= noiseAt)
            {
                if (speed > 45f && ModConfig.RattleRadius.Value > 0) { M.Request(s, Act.Noise, Mathf.RoundToInt(ModConfig.RattleRadius.Value * 10)); noiseAt = Time.time + 1.5f; }
                else if (ticked && ModConfig.ClickRadius.Value > 0) { M.Request(s, Act.Noise, Mathf.RoundToInt(ModConfig.ClickRadius.Value * 10)); noiseAt = Time.time + 2f; }
            }

            // Try the number under the mark.
            bool tryIt = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                         (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (tryIt && Time.time >= lockUntil)
            {
                lockUntil = Time.time + .6f;
                knowsKeys = true;
                triedWrongWay = s.Alternate && (way == 0 || (way == 1) != s.WantRight);
                M.Request(s, Act.Try, now + 100 * way);
            }
        }

        internal void OnCue(Safe s, Cue cue)
        {
            if (s != safe || mode != Mode.Active) return;
            if (cue == Cue.Bolt) { Flash(Lang.T("Got one", "Un de trouvé"), Hud.Good); foundAt = Time.unscaledTime; }
            if (cue == Cue.Groan) Flash(Lang.T("The old lock groans. Hurry up.", "La vieille serrure grince. Dépêche-toi."), Hud.Low);
            if (cue == Cue.Clonk)
                Flash(triedWrongWay ? Lang.T("CLONK. Wrong way! Something heard that.", "CLONK. Mauvais sens ! Quelque chose a entendu.")
                                    : Lang.T("CLONK. Something heard that.", "CLONK. Quelque chose a entendu."), Hud.Low);
        }

        void Flash(string text, Color c) { flash = text; flashColor = c; flashUntil = Time.time + 2.2f; flashAt = Time.unscaledTime; }

        // ---------- HUD ----------

        void LateUpdate()
        {
            bool aiming = mode == Mode.Idle && looked != null && !looked.Open;
            bool flashing = Time.time < flashUntil && flash != "";
            if ((mode != Mode.Active || safe == null) && !aiming && !flashing || Hud.MenuOpen) { hud.Hide(); return; }
            hud.Begin(transform);
            if (mode == Mode.Active && safe != null) Dial();
            else if (aiming)
            {
                bool busy = Busy(looked);
                hud.Prompt(busy ? Lang.T("Someone is working on this safe", "Quelqu'un travaille sur ce coffre") :
                    Lang.T($"Hold {Hud.Interact} to crack the safe", $"Maintiens {Hud.Interact} pour forcer le coffre"));
                if (!busy) hud.Ring(hold / Mathf.Max(.01f, ModConfig.HoldTime.Value));
            }
            if (flashing)
                hud.Text(flash, 0, mode == Mode.Active ? -214 : aiming ? Hud.Second : Hud.First, Hud.Main, flashColor, Hud.Side.Center, 1 + .18f * Hud.Pop(flashAt));
            hud.End();
        }

        /// <summary>While turning: the number under the mark, what is found, which way to turn, and how long the lock still holds.</summary>
        void Dial()
        {
            if (!vignette) vignette = MakeVignette();
            hud.Veil(Color.white, vignette);
            hud.Text((Mathf.RoundToInt(reading) % 100).ToString("00"), 0, -262, 64, Hud.Ink);

            const float mark = 10, gap = 10;
            float left = -(safe.Digits * (mark + gap) - gap) / 2;
            for (int i = 0; i < safe.Digits; i++)
            {
                bool found = i < safe.Found, next = i == safe.Found;
                float size = mark + (i == safe.Found - 1 ? 6 * Hud.Pop(foundAt) : 0);
                var color = found ? Hud.Good : next ? Hud.Yellow : new Color(Hud.Ink.r, Hud.Ink.g, Hud.Ink.b, .35f);
                float x = left + i * (mark + gap) + (mark - size) / 2;
                hud.Box(x - 1, -304, size + 2, size + 2, Hud.Track);
                hud.Box(x, -304, size, size, color);
            }

            if (safe.Found < safe.Digits)
            {
                bool right = safe.WantRight, wrong = safe.Alternate && way != 0 && (way == 1) != right;
                string turn = !safe.Alternate ? Lang.T("Turn either way", "Tourne dans un sens ou l'autre") :
                    right ? Lang.T("Turn right", "Tourne à droite") : Lang.T("Turn left", "Tourne à gauche");
                if (wrong) turn = right ? Lang.T("Wrong way, turn right", "Mauvais sens, tourne à droite") : Lang.T("Wrong way, turn left", "Mauvais sens, tourne à gauche");
                hud.Text(turn, 0, -334, Hud.Main, wrong ? Hud.Low : Hud.Ink);
            }

            float y = -364;
            if (!knowsKeys)
            {
                hud.Text(Lang.T($"{Hud.Key("Mouse")} turn    {Hud.Key("Left click")} try the number    {Hud.Interact} let go",
                    $"{Hud.Key("Souris")} tourner    {Hud.Key("Clic gauche")} essayer    {Hud.Interact} lâcher"), 0, y, Hud.Note, Hud.Ink);
                y -= 28;
            }
            if (safe.Strain <= .5f) return;
            // How long the lock still holds before it groans, then before a monster comes.
            bool late = safe.Strain >= 1;
            var tone = late ? Hud.Low : Hud.Ink;
            if (late && Mathf.Repeat(Time.unscaledTime, .5f) < .2f) tone.a = .45f;
            hud.Bar(y, late ? safe.Strain - 1 : Mathf.InverseLerp(.5f, 1, safe.Strain), tone);
            hud.Text(late ? Lang.T("Too long, the safe is making noise", "Trop long, le coffre fait du bruit") : Lang.T("The lock is getting tired", "La serrure fatigue"),
                0, y - 18, Hud.Note, tone);
        }

        static Texture2D MakeVignette()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, 1.05f, d));
                    px[y * n + x] = new Color32(0, 0, 0, (byte)(a * 245));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
