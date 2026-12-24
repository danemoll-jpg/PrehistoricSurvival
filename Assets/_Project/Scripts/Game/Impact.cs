using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The last day. A light in the south, the shaking ground, then the sky fills with falling glass and turns into an oven. About three and a half minutes to carry food from the tree to the burrow.
    // Real order of events in Montana (light, earthquake, falling spherules, heat), with the hours between them squeezed together.
    public sealed class Impact : MonoBehaviour
    {
        public const float Hour = 13, End = 225; public Material glow, soft, tongue; public bool Running { get; private set; } public float T { get; private set; } public bool Over { get; private set; } int stored, buried, step; float paceR, paceT, heat, boom; ParticleSystem rain, ember, flame, ash; AudioSource roar, dead; readonly List<Light> fires = new List<Light>(); readonly List<Vector3> burning = new List<Vector3>(); string said;
        public float Heat => heat; Survival S => Survival.I;
        void Awake() { Uniforms(0, 0, 0); }
        static void Uniforms(float loss, float ch, float fire) { Daylight.LeafLoss = loss; Daylight.Char = ch; if (Daylight.I) Daylight.I.fire = fire; }

        ParticleSystem Make(string n, Material m, int max, bool world = true)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var a = p.main; a.maxParticles = max; a.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; a.playOnAwake = false; a.loop = true; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; var sh = p.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; return p;
        }
        void Build()
        {
            if (rain) return; rain = Make("Falling glass", glow, 2400); { var m = rain.main; m.startLifetime = 3.2f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(.3f, 1.1f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .34f, .07f, 1), new Color(1, .55f, .2f, 1)); var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-22, -14); v.y = new ParticleSystem.MinMaxCurve(-120, -85); v.z = new ParticleSystem.MinMaxCurve(-46, -34); var s = rain.shape; s.scale = new Vector3(260, 260, 4); s.rotation = new Vector3(90, 0, 0); var r = rain.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .09f; r.lengthScale = 1; }
            ember = Make("Embers", glow, 500); { var m = ember.main; m.startLifetime = new ParticleSystem.MinMaxCurve(3, 7); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(.025f, .09f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .28f, .05f, 1), new Color(1, .45f, .12f, 1)); var v = ember.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-5, 4); v.y = new ParticleSystem.MinMaxCurve(-3, 7); v.z = new ParticleSystem.MinMaxCurve(-8, 0); var s = ember.shape; s.scale = new Vector3(44, 26, 44); var o = ember.noise; o.enabled = true; o.strength = 3; o.frequency = .25f; }
            flame = Make("Fires", tongue, 2200); { var m = flame.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.9f); m.startSpeed = 0; var c = flame.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1, .8f, .45f), 0), new GradientColorKey(new Color(1, .42f, .12f), .35f), new GradientColorKey(new Color(.35f, .05f, .02f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.55f, .15f), new GradientAlphaKey(0, 1) }); c.color = gr; var z = flame.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .25f)); var e = flame.emission; e.enabled = false; var r = flame.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1.5f; r.velocityScale = .03f; r.maxParticleSize = 3; }
            ash = Make("Ash", soft, 700); { var m = ash.main; m.startLifetime = 9; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(.02f, .08f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(.5f, .5f, .5f, .8f), new Color(.25f, .25f, .25f, .8f)); var v = ash.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-1.2f, .6f); v.y = new ParticleSystem.MinMaxCurve(-2.2f, -.8f); v.z = new ParticleSystem.MinMaxCurve(-.8f, .8f); var s = ash.shape; s.scale = new Vector3(46, 26, 46); }
            roar = Sfx.Loop("sky_fire", Climber.I.cam.transform); dead = Sfx.Loop("wind_dead", Climber.I.cam.transform); paceR = S.rex.pace; paceT = S.trike.pace;
        }
        static void Rate(ParticleSystem p, float r) { var e = p.emission; e.enabled = r > 0; e.rateOverTime = r; if (r > 0 && !p.isPlaying) p.Play(); }

        public void Begin()
        {
            if (Running) return; Build(); stored = S.D.stored; buried = S.D.buried; Running = true; Over = false; T = 0; step = 0; heat = 0; boom = 0; S.thief.Gone(); S.thief.Hold(1e6f); S.bird.Hold(1e6f); S.raptor.gameObject.SetActive(false); S.snake.gameObject.SetActive(false); burning.Clear();
        }
        /// <summary>For the check: jump ahead.</summary>
        public void Skip(float t) => T = Mathf.Max(T, t);
        void Tell(string s) { if (said == s) return; said = s; S.Tell(s); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || !Climber.I) return; var eye = Climber.I.Eye; if (Over) { ash.transform.position = eye + Vector3.up * 5; roar.volume = Mathf.MoveTowards(roar.volume, 0, dt); dead.volume = Mathf.MoveTowards(dead.volume, .5f, dt * .3f); return; }
            if (!Running) return; T += dt; var L = Daylight.I; bool log = WorldInfo.I.InLog(Climber.I.transform.position);
            L.flash = T < 1.2f ? T / 1.2f : Mathf.Exp(-(T - 1.2f) / 3.2f); float sky = Mathf.Clamp01((T - 30) / 75); L.fire = sky; heat = Mathf.Clamp01((T - 95) / 110); Daylight.LeafLoss = heat * .8f; Daylight.Char = Mathf.Clamp01((T - 130) / 90) * .75f;
            if (step == 0) { step = 1; Tell("A light in the south, brighter than the sun."); }
            if (step == 1 && T > 9) { step = 2; Sfx.Play("quake", 1, 0); Tell("The ground is shaking!"); boom = 11; }
            if (step == 2 && T > 14) { step = 3; S.rex.pace = 62; S.trike.pace = 46; S.rex.Hide(); S.trike.Hide(); S.rex.Go(210); S.trike.Go(330); foreach (var h in S.herd) { h.grazes = false; h.pace = 50; h.Hide(); h.Go(300); } }
            if (step == 3 && T > 24) { step = 4; Tell("The sky is falling. Carry food from the store to the burrow under the log!"); }
            if (step == 4 && T > 95) { step = 5; Tell("It is getting hot. The tree will burn."); Sfx.Play("quake", .5f, .1f); boom = 5; }
            if (step == 5 && T > 160) { step = 6; Tell("Get into the burrow. Now!"); }
            boom = Mathf.Max(0, boom - dt); if (boom > 0) { float k = Mathf.Min(1, boom / 3) * .85f; Climber.I.Shake = k; S.Thump(k * .8f); }
            Rate(rain, T < 22 ? 0 : Mathf.Lerp(40, 640, (T - 22) / 80)); rain.transform.position = eye + new Vector3(24, 150, 60); Rate(ember, T < 45 || log ? 0 : Mathf.Lerp(5, 75, (T - 45) / 90)); ember.transform.position = eye; roar.volume = Mathf.MoveTowards(roar.volume, Mathf.Clamp01((T - 28) / 80) * (log ? .35f : S.Safe ? .5f : .85f), dt * .5f); if (T > 26 && Random.value < dt * Mathf.Lerp(.5f, 3, sky)) Sfx.At("ember", eye + Random.onUnitSphere * 26, .8f, 60);
            // fires: first far off, in the end the home tree itself
            int want = Mathf.Clamp((int)((T - 55) / 9), 0, 16); while (burning.Count < want) Ignite(burning.Count); foreach (var b in burning) Flames(b, dt);
            for (int i = 0; i < fires.Count; i++) fires[i].intensity = (i < burning.Count ? 1 : 0) * 900 * (.75f + .25f * Mathf.PerlinNoise(Time.time * 5, i * 9));
            // the oven: nothing at first, then more and more; the burrow is safe, the hollow only for a while
            if (!log && !S.Dead) { float k = Mathf.Max(0, S.Safe ? T - 165 : T - 100) / 100; S.D.health -= k * k * .16f * dt; if (S.D.health <= 0) { S.D.health = .001f; S.Burn(); } } if (T > End && log) Below();
        }
        void Ignite(int i)
        {
            // around the far trees; the last four on the home tree and its neighbours
            Vector3 at; if (i >= 12) { float a = i * 1.9f; at = new Vector3(Mathf.Cos(a) * 9, 138 + (i - 12) * 9, Mathf.Sin(a) * 9); } else { float a = -1.2f + i * .8f, d = i < 5 ? 190 - i * 8 : 140 - i * 5; at = new Vector3(Mathf.Sin(a) * d, 24 + i * 13 % 70, 70 + Mathf.Cos(a) * d); } burning.Add(at);
            if (fires.Count < 4) { var l = new GameObject("Fire").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Point; l.color = new Color(1, .42f, .12f); l.range = 120; l.shadows = LightShadows.None; l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(); fires.Add(l); l.transform.position = at + Vector3.up * 8; } else if (i >= 12) fires[i - 12].transform.position = at + new Vector3(0, 6, 8);
        }
        void Flames(Vector3 at, float dt)
        {
            int n = Mathf.FloorToInt(dt * 34 + Random.value); for (int i = 0; i < n; i++) { float w = at.y > 130 ? 5 : 16; Vector2 c = Random.insideUnitCircle * w; flame.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(c.x, Random.Range(-14, 14), c.y), velocity = new Vector3(Random.Range(-3, 3), Random.Range(12, 26), Random.Range(-5, 1)), startSize = Random.Range(5f, 15f) * (at.y > 130 ? .55f : 1), startColor = new Color(1, .72f, .5f, .5f) }, 1); }
        }
        public void Below() { if (!Running) return; Running = false; S.Finish(true); }
        void Quiet() { foreach (var p in new[] { rain, ember, flame, ash }) if (p) { Rate(p, 0); p.Clear(); } foreach (var l in fires) l.intensity = 0; burning.Clear(); }
        /// <summary>Overcome by the heat: the same day once more, from noon, with what was in the store then.</summary>
        public void Retry() { Running = false; Quiet(); Put(); S.D.stored = stored; S.D.buried = buried; Daylight.I.hour = Hour - .35f; S.raptor.gameObject.SetActive(true); }
        void Put() { if (roar) roar.volume = 0; if (dead) dead.volume = 0; Uniforms(0, 0, 0); if (Daylight.I) { Daylight.I.flash = 0; Daylight.I.ash = 0; } if (paceR > 0) { S.rex.pace = paceR; S.trike.pace = paceT; foreach (var h in S.herd) { h.pace = 15; h.grazes = true; } S.rex.Hide(); S.trike.Hide(); foreach (var h in S.herd) h.Hide(); } said = null; T = 0; heat = 0; }
        /// <summary>The world a year later.</summary>
        public void After() { Build(); Quiet(); Put(); Running = false; Over = true; Uniforms(1, 1, 0); Daylight.I.ash = 1; Rate(ash, 45); S.raptor.gameObject.SetActive(false); S.snake.gameObject.SetActive(false); S.thief.Hold(1e6f); S.bird.Hold(1e6f); }
        public void Clear() { if (rain) { Quiet(); Put(); } Running = Over = false; }
    }
}
