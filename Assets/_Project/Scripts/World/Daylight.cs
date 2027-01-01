using UnityEngine;

namespace Prehistoric
{
    // The sun, the sky, the light under the trees and the mist, from one clock (hours). Everything visual about the time of day is here.
    [ExecuteAlways]
    public sealed class Daylight : MonoBehaviour
    {
        public static Daylight I { get; private set; }
        public Light sun, door; public Material sky;
        [Range(0, 24)] public float hour = 7.2f;
        public float rain;      // 0..1
        public float minutesPerDay = 14f; public bool running = true;
        struct Look { public float h; public Color sun, top, low, amb, mist; public float inten, dens; }
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static readonly Look[] L =
        {
            new Look{h=0,    sun=C(.45f,.6f,1f), inten=.35f, top=C(.010f,.017f,.045f), low=C(.03f,.05f,.10f), amb=C(.05f,.075f,.14f), mist=C(.018f,.03f,.058f), dens=.0045f},
            new Look{h=5,    sun=C(.45f,.6f,1f), inten=.30f, top=C(.02f,.03f,.08f), low=C(.10f,.10f,.16f), amb=C(.07f,.09f,.16f), mist=C(.03f,.042f,.075f), dens=.006f},
            new Look{h=6.2f, sun=C(1f,.55f,.26f), inten=2.2f, top=C(.15f,.24f,.44f), low=C(.95f,.52f,.30f), amb=C(.27f,.29f,.34f), mist=C(.12f,.125f,.14f), dens=.0065f},
            new Look{h=8,    sun=C(1f,.78f,.50f), inten=4.6f, top=C(.24f,.42f,.72f), low=C(.92f,.80f,.62f), amb=C(.46f,.52f,.50f), mist=C(.125f,.165f,.145f), dens=.0050f},
            new Look{h=12,   sun=C(1f,.93f,.80f), inten=4.7f, top=C(.24f,.45f,.82f), low=C(.75f,.85f,.92f), amb=C(.60f,.70f,.66f), mist=C(.12f,.175f,.155f), dens=.0026f},
            new Look{h=17,   sun=C(1f,.76f,.46f), inten=4.4f, top=C(.24f,.38f,.66f), low=C(.95f,.75f,.52f), amb=C(.46f,.50f,.46f), mist=C(.135f,.15f,.12f), dens=.0040f},
            new Look{h=19,   sun=C(1f,.42f,.18f), inten=2.0f, top=C(.14f,.17f,.36f), low=C(.95f,.40f,.22f), amb=C(.24f,.23f,.28f), mist=C(.11f,.095f,.11f), dens=.0055f},
            new Look{h=20.3f,sun=C(.45f,.6f,1f), inten=.30f, top=C(.015f,.025f,.07f), low=C(.08f,.08f,.15f), amb=C(.06f,.08f,.15f), mist=C(.022f,.035f,.065f), dens=.005f},
            new Look{h=24,   sun=C(.45f,.6f,1f), inten=.35f, top=C(.010f,.017f,.045f), low=C(.03f,.05f,.10f), amb=C(.05f,.075f,.14f), mist=C(.018f,.03f,.058f), dens=.0045f},
        };
        public bool Night => hour < 5.6f || hour > 19.9f;
        public int day = 1; public float autumn, winter, flash, fire, ash, nightEyes; public float haze = 1, bright = 1; /* more light in the shade at night, for eyes made for it */ public float desert, dust, cover; /* open dry land; a dust storm; how deep under the ground you are, 0..1 */ public float blizzard, deep; /* driving snow; no daylight here at all, 0..1 */ public static float LeafLoss, Char; // season and the last day, all 0..1
        int frame;

