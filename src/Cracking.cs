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
        bool triedWrongWay;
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
                else if (Time.time > waitUntil) { mode = Mode.Idle; safe = null; Flash(Lang.T("Someone else is on it.", "Quelqu'un d'autre s'en occupe."), Color.white); }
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
                if (hurt) Flash(Lang.T("Ouch! You let go of the dial.", "Aïe ! Tu as lâché le cadran."), new Color(1f, .45f, .35f));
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
                triedWrongWay = s.Alternate && (way == 0 || (way == 1) != s.WantRight);
                M.Request(s, Act.Try, now + 100 * way);
            }
        }

        internal void OnCue(Safe s, Cue cue)
        {
            if (s != safe || mode != Mode.Active) return;
            if (cue == Cue.Bolt) Flash(Lang.T("Got one.", "Un de trouvé."), new Color(1f, .82f, .4f));
            if (cue == Cue.Groan) Flash(Lang.T("The old lock groans. Hurry up.", "La vieille serrure grince. Dépêche-toi."), new Color(1f, .6f, .3f));
            if (cue == Cue.Clonk)
                Flash(triedWrongWay ? Lang.T("CLONK. Wrong way! Something heard that.", "CLONK. Mauvais sens ! Quelque chose a entendu.")
                                    : Lang.T("CLONK. Something heard that.", "CLONK. Quelque chose a entendu."), new Color(1f, .35f, .3f));
        }

        void Flash(string text, Color c) { flash = text; flashColor = c; flashUntil = Time.time + 2.2f; }

        // ---------- HUD ----------

        static readonly Color Gold = new Color(1f, .8f, .42f);

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
            float mid = Screen.width * .5f;
            if (mode == Mode.Active && safe != null)
            {
                if (!vignette) vignette = MakeVignette();
                var c = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette, ScaleMode.StretchToFill, true);
                GUI.color = c;
                float y = Screen.height * .76f, h = 116;
                Panel(mid - 190, y, 380, h);
                Label(mid - 190, y + 4, 380, 40, (Mathf.RoundToInt(reading) % 100).ToString("00"), 30, Gold);
                if (safe.Found < safe.Digits)
                {
                    string turn;
                    Color tc = Color.white;
                    if (safe.Alternate)
                    {
                        bool right = safe.WantRight;
                        turn = right ? Lang.T("Turn RIGHT  →", "Tourne à DROITE  →") : Lang.T("←  Turn LEFT", "←  Tourne à GAUCHE");
                        if (way != 0 && (way == 1) != right) { turn += Lang.T("   (wrong way, no click)", "   (mauvais sens, pas de clic)"); tc = new Color(1f, .5f, .4f); }
                    }
                    else turn = Lang.T("Either way", "Dans un sens ou l'autre");
                    Label(mid - 190, y + 42, 380, 20, turn, 14, tc);
                }
                string dots = "";
                for (int i = 0; i < safe.Digits; i++)
                    dots += (safe.Alternate ? (Safe.TurnRight(i) ? "→" : "←") : "") + (i < safe.Found ? "●" : "○") + (i < safe.Digits - 1 ? "   " : "");
                Label(mid - 190, y + 62, 380, 22, dots, 16, Color.white);
                Label(mid - 190, y + 86, 380, 22, Lang.T("Mouse: turn    Left click: try number    E: let go", "Souris : tourner    Clic gauche : essayer    E : lâcher"), 13, new Color(.75f, .75f, .75f));
                if (safe.Strain > .5f)
                {
                    // How long the lock still holds before it groans (yellow), then before a monster comes (red).
                    float k = safe.Strain < 1f ? Mathf.InverseLerp(.5f, 1f, safe.Strain) : safe.Strain - 1f;
                    var c2 = GUI.color;
                    GUI.color = safe.Strain < 1f ? new Color(1f, .8f, .3f, .9f) : Color.Lerp(new Color(1f, .5f, .2f), new Color(1f, .15f, .1f), k);
                    GUI.DrawTexture(new Rect(mid - 188, y + h - 5, 376 * Mathf.Clamp01(k), 3), Texture2D.whiteTexture);
                    GUI.color = c2;
                    if (safe.Strain >= 1f)
                        Label(mid - 190, y + h, 380, 20, Lang.T("Taking too long: the safe is making noise.", "Trop long : le coffre fait du bruit."), 13, new Color(1f, .45f, .35f));
                }
            }
            else if (mode == Mode.Idle && looked != null && !looked.Open)
            {
                string text = Busy(looked) ? Lang.T("Someone is working this safe.", "Quelqu'un travaille sur ce coffre.") :
                    hold > 0 ? Lang.T("Crouching...", "Accroupi...") : Lang.T("Hold [E] to crack the safe", "Maintiens [E] pour forcer le coffre");
                float y = Screen.height * .66f;
                Panel(mid - 160, y, 320, 34);
                Label(mid - 160, y + 2, 320, 30, text, 15, Gold);
                if (hold > 0)
                {
                    var c = GUI.color;
                    GUI.color = Gold;
                    GUI.DrawTexture(new Rect(mid - 158, y + 30, 316 * Mathf.Clamp01(hold / Mathf.Max(.01f, ModConfig.HoldTime.Value)), 3), Texture2D.whiteTexture);
                    GUI.color = c;
                }
            }
            if (Time.time < flashUntil && flash != "")
            {
                float y = Screen.height * (mode == Mode.Active ? .71f : .6f);
                Label(mid - 250, y, 500, 30, flash, 17, flashColor);
            }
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

        internal static void Panel(float x, float y, float w, float h)
        {
            var c = GUI.color;
            GUI.color = new Color(.04f, .045f, .05f, .82f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Gold;
            GUI.DrawTexture(new Rect(x, y, w, 2), Texture2D.whiteTexture);
            GUI.color = c;
        }

        internal static void Label(float x, float y, float w, float h, string text, int size, Color color, bool left = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter,
                richText = false, wordWrap = false, clipping = TextClipping.Clip, fontStyle = FontStyle.Bold
            };
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), text, style);
        }
    }
}
