using UnityEngine;

namespace SafeCracking
{
    /// <summary>Small synthesized sounds, so the mod ships no audio files.</summary>
    internal static class Sfx
    {
        const int Hz = 22050;
        static AudioClip tick, click, bolt, clonk, creak, siren, hiss, rattle;
        internal static AudioClip Tick => tick ??= Make("tick", .035f, Tick_);
        internal static AudioClip Click => click ??= Make("click", .12f, Click_);
        internal static AudioClip Bolt => bolt ??= Make("bolt", .4f, Bolt_);
        internal static AudioClip Clonk => clonk ??= Make("clonk", 1.6f, Clonk_);
        internal static AudioClip Creak => creak ??= Make("creak", 1.3f, Creak_);
        internal static AudioClip Siren => siren ??= Make("siren", 1f, Siren_);
        internal static AudioClip Hiss => hiss ??= Make("hiss", 1f, Hiss_);
        internal static AudioClip Rattle => rattle ??= Make("rattle", .35f, Rattle_);

        static readonly System.Random rng = new System.Random(164);
        static float N() => (float)rng.NextDouble() * 2 - 1;
        static float S(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);

        static AudioClip Make(string name, float seconds, System.Func<float, float, float> f)
        {
            var data = new float[(int)(Hz * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(f((float)i / Hz, seconds), -1, 1);
            var clip = AudioClip.Create("SafeCracking." + name, data.Length, 1, Hz, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Tick_(float t, float d) => (N() * .5f + S(3400, t) * .5f) * Mathf.Exp(-t * 180) * .5f;

        static float Click_(float t, float d) =>
            (S(170, t) * .8f * Mathf.Exp(-t * 45) + S(2350, t) * .35f * Mathf.Exp(-t * 70) + N() * .3f * Mathf.Exp(-t * 260)) * .8f;

        static float Bolt_(float t, float d)
        {
            float thunk = (S(85, t) + .5f * S(140, t)) * Mathf.Exp(-t * 18) + N() * .35f * Mathf.Exp(-t * 90);
            float t2 = t - .12f;
            float slide = t2 > 0 ? N() * .18f * Mathf.Exp(-t2 * 25) * (1 + S(900, t2)) * .5f : 0;
            return (thunk + slide) * .8f;
        }

        static float Clonk_(float t, float d)
        {
            float body = (S(62, t) + .7f * S(97, t)) * Mathf.Exp(-t * 5f);
            float ring = (S(423, t) * .5f + S(1131, t) * .3f + S(2212, t) * .18f + S(3357, t) * .1f) * Mathf.Exp(-t * 2.6f);
            float hit = N() * Mathf.Exp(-t * 60);
            return (body * .9f + ring * .6f + hit * .6f) * .9f;
        }

        static float Creak_(float t, float d)
        {
            float f = 190 + 70 * Mathf.Sin(t * 5.3f) + 40 * Mathf.Sin(t * 13.1f);
            float saw = ((t * f) % 1f) * 2 - 1;
            float grain = Mathf.Abs(Mathf.Sin(t * 47)) > .6f ? 1 : .35f;
            return saw * grain * .22f * Mathf.Sin(Mathf.PI * t / d) + S(70, t) * .25f * Mathf.Exp(-(d - t) * 30);
        }

        static float Siren_(float t, float d)
        {
            float f = 650 + 550 * (.5f - .5f * Mathf.Cos(2 * Mathf.PI * t / d));
            float phase = 650 * t + 550 * (t * .5f - d / (4 * Mathf.PI) * Mathf.Sin(2 * Mathf.PI * t / d));
            float tri = Mathf.PingPong(phase * 2, 2) - 1;
            return tri * .45f;
        }

        static float hissLast;
        static float Hiss_(float t, float d)
        {
            hissLast = hissLast * .6f + N() * .4f;
            float edge = Mathf.Min(1, Mathf.Min(t, d - t) * 40);
            return hissLast * .35f * edge;
        }

        static float Rattle_(float t, float d)
        {
            float k = t % .045f;
            return (N() * .6f + S(2800, t) * .4f) * Mathf.Exp(-k * 160) * .45f * (1 - t / d);
        }
    }
}