        void OnEnable() { I = this; Apply(); }
        void Update()
        {
            if (Application.isPlaying && running && Time.timeScale > 0) { hour += Time.deltaTime * 24f / (minutesPerDay * 60f); if (hour >= 24f) { hour -= 24f; day++; } }
            Apply();
        }
        public void Apply()
        {
            int i = 0; while (i < L.Length - 2 && hour > L[i + 1].h) i++;
            Look a = L[i], b = L[i + 1]; float t = Mathf.InverseLerp(a.h, b.h, hour);
            Color M(Color x, Color y) => Color.Lerp(x, y, t);
            float dim = 1 - 0.75f * rain, inten = Mathf.Lerp(a.inten, b.inten, t) * (1 - 0.85f * rain);
            Color amb = M(a.amb, b.amb) * Mathf.Lerp(1, 0.6f, rain), sc = M(a.sun, b.sun), mist = M(a.mist, b.mist) * Mathf.Lerp(1, .8f, rain); Color skT = M(a.top, b.top), skL = M(a.low, b.low); float thick = 1, lift = nightEyes * Mathf.Clamp01(1 - inten / 1.6f);
            amb = Color.Lerp(amb, new Color(amb.r * .92f, amb.g * .98f, amb.b * 1.18f), winter); mist = Color.Lerp(mist, new Color(mist.r * 1.25f, mist.g * 1.2f, mist.b * 1.6f), winter * .8f); mist = Color.Lerp(mist, new Color(mist.r * 1.35f, mist.g * 1.02f, mist.b * .72f), autumn * (1 - winter) * .8f); thick += winter * .35f; inten *= 1 - winter * .25f; amb *= (1 + 1.1f * lift) * Mathf.Lerp(bright, 1, inten / 4.5f); mist *= 1 + .8f * lift;
            if (fire > 0) { float k = fire; amb = Color.Lerp(amb, new Color(.62f, .25f, .11f), k * .85f); mist = Color.Lerp(mist, new Color(.40f, .115f, .035f), k * .9f); skT = Color.Lerp(skT, new Color(1.1f, .22f, .06f), k); skL = Color.Lerp(skL, new Color(3.2f, .85f, .2f), k); sc = Color.Lerp(sc, new Color(1, .32f, .1f), k); inten = Mathf.Lerp(inten, 2.6f, k); thick += k * .6f; }
            if (ash > 0) { amb = Color.Lerp(amb, new Color(.33f, .34f, .36f), ash); mist = Color.Lerp(mist, new Color(.155f, .16f, .17f), ash); skT = Color.Lerp(skT, new Color(.32f, .33f, .35f), ash); skL = Color.Lerp(skL, new Color(.52f, .52f, .52f), ash); sc = Color.Lerp(sc, new Color(1, .93f, .82f), ash); inten = Mathf.Lerp(inten, 1.5f, ash); thick += ash * .5f; }
            if (desert > 0) { float k = desert, lit = Mathf.Clamp01(inten / 3); skL = Color.Lerp(skL, new Color(skL.r * 1.02f + .05f * lit, skL.g * .90f + .02f * lit, skL.b * .72f), k); skT = Color.Lerp(skT, new Color(skT.r * 1.25f, skT.g * 1.08f, skT.b * .86f), k); mist = Color.Lerp(mist, new Color(mist.r * 1.55f, mist.g * 1.12f, mist.b * .98f), k * lit); amb = Color.Lerp(amb, new Color(amb.r * 1.05f, amb.g * .97f, amb.b * .92f), k * lit); inten *= 1 + .16f * k * lit; }
            if (dust > 0) { float lit = Mathf.Lerp(.12f, 1, Mathf.Clamp01(inten / 3)); amb = Color.Lerp(amb, new Color(.50f, .31f, .17f) * lit, dust * .9f); mist = Color.Lerp(mist, new Color(.30f, .165f, .078f) * lit, dust); skT = Color.Lerp(skT, new Color(.62f, .36f, .18f) * lit, dust); skL = Color.Lerp(skL, new Color(.80f, .47f, .24f) * lit, dust); sc = Color.Lerp(sc, new Color(1, .62f, .32f), dust); inten *= 1 - .82f * dust; }
            if (blizzard > 0) { float lit = Mathf.Lerp(.06f, 1, Mathf.Clamp01(inten / 2.4f)), k = blizzard; amb = Color.Lerp(amb, new Color(.40f, .45f, .53f) * lit, k * .9f); mist = Color.Lerp(mist, new Color(.255f, .285f, .335f) * lit, k); skT = Color.Lerp(skT, new Color(.50f, .55f, .63f) * lit, k); skL = Color.Lerp(skL, new Color(.60f, .65f, .72f) * lit, k); sc = Color.Lerp(sc, new Color(.85f, .92f, 1), k); inten *= 1 - .86f * k; }
            if (flash > 0) { sc = Color.Lerp(sc, new Color(1, .97f, .92f), flash); inten += 15 * flash; skL += new Color(9, 8.6f, 8) * flash; skT += new Color(1.6f, 1.7f, 2) * flash; }
            if (sun)
            {   // the sun crosses in front of the hollow's opening (+z); the moon takes the same path at night
                bool nightSide = hour < 5.6f || hour > 19.9f; float f = nightSide ? Mathf.Repeat(hour - 19.9f, 24f) / 9.7f : (hour - 5.6f) / 14.3f;
                float az = Mathf.Lerp(-62f, 62f, f), el = Mathf.Lerp(9f, 9f, f) + Mathf.Sin(f * Mathf.PI) * 50f;
                az = Mathf.Lerp(az, 0, Mathf.Clamp01(flash * 4)); el = Mathf.Lerp(el, 7, Mathf.Clamp01(flash * 4)); var dir = Quaternion.Euler(-el, az, 0) * Vector3.forward; sun.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up); sun.color = sc; sun.intensity = inten;
            }
            Shader.SetGlobalVector("_PsAmbTop", (amb *= Mathf.Lerp(6.8f, 2.3f, inten / 2)) * 1.15f); Shader.SetGlobalVector("_PsAmbMid", amb * 0.62f); Shader.SetGlobalVector("_PsAmbLow", new Vector4(amb.r * .34f, amb.g * .32f, amb.b * .2f, 1));
            float dusk = .045f * (1 - Mathf.Clamp01(inten / 1.6f)); Shader.SetGlobalVector("_PsBounce", new Vector4(sc.r * inten * .046f + amb.r * .13f + dusk * .8f, sc.g * inten * .034f + amb.g * .12f + dusk * .8f, sc.b * inten * .023f + amb.b * .11f + dusk, 1) * (1 - .965f * deep));
            if (door) { door.color = Color.Lerp(amb, sc, .45f); door.intensity = 46f * (amb.g + inten * .07f); }
            Shader.SetGlobalVector("_PsWind", new Vector4(.8f, .6f, 0, Mathf.Lerp(.35f, 1f, Mathf.Max(rain, blizzard * 1.6f)))); Shader.SetGlobalVector("_PsWet", new Vector4(rain, 0, 0, 0));
            Shader.SetGlobalVector("_MistSun", sc * inten * (0.42f * (1 - .9f * blizzard)) /* no beams of light in driving snow */); Shader.SetGlobalVector("_MistSky", mist * dim);
            float dens = Mathf.Lerp(a.dens, b.dens, t) * (1 + rain * .8f) * thick * haze; if (desert > 0) dens = (dens * (1 + rain * 2) + dust * .11f) * (1 - .93f * cover); if (blizzard > 0) dens = Mathf.Lerp(dens, .0125f, blizzard); dens *= 1 - .9f * deep;
            Shader.SetGlobalVector("_MistP", new Vector4(dens, 0.0035f, 0, 0.62f)); Shader.SetGlobalVector("_MistQ", new Vector4(300f, dens * 0.8f, Application.isPlaying ? Time.frameCount % 32 : 0, 0));
            Shader.SetGlobalVector("_PsSkyTop", skT * dim); Shader.SetGlobalVector("_PsSkyLow", skL * dim); if (sky) { sky.SetVector("_SkyTop", skT * dim); sky.SetVector("_SkyLow", skL * dim); sky.SetVector("_SkySun", sc * inten * .3f * (1 - rain)); }
        }
    }
}
